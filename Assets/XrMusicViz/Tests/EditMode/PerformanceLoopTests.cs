using NUnit.Framework;
using XrMusicViz.Core;

namespace XrMusicViz.Tests
{
    public sealed class PerformanceLoopTests
    {
        [Test]
        public void OverdubCrossesTheLoopBoundaryAndUndoRestoresEveryStep()
        {
            var loop = new PerformanceLoop();
            loop.Begin();
            for (int i = 0; i < 64; i++)
            {
                loop.RecordPad(i % 8, 0.65f);
                Assert.That(loop.Advance(out _).Length, Is.Zero, "The live layer must not echo");
            }
            Assert.That(loop.Recording, Is.False);
            Assert.That(loop.HasLoop && loop.CanUndo);
            for (int i = 0; i < 37; i++) loop.Advance(out _);

            loop.Begin();
            for (int i = 0; i < 64; i++)
            {
                int step = (37 + i) % 64;
                Assert.That(loop.Step, Is.EqualTo(step));
                loop.RecordPad((step + 1) % 8, 0.9f);
                if (step == 63) loop.RecordHarp(0.7f, 0.4f);
                var previous = loop.Advance(out var note);
                Assert.That(previous[step % 8], Is.EqualTo(0.65f));
                Assert.That(previous[(step + 1) % 8], Is.Zero);
                Assert.That(note.Active, Is.False);
            }
            Assert.That(loop.Step, Is.EqualTo(37));
            for (int i = 0; i < 64; i++)
            {
                int step = loop.Step;
                var mix = loop.Advance(out var harp);
                Assert.That(mix[step % 8], Is.EqualTo(0.65f));
                Assert.That(mix[(step + 1) % 8], Is.EqualTo(0.9f));
                Assert.That(harp.Active, Is.EqualTo(step == 63));
                if (harp.Active)
                {
                    Assert.That(harp.Pitch, Is.EqualTo(0.7f));
                    Assert.That(harp.Filter, Is.EqualTo(0.4f));
                }
            }
            loop.Undo();
            Assert.That(loop.HasLoop && !loop.CanUndo);
            for (int i = 0; i < 64; i++)
            {
                int step = loop.Step;
                var first = loop.Advance(out var note);
                Assert.That(first[step % 8], Is.EqualTo(0.65f));
                Assert.That(first[(step + 1) % 8], Is.Zero);
                Assert.That(note.Active, Is.False);
            }
        }

        [Test]
        public void FinishDoesNotEchoAndCancellingAnEditKeepsUndo()
        {
            var loop = new PerformanceLoop();
            loop.Begin();
            loop.RecordPad(7, 0.35f);
            loop.Finish();
            Assert.That(loop.Advance(out _).Length, Is.Zero);
            loop.Begin();
            loop.RecordPad(0, 0.9f);
            loop.Undo();
            Assert.That(!loop.Recording && loop.HasLoop && loop.CanUndo);
            for (int i = 1; i < 64; i++) Assert.That(loop.Advance(out _)[0], Is.Zero);
            Assert.That(loop.Advance(out _)[7], Is.EqualTo(0.35f));
            loop.Begin();
            for (int i = 0; i < 64; i++) loop.Advance(out _);
            loop.Undo();
            Assert.That(loop.HasLoop || loop.CanUndo, Is.False);
            Assert.That(loop.Step, Is.Zero);
        }

        [Test]
        public void ClearDuringRecordingDoesNotLeaveStaleHarpOrPadEvents()
        {
            var loop = new PerformanceLoop();
            loop.Begin();
            loop.RecordPad(2, 1f);
            loop.RecordHarp(1f, 1f);
            loop.Finish();
            loop.Begin();
            loop.RecordPad(5, 0.8f);
            loop.Clear();
            Assert.True(loop.UndoClear);
            Assert.That(loop.Advance(out var silent).Length, Is.Zero);
            Assert.False(silent.Active);
            loop.Clear();
            loop.Undo();
            Assert.That(loop.HasLoop && !loop.Recording && !loop.CanUndo);
            var recovered = loop.Advance(out var savedHarp);
            Assert.That(recovered[2], Is.EqualTo(1f));
            Assert.That(recovered[5], Is.EqualTo(0.8f));
            Assert.True(savedHarp.Active);
            loop.Clear();
            loop.Begin();
            loop.RecordPad(-1, 0.5f);
            loop.RecordPad(8, 0.5f);
            loop.Finish();
            Assert.That(loop.HasLoop, Is.False);
            loop.Begin();
            loop.RecordPad(1, 0.75f);
            for (int i = 0; i < 64; i++) loop.Advance(out _);
            var hits = loop.Advance(out var harp);
            Assert.That(harp.Active, Is.False);
            for (int pad = 0; pad < hits.Length; pad++)
                Assert.That(hits[pad], Is.EqualTo(pad == 1 ? 0.75f : 0f));
        }
    }
}
