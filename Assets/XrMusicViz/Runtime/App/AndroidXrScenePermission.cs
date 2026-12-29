#if UNITY_EDITOR || (UNITY_ANDROID && VIBEVIZ_ANDROID_XR)
namespace XrMusicViz.App
{
    /// <summary>Only Room Surfaces needs real planes. Never overlap the startup hand prompt.</summary>
    internal sealed class AndroidXrScenePermission
    {
        internal enum Action { Off, Request, Track }

        internal bool RoomSurfacesActive { get; set; }
        internal bool HandRequestFinished { get; set; }
        bool _handled;

        internal Action Evaluate(bool granted)
        {
            if (!RoomSurfacesActive) return Action.Off;
            if (granted)
            {
                _handled = true;
                return Action.Track;
            }

            // Denial, dismissal or revocation keeps the fallback for this session.
            if (_handled || !HandRequestFinished) return Action.Off;
            _handled = true;
            return Action.Request;
        }
    }
}
#endif
