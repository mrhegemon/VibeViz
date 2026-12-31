using NUnit.Framework;
using UnityEngine;
using XrMusicViz.App;
using XrMusicViz.App.Hands;

namespace XrMusicViz.Tests
{
    public sealed class PointerFilterTests
    {
        const float Frame = 1f / 72f;

        static PointerSample Hand(float gap = 0.045f, float x = 0f)
        {
            var sample = new PointerSample
            {
                Tip = new HandsPointer.TipState
                {
                    Tracked = true,
                    IsHand = true,
                    Position = new Vector3(x, 0f, 0.4f),
                    PalmPosition = new Vector3(x, 0f, 0.36f),
                    PalmNormal = Vector3.back,
                    AimValid = true,
                    AimOrigin = new Vector3(x, 0f, 0.32f),
                    AimDirection = Vector3.forward
                }
            };
            sample.SetFingerDistance(gap);
            return sample;
        }

        [Test]
        public void SteadierSettingDampsRestingAimButKeepsFastTravel()
        {
            var quick = new PointerFilter { Smoothing = 0 };
            var steady = new PointerFilter { Smoothing = 2 };
            quick.Step(Hand(), Frame, null);
            steady.Step(Hand(), Frame, null);
            var jitter = Hand(x: .002f);
            Assert.Less(steady.Step(jitter, Frame, null).AimOrigin.x, quick.Step(jitter, Frame, null).AimOrigin.x);
            var swipe = Hand(x: .065f);
            Assert.That(steady.Step(swipe, Frame, null).Position.x,
                Is.EqualTo(quick.Step(swipe, Frame, null).Position.x).Within(.0002f));
        }

        [Test]
        public void SelectProfileTakeoverRequiresReleaseBeforeFirstClick()
        {
            var filter = new PointerFilter();
            var pad = Hand();
            pad.Tip.IsHand = false;
            pad.SetControllerPress(0f, false);
            filter.Step(pad, Frame, null);
            pad.Tip.SelectIsPrimary = true;
            pad.SetControllerPress(1f, true);
            var changed = filter.Step(pad, Frame, null);
            Assert.IsTrue(changed.Reacquired);
            Assert.IsTrue(changed.PinchCanceled);
            Assert.IsFalse(filter.Step(pad, Frame, null).Pinching);
            pad.SetControllerPress(0f, false);
            filter.Step(pad, Frame, null);
            pad.SetControllerPress(1f, true);
            Assert.IsTrue(filter.Step(pad, Frame, null).Pinching);
        }

        [Test]
        public void FingerAndMetaHysteresisOnlyPressOnceAcrossThresholdJitter()
        {
            var side = new PointerFilter();
            Assert.False(side.Step(Hand(), Frame, null).Pinching);
            Assert.False(side.Step(Hand(0.030f), Frame, null).Pinching);
            Assert.True(side.Step(Hand(0.024f), Frame, null).Pinching);
            Assert.True(side.Step(Hand(0.031f), Frame, null).Pinching);
            Assert.False(side.Step(Hand(0.036f), Frame, null).Pinching);
            foreach (float strength in new[] { 0.91f, 0.84f, 0.71f, 0.69f })
            {
                PointerSample sample = Hand();
                sample.AddMetaPinch(strength, false);
                Assert.AreEqual(strength >= 0.7f, side.Step(sample, Frame, null).Pinching);
            }
        }

        [Test]
        public void LostHandOrThumbCancelsHeldPressAndRequiresReleaseToRearm()
        {
            foreach (bool loseHand in new[] { false, true })
            {
                var side = new PointerFilter();
                side.Step(Hand(), Frame, null);
                Assert.True(side.Step(Hand(0.018f), Frame, null).Pinching);
                PointerSample lost = loseHand ? default : Hand(0.018f, 0.08f);
                lost.HasPinch = false;
                var canceled = side.Step(lost, Frame, null);
                Assert.AreEqual(!loseHand, canceled.Tracked);
                Assert.True(canceled.PinchCanceled);
                Assert.False(canceled.Pinching);
                Assert.AreEqual(Vector3.zero, canceled.Velocity);
                var returned = side.Step(Hand(0.018f), Frame, null);
                Assert.AreEqual(loseHand, returned.Reacquired);
                Assert.False(returned.Pinching);
                Assert.False(side.Step(Hand(0.029f), Frame, null).Pinching);
                Assert.False(side.Step(Hand(), Frame, null).Pinching);
                Assert.True(side.Step(Hand(0.02f), Frame, null).Pinching);
            }
        }

