using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using XrMusicViz.Core;
using XrMusicViz.Look;
using XrMusicViz.Visuals;

namespace XrMusicViz.Tests
{
    /// <summary>
    /// Builds every catalog visual, runs it through silence, loud music with beats, a hand and a frame
    /// hitch, then tears it down. Unity fails the test on any error or exception log.
    /// </summary>
    public sealed class VisualSweepTests
    {
        const int WarmupTicks = 90;
        const int MeasuredTicks = 600;

        [UnityTest]
        public IEnumerator EveryVisual_RunsQuietAndLoud()
        {
            string path = ReportPath();
            StringBuilder report = null;
            if (path != null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                report = new StringBuilder("scene_number,scene,warmup_ticks,measured_ticks,mean_tick_ms,p50_tick_ms,p95_tick_ms,p99_tick_ms,max_tick_ms,gc_alloc_events,allocating_ticks,max_events_per_tick\n");
            }

            using var allocations = report == null ? default : CalibratedRecorder();
            var solid = new Material(Shader.Find("Unlit/Color"));
            var textured = new Material(Shader.Find("Unlit/Texture"));
            var context = new VisualContext
            {
                BarMaterial = VisualUtil.SolidMaterial(solid),
                TexturedMaterial = textured,
                BandCount = 48
            };
            var features = new AudioFeatures(48);
            Palette[] palettes = Palette.Presets();
            VisualBase[] visuals = VisualCatalog.CreateAll();
            Assert.That(visuals.Length, Is.EqualTo(VisualCatalogContract.Count));

            for (int v = 0; v < visuals.Length; v++)
            {
                VisualBase visual = visuals[v];
                var root = new GameObject(visual.Name);
                visual.Build(root.transform, context);
                Assert.That(visual.Framing.Radius, Is.InRange(0.1f, 10f), visual.Name + " framing radius");
                foreach (float aspect in new[] { 0.46f, 1.6f })
                    Assert.That(visual.Framing.FitRadius(60f, aspect), Is.InRange(0.2f, visual.Framing.Radius + 0.001f), visual.Name + " fit radius at aspect " + aspect);

                for (int frame = 0; frame < WarmupTicks; frame++)
                {
                    Fill(features, frame < 20 ? 0f : 1f, frame);
                    var hand = new VisualHandPoint
                    {
                        Active = frame > 45,
                        LocalPosition = new Vector3(0.3f * Mathf.Sin(frame * 0.2f), 0f, 0.1f),
                        Pinching = frame > 60,
                        Strength = 1f
                    };
                    visual.SetHandPoints(hand, default);
                    visual.Tick(features, palettes[v % palettes.Length], frame == 50 ? 0.25f : 1f / 72f);
                    if (frame % 30 == 29) yield return null;
                }

                Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                Assert.That(renderers.Length, Is.GreaterThan(0), visual.Name + " draws nothing");
                foreach (Renderer renderer in renderers)
                {
                    Assert.That(renderer.sharedMaterial, Is.Not.Null, visual.Name + "/" + renderer.name + " has no material");
                    Vector3 size = renderer.bounds.size;
                    float sum = size.x + size.y + size.z;
                    Assert.That(float.IsNaN(sum) || float.IsInfinity(sum), Is.False, visual.Name + "/" + renderer.name + " bounds");
                }

                if (report != null)
                    yield return ProfileTicks(v + 1, visual, features, palettes[v % palettes.Length], report, allocations);

                visual.Teardown();
                Object.Destroy(root);
                yield return null;
                Assert.That(context.BarMaterial != null, Is.True, visual.Name + " destroyed the shared material");
            }

            Object.Destroy(solid);
            Object.Destroy(textured);
            if (report != null) File.WriteAllText(path, report.ToString());
        }

        // Opt in with -visualSweepCsv <file> on a PlayMode test run. Normal smoke tests stay short.
        static string ReportPath()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-visualSweepCsv");
            if (i < 0) return null;
            if (++i >= args.Length || string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("-"))
                Assert.Fail("-visualSweepCsv requires a CSV output path");
            return Path.GetFullPath(args[i]);
        }

        // Unity Mono can return a constant zero for GC.GetAllocatedBytesForCurrentThread. The GC.Alloc
        // marker exposes an event count, so check both an empty window and three deliberate allocations.
        static ProfilerRecorder CalibratedRecorder()
        {
            Stopwatch.GetTimestamp();
            var recorder = new ProfilerRecorder(ProfilerCategory.Memory, "GC.Alloc", 1,
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread | ProfilerRecorderOptions.SumAllSamplesInFrame |
                ProfilerRecorderOptions.WrapAroundWhenCapacityReached);
            if (recorder.Valid)
            {
                recorder.Start();
                Stopwatch.GetTimestamp();
                Stopwatch.GetTimestamp();
                long control = ReadEvents(recorder);
                recorder.Start();
                for (int i = 0; i < 3; i++) System.GC.KeepAlive(new byte[128]);
                long probe = ReadEvents(recorder);
                UnityEngine.Debug.Log($"Visual sweep GC.Alloc calibration: control {control}, probe {probe} (expected 0, 3)");
                if (control == 0 && probe == 3) return recorder;
                recorder.Dispose();
            }

            UnityEngine.Debug.Log("Visual sweep GC.Alloc unavailable. Leaving allocation fields empty.");
            return default;
        }

