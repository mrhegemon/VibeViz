using System;
using System.Collections.Generic;
using UnityEngine;
using XrMusicViz.Core;
using XrMusicViz.Look;
using XrMusicViz.Visuals;

namespace XrMusicViz.App
{
    public sealed partial class MusicVizApp
    {
        readonly bool[] _favorites = new bool[VisualCatalogContract.Count];
        readonly List<int> _recents = new List<int>(12);
        bool _steadyCamera, _diagnostics;
        VisualDelay _delay;
        int _syncDelayMs, _displayStep = -1;
        int _savedRevision;
        float _saveTimer, _messageTimer;
        string _manualPerformance, _performanceMessage;
        readonly float[] _frames = new float[120], _sortedFrames = new float[120];
        int _frameIndex, _sampleCount;
        float _statsTimer;
        float _cameraNoticeUntil;
        int _waitingForCamera;
        string _cameraNotice;
        string _stats = string.Empty;

        void RestorePreferences()
        {
            _state.Favorites = _favorites;
            _state.Recent = _recents;
            foreach (string key in UserSettings.GetString("favorites", "").Split('|'))
            {
                int index = FindScene(key);
                if (index >= 0) _favorites[index] = true;
            }
            foreach (string key in UserSettings.GetString("recent", "").Split('|'))
            {
                int index = FindScene(key);
                if (index >= 0 && !_recents.Contains(index)) _recents.Add(index);
                if (_recents.Count == 12) break;
            }
            _steadyCamera = UserSettings.GetInt("steadyCamera", 0) != 0;
            _diagnostics = UserSettings.GetInt("diagnostics", 0) != 0;
            _syncDelayMs = Mathf.Clamp(UserSettings.GetInt("syncDelay", 0), 0, 300);
            _manualPerformance = UserSettings.GetString("performance.manual", "");
            _arcaneSynth.LoadPerformance(UserSettings.GetString("performance.auto", ""));
            _savedRevision = _arcaneSynth.PerformanceRevision;
        }

        int FindScene(string name)
        {
            for (int i = 0; i < _visuals.Length; i++)
                if (_visuals[i].Name == name) return i;
            return -1;
        }

        void RememberScene(int index)
        {
            if (_arcaneSynth.BeatPreviewActive) return;
            if (_recents.Count > 0 && _recents[0] == index) return;
            _recents.Remove(index);
            if (_recents.Count == 12) _recents.RemoveAt(11);
            _recents.Insert(0, index);
            UserSettings.SetString("recent", string.Join("|", _recents.ConvertAll(i => _visuals[i].Name)));
        }

        void ToggleFavorite(int index)
        {
            if ((uint)index >= _favorites.Length) return;
            _favorites[index] = !_favorites[index];
            var names = new List<string>();
            for (int i = 0; i < _favorites.Length; i++)
                if (_favorites[i]) names.Add(_visuals[i].Name);
            UserSettings.SetString("favorites", string.Join("|", names));
            MarkDirty();
        }

        void SaveIfChanged()
        {
            if (_arcaneSynth == null || _arcaneSynth.BeatPreviewActive || UserSettings.Disabled || Application.isBatchMode) return;
            int revision = _arcaneSynth.PerformanceRevision;
            if (_savedRevision == revision) return;
            UserSettings.SetString("performance.auto", _arcaneSynth.SavePerformance());
            _savedRevision = revision;
            UserSettings.Save();
        }

        void ManualPerformance(bool save)
        {
            if (_arcaneSynth.BeatPreviewActive) return;
            if (_arcaneSynth.LoopRecording) _performanceMessage = "Finish recording first";
            else if (save)
            {
                _manualPerformance = _arcaneSynth.SavePerformance();
                UserSettings.SetString("performance.manual", _manualPerformance);
                UserSettings.Save();
                _performanceMessage = "Saved on this device";
            }
            else if (_arcaneSynth.LoadPerformance(_manualPerformance))
            {
                EnsureArcaneSynthSource();
                _performanceMessage = "Loaded saved loop and beats";
            }
            else _performanceMessage = "Could not load this save";
            _messageTimer = 3f;
            _worldHud.ShowNotice(_performanceMessage, 3f);
            MarkDirty();
        }

        void SetSyncDelay(int milliseconds)
        {
            _syncDelayMs = Mathf.Clamp(milliseconds, 0, 300);
            UserSettings.SetInt("syncDelay", _syncDelayMs);
            _delay?.Reset();
            MarkDirty();
        }

        string RoomStatus()
        {
            if (Time.unscaledTime < _cameraNoticeUntil) return _cameraNotice;
            if (!(_visual is RoomSurfaceVisual room)) return string.Empty;
            return room.HasLiveSurface ? "Using room surfaces" :
                room.Scanning ? "Scanning · sample room" : "Sample room";
        }

        void CheckCamera()
        {
            if (_passthrough == null) return;
            const BackgroundController.BackgroundMode camera = BackgroundController.BackgroundMode.Passthrough;
            if (_surface == DevicePresentation.Surface.Immersive)
            {
                // OpenXR can finish registering its camera after Boot has enumerated backgrounds.
                if (!_backgroundModes.Contains(camera) && _passthrough.HasCameraProvider)
                    _backgroundModes.Add(camera);
                return;
            }
            if (_background.Mode != camera || _passthrough.CameraAuthorized || !Application.isFocused)
            {
                _waitingForCamera = 0;
                return;
            }
            // Leave the system prompt alone. If it returns without access, draw a real backdrop
            // instead of clearing only depth on top of a missing or frozen camera image.
            if (++_waitingForCamera < 5) return;
            _cameraNotice = "Camera unavailable · check Settings, then retry in Look";
            _cameraNoticeUntil = Time.unscaledTime + 12f;
            _waitingForCamera = 0;
            UiSetBackground(BackgroundController.BackgroundMode.Solid);
        }

        void ToggleDiagnostics()
        {
            _diagnostics = !_diagnostics;
            UserSettings.SetInt("diagnostics", _diagnostics ? 1 : 0);
            ResetStatistics();
            MarkDirty();
        }

        void ResetStatistics()
        {
            _sampleCount = _frameIndex = 0;
            _statsTimer = 0f;
            _stats = string.Empty;
        }

        string DiagnosticsLine() => _diagnostics ? _stats : string.Empty;

        void TickPreferences(float dt)
        {
            _saveTimer += dt;
            if (_saveTimer >= 1f)
            {
                _saveTimer = 0f;
                SaveIfChanged();
                CheckCamera();
            }
            if (_messageTimer > 0 && (_messageTimer -= dt) <= 0) _uiDirty = true;
            if (!_diagnostics || _inputSuspended) return;
            float frame = Time.unscaledDeltaTime * 1000f;
            if (frame <= 0) return;
            _frames[_frameIndex] = frame;
            _frameIndex = (_frameIndex + 1) % _frames.Length;
            _sampleCount = Math.Min(_sampleCount + 1, _frames.Length);
            _statsTimer += dt;
            if (_statsTimer < 0.5f) return;
            _statsTimer = 0f;
            Array.Copy(_frames, _sortedFrames, _sampleCount);
            Array.Sort(_sortedFrames, 0, _sampleCount);
            float sum = 0;
            for (int i = 0; i < _sampleCount; i++) sum += _frames[i];
            float p95 = _sortedFrames[Mathf.CeilToInt(_sampleCount * 0.95f) - 1];
            _stats = $"{1000f * _sampleCount / sum:0} FPS · p95 {p95:0.0} ms · +{_syncDelayMs} ms";
            _hudStatusDirty = true;
        }
    }
}