        [Test]
        public void ReturningHeldPressCannotPokeOrSummonUntilReleased()
        {
            foreach (bool hand in new[] { true, false })
            {
                var side = new PointerFilter();
                var pad = new PadPress();
                var summon = new PalmSummon();
                var held = Hand(0.018f);
                held.Tip.IsHand = hand;
                if (!hand) held.SetControllerPress(1f, true);
                for (int i = 0; i < 40; i++)
                {
                    var tip = side.Step(held, Frame, Vector3.zero);
                    Assert.False(pad.Tick(tip, i < 4 ? -0.03f : 0f), "held press became a poke");
                    Assert.False(summon.Tick(tip, false, Frame), "held pinch became an open palm");
                }

                var open = Hand();
                open.Tip.IsHand = hand;
                if (!hand) open.SetControllerPress(0f, false);
                Assert.False(pad.Tick(side.Step(open, Frame, null), 0f));
                Assert.False(pad.Tick(side.Step(open, Frame, null), -0.03f));
                Assert.True(pad.Tick(side.Step(open, Frame, null), 0f));
            }
        }

        [Test]
        public void ControllerTakeoverRequiresNeutralOnThatSideOnly()
        {
            var left = new PointerFilter();
            var right = new PointerFilter();
            left.Step(Hand(), Frame, null);
            right.Step(Hand(), Frame, null);
            var pad = Hand();
            pad.Tip.IsHand = false;
            pad.Tip.Thumbstick = Vector2.right;
            pad.SetControllerPress(0.9f, false);
            var changed = left.Step(pad, Frame, Vector3.zero);
            Assert.True(changed.Reacquired);
            Assert.False(changed.Pinching);
            Assert.False(changed.PalmUpToHead);
            Assert.AreEqual(Vector2.zero, changed.Thumbstick);
            Assert.True(right.Step(Hand(0.015f), Frame, null).Pinching);

            pad.Tip.Thumbstick = Vector2.zero;
            pad.SetControllerPress(0f, false);
            left.Step(pad, Frame, null);
            pad.Tip.Thumbstick = Vector2.right;
            pad.SetControllerPress(0f, true);
            var pressed = left.Step(pad, Frame, null);
            Assert.True(pressed.Pinching);
            Assert.AreEqual(Vector2.right, pressed.Thumbstick);
            pad.SetControllerPress(0.45f, false);
            Assert.True(left.Step(pad, Frame, null).Pinching);
            pad.SetControllerPress(0.4f, false);
            Assert.False(left.Step(pad, Frame, null).Pinching);
        }

        [Test]
        public void ControllerShortcutsNeedTheirOwnReleaseAfterReconnectOrMissingSample()
        {
            var primary = new XrButton(UnityEngine.XR.CommonUsages.primaryButton);
            var menu = new XrButton(UnityEngine.XR.CommonUsages.menuButton);
            Assert.False(primary.Step(true, true));
            Assert.False(primary.Step(true, false));
            Assert.False(menu.Step(false, true));
            Assert.True(menu.Step(true, false));
            Assert.False(menu.Step(true, false));
            Assert.False(primary.Step(false, false));
            Assert.False(primary.Step(true, true), "controller changed while press was armed");
            Assert.False(primary.Step(false, false));
            Assert.False(primary.Step(null, false));
            Assert.False(primary.Step(true, false), "missing feature cannot count as a release");
            Assert.False(primary.Step(false, false));
            Assert.True(primary.Step(true, false));
            Assert.False(primary.Step(false, false));
            Assert.False(primary.WasPressedThisFrame(Hand().Tip));
            Assert.False(primary.Step(true, false), "an intervening hand disarms the old controller");
        }

