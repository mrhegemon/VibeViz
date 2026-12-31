using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.OpenXR.Input;
using HandInteraction = UnityEngine.XR.OpenXR.Features.Interactions.HandInteractionProfile.HandInteraction;
using SimpleController = UnityEngine.XR.OpenXR.Features.Interactions.KHRSimpleControllerProfile.KHRSimpleController;
using Tracking = UnityEngine.XR.InputTrackingState;
using XrMusicViz.App.Hands;

namespace XrMusicViz.Tests
{
    public sealed class OpenXrPointerTests : InputTestFixture
    {
        [Test]
        public void PicoOnlyUsesHeadAimForAnEyeCenteredPlaceholderRay()
        {
            Vector3 eye = new Vector3(0f, 1.65f, 0f);
            var tip = new HandsPointer.TipState { RayOnly = true, AimOrigin = eye, AimDirection = Vector3.forward };
            HandsPointer.ResolvePicoAim(ref tip, eye, Vector3.down);
            Assert.That(tip.AimDirection, Is.EqualTo(Vector3.down));
            Assert.That(tip.HeadAimed, Is.True);

            tip.AimDirection = Vector3.right;
            HandsPointer.ResolvePicoAim(ref tip, eye, Vector3.down);
            Assert.That(tip.AimDirection, Is.EqualTo(Vector3.right));
            tip.AimOrigin = eye + 0.2f * Vector3.right;
            tip.AimDirection = Vector3.forward;
            HandsPointer.ResolvePicoAim(ref tip, eye, Vector3.down);
            Assert.That(tip.AimDirection, Is.EqualTo(Vector3.forward));
        }

        [Test]
        public void TickReadsHandAndSimpleControllerRaysAndCancelsOnIncompleteTracking()
        {
            // Register the OpenXR layouts in the fixture's isolated Input System, without starting a loader.
            InputSystem.RegisterLayout<PoseControl>("Pose");
            InputSystem.RegisterLayout<HapticControl>("Haptic");
            InputSystem.RegisterLayout<HandInteraction>();
            InputSystem.RegisterLayout<SimpleController>();
            var hand = InputSystem.AddDevice<HandInteraction>();
            var controller = InputSystem.AddDevice<SimpleController>();
            InputSystem.SetDeviceUsage(hand, CommonUsages.LeftHand);
            InputSystem.SetDeviceUsage(controller, CommonUsages.RightHand);

            var pointer = new HandsPointer();
            SetAim(hand.pointer, Vector3.left, Quaternion.identity);
            SetAim(controller.pointer, Vector3.right, Quaternion.Euler(0, 90, 0));
            pointer.Tick();
            Assert.That(pointer.Left.IsHand && pointer.Left.RayOnly && pointer.Left.AimValid, Is.True);
            Assert.That(pointer.Left.AimOrigin, Is.EqualTo(Vector3.left));
            Assert.That(pointer.Right.IsHand, Is.False);
            Assert.That(pointer.Right.SelectIsPrimary, Is.True);
            Assert.That(pointer.Right.NeedsHoldToRestore, Is.True);
            Assert.That(pointer.Left.NeedsHoldToRestore, Is.True, "An aim-only hand has no palm to lift.");
            Assert.That(pointer.Right.RayOnly && pointer.Right.AimValid, Is.True);
            Assert.That(pointer.Right.AimOrigin, Is.EqualTo(Vector3.right));
            Assert.That(Vector3.Dot(pointer.Right.AimDirection, Vector3.right), Is.GreaterThan(0.999f));

            Set(hand.pointerActivateValue, 1f);
            pointer.Tick();
            Assert.That(pointer.Left.Pinching, Is.True);
            Assert.That(pointer.Right.Pinching, Is.False);

            Set(hand.pointerActivateValue, 0f);
            Press(controller.select);
            pointer.Tick();
            Assert.That(pointer.Left.Pinching, Is.False);
            Assert.That(pointer.Right.Pinching, Is.True);

            Set(hand.pinchValue, 1f);
            Set(controller.pointer.trackingState, (int)Tracking.Position);
            pointer.Tick();
            Assert.That(pointer.Left.Pinching, Is.True);
            Assert.That(pointer.Right.AimValid, Is.False);
            Assert.That(pointer.Right.PinchCanceled, Is.True);

            Set(controller.pointer.trackingState, (int)(Tracking.Position | Tracking.Rotation));
            pointer.Tick();
            Assert.That(pointer.Right.AimValid, Is.True);
            Assert.That(pointer.Right.Pinching, Is.False, "A held select must not replay after tracking loss.");
        }

        void SetAim(PoseControl aim, Vector3 origin, Quaternion rotation)
        {
            Set(aim.position, origin);
            Set(aim.rotation, rotation);
            Set(aim.trackingState, (int)(Tracking.Position | Tracking.Rotation));
            Press(aim.isTracked);
        }
    }
}
