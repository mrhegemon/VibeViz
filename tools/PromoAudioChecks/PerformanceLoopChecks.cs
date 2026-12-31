using XrMusicViz.Audio;
using Groove = XrMusicViz.Audio.ArcaneSynthInput.GroovePreset;

static class PerformanceLoopChecks
{
    enum Take { LiveOnly, Recorded, ManualReplay }

    public static void Run()
    {
        foreach (int rate in new[] { 44100, 48000 })
        foreach (Groove groove in Enum.GetValues<Groove>())
            CheckReplay(rate, groove);
        CheckLifecycle();
        CheckLocalPerformance();
        CheckAllocations();
        Console.WriteLine("Loop PCM matched manual replay on all four grooves at 44.1 and 48 kHz with 127 and 2048 frame callbacks.");
    }

    // Compute the sixteenth-note boundaries independently of the synth's accumulator.
    static int Boundary(ArcaneSynthInput synth, int step) =>
        (int)Math.Ceiling(15d * synth.SampleRate * step / synth.Bpm);

    static void CheckReplay(int rate, Groove groove)
    {
        // One isolated input per take. A short pinch should survive even between ticks.
        bool harp = groove is Groove.Breakbeat or Groove.AmbientPulse;
        int heldSteps = groove == Groove.AmbientPulse ? 2 : 1;
        var clock = new ArcaneSynthInput(rate);
        clock.SetGroove(groove);
        int commit = Boundary(clock, 64);
        // The callback renders the triggering sample as part of the step it enters.
        int repeat = Boundary(clock, 65) - 1;
        int release = Boundary(clock, 65 + heldSteps) - 1;
        string label = $"{groove} at {rate} Hz";

        float[] Render(Take take, int block)
        {
            var synth = new ArcaneSynthInput(rate);
            synth.SetGroove(groove);
            synth.Start();
            float[] buffer = new float[2 * block];
            float[] pcm = new float[2 * (release + 1024)];
            int frame = 0;
            void Until(int end)
            {
                Pump(synth, buffer, end - frame, pcm, frame);
                frame = end;
            }
            void Strike()
            {
                if (harp) synth.SetAirHarp(true, 0.72f, 0.36f);
                else synth.TriggerPad(groove == Groove.House ? 3 : 6, 0.63f);
            }

            if (take == Take.Recorded) synth.ToggleLoopRecording();
            Until(37);
            Strike();
            if (harp)
            {
                if (heldSteps == 1) Until(291);
                else
                {
                    // A tracking update after the second tick is still the same hold.
                    // Releasing before tick three must not record an extra subdivision.
                    Until(Boundary(synth, 2) + 111);
                    synth.SetAirHarp(true, 0.72f, 0.36f);
                    Until(Boundary(synth, 2) + 291);
                }
                synth.SetAirHarp(false, 0f, 0f);
            }
            Until(commit - 1);
            if (take == Take.Recorded)
                Require(synth.LoopRecording && !synth.HasLoop && synth.LoopStep == 63, label + " early commit");
            Until(commit);
            if (take == Take.Recorded)
                Require(!synth.LoopRecording && synth.HasLoop && synth.LoopStep == 0, label + " missed commit");
            if (take == Take.ManualReplay)
            {
                Until(repeat);
                Strike();
                Until(release);
                if (harp) synth.SetAirHarp(false, 0f, 0f);
            }
            Until(pcm.Length / 2);
            synth.Stop();
            return pcm;
        }

        var live = Render(Take.LiveOnly, 512);
        var recorded = Render(Take.Recorded, 127);
        Require(recorded.AsSpan(0, 2 * repeat).SequenceEqual(live.AsSpan(0, 2 * repeat)), label + " duplicated live input");
        Require(!recorded.AsSpan(2 * repeat, 512).SequenceEqual(live.AsSpan(2 * repeat, 512)), label + " no replay");
        Require(recorded.SequenceEqual(Render(Take.ManualReplay, 512)), label + " replay differs from manual input");
        Require(recorded.SequenceEqual(Render(Take.Recorded, 2048)), label + " callback-dependent PCM");
    }

