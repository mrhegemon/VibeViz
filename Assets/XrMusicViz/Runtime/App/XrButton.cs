using UnityEngine.XR;
using XrMusicViz.App.Hands;

namespace XrMusicViz.App
{
    /// <summary>
    /// One independent release gate per controller button. Read the pose source, since a
    /// tracked hand and a parked controller can share an XR node.
    /// </summary>
    internal sealed class XrButton
    {
        readonly InputFeatureUsage<bool> _usage;
        bool _armed;

        public XrButton(InputFeatureUsage<bool> usage) => _usage = usage;

        public bool WasPressedThisFrame(in HandsPointer.TipState tip)
        {
            if (!tip.Tracked || tip.IsHand || !tip.Controller.isValid ||
                (tip.SelectIsPrimary && _usage.Equals(CommonUsages.primaryButton)) ||
                !tip.Controller.TryGetFeatureValue(_usage, out bool pressed))
                return Step(null, true);
            return Step(pressed, tip.Reacquired);
        }

        internal bool Step(bool? pressed, bool reacquired)
        {
            bool fire = !reacquired && _armed && pressed == true;
            _armed = pressed == false; // A missing sample is not a release.
            return fire;
        }
    }
}
