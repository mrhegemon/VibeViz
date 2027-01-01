using System.Collections.Generic;
using UnityEngine;
using XrMusicViz.App.Ui;
using XrMusicViz.Audio;
using XrMusicViz.Core;
using XrMusicViz.Look;
using XrMusicViz.Visuals;

namespace XrMusicViz.App
{
    /// <summary>
    /// What the on-screen controls show and ask for, auto-advance, and the choices remembered between runs
    /// on both screens and headsets.
    /// </summary>
    public sealed partial class MusicVizApp
    {
        const float AutoCycleSeconds = 28f;

        readonly UiState _state = new UiState();
        readonly List<BackgroundController.BackgroundMode> _backgroundModes = new List<BackgroundController.BackgroundMode>();
        ScreenUi _ui;
        bool _uiDirty = true;
        bool _autoCycle;
        float _autoTimer;
        float _volume = 1f;
        int _lastTrackIndex = -1;
        int _noticeState = -1;
        string _audioError;
        bool _retryFile, _openingFile;
        int _audioRequest;

        void BuildBackgroundList()
        {
            _backgroundModes.Clear();
            _backgroundModes.Add(BackgroundController.BackgroundMode.Solid);
            _backgroundModes.Add(BackgroundController.BackgroundMode.Gradient);
            _backgroundModes.Add(BackgroundController.BackgroundMode.Synthwave);
            _backgroundModes.Add(BackgroundController.BackgroundMode.Stars);
            if (_passthrough != null && _passthrough.SupportsPassthrough)
                _backgroundModes.Add(BackgroundController.BackgroundMode.Passthrough);
        }

        void CreateScreenUi()
        {
            if (!DevicePresentation.OnScreenHudIsPrimary(_surface)) return;

            foreach (VisualBase visual in _visuals)
            {
                _state.Visuals.Add(new UiVisual
                {
                    Name = visual.Name,
                    Category = VisualCategories.Of(visual.Name),
                    Thumbnail = Resources.Load<Texture2D>("Thumbs/" + HudCopy.ThumbnailKey(visual.Name))
                        ?? SceneThumb.Make(visual.Name, VisualCategories.Of(visual.Name))
                });
            }

            foreach (IAudioInput source in _sources) _state.Sources.Add(DescribeSource(source));
            foreach (BackgroundController.BackgroundMode mode in _backgroundModes) _state.Backgrounds.Add(mode.ToString());
            _state.Palettes = _palettes;
            _state.CanOpenTrack = HasTrackPicker();
            _state.Volume = _volume;

            bool showHint = UserSettings.GetInt("hint", 0) == 0;
            bool usesArCore = Application.platform == RuntimePlatform.Android
                && _surface == DevicePresentation.Surface.Augmented;
            bool handheld = Application.isMobilePlatform;
#if UNITY_VISIONOS
            handheld = true; // Windowed gaze and pinch need the larger touch controls.
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            handheld |= HasArg("-uiHandheld");
#endif
            _state.CanShareBeats = CanShareBeats && !handheld;
            FillState();
            _ui = new ScreenUi(transform, _state, Execute, handheld, showHint,
                _surface == DevicePresentation.Surface.Augmented, usesArCore);
            _ui.HarpChanged = _arcaneSynth.SetAirHarp;
            if (usesArCore && UserSettings.GetInt("arcorePrivacyNotice", 0) == 0)
            {
                _ui.OpenLook();
                UserSettings.SetInt("arcorePrivacyNotice", 1);
            }
        }

        static UiSource DescribeSource(IAudioInput input)
        {
            switch (input)
            {
                case ClipInput clip:
                    return new UiSource { Title = HudCopy.TrackTitle(clip.ClipName), Detail = "Local file", Kind = UiSourceKind.Track };
                case MicrophoneInput _:
                    return new UiSource { Title = "Microphone", Detail = "Reacts to the room", Kind = UiSourceKind.Microphone };
                case ArcaneSynthInput _:
                    return new UiSource { Title = "Arcane Synth", Detail = "Generated beat and sound pads", Kind = UiSourceKind.Synth };
                case LoopbackInput _:
                    return new UiSource { Title = "System audio", Detail = Application.platform == RuntimePlatform.OSXPlayer
                        ? "Requires a virtual audio device" : "Reacts to what this device plays", Kind = UiSourceKind.SystemAudio };
                default:
                    return new UiSource { Title = "Silent", Detail = "Animate without sound", Kind = UiSourceKind.Silent };
            }
        }