        static long ReadEvents(ProfilerRecorder recorder)
        {
            recorder.Stop();
            long count = recorder.Count > 0 ? recorder.GetSample(0).Count : 0;
            recorder.Reset();
            return count;
        }

        // Elapsed time and main-thread GC.Alloc events for Tick alone. These synthetic ticks
        // are batched between renders and cannot measure headset frame rate, GPU time or input latency.
        static IEnumerator ProfileTicks(int number, VisualBase visual, AudioFeatures features, Palette palette,
            StringBuilder report, ProfilerRecorder allocations)
        {
            var elapsed = new long[MeasuredTicks];
            bool countEvents = allocations.Valid;
            long total = 0, events = 0, peakEvents = 0;
            int allocatingTicks = 0;
            for (int i = 0; i < MeasuredTicks; i++)
            {
                int phase = i % 120;
                Fill(features, phase < 20 ? 0f : 1f, WarmupTicks + i);
                visual.SetHandPoints(new VisualHandPoint
                {
                    Active = phase >= 40,
                    Pinching = phase >= 60 && phase < 100,
                    Direct = true,
                    LocalPosition = new Vector3(0.3f * Mathf.Sin(i * 0.2f), 0f, 0.1f),
                    Strength = 1f
                }, default);

                if (countEvents) allocations.Start();
                long start = Stopwatch.GetTimestamp();
                visual.Tick(features, palette, 1f / 72f);
                long duration = Stopwatch.GetTimestamp() - start;
                long allocated = countEvents ? ReadEvents(allocations) : 0;

                elapsed[i] = duration;
                total += duration;
                events += allocated;
                if (allocated > 0) allocatingTicks++;
                if (allocated > peakEvents) peakEvents = allocated;
                if (i % 30 == 29) yield return null;
            }

            System.Array.Sort(elapsed);
            double ms = 1000.0 / Stopwatch.Frequency;
            double Percentile(int p) => elapsed[(p * MeasuredTicks + 99) / 100 - 1] * ms;
            report.AppendFormat(CultureInfo.InvariantCulture,
                "{0},\"{1}\",{2},{3},{4:F6},{5:F6},{6:F6},{7:F6},{8:F6},{9},{10},{11}\n",
                number, visual.Name.Replace("\"", "\"\""), WarmupTicks, MeasuredTicks, total * ms / MeasuredTicks,
                Percentile(50), Percentile(95), Percentile(99), elapsed[MeasuredTicks - 1] * ms,
                countEvents ? events : (long?)null, countEvents ? allocatingTicks : (int?)null,
                countEvents ? peakEvents : (long?)null);
        }

        static void Fill(AudioFeatures f, float level, int frame)
        {
            for (int i = 0; i < f.BandCount; i++)
            {
                f.Bands[i] = level * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(i * 0.37f + frame * 0.11f)));
                f.Peaks[i] = Mathf.Min(1f, f.Bands[i] * 1.1f);
                f.BandBeats[i] = level > 0f && frame % 12 == 0 && i % 6 == 0;
            }

            for (int i = 0; i < f.Waveform.Length; i++) f.Waveform[i] = level * Mathf.Sin(i * 0.2f + frame);

            bool beat = level > 0f && frame % 24 == 0;
            float pulse = level * Mathf.Max(0f, 1f - (frame % 24) / 12f);
            f.Loudness = level * 0.9f;
            f.Rms = level * 0.6f;
            f.Bass = level * 0.8f;
            f.Mid = level * 0.7f;
            f.Treble = level * 0.6f;
            f.Centroid = 0.5f;
            f.Flux = level * 0.5f;
            f.Energy = level * 0.7f;
            f.Silent = level <= 0f;
            f.Beat = beat;
            f.MidBeat = level > 0f && frame % 18 == 0;
            f.TrebleBeat = level > 0f && frame % 9 == 0;
            f.BeatStrength = beat ? 1f : 0f;
            f.Pulse = pulse;
            f.BassHit = pulse;
            f.MidHit = pulse * 0.7f;
            f.TrebleHit = pulse * 0.5f;
            f.Time = frame / 72f;
        }
    }
}
