#if UNITY_ANDROID && !UNITY_EDITOR && !VIBEVIZ_ANDROID_XR && !VIBEVIZ_PICO
#define QUEST_PASSTHROUGH
#endif

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
#if QUEST_PASSTHROUGH
using Unity.XR.CompositionLayers.Services;
using UnityEngine.XR.OpenXR.CompositionLayers;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR && VIBEVIZ_ANDROID_XR
using UnityEngine.Android;
#endif

namespace XrMusicViz.App
{
    /// <summary>
    /// Ensures Immersive (OpenXR / Meta) scenes can show passthrough and use floor-origin 6DoF.
    /// Meta's OpenXR Camera feature creates a Passthrough composition layer when ARCameraManager is enabled
    /// and the camera clears with alpha 0. In Meta XR Simulator the synthetic environment stands in for MR.
    /// </summary>
    public sealed class PassthroughBootstrap : MonoBehaviour
    {
        ARCameraManager _cameraManager;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool _loggedCameraFrame;
        int _cameraFrames;
#endif

        public bool HasCameraProvider => SupportsPassthrough && _cameraManager != null && _cameraManager.subsystem != null;
        public bool CameraAuthorized => _cameraManager != null && _cameraManager.permissionGranted;
        public bool SupportsPassthrough { get; private set; }
        public bool PassthroughActive => SupportsPassthrough && _cameraManager != null && _cameraManager.enabled;

        public void ConfigureForImmersive()
        {
            TrySetFloorTrackingOrigin();
            // Generic OpenXR loaders can provide head tracking without any AR Foundation providers.
            var loader = XRGeneralSettings.Instance?.Manager?.activeLoader;
            SupportsPassthrough = loader != null && loader.GetLoadedSubsystem<XRCameraSubsystem>() != null;
            if (!SupportsPassthrough)
            {
                Debug.Log("XR Music Viz: no XR camera provider. Using virtual backgrounds.");
                return;
            }

            if (loader.GetLoadedSubsystem<XRSessionSubsystem>() != null) EnsureArSession();
#if QUEST_PASSTHROUGH
            OpenXRLayerProvider.Stopped -= OnLayerProviderStopped;
            OpenXRLayerProvider.Stopped += OnLayerProviderStopped;
#endif
            EnsureCameraManager();
#if UNITY_ANDROID && !UNITY_EDITOR && VIBEVIZ_ANDROID_XR
            _hasPlaneProvider = loader.GetLoadedSubsystem<XRPlaneSubsystem>() != null;
#else
            if (loader.GetLoadedSubsystem<XRPlaneSubsystem>() != null) EnsurePlaneManager();
#endif
            SetPassthroughEnabled(true);
            Debug.Log("XR Music Viz: passthrough bootstrap ready (ARCameraManager + floor tracking origin).");
        }

#if QUEST_PASSTHROUGH
        void OnDestroy() => OpenXRLayerProvider.Stopped -= OnLayerProviderStopped;

        void OnLayerProviderStopped()
        {
            var manager = CompositionLayerManager.Instance;
            if (manager?.LayerProvider is not OpenXRLayerProvider outgoing) return;

            // OpenXR 1.19 only detaches onBeforeRender when its active list empties.
            // Otherwise each wake adds another callback submitting the new session's layers.
            outgoing.UpdateLayers(null, null, null, null);

            // On pause or session end Meta OpenXR 2.7 destroys the passthrough handles.
            // OpenXR disposes the handler without the normal RemoveLayer step,
            // leaving the old handle in xrEndFrame's list for the first frame on wake.
            var passthroughType = CompositionLayerManager.PassthroughLayerType;
            if (passthroughType == null) return;

            foreach (var layer in manager.CompositionLayers)
            {
                if (layer == null || layer.LayerData?.GetType() != passthroughType) continue;
                OpenXRLayerUtility.RemoveActiveLayer(layer.Order);
#if DEVELOPMENT_BUILD
                Debug.Log($"XR Music Viz: removed stopped passthrough layer at order {layer.Order}.");
#endif
            }
        }
#endif

        /// <summary>Phone AR: ARKit / ARCore camera feed behind the chandelier.</summary>
        public void ConfigureForAugmented()
        {
            SupportsPassthrough = true;
            EnsureArSession();
            EnsureArInput();
            EnsureCameraManager();
            EnsureCameraBackground();
            EnsurePlaneManager();
            PrepareAugmentedCamera();
            Debug.Log("XR Music Viz: AR camera background ready (ARKit / ARCore).");
        }

