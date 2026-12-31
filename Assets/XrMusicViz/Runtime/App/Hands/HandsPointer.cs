using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Hands;
using UnityEngine.XR.OpenXR.Features.Interactions;
using InputSystem = UnityEngine.InputSystem.InputSystem;
using InputUsages = UnityEngine.InputSystem.CommonUsages;
using PoseControl = UnityEngine.XR.OpenXR.Input.PoseControl;

namespace XrMusicViz.App.Hands
{
    /// <summary>
    /// Prefer the tracked index finger on each side independently. A running hands subsystem
    /// can coexist with a live controller, or keep running while both hands are out of view.
    /// </summary>
    public sealed class HandsPointer
    {
        public struct TipState
        {
            public bool Tracked;
            /// <summary>First real sample after acquisition, a device change or a pose discontinuity.</summary>
            public bool Reacquired;
            /// <summary>Tracking interrupted a pinch or returned with the input still held.</summary>
            public bool PinchCanceled;
            public Vector3 Position;
            /// <summary>Small correction for swipe distance only. All pointing and touch tests use Position.</summary>
            internal Vector3 SwipeOffset;
            public Vector3 PalmPosition;
            public Vector3 PalmNormal;
            public bool PalmUpToHead;
            public Vector3 Velocity;
            public bool Pinching;
            public float PinchStrength;
            public bool IsHand;
            public bool RayOnly;
            internal bool HeadAimed;
            internal bool PalmOnly;
            // The simple controller's Select button doubles as the primary input.
            internal bool SelectIsPrimary;
            internal bool HasStick, HasMenu, PokeOnly;
            internal bool NeedsHoldToRestore => Tracked && (!IsHand || RayOnly) && !HasMenu && !PokeOnly;
            // A hand and multiple devices can share an XR node. Keep the actual pose source for feedback.
            internal InputDevice Controller;
            /// <summary>Far-pointing ray (Meta aim pose, shoulder-to-knuckle fallback, or controller forward).</summary>
            public bool AimValid;
            public Vector3 AimOrigin;
            public Vector3 AimDirection;
            public Vector2 Thumbstick;
        }

        public TipState Left;
        public TipState Right;
        public bool HandsSubsystemActive { get; private set; }
        internal bool SimulatorPointing { get; set; }

        readonly List<XRHandSubsystem> _handSubsystems = new List<XRHandSubsystem>();
        readonly List<InputDevice> _devices = new List<InputDevice>(4);
        readonly PointerFilter _leftFilter = new PointerFilter();
        readonly PointerFilter _rightFilter = new PointerFilter();
        internal int Smoothing
        {
            set => _leftFilter.Smoothing = _rightFilter.Smoothing = Mathf.Clamp(value, 0, 2);
        }
        XRHandSubsystem _hands;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool VirtualOverrideActive => _virtualOverride;
        bool _virtualOverride;
        TipState _virtualLeft;
        TipState _virtualRight;

        public void SetVirtualOverride(bool active, in TipState left, in TipState right)
        {
            _virtualOverride = active;
            _virtualLeft = left;
            _virtualRight = right;
        }

        public void ClearVirtualOverride()
        {
            _virtualOverride = false;
        }
#endif

        // Focus can disappear and return without a single untracked frame.
        internal void Interrupt()
        {
            Left = _leftFilter.Step(default, 0f, null);
            Right = _rightFilter.Step(default, 0f, null);
        }

        public void Tick(float dt = 1f / 72f)
        {
            float safeDt = Mathf.Max(1f / 240f, dt);
            Camera cam = Camera.main;
            Transform head = cam != null ? cam.transform : null;
            Vector3? eye = head != null ? head.position : (Vector3?)null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_virtualOverride)
            {
                HandsSubsystemActive = _virtualLeft.IsHand || _virtualRight.IsHand;
                Left = _leftFilter.Step(new PointerSample { Tip = _virtualLeft }, safeDt, eye, scripted: true);
                Right = _rightFilter.Step(new PointerSample { Tip = _virtualRight }, safeDt, eye, scripted: true);
                return;
            }
#endif
            EnsureHandsSubsystem();
            HandsSubsystemActive = _hands != null && _hands.running;
            Left = _leftFilter.Step(SampleSide(Handedness.Left, head), safeDt, eye);
            Right = _rightFilter.Step(SampleSide(Handedness.Right, head), safeDt, eye);
        }

        void EnsureHandsSubsystem()
        {
            if (_hands != null && _hands.running) return;
            _handSubsystems.Clear();
            SubsystemManager.GetSubsystems(_handSubsystems);
            _hands = null;
            foreach (var subsystem in _handSubsystems)
            {
                if (subsystem == null || !subsystem.running) continue;
                _hands = subsystem;
                break;
            }
        }