        [Test]
        public void ReservedPalmCanSummonButCannotCarryAPinchIntoThePanel()
        {
            var side = new PointerFilter();
            var summon = new PalmSummon();
            var palm = Hand();
            palm.Tip.PalmOnly = true;
            palm.HasPinch = false;
            side.Step(Hand(), Frame, null);
            Assert.True(side.Step(Hand(0.015f), Frame, null).Pinching);
            var canceled = side.Step(palm, Frame, Vector3.zero);
            Assert.True(canceled.PinchCanceled);
            int calls = 0;
            for (int i = 0; i < 60; i++)
            {
                var tip = side.Step(palm, Frame, Vector3.zero);
                if (summon.Tick(tip, false, Frame)) calls++;
                Assert.False(tip.Pinching);
            }
            Assert.AreEqual(1, calls);
            var returned = side.Step(Hand(0.015f), Frame, null);
            Assert.True(returned.Reacquired);
            Assert.False(returned.Pinching);
        }

        [Test]
        public void SmallJitterIsDampedButLargeMotionIsResponsiveAndJumpsReset()
        {
            var side = new PointerFilter();
            side.Step(Hand(), Frame, null);
            var small = Hand(x: 0.002f);
            small.Tip.AimDirection = new Vector3(0.015f, 0f, 1f).normalized;
            var still = side.Step(small, Frame, null);
            Assert.That(still.Position.x, Is.InRange(0.0001f, 0.001f));
            Assert.That(still.AimDirection.x, Is.InRange(0.001f, 0.0075f));
            Assert.That(still.AimDirection.magnitude, Is.EqualTo(1f).Within(0.001f));
            var moving = side.Step(Hand(0.02f, 0.05f), Frame, null);
            Assert.Greater(moving.Position.x, 0.04f);
            Assert.Greater(moving.Velocity.x, 0.5f);
            var jump = side.Step(Hand(0.02f, 0.4f), Frame, null);
            Assert.True(jump.Reacquired);
            Assert.True(jump.PinchCanceled);
            Assert.AreEqual(0.4f, jump.Position.x);
            Assert.AreEqual(Vector3.zero, jump.Velocity);
            Assert.True(side.Step(Hand(x: 0.42f), 0.1f, null).Reacquired);
        }

        [Test]
        public void PalmSummonRequiresARealPalmAndKeepsHysteresisAtTheEdge()
        {
            var side = new PointerFilter();
            var sample = Hand();
            sample.Tip.PalmNormal = new Vector3(0.8f, 0f, -0.6f);
            Assert.False(side.Step(sample, Frame, Vector3.zero).PalmUpToHead);
            Assert.True(side.Step(Hand(), Frame, Vector3.zero).PalmUpToHead);
            Assert.True(side.Step(sample, Frame, Vector3.zero).PalmUpToHead);
            sample.Tip.PalmNormal = Vector3.zero;
            Assert.False(side.Step(sample, Frame, Vector3.zero).PalmUpToHead);
            Assert.False(side.Step(Hand(0.02f), Frame, Vector3.zero).PalmUpToHead);
        }

        [Test]
        public void ScriptedPosesRemainExactIncludingAnImmediatePinch()
        {
            var pointer = new HandsPointer();
            var pose = Hand().Tip;
            pose.Pinching = true;
            pointer.SetVirtualOverride(true, default, pose);
            pointer.Tick(Frame);
            Assert.True(pointer.Right.Pinching);
            pose.Position += Vector3.right * 0.002f;
            pointer.SetVirtualOverride(true, default, pose);
            pointer.Tick(Frame);
            Assert.AreEqual(pose.Position, pointer.Right.Position);
            Assert.False(pointer.Right.Reacquired);
        }
    }
}
