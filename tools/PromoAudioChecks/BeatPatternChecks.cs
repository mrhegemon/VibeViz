using XrMusicViz.Audio;
using XrMusicViz.Core;
using Groove = XrMusicViz.Audio.ArcaneSynthInput.GroovePreset;

static class BeatPatternChecks
{
    public static void Run()
    {
        CheckLanes();
        foreach (int rate in new[] { 44100, 48000 })
        foreach (Groove groove in Enum.GetValues<Groove>())
        {
            CheckReset(groove, rate);
            var manual = Render(groove, rate, 512, manual: true);
            foreach (int block in new[] { 127, 2048 })
                Require(manual.SequenceEqual(Render(groove, rate, block, manual: false)),
                    $"{groove} at {rate} Hz with {block}-frame callbacks: step edits or loop replay drifted");
        }
        Console.WriteLine("All four lanes played. Reset restored stock PCM. Step edits matched manual hits at bar and loop boundaries on every groove at 44.1 and 48 kHz.");
        CheckAllocations();
    }

    static void CheckReset(Groove groove, int rate)
    {
        // Start each comparison on a fresh clock. A full bar can span a fractional frame.
        float[] Bar(Action<ArcaneSynthInput> edit = null)
        {
            var synth = new ArcaneSynthInput(rate);
            synth.SetGroove(groove);
            edit?.Invoke(synth);
            synth.Start();
            var pcm = new float[2 * Boundary(synth, BeatPattern.Steps)];
            synth.RenderStereo(pcm, pcm.Length, 2);
            synth.Stop();
            return pcm;
        }
        var cleared = Bar(s => s.ClearPattern());
        Require(cleared.All(x => x == 0f), $"{groove} played after clearing the grid");
        var reset = Bar(s => { s.ClearPattern(); s.ResetPattern(); });
        Require(reset.Any(x => x != 0f) && reset.SequenceEqual(Bar()), $"{groove} reset changed the factory audio");
    }

    static void CheckLanes()
    {
        // One isolated hit per lane. The edit must survive a round trip to another groove.
        var hits = new List<float[]>();
        for (int lane = 0; lane < BeatPattern.Lanes; lane++)
        {
            var synth = new ArcaneSynthInput();
            synth.SetGroove(Groove.Synthwave);
            synth.ClearPattern();
            synth.ToggleStep(lane, 0);
            synth.CycleGroove();
            synth.ResetPattern();
            synth.SetGroove(Groove.Synthwave);
            synth.Start();
            int start = 2 * (Boundary(synth, 1) - 1);
            var pcm = new float[start + 1024];
            synth.RenderStereo(pcm, pcm.Length, 2);
            synth.Stop();
            Require(pcm.AsSpan(0, start).IndexOfAnyExcept(0f) < 0, $"lane {lane} played before the clock");
            Require(pcm[start] != 0f && pcm.All(float.IsFinite), $"lane {lane} silent or invalid");
            Require(!hits.Any(hit => pcm.SequenceEqual(hit)), $"lane {lane} duplicated a different voice");
            hits.Add(pcm);
        }
    }

    static int Boundary(ArcaneSynthInput synth, int tick) =>
        (int)Math.Ceiling(15d * synth.SampleRate * tick / synth.Bpm);

    // Compare live edits against manually scheduled pad hits with an empty sequencer.
    // The manual take uses neither the pattern editor nor the looper to schedule hits.
    static float[] Render(Groove groove, int rate, int block, bool manual)
    {
        var synth = new ArcaneSynthInput(rate);
        synth.SetGroove(groove);
        synth.ClearPattern();
        synth.Start();
        var buffer = new float[2 * block];
        var pcm = new float[2 * (Boundary(synth, 65) + 1024)];
        int frame = 0;
        void Until(int end)
        {
            while (frame < end)
            {
                int count = Math.Min(end - frame, block);
                Array.Clear(buffer);
                synth.RenderStereo(buffer, 2 * count, 2);
                Array.Copy(buffer, 0, pcm, 2 * frame, 2 * count);
                frame += count;
            }
        }

        if (!manual) synth.ToggleLoopRecording();
        synth.TriggerPad(3, 0.63f);
        if (manual)
        {
            for (int bar = 1; bar <= 3; bar++)
            {
                Until(Boundary(synth, 16 * bar) - 1);
                synth.TriggerPad(0, 0.95f);
                Until(Boundary(synth, 16 * bar + 1) - 1);
                synth.TriggerPad(2, 0.52f);
            }
            Until(Boundary(synth, 64) - 1);
            synth.TriggerPad(1, 0.82f);
            Until(Boundary(synth, 65) - 1);
            synth.TriggerPad(0, 0.95f);
            synth.TriggerPad(3, 0.63f);
        }
        else
        {
            // Edit immediately before each side of the wrap. Let subsequent bars run
            // through the same two cells with unrestricted audio callback boundaries.
            Until(Boundary(synth, 16) - 1);
            synth.ToggleStep(BeatPattern.Kick, 15);
            Until(Boundary(synth, 17) - 1);
            synth.ToggleStep(BeatPattern.Hat, 0);
            Until(Boundary(synth, 64) - 1);
            Require(synth.LoopRecording && synth.LoopStep == 63, "edits interrupted the take");
            synth.ClearPattern();
            synth.ToggleStep(BeatPattern.Snare, 15);
            Until(Boundary(synth, 64));
            Require(synth.HasLoop && synth.LoopStep == 0 && synth.PlayingStep == 15, "missed loop commit");
            Until(Boundary(synth, 65) - 1);
            synth.ToggleStep(BeatPattern.Kick, 0);
            Until(Boundary(synth, 65));
            synth.ResetPattern();
            Require(!synth.PatternEdited && synth.HasLoop && synth.LoopStep == 1 && synth.PlayingStep == 0,
                "restoring the groove changed loop playback");
        }
        Until(pcm.Length / 2);
        synth.Stop();
        return pcm;
    }

    static void CheckAllocations()
    {
        var synth = new ArcaneSynthInput();
        synth.Start();
        var buffer = new float[2 * 127];
        const int edits = 4096;
        void Exercise()
        {
            for (int i = 0; i < edits; i++)
            {
                if (i % 512 == 0) synth.CycleGroove();
                if (i % 512 == 128) synth.ClearPattern();
                if (i % 512 == 384) synth.ResetPattern();
                int lane = i / BeatPattern.Steps % BeatPattern.Lanes, step = i % BeatPattern.Steps;
                bool on = synth.Pattern.IsOn(lane, step);
                synth.ToggleStep(lane, step);
                Require(on != synth.Pattern.IsOn(lane, step), "toggle ignored");
                Array.Clear(buffer);
                synth.RenderStereo(buffer, buffer.Length, 2);
            }
        }
        Exercise();
        long before = GC.GetAllocatedBytesForCurrentThread();
        Exercise();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        synth.Stop();
        Require(allocated == 0, $"step edits allocated {allocated} managed bytes after warm-up");
        Console.WriteLine($"Zero managed bytes over {edits:N0} warmed step edits and audio callbacks.");
    }

    static void Require(bool ok, string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }
}