        public void SetPassthroughEnabled(bool enabled)
        {
            if (!SupportsPassthrough) return;
            if (_cameraManager == null) EnsureCameraManager();
            if (_cameraManager != null) _cameraManager.enabled = enabled;

            Camera cam = Camera.main;
            if (cam == null) return;

            // Phone AR draws the camera image through ARCameraBackground. With only the manager off it would
            // keep showing the last frame behind a virtual backdrop. (Headsets have no such component.)
            // ARCameraBackground owns the color buffer. A SolidColor clear on top of it
            // replaces the camera picture with black while tracking still runs.
            ARCameraBackground background = cam.GetComponent<ARCameraBackground>();
            if (background != null)
            {
                background.enabled = enabled;
                cam.allowMSAA = false;
                cam.allowHDR = false;
                cam.clearFlags = enabled ? CameraClearFlags.Depth : CameraClearFlags.SolidColor;
                return;
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            if (enabled)
            {
                Color c = cam.backgroundColor;
                c.a = 0f;
                cam.backgroundColor = c;
            }
        }

        void PrepareAugmentedCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            cam.allowMSAA = false;
            cam.allowHDR = false;
            cam.clearFlags = CameraClearFlags.Depth;
            QualitySettings.antiAliasing = 0;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_cameraManager != null)
            {
                _cameraManager.frameReceived -= OnCameraFrame;
                _cameraManager.frameReceived += OnCameraFrame;
            }
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        void OnCameraFrame(ARCameraFrameEventArgs args)
        {
            if (_loggedCameraFrame) return;
            int width = 0;
            int height = 0;
            if (args.textures != null)
            {
                for (int i = 0; i < args.textures.Count; i++)
                {
                    Texture texture = args.textures[i];
                    if (texture == null || texture.width <= 0) continue;
                    width = texture.width;
                    height = texture.height;
                    break;
                }
            }

            if (width <= 0) return;
            _cameraFrames++;

            ARCameraBackground background = Camera.main != null
                ? Camera.main.GetComponent<ARCameraBackground>()
                : null;
            string shader = "none";
            if (background != null && background.material != null && background.material.shader != null)
            {
                shader = background.material.shader.name;
            }

            bool rendering = background != null && background.backgroundRenderingEnabled;
            if (!rendering && shader == "none" && _cameraFrames < 30) return;

            _loggedCameraFrame = true;
            Debug.Log(
                "XR Music Viz: AR camera frame " + width + "x" + height
                + " shader=" + shader
                + " rendering=" + rendering);
            if (rendering && shader != "none")
            {
                Debug.Log("XR Music Viz: AR camera background visible");
            }
            else
            {
                Debug.LogWarning("XR Music Viz: AR camera frame arrived but the background is not rendering.");
            }

            if (_cameraManager != null) _cameraManager.frameReceived -= OnCameraFrame;
        }
#endif

        static void EnsureArSession()
        {
            if (FindFirstObjectByType<ARSession>() != null) return;
            var go = new GameObject("AR Session");
            go.AddComponent<ARSession>();
        }

        /// <summary>Starts the input subsystem that reports the phone's pose; without it the AR camera never moves.</summary>
        static void EnsureArInput()
        {
            if (FindFirstObjectByType<ARInputManager>() != null) return;
            new GameObject("AR Input Manager").AddComponent<ARInputManager>();
        }

        void EnsureCameraManager()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            _cameraManager = cam.GetComponent<ARCameraManager>();
            if (_cameraManager == null)
            {
                _cameraManager = cam.gameObject.AddComponent<ARCameraManager>();
            }
        }

        static void EnsureCameraBackground()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            if (cam.GetComponent<ARCameraBackground>() == null)
            {
                cam.gameObject.AddComponent<ARCameraBackground>();
            }
        }

        public void SetRoomSurfacesActive(bool active)
        {
#if UNITY_ANDROID && !UNITY_EDITOR && VIBEVIZ_ANDROID_XR
            _scenePermission.RoomSurfacesActive = active;
            RefreshAndroidXrPlanes();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR && VIBEVIZ_ANDROID_XR
        const string ScenePermission = "android.permission.SCENE_UNDERSTANDING_COARSE";
        readonly AndroidXrScenePermission _scenePermission = new AndroidXrScenePermission();
        bool _hasPlaneProvider;

        public void AndroidXrHandRequestFinished()
        {
            if (this == null) return;
            _scenePermission.HandRequestFinished = true;
            RefreshAndroidXrPlanes();
        }

        void OnApplicationFocus(bool focused)
        {
            // The user can grant or revoke scene access in system settings.
            if (focused) RefreshAndroidXrPlanes();
        }

        void RefreshAndroidXrPlanes()
        {
            if (!_hasPlaneProvider) return;
            bool granted = _scenePermission.RoomSurfacesActive && Permission.HasUserAuthorizedPermission(ScenePermission);
            AndroidXrScenePermission.Action action = _scenePermission.Evaluate(granted);
            if (action == AndroidXrScenePermission.Action.Track)
            {
                EnsurePlaneManager();
                return;
            }

            // Adding ARPlaneManager starts the native tracker immediately. Leave it absent
            // until consent, so RoomSurfaceVisual can use its built-in fallback geometry.
            Camera cam = Camera.main;
            if (cam != null && cam.TryGetComponent(out ARPlaneManager planes)) planes.enabled = false;
            if (action != AndroidXrScenePermission.Action.Request) return;

            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += OnScenePermissionGranted;
            Permission.RequestUserPermission(ScenePermission, callbacks);
        }

        void OnScenePermissionGranted(string permission)
        {
            if (this != null) RefreshAndroidXrPlanes();
        }
#endif

        static void EnsurePlaneManager()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            ARPlaneManager planes = cam.GetComponent<ARPlaneManager>();
            if (planes == null) planes = cam.gameObject.AddComponent<ARPlaneManager>();
#if UNITY_ANDROID && !UNITY_EDITOR && VIBEVIZ_ANDROID_XR
            else planes.enabled = true;
#endif
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
        }

        static void TrySetFloorTrackingOrigin()
        {
            var subsystems = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(subsystems);
            foreach (XRInputSubsystem subsystem in subsystems)
            {
                if (subsystem == null || !subsystem.running) continue;
                if (subsystem.GetTrackingOriginMode() == TrackingOriginModeFlags.Floor) continue;
                if (subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor))
                {
                    Debug.Log("XR Music Viz: tracking origin set to Floor.");
                }
                else
                {
                    Debug.LogWarning("XR Music Viz: could not set Floor tracking origin on active XRInputSubsystem.");
                }
            }
        }
    }
}