        void FillState()
        {
            _state.VisualIndex = _visualIndex;
            _state.SourceIndex = _sourceIndex;
            _state.PaletteIndex = _paletteIndex;
            _state.BackgroundIndex = _backgroundModes.IndexOf(_background.Mode);
            _state.FeelIndex = _feelIndex;
            _state.AutoCycle = _autoCycle;
            _state.Paused = _source is ClipInput clip && clip.Paused
                || _source is ArcaneSynthInput synth && !synth.BeatEnabled;
            _state.Notice = CurrentNotice();
            _state.PreviewingBeat = _arcaneSynth.BeatPreviewActive;
            if (_state.CanShareBeats)
            {
                bool supported = BeatLink.SupportsScene(_visual.Name);
                _state.BeatSummary = supported ? _arcaneSynth.ScaleName : "Web · Pulsar Ridge";
                _state.BeatDetails = (supported ? _visual.Name : "Web · Pulsar Ridge")
                    + "  /  " + PaletteName() + "  /  " + MusicReadout.FeelNames[_feelIndex] + "  /  " + _arcaneSynth.ScaleName;
                _state.OriginalBeat = _incomingBeat.Pattern;
            }
            _state.AudioError = !string.IsNullOrEmpty(_audioError) || (_source is LoopbackInput &&
                _loopback.State is LoopbackCaptureState.PermissionDenied or LoopbackCaptureState.Error or LoopbackCaptureState.DeviceMissing);
            _state.SteadyCamera = _steadyCamera;
            _state.HasSavedPerformance = !string.IsNullOrEmpty(_manualPerformance);
            _state.SyncDelayMs = _syncDelayMs;
            _state.Diagnostics = _diagnostics;
        }

