using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using UnityEngine.XR;
using XrMusicViz.App.Hands;
using XrMusicViz.Core;
using Is = NUnit.Framework.Is;
using Tip = XrMusicViz.App.Hands.HandsPointer.TipState;

namespace XrMusicViz.Tests
{
    public sealed class ControllerHapticsTests
    {
        const float Dt = 1f / 90f;
        static readonly Tip Controller = new Tip { Tracked = true };
        static readonly AudioFeatures Beat = new AudioFeatures(1) { Beat = true, BeatStrength = 1f };

        sealed class Output : ControllerHaptics.IOutput
        {
            public int Sends, Stops;
            public float Amplitude, Seconds;
            public bool Available = true;

            public bool Send(InputDevice device, float amplitude, float seconds)
            {
                Sends++;
                Amplitude = amplitude;
                Seconds = seconds;
                return Available;
            }

            public void Stop(InputDevice device) => Stops++;
        }

        [TestCase(0.65f, 0.16f, 0.018f)]
        [TestCase(0.875f, 0.44f, 0.029f)]
        [TestCase(1.1f, 0.72f, 0.040f)]
        [TestCase(8f, 0.72f, 0.040f)]
        public void LiveNoteScalesAndClampsPulseEvenOnABeat(float velocity, float amplitude, float seconds)
        {
            var output = new Output();
            var haptics = new ControllerHaptics(output);
            haptics.Tick(Controller, true, velocity, Beat, Dt);
            for (int i = 0; i < 16; i++) haptics.Tick(Controller, true, 0f, Beat, Dt);
            haptics.Stop();
            Assert.That(output.Sends, Is.EqualTo(1));
            Assert.That(output.Amplitude, Is.EqualTo(amplitude).Within(0.0001f));
            Assert.That(output.Seconds, Is.EqualTo(seconds).Within(0.0001f));
            Assert.That(output.Stops, Is.Zero, "expired impulse");
        }

        [Test]
        public void OnlyTheActiveControllerPulsesAndHandoverStopsThePreviousImpulse()
        {
            var left = new Output();
            var right = new Output();
            var a = new ControllerHaptics(left);
            var b = new ControllerHaptics(right);
            var hand = new Tip { Tracked = true, IsHand = true };
            a.Tick(hand, true, 1f, Beat, Dt);
            b.Tick(Controller, true, 1f, Beat, Dt);
            Assert.That(left.Sends, Is.Zero);
            Assert.That(right.Sends, Is.EqualTo(1));
            b.Tick(hand, true, 1f, Beat, Dt);
            b.Tick(default, false, 0f, Beat, Dt);
            b.Tick(new Tip { Tracked = true, Reacquired = true }, true, 1f, Beat, Dt);
            b.Tick(new Tip { Tracked = true, PinchCanceled = true }, true, 1f, Beat, Dt);
            Assert.That(right.Stops, Is.EqualTo(1));
            Assert.That(right.Sends, Is.EqualTo(1));
            b.Tick(Controller, false, 0f, Beat, Dt);
            Assert.That(right.Sends, Is.EqualTo(2));
            Assert.That(right.Seconds, Is.EqualTo(0.045f));
            b.Tick(Controller, true, 0f, Beat, Dt);
            Assert.That(right.Stops, Is.EqualTo(2));
            Assert.That(right.Sends, Is.EqualTo(2));
        }

        [Test]
        public void UnsupportedDevicesAreNeverStoppedAndSuccessfulStopsAreIdempotent()
        {
            var output = new Output { Available = false };
            var haptics = new ControllerHaptics(output);
            haptics.Tick(Controller, true, 1f, Beat, Dt);
            haptics.Stop();
            Assert.That(output.Stops, Is.Zero);
            output.Available = true;
            haptics.Tick(Controller, true, 1f, Beat, Dt);
            haptics.Stop();
            haptics.Stop();
            Assert.That(output.Stops, Is.EqualTo(1));
            // The actual XR backend must also tolerate the absent device on a simulated pose.
            new ControllerHaptics().Tick(Controller, true, 1f, Beat, Dt);
        }

        [Test]
        public void WarmedRoutingWithSimulatedOutputDoesNotAllocate()
        {
            var haptics = new ControllerHaptics(new Output());
            haptics.Tick(Controller, true, 0.9f, Beat, Dt);
            haptics.Stop();
            Assert.That(() =>
            {
                for (int i = 0; i < 4096; i++)
                    haptics.Tick(Controller, true, i % 16 == 0 ? 0.9f : 0f, Beat, Dt);
            }, Is.Not.AllocatingGCMemory());
        }
    }
}
