using System.Text.RegularExpressions;
using XrMusicViz.Audio;
using XrMusicViz.Core;
using Groove = XrMusicViz.Audio.ArcaneSynthInput.GroovePreset;

static class BeatPreviewChecks
{
    static readonly BeatPattern Shared = new(0x9111, 0x1010, 0x4444, 0x9249);

    public static void Run()
    {
        CheckGuards();
        CheckBassPitches();
        foreach (int rate in new[] { 44100, 48000 })
        {
            CheckCancel(rate);
            CheckKeep(rate);
        }
        Console.WriteLine("Beat preview started silent, isolated the loop, resumed sample-exactly on Cancel and kept only the chosen groove, scale and grid.");
    }

    // Read the checked-in web table instead of duplicating its pitches in a fixture.
    // This keeps the offline checks independent of Node and audio hardware.
    static void CheckBassPitches()
    {
        string js = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "synth.js"));
        static int[] Integers(Group group) => group.Value.Split(',').Select(int.Parse).ToArray();
        var scales = Regex.Matches(js, @"notes:\s*\[([\d,\s]+)\]").Select(m => Integers(m.Groups[1])).ToArray();
        var degrees = Regex.Match(js, @"const deg = \[([\d,\s]+)\]\[step % (\d+)\]");
        var transpose = Regex.Match(js, @"const midi = scale\[deg % scale.length\] - (\d+)");
        Require(scales.Length == 4 && degrees.Success && transpose.Success, "check browser playBassStep contract");
        var pattern = Integers(degrees.Groups[1]);
        int period = int.Parse(degrees.Groups[2].Value), shift = int.Parse(transpose.Groups[1].Value);
        var bass = new BeatPattern(0, 0, 0, 0xffff);

        for (int scale = 0; scale < scales.Length; scale++)
        {
            void Check(ArcaneSynthInput synth, string mode)
            {
                synth.Start();
                synth.SetBeatEnabled(true);
                for (int step = 0; step < BeatPattern.Steps; step++)
                {
                    // Ambient at 48 kHz has an integer number of frames per step.
                    synth.StepDeterministic(15f / 96f);
                    int midi = scales[scale][pattern[step % period]] - shift;
                    double hz = 440 * Math.Pow(2, (midi - 69) / 12.0);
                    Require(synth.PlayingStep == step && Math.Abs(synth.PlayingBassHz - hz) < 0.001,
                        $"{mode} bass pitch mismatch on scale {scale}, step {step + 1}");
                }
            }

            var native = new ArcaneSynthInput();
            Require(native.BeginBeatPreview((int)Groove.AmbientPulse, scale, bass), "native preview rejected");
            Check(native, "preview");
            native.EndBeatPreview(keep: false);
            native.SetGroove(Groove.AmbientPulse);
            native.SetPattern(bass);
            native.StepDeterministic(45f / 96f);
            Require(Math.Abs(native.PlayingBassHz - 82.40689) < 0.001, "default native third step lost E2");

            var linux = new ArcaneSynthInput(browserBass: true);
            linux.SetGroove(Groove.AmbientPulse);
            for (int i = 0; i < scale; i++) linux.CycleScale();
            linux.SetPattern(bass);
            Check(linux, "local");
            Require(linux.BeginBeatPreview((int)Groove.AmbientPulse, scale, bass), "Linux preview rejected");
            linux.EndBeatPreview(keep: true);
            Check(linux, "kept");
            var restored = new ArcaneSynthInput(browserBass: true);
            Require(restored.LoadPerformance(linux.SavePerformance()), "Linux save rejected");
            Check(restored, "reopened");
        }
        Console.WriteLine("Browser bass pitches matched all 4 scales × 16 steps in preview, local, kept and reopened beats.");
    }

    static float[] Render(ArcaneSynthInput synth, int frames)
    {
        var pcm = new float[2 * frames];
        synth.RenderStereo(pcm, pcm.Length, 2);
        return pcm;
    }

    static void CheckGuards()
    {
        var synth = new ArcaneSynthInput();
        string saved = synth.SavePerformance();
        Require(!synth.BeginBeatPreview(-1, 0, Shared) && !synth.BeginBeatPreview(4, 0, Shared) &&
                !synth.BeginBeatPreview(0, -1, Shared) && !synth.BeginBeatPreview(0, 4, Shared) &&
                synth.SavePerformance() == saved, "invalid beat parameters");
        synth.ToggleLoopRecording();
        Require(!synth.BeginBeatPreview(0, 0, Shared) && synth.LoopRecording, "recording interrupted");
        synth.ToggleLoopRecording();
        synth.ToggleCountIn();
        synth.ToggleLoopRecording();
        Require(!synth.BeginBeatPreview(0, 0, Shared) && synth.CountInBeats == 4, "count-in interrupted");
    }

    static ArcaneSynthInput WithLocalMusic(int rate)
    {
        var synth = new ArcaneSynthInput(rate);
        synth.Start();
        synth.SetGroove(Groove.House);
        synth.ToggleStep(BeatPattern.Snare, 7);
        synth.CycleGroove();
        synth.ToggleStep(BeatPattern.Hat, 1);
        synth.CycleScale();
        synth.ToggleMetronome();
        synth.ToggleLoopRecording();
        synth.TriggerPad(5);
        synth.SetAirHarp(true, 0.5f, 0.8f);
        synth.StepDeterministic(0.22f);
        synth.EndLiveInput();
        synth.ToggleCountIn();
        synth.StepDeterministic(0.13f);
        Require(synth.HasLoop && synth.CanUndoLoop && synth.LoopStep > 0, "no local loop");
        return synth;
    }

    static void CheckCancel(int rate)
    {
        var synth = WithLocalMusic(rate);
        var control = WithLocalMusic(rate);
        string saved = synth.SavePerformance();
        int revision = synth.PerformanceRevision;
        Require(synth.BeginBeatPreview(0, 0, Shared) && synth.BeatPreviewActive && !synth.BeatEnabled &&
                synth.PlayingStep == -1 && synth.Pattern == Shared, "preview didn't open paused");
        Require(!synth.BeginBeatPreview(1, 2, default) && !synth.LoadPerformance(saved), "preview overwritten");
        synth.ToggleLoopRecording();
        synth.ClearLoop();
        synth.UndoLoop();
        synth.ToggleCountIn();
        synth.ToggleMetronome();
        synth.SetGroove(Groove.Breakbeat);
        synth.CycleGroove();
        synth.CycleScale();
        synth.TriggerPad(4);
        synth.SetAirHarp(true, 0.4f, 0.8f);
        Require(!synth.HasLoop && !synth.LoopRecording && !synth.Metronome && !synth.CountInEnabled &&
                synth.GrooveIndex == 0 && synth.ScaleIndex == 0 && synth.Bpm == 124f, "draft controls leaked");
        Require(Render(synth, rate).All(x => x == 0f), "local audio leaked into paused preview");
        synth.ToggleBeat();
        var reference = new ArcaneSynthInput(rate, browserBass: true);
        reference.Start();
        reference.SetGroove(Groove.House);
        reference.SetPattern(Shared);
        var first = Render(synth, rate / 5);
        Require(synth.PlayingStep == 0 && first.Any(x => x != 0f) &&
                first.SequenceEqual(Render(reference, rate / 5)), "preview first tick or PCM changed");
        Require(Render(synth, 2 * rate).SequenceEqual(Render(reference, 2 * rate)), "preview bar differs from Linux PCM");
        synth.ToggleStep(BeatPattern.Snare, 2);
        Require(synth.Pattern == Shared.Toggle(BeatPattern.Snare, 2), "preview edit");
        synth.ClearPattern();
        Require(synth.Pattern.IsEmpty, "preview clear");
        synth.ResetPattern();
        Require(!synth.PatternEdited, "preview reset");
        synth.SetPattern(Shared);
        Require(synth.Pattern == Shared && synth.SavePerformance() == saved &&
                synth.PerformanceRevision == revision, "preview affected local save");
        var block = new float[254];
        void EditAndRender()
        {
            for (int i = 0; i < 1024; i++)
            {
                synth.ToggleStep(BeatPattern.Hat, i % BeatPattern.Steps);
                Array.Clear(block);
                synth.RenderStereo(block, block.Length, 2);
            }
        }
        EditAndRender();
        long before = GC.GetAllocatedBytesForCurrentThread();
        EditAndRender();
        Require(GC.GetAllocatedBytesForCurrentThread() == before, "draft edits or callbacks allocated after warm-up");
        synth.EndBeatPreview(keep: false);
        Require(!synth.BeatPreviewActive && synth.BeatEnabled && synth.SavePerformance() == saved &&
                synth.PerformanceRevision == revision && synth.CanUndoLoop &&
                Render(synth, rate).SequenceEqual(Render(control, rate)), "cancel lost original PCM or state");
    }

    static void CheckKeep(int rate)
    {
        var synth = WithLocalMusic(rate);
        int revision = synth.PerformanceRevision;
        Require(SynthPerformance.TryDecode(synth.SavePerformance(), out var expected), "invalid original save");
        Require(synth.BeginBeatPreview(0, 3, Shared), "preview rejected");
        synth.ToggleStep(BeatPattern.Kick, 1);
        expected.Groove = 0;
        expected.Scale = 3;
        expected.Patterns[0] = Shared.Toggle(BeatPattern.Kick, 1);
        synth.EndBeatPreview(keep: true);
        Require(!synth.BeatPreviewActive && !synth.BeatEnabled && synth.SavePerformance() == expected.Encode() &&
                synth.PerformanceRevision == revision + 1 && Render(synth, rate).All(x => x == 0f),
                "keep lost edits, changed unrelated state or resumed old sound");
        synth.UndoLoop();
        Require(!synth.HasLoop && !synth.CanUndoLoop, "keep lost loop undo history");

        Require(synth.BeginBeatPreview(0, 3, default), "same groove preview rejected");
        synth.SetBeatEnabled(true);
        synth.StepDeterministic(0.33f);
        int step = synth.PlayingStep;
        synth.EndBeatPreview(keep: true);
        Require(synth.BeatEnabled && synth.Pattern.IsEmpty && step >= 0 && synth.PlayingStep == step,
                "keep lost the preview transport or empty pattern");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