        void SyncUi(float dt)
        {
            if (_ui == null) return;

            int notice = _pendingAudio != null ? 1 : _source is LoopbackInput ? 10 + (int)_loopback.State : 0;
            if (notice != _noticeState)
            {
                _noticeState = notice;
                _uiDirty = true;
            }

            AudioFeatures features = _analyzer.Features;
            _state.Bass = features.Bass;
            _state.Mid = features.Mid;
            _state.Treble = features.Treble;
            _state.Bpm = DisplayBpm;
            _state.LoopRecording = _arcaneSynth.LoopRecording;
            _state.HasLoop = _arcaneSynth.HasLoop;
            _state.CanUndoLoop = _arcaneSynth.CanUndoLoop;
            _state.LoopStep = _arcaneSynth.LoopStep;
            _state.Groove = _arcaneSynth.GrooveName;
            _state.Pattern = _arcaneSynth.Pattern;
            _state.PatternEdited = _arcaneSynth.PatternEdited;
            _state.PlayingStep = _displayStep;
            _state.UndoClear = _arcaneSynth.UndoClear;
            _state.CountInBeats = _arcaneSynth.CountInBeats;
            _state.Metronome = _arcaneSynth.Metronome;
            _state.CountIn = _arcaneSynth.CountInEnabled;
            _state.RoomStatus = RoomStatus();
            _state.DiagnosticsText = DiagnosticsLine();

            if (_uiDirty)
            {
                _uiDirty = false;
                FillState();
                _state.Revision++;
                RememberChoices();
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _ui.Active = !_uiCaptureHideScreen;
#endif
            _ui.Tick(dt);
        }

        string CurrentNotice()
        {
            if (_audioError != null) return _audioError;
            if (_openingFile) return "Opening audio…";
            if (_messageTimer > 0) return _performanceMessage;
            if (_pendingAudio is LoopbackInput) return "Allow audio capture to use system audio";
            if (_pendingAudio is MicrophoneInput) return "Allow microphone access to use the microphone";
            if (_source is LoopbackInput && _loopback.State != LoopbackCaptureState.Capturing)
            {
                if (_loopback.State == LoopbackCaptureState.DeviceMissing && Application.platform == RuntimePlatform.OSXPlayer)
                    return "No virtual audio device found. Set up BlackHole or choose another input in Audio.";
                return "System audio: " + LoopbackStatusPresenter.StateLabel(_loopback.State);
            }

            return string.Empty;
        }

        void AudioFailure(string message, bool file = false)
        {
            _retryFile = file;
            _audioError = message;
            _worldHud.ShowNotice(message, 9f);
            MarkDirty();
        }

        void Execute(UiCommand command)
        {
            switch (command.Type)
            {
                case UiCommandType.NextVisual: ChooseVisual(_visualIndex + 1); break;
                case UiCommandType.PreviousVisual: ChooseVisual(_visualIndex - 1); break;
                case UiCommandType.SelectVisual: ChooseVisual(command.Index); break;
                case UiCommandType.RandomVisual: ChooseVisual(_visualIndex + Random.Range(1, _visuals.Length)); break;
                case UiCommandType.ToggleAuto:
                    _autoCycle = !_autoCycle;
                    _autoTimer = 0f;
                    break;
                case UiCommandType.PlayPause: PlayPause(); break;
                case UiCommandType.TogglePads: ToggleSynthDeck(); break;
                case UiCommandType.StrikePad: TriggerDesktopPad(command.Index); return;
                case UiCommandType.CycleGroove: _arcaneSynth.CycleGroove(); break;
                case UiCommandType.ToggleLoopRecording: _arcaneSynth.ToggleLoopRecording(); break;
                case UiCommandType.UndoLoop: _arcaneSynth.UndoLoop(); break;
                case UiCommandType.ClearLoop: _arcaneSynth.ClearLoop(); break;
                case UiCommandType.ToggleSteadyCamera:
                    _steadyCamera = !_steadyCamera;
                    UserSettings.SetInt("steadyCamera", _steadyCamera ? 1 : 0);
                    break;
                case UiCommandType.ToggleFavorite: ToggleFavorite(command.Index); return;
                case UiCommandType.ToggleCountIn: _arcaneSynth.ToggleCountIn(); break;
                case UiCommandType.ToggleMetronome: _arcaneSynth.ToggleMetronome(); break;
                case UiCommandType.ToggleDiagnostics: ToggleDiagnostics(); return;
                case UiCommandType.SetSyncDelay: SetSyncDelay(command.Index); return;
                case UiCommandType.SavePerformance: ManualPerformance(true); return;
                case UiCommandType.LoadPerformance: ManualPerformance(false); return;
                case UiCommandType.HintSeen: UserSettings.SetInt("hint", 1); return;
                case UiCommandType.RetryAudio:
                    if (_retryFile && _state.CanOpenTrack) StartCoroutine(OpenUserTrack());
                    else ChooseSource(_lastSourceChoice);
                    break;
                case UiCommandType.UseSynth: ChooseSource(_sources.IndexOf(_arcaneSynth)); break;
                // The synth marks changed patterns for the next autosave.
                case UiCommandType.ToggleStep:
                    _arcaneSynth.ToggleStep(command.Index / BeatPattern.Steps, command.Index % BeatPattern.Steps);
                    return;
                case UiCommandType.ClearPattern: _arcaneSynth.ClearPattern(); return;
                case UiCommandType.PasteBeatLink: PasteBeat(); return;
                case UiCommandType.CopyBeatLink: ShareBeat(false); return;
                case UiCommandType.OpenBeatLink: ShareBeat(true); return;
                case UiCommandType.OriginalBeat:
                    if (_arcaneSynth.BeatPreviewActive) _arcaneSynth.SetPattern(_incomingBeat.Pattern);
                    return;
                case UiCommandType.KeepBeat: FinishBeat(true); return;
                case UiCommandType.CancelBeat: FinishBeat(false); return;
                case UiCommandType.ResetPattern: _arcaneSynth.ResetPattern(); return;
                case UiCommandType.NextTrack: StepTrack(1); break;
                case UiCommandType.PreviousTrack: StepTrack(-1); break;
                case UiCommandType.SetVolume: SetVolume(command.Index / 100f); break;
                case UiCommandType.NextSource: CycleSource(); break;
                case UiCommandType.SelectSource: ChooseSource(command.Index); break;
                case UiCommandType.OpenTrack:
                    if (_state.CanOpenTrack) StartCoroutine(OpenUserTrack());
                    break;
                case UiCommandType.CyclePalette: CyclePalette(); break;
                case UiCommandType.SelectPalette:
                    _paletteIndex = Mathf.Clamp(command.Index, 0, _palettes.Length - 1);
                    ApplyLook();
                    break;
                case UiCommandType.CycleBackground: ToggleBackground(); break;
                case UiCommandType.SelectBackground:
                    if (command.Index >= 0 && command.Index < _backgroundModes.Count) UiSetBackground(_backgroundModes[command.Index]);
                    break;
                case UiCommandType.CycleFeel: CycleFeel(1); break;
                case UiCommandType.SelectFeel: UiSetFeel(command.Index); break;
                case UiCommandType.Recenter:
                    _chandelier.SetPinned(false);
                    ResetView();
                    _vrRoom.Recentre();
                    break;
                case UiCommandType.TogglePin: _chandelier.TogglePin(); break;
            }

            MarkDirty();
        }

        void UiSetFeel(int index)
        {
            _feelIndex = MusicReadout.WrapFeel(index);
            MarkDirty();
        }

        void UiSetBackground(BackgroundController.BackgroundMode mode)
        {
            _background.SetMode(mode);
            SyncPassthroughWithBackground();
            MarkDirty();
        }

        string PaletteName()
        {
            if (_palettes == null || _palettes.Length == 0) return "none";
            return _palettes[_paletteIndex].Name;
        }

        void ChooseVisual(int index)
        {
            ActivateVisual(index);
            _autoTimer = 0f;
        }

        void ChooseSource(int index)
        {
            if (index < 0 || index >= _sources.Count) return;
            int request = ++_audioRequest;
            IAudioInput source = _sources[index];
            _lastSourceChoice = index;
            _audioError = null;
            _retryFile = false;
            _pendingAudio = null;
            // Android playback capture also needs RECORD_AUDIO before the MediaProjection prompt.
            if ((source is MicrophoneInput || source is LoopbackInput) && !MicrophoneInput.PermissionGranted)
            {
                _pendingAudio = source;
#if (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
                StartCoroutine(RequestAppleMicrophone(request));
#else
                MicrophoneInput.RequestPermission(() =>
                {
                    if (_pendingAudio != source || request != _audioRequest) return;
                    _pendingAudio = null;
                    AudioFailure("Audio permission denied. Check Settings.");
                });
#endif
                return;
            }

            // Picking system audio again after refusing the capture prompt asks again.
            if (source == _source && source is LoopbackInput && _loopback.State is LoopbackCaptureState.PermissionDenied
                    or LoopbackCaptureState.Error or LoopbackCaptureState.DeviceMissing)
            {
                source.Start();
                return;
            }

            if (source is MicrophoneInput && !source.IsAvailable)
            {
                AudioFailure("No microphone available. Check app permissions.");
                return;
            }
            if (source is ArcaneSynthInput synth) synth.SetBeatEnabled(true);
            if (source == _source && source is ClipInput { Paused: true } clip) clip.Resume();
            SelectSource(source);
        }

#if (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
        System.Collections.IEnumerator RequestAppleMicrophone(int request)
        {
            yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
            if (request != _audioRequest || MicrophoneInput.PermissionGranted) yield break;
            _pendingAudio = null;
            AudioFailure("Microphone denied. Check Settings.");
        }
#endif

        void PlayPause()
        {
            if (_source is ClipInput clip)
            {
                if (clip.Paused) clip.Resume();
                else clip.Pause();
            }
            else if (_source is ArcaneSynthInput synth)
            {
                synth.ToggleBeat();
            }
            else
            {
                StepTrack(0);   // from a live source, Play goes back to the last track
            }

            _uiDirty = true;
        }

        void StepTrack(int direction)
        {
            var tracks = new List<int>();
            for (int i = 0; i < _sources.Count; i++)
            {
                if (_sources[i] is ClipInput clip && clip.IsAvailable) tracks.Add(i);
            }

            if (tracks.Count == 0) return;
            int at = tracks.IndexOf(_sourceIndex);
            int next = at >= 0 ? tracks[(at + direction + tracks.Count) % tracks.Count]
                : tracks.Contains(_lastTrackIndex) ? _lastTrackIndex : tracks[0];
            ChooseSource(next);
        }

        void SetVolume(float volume)
        {
            _volume = Mathf.Clamp01(volume);
            _state.Volume = _volume;
            if (_source is ClipInput clip) clip.Volume = _volume;
            if (_source is ArcaneSynthInput synth) synth.SetVolume(_volume);
        }

        void TickAutoCycle(float dt)
        {
            // The scene explanation follows the music. Keep other sheets still while choosing controls.
            if (!_autoCycle || HeadsetMenuOpen || (_ui != null && _ui.SheetOpen && !_ui.Explaining)) return;
            _autoTimer += dt;
            // Change on a beat if one comes soon, so the cut lands with the music.
            if (_autoTimer < AutoCycleSeconds || (!_analyzer.Features.Beat && _autoTimer < AutoCycleSeconds + 6f)) return;
            _autoTimer = 0f;
            ActivateVisual(_visualIndex + 1);
        }

        // ---------------------------------------------------------------- remembered choices

        void RememberChoices()
        {
            if (!_ready || _arcaneSynth.BeatPreviewActive) return;
            UserSettings.SetString("visual", _visual?.Name);
            UserSettings.SetString("palette", PaletteName());
            UserSettings.SetString("background", _background.Mode.ToString());
            UserSettings.SetInt("feel", _feelIndex);
            UserSettings.SetInt("volume", Mathf.RoundToInt(_volume * 100f));
            UserSettings.SetInt("auto", _autoCycle ? 1 : 0);
            // Keep the last built-in choice across temporary file playback and permission-based inputs.
            string key = BuiltInSourceKey();
            if (key != null) UserSettings.SetString("source", key);
        }

        string BuiltInSourceKey() => _source switch
        {
            ArcaneSynthInput _ => "synth",
            SyntheticInput _ => "silent",
            _ => null
        };

        int StartupIndex(string choice)
        {
            // "test" was the silent signal before the two built-ins were explicitly named.
            return choice == "silent" || choice == "test"
                ? _sources.FindIndex(source => source is SyntheticInput)
                : _sources.IndexOf(_arcaneSynth);
        }

        /// <summary>Applies the last session's choices on top of the defaults.</summary>
        void RestoreChoices(ref int visualIndex)
        {

            string palette = UserSettings.GetString("palette", string.Empty);
            for (int i = 0; i < _palettes.Length; i++)
            {
                if (_palettes[i].Name == palette) _paletteIndex = i;
            }

            if (System.Enum.TryParse(UserSettings.GetString("background", string.Empty), out BackgroundController.BackgroundMode mode)
                && _backgroundModes.Contains(mode))
            {
                _background.SetMode(mode);
            }

            _feelIndex = MusicReadout.WrapFeel(UserSettings.GetInt("feel", _feelIndex));
            _volume = Mathf.Clamp01(UserSettings.GetInt("volume", 100) / 100f);
            _autoCycle = UserSettings.GetInt("auto", 0) == 1;

            string visual = UserSettings.GetString("visual", string.Empty);
            for (int i = 0; i < _visuals.Length; i++)
            {
                if (_visuals[i].Name == visual) visualIndex = i;
            }

            _sourceIndex = StartupIndex(UserSettings.GetString("source", "synth"));
        }

        void OnApplicationPause(bool paused)
        {
            _paused = paused;
            if (!_ready) return;
            if (paused)
            {
                InterruptInput();
                SaveIfChanged();
                UserSettings.Save();
            }
            else if (_source is MicrophoneInput) _source.Start();   // recording stops in the background
        }

        void OnApplicationQuit()
        {
            _arcaneSynth?.EndLiveInput();
            SaveIfChanged();
            UserSettings.Save();
        }

        static bool HasTrackPicker()
        {
#if UNITY_EDITOR
            return true;
#elif UNITY_ANDROID
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var picker = new AndroidJavaClass("com.xrmusicviz.loopback.UserTrackPicker");
                return activity != null && picker.CallStatic<bool>("canOpen", activity);
            }
            catch (AndroidJavaException)
            {
                return false;   // No picker bridge in this player.
            }
#elif UNITY_STANDALONE_OSX
            return System.IO.File.Exists("/usr/bin/osascript");
#elif UNITY_STANDALONE_LINUX
            return LinuxPicker != null;
#elif UNITY_STANDALONE_WIN || UNITY_IOS || UNITY_VISIONOS
            return true;
#else
            return false;
#endif
        }

