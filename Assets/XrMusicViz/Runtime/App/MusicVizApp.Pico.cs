#if UNITY_ANDROID && !UNITY_EDITOR && VIBEVIZ_PICO
using System.Collections;
using UnityEngine.Android;
using UnityEngine.XR.Hands.OpenXR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace XrMusicViz.App
{
    public sealed partial class MusicVizApp
    {
        XRManagerSettings _picoManager;

        IEnumerator StartPicoXr()
        {
            const string permission = "com.picovr.permission.HAND_TRACKING";
            var settings = XRGeneralSettings.Instance;
            if (settings == null || settings.Manager == null) yield break;
            if (settings.InitManagerOnStart)
            {
                // The vendor SDK owns the loader lifecycle.
                if (settings.Manager.activeLoader != null && !Permission.HasUserAuthorizedPermission(permission))
                    Permission.RequestUserPermission(permission);
                yield break;
            }

            // Manual XR startup requires graphics initialization to finish after Start.
            yield return null;
            if (!Permission.HasUserAuthorizedPermission(permission))
            {
                bool finished = false;
                void Complete(string _) => finished = true;
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += Complete;
                callbacks.PermissionDenied += Complete;
                callbacks.PermissionRequestDismissed += Complete;
                Permission.RequestUserPermission(permission, callbacks);
                while (!finished) yield return null;
            }

            // The generic runtime cannot locate hand spaces without permission.
            // Configure both action and joint input before OpenXR locks its features.
            bool granted = Permission.HasUserAuthorizedPermission(permission);
            var actions = OpenXRSettings.Instance.GetFeature<HandInteractionProfile>();
            var joints = OpenXRSettings.Instance.GetFeature<HandTracking>();
            if (actions != null) actions.enabled = granted;
            if (joints != null) joints.enabled = granted;
            _picoManager = settings.Manager;
            yield return _picoManager.InitializeLoader();
            if (_picoManager.activeLoader != null) _picoManager.StartSubsystems();
        }
    }
}
#endif