        PointerSample SampleSide(Handedness side, Transform head)
        {
            bool left = side == Handedness.Left;
            var usage = left ? InputUsages.LeftHand : InputUsages.RightHand;
            var interaction = InputSystem.GetDevice<HandInteractionProfile.HandInteraction>(usage);
            if (HandsSubsystemActive)
            {
                XRHand hand = left ? _hands.leftHand : _hands.rightHand;
                if (hand.isTracked && hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out Pose index))
                {
                    var sample = SampleHand(hand, index.position, left, head);
                    // An alternate aim device must not turn a system gesture into a click.
                    if (sample.Tip.Tracked && !sample.Tip.PalmOnly && (!sample.MetaAim || SimulatorPointing))
                        AddHandAim(interaction, ref sample);
                    return sample;
                }
            }

            // A runtime can expose a valid aim/select pair without exposing any finger joints.
            var ray = new PointerSample();
            if (AddHandAim(interaction, ref ray))
            {
                ray.Tip.IsHand = true;
#if VIBEVIZ_PICO
                if (head != null) ResolvePicoAim(ref ray.Tip, head.position, head.forward);
#endif
                return ray;
            }
            var simple = InputSystem.GetDevice<KHRSimpleControllerProfile.KHRSimpleController>(usage);
            if (simple != null && simple.enabled && AddAim(simple.pointer, ref ray.Tip))
            {
                ray.Tip.SelectIsPrimary = true;
                ray.SetControllerPress(0f, simple.select.isPressed);
                return ray;
            }

            // A hand-tracking device and a controller can share a node. Query all devices
            // so that a stale hand pose cannot mask a tracked physical controller.
            _devices.Clear();
            InputDevices.GetDevicesAtXRNode(left ? XRNode.LeftHand : XRNode.RightHand, _devices);
            foreach (var device in _devices)
            {
                if (!TryController(device, out PointerSample controller)) continue;
                // A grip pose describes how the controller sits in the hand. The
                // separate OpenXR aim pose is the ray the user actually points.
                var touch = InputSystem.GetDevice<OculusTouchControllerProfile.OculusTouchController>(usage);
                var plus = InputSystem.GetDevice<MetaQuestTouchPlusControllerProfile.QuestTouchPlusController>(usage);
                if (plus != null && plus.enabled && AddAim(plus.pointer, ref controller.Tip)) return controller;
                if (touch != null && touch.enabled) AddAim(touch.pointer, ref controller.Tip);
                return controller;
            }
            return default;
        }

#if VIBEVIZ_PICO || UNITY_EDITOR
        // Some PICO runtimes report a working pinch but a fixed identity pose
        // at the eye for both hands. Aim that pinch with the head instead.
        internal static void ResolvePicoAim(ref TipState tip, Vector3 eye, Vector3 forward)
        {
            if (!tip.RayOnly || (tip.AimOrigin - eye).sqrMagnitude > 0.01f * 0.01f ||
                tip.AimDirection != Vector3.forward) return;
            tip.HeadAimed = true;
            tip.AimDirection = forward;
        }