    static void CheckLifecycle()
    {
        var synth = new ArcaneSynthInput();
        var buffer = new float[1024];
        synth.Start();
        synth.SetBeatEnabled(false);
        synth.ToggleLoopRecording();
        Require(synth.BeatEnabled && synth.LoopRecording, "record must start the clock");
        synth.TriggerPad(3);
        Pump(synth, buffer, Boundary(synth, 2));
        synth.SetBeatEnabled(false);
        Require(!synth.LoopRecording && synth.HasLoop && synth.LoopStep == 2, "pause must finish the take");
        Pump(synth, buffer, Boundary(synth, 3));
        Require(synth.LoopStep == 2 && synth.CurrentStep == 2, "paused clock moved");
        synth.ToggleBeat();
        synth.ToggleLoopRecording();
        synth.SetAirHarp(true, 0.4f, 0.3f);
        synth.EndLiveInput();
        Require(!synth.LoopRecording && synth.CanUndoLoop, "lost live input left the take open");
        synth.UndoLoop();
        Require(synth.HasLoop && !synth.CanUndoLoop, "undo must retain first pass");
        synth.ToggleLoopRecording();
        synth.TriggerPad(5);
        synth.Stop();
        Require(!synth.IsRunning && !synth.LoopRecording && synth.HasLoop && synth.CanUndoLoop, "stop must finish overdub");
        Array.Clear(buffer);
        synth.RenderStereo(buffer, buffer.Length, 2);
        Require(buffer.All(x => x == 0f) && synth.LoopStep == 2, "stopped callback changed output or clock");
        synth.Start();
        Pump(synth, buffer, Boundary(synth, 1));
        Require(synth.LoopStep == 3 && synth.CurrentStep == 3, "restart lost loop alignment");
        synth.ClearLoop();
        Require(!synth.HasLoop && synth.UndoClear && synth.LoopStep == 0, "clear must be reversible");
        synth.UndoLoop();
        Require(synth.HasLoop && !synth.CanUndoLoop, "cleared take did not return");
        synth.Stop();
    }

    static void CheckLocalPerformance()
    {
        foreach (int rate in new[] { 44100, 48000 })
        {
            var synth = new ArcaneSynthInput(rate);
            var buffer = new float[254];
            synth.Start();
            synth.ToggleCountIn();
            synth.ToggleLoopRecording();
            Require(synth.CountInBeats == 4 && synth.LoopRecording, "missing count-in");
            synth.TriggerPad(3);
            Pump(synth, buffer, Boundary(synth, 16) - 1);
            Require(synth.CountInBeats == 1 && !synth.HasLoop, "count-in ended early");
            Pump(synth, buffer, 1);
            Require(synth.CountInBeats == 0 && synth.LoopRecording, "record did not start on time");
            synth.TriggerPad(6);
            synth.SetAirHarp(true, 0.25f, 0.7f);
            synth.EndLiveInput();
            synth.CycleScale();
            synth.ToggleMetronome();
            for (int groove = 0; groove < 4; groove++)
            {
                synth.SetGroove((Groove)groove);
                synth.ToggleStep(groove, 11);
            }
            string state = synth.SavePerformance();
            var restored = new ArcaneSynthInput(rate);
            Require(restored.LoadPerformance(state) && restored.SavePerformance() == state, "incomplete save");
            Require(restored.HasLoop && restored.CountInEnabled && restored.Metronome, "settings lost");
            Require(XrMusicViz.Core.SynthPerformance.TryDecode(state, out var notes) &&
                notes.Hits[3] == 0 && notes.Hits[6] > 0 && notes.Harp[0].Active, "wrong recorded events");
            notes.Hits[6] = float.NaN;
            Require(!restored.LoadPerformance(notes.Encode()) && !restored.LoadPerformance(state[1..]) &&
                restored.SavePerformance() == state, "corrupt save changed a live performance");
            restored.ToggleLoopRecording();
            restored.EndLiveInput();
            Require(!restored.LoopRecording && restored.HasLoop, "interrupted countdown damaged loop");
        }
        Console.WriteLine("Count-in, local performance round trip, corrupt data and reversible clear passed.");
    }

    static void CheckAllocations()
    {
        var synth = new ArcaneSynthInput(48000);
        synth.SetGroove(Groove.AmbientPulse);
        synth.Start();
        var buffer = new float[1024];
        int frames = Boundary(synth, 64);
        void Exercise()
        {
            synth.ClearLoop();
            synth.ToggleLoopRecording();
            synth.TriggerPad(6);
            Pump(synth, buffer, frames);
            Require(!synth.LoopRecording && synth.HasLoop, "recording did not commit");
            synth.ToggleLoopRecording();
            synth.SetAirHarp(true, 0.4f, 0.3f);
            Pump(synth, buffer, 128);
            synth.SetAirHarp(false, 0f, 0f);
            Pump(synth, buffer, frames - 128);
            Require(!synth.LoopRecording && synth.CanUndoLoop, "overdub did not commit");
            Pump(synth, buffer, frames);
            synth.UndoLoop();
            Require(synth.HasLoop && !synth.CanUndoLoop, "overdub undo lost the original");
        }
        Exercise();
        long before = GC.GetAllocatedBytesForCurrentThread();
        Exercise();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        synth.Stop();
        Require(allocated == 0, $"loop allocated {allocated} managed bytes after warm-up");
        Console.WriteLine($"Zero managed bytes in {3 * frames:N0} warmed frames of recording, overdub and playback.");
    }

    static void Pump(ArcaneSynthInput synth, float[] buffer, int frames, float[] pcm = null, int offset = 0)
    {
        while (frames > 0)
        {
            int count = Math.Min(frames, buffer.Length / 2);
            Array.Clear(buffer, 0, 2 * count);
            synth.RenderStereo(buffer, 2 * count, 2);
            if (pcm != null) Array.Copy(buffer, 0, pcm, 2 * offset, 2 * count);
            offset += count;
            frames -= count;
        }
    }

    static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidOperationException(reason);
    }
}
