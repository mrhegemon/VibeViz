using System;
using UnityEngine;
using XrMusicViz.App.Ui;
using XrMusicViz.Audio;
using XrMusicViz.Core;

namespace XrMusicViz.App
{
    public sealed partial class MusicVizApp
    {
        BeatLink _incomingBeat;
        int _previousScene, _previousPalette, _previousFeel, _previousClipSample;
        bool _previousClipPaused;
        IAudioInput _previousInput;

        bool CanShareBeats => _surface == DevicePresentation.Surface.Flat &&
            (Application.platform == RuntimePlatform.LinuxPlayer || Application.platform == RuntimePlatform.LinuxEditor);

        // Unlike the capture/debug flags this is available in a release player.
        string LaunchBeat()
        {
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
            if (!CanShareBeats) return null;
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "--beat-link");
            if (index < 0) return null;
            return index + 1 < args.Length ? args[index + 1] : "";
#else
            return null;
#endif
        }

        void BeatMessage(string message)
        {
            _performanceMessage = message;
            _messageTimer = 5f;
            _uiDirty = true;
        }

        void PasteBeat()
        {
            if (!CanShareBeats) return;
            string input;
            try { input = GUIUtility.systemCopyBuffer; }
            catch (Exception)
            {
                BeatMessage("Clipboard unavailable. Launch with --beat-link and a quoted link.");
                return;
            }
            PreviewBeat(input);
        }

        void PreviewBeat(string input)
        {
            if (_ui == null || !CanShareBeats) return;
            if (_arcaneSynth.BeatPreviewActive)
            {
                BeatMessage("Keep or cancel this remix before pasting another link.");
                return;
            }
            if (!BeatLink.TryParse(input, out var link) || FindScene(link.Scene) < 0 || link.Palette >= _palettes.Length)
            {
                BeatMessage("Use a Vibe Vision beat link. In the web editor, choose Copy link.");
                return;
            }
            if (_openingFile || _pendingAudio != null)
            {
                BeatMessage("Finish choosing audio first.");
                return;
            }

            // Flush local edits before suspending autosave. Neither closing the player
            // nor copying a remix should replace the listener's performance.
            SaveIfChanged();
            if (!_arcaneSynth.BeginBeatPreview(link.Groove, link.Scale, link.Pattern))
            {
                BeatMessage("Finish recording before opening a beat.");
                return;
            }

            _incomingBeat = link;
            _previousScene = _visualIndex;
            _previousPalette = _paletteIndex;
            _previousFeel = _feelIndex;
            _previousInput = _source;
            if (_source is ClipInput clip)
            {
                _previousClipPaused = clip.Paused;
                _previousClipSample = clip.Position;
            }
            _messageTimer = 0;
            SelectSource(_arcaneSynth); // ChooseSource would start playback immediately.
            SetBeatLook(FindScene(link.Scene), link.Palette, link.Feel);
            FillState();
            _ui.ShowIncomingBeat();
        }

        void SetBeatLook(int scene, int palette, int feel)
        {
            _paletteIndex = palette;
            _feelIndex = feel;
            ApplyLook();
            if (_visualIndex != scene) ChooseVisual(scene);
            _delay?.Reset();
            _analyzer.Reset();
            _tempo.Reset();
            MarkDirty();
        }

        void FinishBeat(bool keep)
        {
            if (!_arcaneSynth.BeatPreviewActive) return;
            if (!keep)
            {
                // Restore the look and input while preference writes are still suspended.
                SetBeatLook(_previousScene, _previousPalette, _previousFeel);
                SelectSource(_previousInput);
                if (_source is ClipInput clip)
                {
                    clip.Position = _previousClipSample;
                    if (_previousClipPaused) clip.Pause();
                }
            }
            _arcaneSynth.EndBeatPreview(keep);
            _previousInput = null;
            _state.PreviewingBeat = false;
            _messageTimer = 0;
            _delay?.Reset();
            if (keep)
            {
                RememberScene(_visualIndex);
                RememberChoices();
                SaveIfChanged();
                BeatMessage(_arcaneSynth.GrooveName + " beat kept. Your loop and manual save are unchanged.");
            }
            MarkDirty();
        }

        // Never forward clipboard text, extra query parameters or a user-supplied host.
        string CurrentBeatUrl() => new BeatLink(_arcaneSynth.Pattern, _arcaneSynth.GrooveIndex,
            _arcaneSynth.ScaleIndex, _visual.Name, _paletteIndex, _feelIndex).ToUrl();

        void ShareBeat(bool open)
        {
            if (!CanShareBeats || _source != _arcaneSynth) return;
            string url = CurrentBeatUrl();
            if (open)
            {
                Application.OpenURL(url);
                BeatMessage("Opening the web editor…");
                return;
            }
            try
            {
                GUIUtility.systemCopyBuffer = url;
                BeatMessage("Link copied. Paste it into a message to send your beat.");
            }
            catch (Exception)
            {
                BeatMessage("Could not copy. Open in browser to share this beat.");
            }
        }
    }
}
