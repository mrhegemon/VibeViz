using UnityEngine;
using UnityEngine.XR;
using XrMusicViz.Core;

namespace XrMusicViz.App.Hands
{
    /// <summary>One side of the deck. Feedback follows the same controller that supplied the pose.</summary>
    internal sealed class ControllerHaptics
    {
        internal interface IOutput
        {
            bool Send(InputDevice device, float amplitude, float seconds);
            void Stop(InputDevice device);
        }

        sealed class XrOutput : IOutput
        {
            public bool Send(InputDevice device, float amplitude, float seconds) =>
                device.isValid && device.TryGetHapticCapabilities(out var caps) &&
                caps.supportsImpulse && caps.numChannels > 0 &&
                device.SendHapticImpulse(0u, amplitude, seconds);

            public void Stop(InputDevice device)
            {
                if (device.isValid) device.StopHaptics();
            }
        }

        readonly IOutput _output;
        InputDevice _active;
        float _remaining;
        bool _padPulse;

        internal ControllerHaptics(IOutput output = null) => _output = output ?? new XrOutput();

        internal void Tick(in HandsPointer.TipState tip, bool padsOpen, float strikeVelocity,
            AudioFeatures audio, float dt)
        {
            _remaining = Mathf.Max(0f, _remaining - dt);
            bool controller = tip.Tracked && !tip.IsHand && !tip.Reacquired && !tip.PinchCanceled;
            if (_remaining > 0f && (!controller || tip.Controller != _active || padsOpen != _padPulse)) Stop();
            if (!controller) return;

            float amplitude, seconds;
            if (padsOpen)
            {
                // Replayed notes and the analyzer can never overwrite a live strike.
                if (!(strikeVelocity > 0f)) return;
                float force = Mathf.InverseLerp(ArcanePadRig.SoftStrike, ArcanePadRig.HardStrike, strikeVelocity);
                amplitude = Mathf.Lerp(0.16f, 0.72f, force);
                seconds = Mathf.Lerp(0.018f, 0.040f, force);
            }
            else
            {
                if (!audio.Beat) return;
                amplitude = Mathf.Clamp01(0.22f + 0.5f * audio.BeatStrength);
                seconds = 0.045f;
            }

            if (!_output.Send(tip.Controller, amplitude, seconds)) return;
            _active = tip.Controller;
            _remaining = seconds;
            _padPulse = padsOpen;
        }

        internal void Stop()
        {
            // StopHaptics affects the entire device. Only interrupt an impulse we own.
            if (_remaining > 0f) _output.Stop(_active);
            _remaining = 0f;
        }
    }
}