        System.Collections.IEnumerator OpenUserTrack()
        {
            if (_openingFile) yield break;
            _openingFile = true;
            _audioError = null;
            _retryFile = false;
            _pendingAudio = null;
            MarkDirty();
            try { yield return PickAndLoadTrack(++_audioRequest); }
            finally
            {
#if (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
                ReleaseAppleTrack();
#endif
                _openingFile = false;
                MarkDirty();
            }
        }

        // A picker returns null for cancellation and an empty path on failure.
        System.Collections.IEnumerator PickAndLoadTrack(int request)
        {
            string path = null;
#if UNITY_EDITOR
            path = UnityEditor.EditorUtility.OpenFilePanel("Open a track", "", "mp3,wav,ogg");
            if (string.IsNullOrEmpty(path)) yield break;
#elif UNITY_ANDROID && !UNITY_EDITOR
            path = "";
            bool pickerStarted = false;
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var picker = new AndroidJavaClass("com.xrmusicviz.loopback.UserTrackPicker");
                picker.CallStatic("begin", activity);
                pickerStarted = true;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("XR Music Viz: file picker failed: " + ex.Message);
            }

            float waited = 0f;
            while (pickerStarted && waited < 120f && request == _audioRequest)
            {
                bool done = false;
                try
                {
                    using (var picker = new AndroidJavaClass("com.xrmusicviz.loopback.UserTrackPicker"))
                    {
                        done = picker.CallStatic<bool>("isDone");
                        if (done)
                        {
                            path = picker.CallStatic<string>("getPath");
                            if (path == null && picker.CallStatic<string>("getError") != "No file chosen.") path = "";
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("XR Music Viz: file picker poll failed: " + ex.Message);
                    break;
                }

                if (done) break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (request == _audioRequest && waited >= 120f)
            {
                AudioFailure("File picker timed out. Open Audio to retry.", true);
                yield break;
            }
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            path = PickMacTrack();
#elif UNITY_STANDALONE_LINUX
            yield return PickLinuxTrack(result => path = result);
#elif UNITY_STANDALONE_WIN
            path = PickWindowsTrack();
#elif UNITY_IOS || UNITY_VISIONOS
            yield return PickAppleTrack(result => path = result);
#endif
            // A cancelled picker is silent. Never let a slow decode take over a newer selection.
            if (request != _audioRequest || path == null) yield break;
            yield return LoadUserTrack(path, request);
        }

        System.Collections.IEnumerator LoadUserTrack(string path, int request)
        {
            if (!System.IO.File.Exists(path))
            {
                AudioFailure("Could not open the file. Choose another track.", true);
                yield break;
            }
            if (!UserClipLoader.Supports(path))
            {
                AudioFailure("Choose an MP3, WAV or OGG file.", true);
                yield break;
            }

            AudioClip clip = null;
            yield return UserClipLoader.LoadClip(path, loaded => clip = loaded);
            if (request != _audioRequest || clip == null || clip.samples <= 0 || clip.loadState == AudioDataLoadState.Failed)
            {
                if (clip != null) Destroy(clip);
                if (request == _audioRequest) AudioFailure("Cannot decode track. Try MP3, WAV or OGG.", true);
                yield break;
            }

            var input = new ClipInput(clip);
            _sources.Add(input);
            if (_ui != null)
            {
                _state.Sources.Add(DescribeSource(input));
            }

            SelectSource(input);
            MarkDirty();
        }

#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
        static string PickMacTrack()
        {
            try
            {
                var start = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "/usr/bin/osascript",
                    Arguments = "-e \"POSIX path of (choose file of type {\\\"public.audio\\\"} with prompt \\\"Open a track\\\")\"",
                    RedirectStandardOutput = true,
                    UseShellExecute = false
                };
                using (var process = System.Diagnostics.Process.Start(start))
                {
                    if (process == null) return "";
                    string output = process.StandardOutput.ReadToEnd().Trim();
                    process.WaitForExit();
                    return process.ExitCode == 0 ? output : null;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("XR Music Viz: Mac file picker failed: " + ex.Message);
                return "";
            }
        }
#endif
    }
}
