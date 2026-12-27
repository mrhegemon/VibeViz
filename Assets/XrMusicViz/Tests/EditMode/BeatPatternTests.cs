using NUnit.Framework;
using XrMusicViz.Audio;
using XrMusicViz.Core;
using Groove = XrMusicViz.Audio.ArcaneSynthInput.GroovePreset;

namespace XrMusicViz.Tests
{
    public sealed class BeatPatternTests
    {
        [TestCase(Groove.House, 0x1111, 0x1010, 0x4444, 0x9249)]
        [TestCase(Groove.Synthwave, 0x1151, 0x1010, 0x5555, 0xFFFF)]
        [TestCase(Groove.Breakbeat, 0x0921, 0x2010, 0xFFFF, 0x8925)]
        [TestCase(Groove.AmbientPulse, 0x0101, 0x0010, 0x2244, 0x0501)]
        public void FactoryGroovesKeepAllFourOriginalVoices(Groove groove, int kick, int snare, int hat, int bass)
        {
            var synth = new ArcaneSynthInput();
            synth.SetGroove(groove);
            var masks = new[] { kick, snare, hat, bass };
            for (int lane = 0; lane < 4; lane++)
            for (int step = 0; step < 16; step++)
                Assert.That(synth.Pattern.IsOn(lane, step), Is.EqualTo((masks[lane] & (1 << step)) != 0));

            Assert.That(synth.PatternEdited, Is.False);
        }

        [Test]
        public void EveryCellCanBeChangedIndependentlyAndOutOfBoundsEditsAreIgnored()
        {
            var synth = new ArcaneSynthInput();
            synth.ClearPattern();
            Assert.That(synth.Pattern.IsEmpty);
            for (int lane = 0; lane < BeatPattern.Lanes; lane++)
            for (int step = 0; step < BeatPattern.Steps; step++)
            {
                synth.ToggleStep(lane, step);
                Assert.That(synth.Pattern.IsOn(lane, step));
                synth.ToggleStep(lane, step);
                Assert.That(synth.Pattern.IsEmpty);
            }

            synth.ToggleStep(-1, 15);
            synth.ToggleStep(4, 0);
            synth.ToggleStep(0, -1);
            synth.ToggleStep(0, 16);
            Assert.That(synth.Pattern.IsEmpty);
            synth.ToggleStep(3, 15);
            Assert.That(synth.Pattern.IsOn(0, -1) || synth.Pattern.IsOn(-1, 15), Is.False);
        }

        [Test]
        public void EditsFollowTheGrooveAndResetOnlyAffectsThisSessionAndGroove()
        {
            var synth = new ArcaneSynthInput();
            synth.Start();
            synth.SetGroove(Groove.House);
            var house = synth.Pattern;
            synth.ToggleStep(0, 0);
            Assert.That(synth.PatternEdited);
            Assert.That(house.IsOn(0, 0));
            Assert.That(synth.Pattern.IsOn(0, 0), Is.False);
            synth.ToggleStep(0, 0);
            Assert.That(synth.PatternEdited, Is.False);
            synth.ClearPattern();
            synth.CycleGroove();
            Assert.That(synth.PatternEdited, Is.False);
            var synthwave = synth.Pattern;
            synth.ToggleStep(3, 15);
            var edited = synth.Pattern;
            synth.Stop();
            synth.Start();
            synth.SetGroove(Groove.House);
            Assert.That(synth.Pattern.IsEmpty && synth.PatternEdited);
            synth.ResetPattern();
            Assert.That(synth.Pattern, Is.EqualTo(house));
            synth.CycleGroove();
            Assert.That(synth.Pattern, Is.EqualTo(edited));
            Assert.That(synth.PatternEdited);
            var other = new ArcaneSynthInput();
            other.SetGroove(Groove.Synthwave);
            Assert.That(other.Pattern, Is.EqualTo(synthwave));
            synth.Stop();
        }

        [Test]
        public void EditingKeepsThePausedPlayheadAndRecordedLoopIntactAtTheBarBoundary()
        {
            var synth = new ArcaneSynthInput(48000);
            synth.SetGroove(Groove.AmbientPulse); // 96 BPM, 7,500 samples per step.
            synth.Start();
            Assert.That(synth.PlayingStep, Is.EqualTo(-1));
            synth.ToggleLoopRecording();
            synth.TriggerPad(5);
            synth.StepDeterministic(2.5f);
            Assert.That(synth.PlayingStep, Is.EqualTo(15));
            Assert.That(synth.CurrentStep, Is.Zero);
            synth.ClearPattern();
            Assert.That(synth.LoopRecording);
            synth.SetBeatEnabled(false);
            synth.ToggleStep(0, 0);
            synth.ResetPattern();
            synth.StepDeterministic(0.5f);
            Assert.That(synth.BeatEnabled, Is.False);
            Assert.That(synth.PlayingStep, Is.EqualTo(15));
            Assert.That(synth.LoopStep, Is.EqualTo(16));
            Assert.That(synth.HasLoop && synth.CanUndoLoop);
            synth.ToggleStep(1, 0);
            synth.SetBeatEnabled(true);
            synth.StepDeterministic(0.15625f);
            Assert.That(synth.PlayingStep, Is.Zero);
            Assert.That(synth.LoopStep, Is.EqualTo(17));
            synth.ClearLoop();
            Assert.That(synth.PatternEdited);
            synth.Stop();
        }
    }
}