#endif

        static bool AddHandAim(HandInteractionProfile.HandInteraction device, ref PointerSample sample)
        {
            if (device == null || !device.enabled || !AddAim(device.pointer, ref sample.Tip)) return false;
            float value = Mathf.Max(device.pointerActivateValue.ReadValue(), device.pinchValue.ReadValue());
            sample.AddMetaPinch(value, device.pointerActivated.isPressed);
            return true;
        }

        static bool AddAim(PoseControl pointer, ref TipState tip)
        {
            var pose = pointer.ReadValue();
            const InputTrackingState required = InputTrackingState.Position | InputTrackingState.Rotation;
            if (!pose.isTracked || (pose.trackingState & required) != required) return false;
            if (!tip.Tracked)
            {
                tip.RayOnly = true;
                tip.Tracked = true;
                tip.Position = tip.PalmPosition = pose.position;
            }
            tip.AimValid = true;
            tip.AimOrigin = pose.position;
            tip.AimDirection = pose.rotation * Vector3.forward;
            return true;
        }

        static PointerSample SampleHand(XRHand hand, Vector3 index, bool left, Transform head)
        {
            var sample = new PointerSample();
            ref TipState tip = ref sample.Tip;
            tip.IsHand = true;
            tip.Tracked = true;
            tip.Position = index;
            tip.PalmPosition = index;
            if (hand.GetJoint(XRHandJointID.Palm).TryGetPose(out Pose palm))
            {
                tip.PalmPosition = palm.position;
                // A missing palm leaves a zero normal, which cannot summon the panel.
                tip.PalmNormal = -(palm.rotation * Vector3.up);
            }

            if (hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out Pose thumb))
                sample.SetFingerDistance(Vector3.Distance(index, thumb.position));

            MetaAimHand aim = left ? MetaAimHand.left : MetaAimHand.right;
            if (aim != null && aim.added && aim.isTracked.isPressed)
            {
                MetaAimFlags flags = (MetaAimFlags)aim.aimFlags.ReadValue();
                // Only a clearly open palm can restore a hidden panel during a
                // system gesture. It cannot hover, poke, play, swipe or grab.
                if ((flags & MetaAimFlags.MenuPressed) != 0) return default;
                if ((flags & MetaAimFlags.SystemGesture) != 0)
                {
                    if (!sample.HasPinch || sample.Hold || (flags & MetaAimFlags.IndexPinching) != 0
                        || aim.pinchStrengthIndex.ReadValue() >= 0.7f) return default;
                    tip.PalmOnly = true;
                    sample.HasPinch = false;
                    return sample;
                }
                if ((flags & MetaAimFlags.Valid) != 0)
                {
                    tip.AimValid = true;
                    sample.MetaAim = true;
                    tip.AimOrigin = aim.devicePosition.ReadValue();
                    tip.AimDirection = aim.deviceRotation.ReadValue() * Vector3.forward;
                    sample.AddMetaPinch(aim.pinchStrengthIndex.ReadValue(), (flags & MetaAimFlags.IndexPinching) != 0);
                }
            }

            if (!tip.AimValid && head != null && hand.GetJoint(XRHandJointID.IndexProximal).TryGetPose(out Pose knuckle))
            {
                Vector3 flatRight = Vector3.ProjectOnPlane(head.right, Vector3.up).normalized;
                Vector3 shoulder = head.position + Vector3.down * 0.18f + flatRight * (left ? -0.16f : 0.16f);
                Vector3 dir = knuckle.position - shoulder;
                tip.AimValid = dir.sqrMagnitude > 1e-4f;
                tip.AimOrigin = knuckle.position;
                tip.AimDirection = dir.normalized;
            }
            return sample;
        }

        static bool TryController(InputDevice device, out PointerSample sample)
        {
            sample = default;
            if (!device.isValid) return false;
            var role = device.characteristics;
            if ((role & InputDeviceCharacteristics.Controller) == 0 ||
                (role & InputDeviceCharacteristics.HandTracking) != 0) return false;
            if (device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && !tracked) return false;
            const InputTrackingState pose = InputTrackingState.Position | InputTrackingState.Rotation;
            if (device.TryGetFeatureValue(CommonUsages.trackingState, out InputTrackingState state) &&
                (state & pose) != pose) return false;
            if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 pos) ||
                !device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rot)) return false;

            ref TipState tip = ref sample.Tip;
            tip.Controller = device;
            tip.Tracked = true;
            tip.Position = pos + rot * new Vector3(0f, 0f, 0.06f);
            tip.PalmPosition = pos;
            tip.PalmNormal = rot * Vector3.up;
            tip.AimValid = true;
            tip.AimOrigin = pos;
            tip.AimDirection = rot * Vector3.forward;
            tip.HasStick = device.TryGetFeatureValue(CommonUsages.primary2DAxis, out tip.Thumbstick);
            tip.HasMenu = device.TryGetFeatureValue(CommonUsages.menuButton, out _);

            bool hasGrip = device.TryGetFeatureValue(CommonUsages.grip, out float grip);
            bool hasTrigger = device.TryGetFeatureValue(CommonUsages.trigger, out float trigger);
            bool hasGripButton = device.TryGetFeatureValue(CommonUsages.gripButton, out bool gripButton);
            bool hasTriggerButton = device.TryGetFeatureValue(CommonUsages.triggerButton, out bool triggerButton);
            if (hasGrip || hasTrigger || hasGripButton || hasTriggerButton)
                sample.SetControllerPress(Mathf.Max(grip, trigger), gripButton || triggerButton);
            else if (device.TryGetFeatureValue(CommonUsages.primaryButton, out bool select))
            {
                // KHRSimpleControllerProfile binds /input/select/click to PrimaryButton.
                tip.SelectIsPrimary = true;
                sample.SetControllerPress(0f, select);
            }
            else tip.PokeOnly = true;
            return true;
        }
    }
}
