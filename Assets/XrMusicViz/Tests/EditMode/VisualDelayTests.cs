using NUnit.Framework;
using XrMusicViz.Core;

namespace XrMusicViz.Tests
{
    public class VisualDelayTests
    {
        [Test]
        public void DelaysAudioAnalysisAndPlayheadTogetherWithoutReusingTheOldSource()
        {
            var delay = new VisualDelay(2);
            float[] frame = { 1, 2 };
            Assert.AreEqual(-1, delay.Process(frame, 10, 0, 125));
            CollectionAssert.AreEqual(new float[2], frame);
            frame[0] = 3;
            Assert.AreEqual(-1, delay.Process(frame, 11, .10, 125));
            Assert.AreEqual(10, delay.Process(frame, 12, .125, 125));
            CollectionAssert.AreEqual(new float[] { 1, 2 }, frame);
            Assert.AreEqual(11, delay.Process(frame, 13, .23, 125));
            Assert.AreEqual(3, frame[0]);
            delay.Reset();
            Assert.AreEqual(-1, delay.Process(frame, 14, 1, 125));
            frame[0] = 4;
            Assert.AreEqual(15, delay.Process(frame, 15, 2, 0));
            Assert.AreEqual(4, frame[0]);
        }

        [Test]
        public void HoldsThreeHundredMillisecondsAtHighRefreshWithoutAllocating()
        {
            var delay = new VisualDelay(1);
            var frame = new float[1];
            delay.Process(frame, 0, 0, 300);
            int step = -1;
            long start = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 1; i <= 240; i++)
            {
                frame[0] = i;
                step = delay.Process(frame, i, i / 240d, 300);
            }
            long used = System.GC.GetAllocatedBytesForCurrentThread() - start;
            Assert.AreEqual(0, used);
            Assert.AreEqual(168, step);
            Assert.AreEqual(step, frame[0]);
        }
    }
}
