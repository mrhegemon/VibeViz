#if (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
using System;
using System.Collections;
using System.Runtime.InteropServices;
using System.Text;

namespace XrMusicViz.App
{
    public sealed partial class MusicVizApp
    {
        [DllImport("__Internal")] static extern IntPtr VVBeginTrackImport();
        [DllImport("__Internal")] static extern int VVPollTrackImport(IntPtr handle, [Out] byte[] buffer, int capacity);
        [DllImport("__Internal")] static extern void VVEndTrackImport(IntPtr handle);

        IntPtr _appleTrackImport;

        // The caller releases the temporary copy in finally after decoding.
        // Null means the user cancelled. Empty means the picker failed.
        IEnumerator PickAppleTrack(Action<string> done)
        {
            var path = new byte[4096];
            int result = 0;
            while (result == 0)
            {
                try
                {
                    if (_appleTrackImport == IntPtr.Zero) _appleTrackImport = VVBeginTrackImport();
                    result = _appleTrackImport == IntPtr.Zero ? -2
                        : VVPollTrackImport(_appleTrackImport, path, path.Length);
                }
                catch (DllNotFoundException) { result = -2; }
                catch (EntryPointNotFoundException) { result = -2; }
                if (result == 0) yield return null;
            }
            done(result == -1 ? null : result > 0 ? Encoding.UTF8.GetString(path, 0, result) : string.Empty);
        }

        void ReleaseAppleTrack()
        {
            if (_appleTrackImport == IntPtr.Zero) return;
            VVEndTrackImport(_appleTrackImport);
            _appleTrackImport = IntPtr.Zero;
        }
    }
}
#endif
