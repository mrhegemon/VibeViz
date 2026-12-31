using System.Collections.Generic;
using UnityEngine;
using XrMusicViz.App.Hands;
using XrMusicViz.Audio;
using XrMusicViz.Core;
using Icon = XrMusicViz.App.Ui.UiIcon.Kind;

namespace XrMusicViz.App
{
    public sealed partial class MusicVizApp
    {
        enum HeadsetPage { Home, Groups, Gallery, Audio, Beats, Setup, Performance }
        const int FavoriteGroup = 6, RecentGroup = 7, AllGroup = 8;
        const int PageSize = 8;
        static readonly Icon[] GroupIcons = { Icon.Pulse, Icon.Wave, Icon.Palette, Icon.Grid, Icon.Hand, Icon.Landscape };
        static readonly string[] LaneNames = { "Kick", "Snare", "Hat", "Bass" };
        static readonly string[] SmoothingNames = { "Quick", "Normal", "Steady" };
        readonly List<int> _galleryItems = new List<int>();
        HeadsetPage _headsetPage;
        bool HeadsetMenuOpen => _headsetPage != HeadsetPage.Home;
        int _group = AllGroup, _galleryPage, _beatLane, _beatOffset;
        int _menuVisual, _menuGroove, _menuSource, _playhead;
        bool _menuBeat, _menuPads, _menuRecording, _menuOpeningFile;
        bool? _headsetPicker;
        int _confirmSlot = -1;
        float _confirmDeadline, _headsetUnmutedVolume = 1f;
        BeatPattern _menuPattern;

        PalmSummon _rightSummon;
        ControllerRecall _leftRecall, _rightRecall;
        int _distanceCm, _dropCm, _tiltDegrees, _sizePercent, _swipeCm, _smoothLevel;
        bool _leftAirHand, _headsetInitialized;

        void InitHeadset()
        {
            _distanceCm = Mathf.Clamp(UserSettings.GetInt("hudDistance", 48), 40, 60);
            _dropCm = Mathf.Clamp(UserSettings.GetInt("hudDrop", 26), 16, 36);
            _tiltDegrees = Mathf.Clamp(UserSettings.GetInt("hudTilt", 22), 10, 34);
            _sizePercent = Mathf.Clamp(UserSettings.GetInt("hudSize", 100), 90, 120);
            _swipeCm = Mathf.Clamp(UserSettings.GetInt("swipe", 10), 8, 14);
            _smoothLevel = Mathf.Clamp(UserSettings.GetInt("smoothing", 1), 0, 2);
            _leftAirHand = UserSettings.GetInt("leftAirHand", 0) == 1;
            _handsPointer.Smoothing = _smoothLevel;
            ApplyPlacement();
            _headsetInitialized = true;
        }

        void ApplyPlacement()
        {
            _worldHud.SetPlacement(_distanceCm * .01f, _dropCm * .01f, _tiltDegrees, _sizePercent * .01f);
            _padRig.ResetInput();
        }

        void RefreshHeadsetStatus()
        {
            string line = CurrentNotice();
            if (string.IsNullOrEmpty(line))
            {
                line = DiagnosticsLine();
                string room = RoomStatus();
                if (!string.IsNullOrEmpty(room)) line = string.IsNullOrEmpty(line) ? room : room + " · " + line;
            }
            _worldHud.SetStatusStrip(line);
            if (!HeadsetMenuOpen) return;

            // Controller shortcuts and the separate pad deck can also change these values.
            if (!_worldHud.Visible || _worldHud.UserHidden) ShowHeadsetPage(HeadsetPage.Home);
            else if (_menuVisual != _visualIndex || _menuSource != _sourceIndex || _menuPads != _padRig.Visible
                || _menuGroove != _arcaneSynth.GrooveIndex || _menuBeat != _arcaneSynth.BeatEnabled
                || _menuRecording != _arcaneSynth.LoopRecording || _menuOpeningFile != _openingFile
                || (_confirmSlot >= 0 && Time.unscaledTime >= _confirmDeadline)
                || _menuPattern != _arcaneSynth.Pattern)
                ShowHeadsetPage(_headsetPage);
        }

        void ShowHeadsetPage(HeadsetPage page)
        {
            if (!_headsetInitialized) InitHeadset();
            if (_headsetPage != page || page != HeadsetPage.Performance || Time.unscaledTime >= _confirmDeadline
                || _arcaneSynth.LoopRecording) _confirmSlot = -1;
            _headsetPage = page;
            if (page == HeadsetPage.Home)
            {
                _worldHud.ClosePage();
                return;
            }

            _menuVisual = _visualIndex;
            _menuSource = _sourceIndex;
            _menuPads = _padRig.Visible;
            _menuGroove = _arcaneSynth.GrooveIndex;
            _menuBeat = _arcaneSynth.BeatEnabled;
            _menuRecording = _arcaneSynth.LoopRecording;
            _menuOpeningFile = _openingFile;
            _menuPattern = _arcaneSynth.Pattern;
            switch (page)
            {
                case HeadsetPage.Groups: DrawGroups(); break;
                case HeadsetPage.Gallery: DrawGallery(); break;
                case HeadsetPage.Audio: DrawAudioPage(); break;
                case HeadsetPage.Performance: DrawPerformancePage(); break;
                case HeadsetPage.Beats: DrawBeats(); break;
                case HeadsetPage.Setup: DrawSetup(); break;
            }
            _worldHud.SetCell(11, Icon.Close, "Done", "", "Return to main controls");
        }

        void SelectHeadsetCell(int slot)
        {
            if (slot == 11) _headsetPage = HeadsetPage.Home;
            switch (_headsetPage)
            {
                case HeadsetPage.Groups:
                    if (slot == 9) ToggleFavorite(_visualIndex);
                    else if (slot == 10)
                    {
                        _autoCycle = !_autoCycle;
                        _autoTimer = 0f;
                    }
                    else
                    {
                        _group = slot;
                        _galleryPage = 0;
                        _headsetPage = HeadsetPage.Gallery;
                    }
                    break;
                case HeadsetPage.Gallery:
                    if (slot == 9) _headsetPage = HeadsetPage.Groups;
                    else if (slot == 8) _galleryPage--;
                    else if (slot == 10) _galleryPage++;
                    else if (_galleryItems.Count == 0) ToggleFavorite(_visualIndex);
                    else
                    {
                        ChooseVisual(_galleryItems[_galleryPage * PageSize + slot]);
                        _headsetPage = HeadsetPage.Home;
                    }
                    break;
                case HeadsetPage.Audio: SelectAudioCell(slot); break;
                case HeadsetPage.Performance: SelectPerformanceCell(slot); break;
                case HeadsetPage.Beats:
                    if (slot == 8) _beatLane = (_beatLane + 1) % BeatPattern.Lanes;
                    else if (slot == 9) _beatOffset = PageSize - _beatOffset;
                    else if (slot == 10) ToggleSynthBeat();
                    else _arcaneSynth.ToggleStep(_beatLane, _beatOffset + slot);
                    break;
                case HeadsetPage.Setup: SelectSetupCell(slot); break;
            }
            MarkDirty();
            ShowHeadsetPage(_headsetPage);
        }

        void DrawGroups()
        {
            _worldHud.BeginPage("SCENES    /    COLLECTIONS");
            for (int i = 0; i < VisualCategories.All.Length; i++)
            {
                string name = VisualCategories.All[i];
                _worldHud.SetCell(i, GroupIcons[i], name, "", "Browse " + name);
            }
            _worldHud.SetCell(6, Icon.Bookmarked, "Favorites", "", "Browse your favorites");
            _worldHud.SetCell(7, Icon.Back, "Recent", "", "Browse recently played scenes");
            _worldHud.SetCell(8, Icon.Grid, "All scenes", _visuals.Length.ToString(), "Browse every scene");
            bool saved = _favorites[_visualIndex];
            _worldHud.SetCell(9, saved ? Icon.Bookmarked : Icon.Bookmark, saved ? "Remove" : "Favorite", "This scene",
                saved ? "Remove this scene from favorites" : "Add this scene to favorites", saved);
            _worldHud.SetCell(10, Icon.Auto, "Auto", _autoCycle ? "On" : "Off", "Advance scenes automatically", _autoCycle);
        }

        void DrawGallery()
        {
            string group = _group == AllGroup ? "All scenes" : _group == FavoriteGroup ? "Favorites"
                : _group == RecentGroup ? "Recent" : VisualCategories.All[_group];
            _galleryItems.Clear();
            if (_group == RecentGroup) _galleryItems.AddRange(_recents);
            else
                for (int i = 0; i < _visuals.Length; i++)
                    if (_group == AllGroup || (_group == FavoriteGroup ? _favorites[i] : VisualCategories.Of(_visuals[i].Name) == group))
                        _galleryItems.Add(i);

            int pages = Mathf.Max(1, (_galleryItems.Count + PageSize - 1) / PageSize);
            _galleryPage = (_galleryPage + pages) % pages;
            _worldHud.BeginPage($"{group}    /    {_galleryPage + 1} of {pages}");
            int start = _galleryPage * PageSize;
            for (int i = 0; i < PageSize && i + start < _galleryItems.Count; i++)
            {
                int index = _galleryItems[i + start];
                string name = _visuals[index].Name;
                _worldHud.SetCell(i, Icon.Check, HudCopy.Fit(name, 16), "", name, index == _visualIndex, name);
            }
            if (_galleryItems.Count == 0 && _group == FavoriteGroup)
                _worldHud.SetCell(0, Icon.Bookmark, "Add first", "This scene", "Add this scene to favorites");
            if (pages > 1)
            {
                _worldHud.SetCell(8, Icon.Previous, "Previous", "", "Previous page");
                _worldHud.SetCell(10, Icon.Next, "Next", "", "Next page");
            }
            _worldHud.SetCell(9, Icon.Grid, "Groups", "", "Back to scene collections");
        }

        void DrawAudioPage()
        {
            _worldHud.BeginPage("AUDIO    /    CHOOSE INPUT");
            for (int i = 0; i < _sources.Count && i < 4; i++)
            {
                if (_sources[i] is ClipInput) continue;
                var source = DescribeSource(_sources[i]);
                var icon = _sources[i] is ArcaneSynthInput ? Icon.Note : _sources[i] is MicrophoneInput ? Icon.Mic
                    : _sources[i] is LoopbackInput ? Icon.System : Icon.Mute;
                bool playing = _sources[i] == _source;
                _worldHud.SetCell(i, icon, source.Title, playing ? "Selected" : "Select", source.Detail, playing);
            }
            _worldHud.SetCell(4, Icon.Sliders, "Perform", "Mix / Save", "Volume, loop saves, count-in and synth settings");
            _headsetPicker ??= HasTrackPicker();
            if (_headsetPicker.Value)
                _worldHud.SetCell(5, Icon.Folder, "File", _openingFile ? "Opening" : "Open", "Choose an MP3, WAV or OGG track");
            if (_lastTrackIndex >= 0)
            {
                var clip = _source as ClipInput;
                bool playing = clip != null && !clip.Paused;
                string name = DescribeSource(clip ?? _sources[_lastTrackIndex]).Title;
                _worldHud.SetCell(6, playing ? Icon.Pause : Icon.Play, playing ? "Pause" : "Play",
                    HudCopy.Fit(name, 12), name, playing);
                _worldHud.SetCell(7, Icon.Next, "Next file", "", "Cycle imported tracks");
            }
            else DrawGrooveAndScale();
            _worldHud.SetCell(8, Icon.Grid, "Edit beat", "16 steps", "Switch to synth and edit the beat");
            _worldHud.SetCell(9, Icon.Pads, "Pads", _menuPads ? "Hide" : "Show", "Toggle the synth deck", _menuPads);
            DrawBeatSwitch();
        }

        void DrawGrooveAndScale()
        {
            var synth = _arcaneSynth;
            _worldHud.SetCell(6, Icon.Wave, "Groove", synth.GrooveName, "Switch synth groove");
            _worldHud.SetCell(7, Icon.Note, "Scale", synth.ScaleName, "Switch synth scale");
        }

        void SelectAudioCell(int slot)
        {
            switch (slot)
            {
                case 4: _headsetPage = HeadsetPage.Performance; break;
                case 5:
                    if (_headsetPicker == true && !_openingFile) StartCoroutine(OpenUserTrack());
                    break;
                case 6 when _lastTrackIndex >= 0:
                    if (_source is ClipInput) PlayPause();
                    else ChooseSource(_lastTrackIndex);
                    break;
                case 7 when _lastTrackIndex >= 0: StepTrack(1); break;
                case 6: _arcaneSynth.CycleGroove(); break;
                case 7: _arcaneSynth.CycleScale(); break;
                case 8: OpenBeatEditor(); break;
                case 9: ToggleArcanePadsOverlay(); break;
                case 10: ToggleSynthBeat(); break;
                default:
                    ChooseSource(slot);
                    _headsetPage = HeadsetPage.Home;
                    break;
            }
        }

        void DrawPerformancePage()
        {
            _worldHud.BeginPage("PERFORMANCE    /    MIX & SAVE");
            bool saved = !string.IsNullOrEmpty(_manualPerformance);
            bool muted = _volume <= 0f;
            string level = Mathf.RoundToInt(_volume * 100f) + "%";
            _worldHud.SetCell(0, Icon.Bookmark, _confirmSlot == 0 ? "Confirm" : "Save copy",
                _menuRecording ? "Busy" : saved ? "Overwrite" : "On device",
                _menuRecording ? "Finish recording first" : "Save your synth settings, beats and loop", _confirmSlot == 0);
            _worldHud.SetCell(1, Icon.Folder, _confirmSlot == 1 ? "Confirm" : "Load copy",
                _menuRecording ? "Busy" : !saved ? "No save" : _confirmSlot == 1 ? "Replace" : "On device",
                _menuRecording ? "Finish recording first" : saved ? "Replace the current performance" : "Save a copy first", _confirmSlot == 1);
            var synth = _arcaneSynth;
            _worldHud.SetCell(2, Icon.Pulse, "Metronome", synth.Metronome ? "On" : "Off", "Click on each synth beat", synth.Metronome);
            _worldHud.SetCell(3, Icon.Auto, "Count-in", synth.CountInEnabled ? "4 beats" : "Off", "Count in before loop recording", synth.CountInEnabled);
            _worldHud.SetCell(4, Icon.Speaker, "Volume -", level, "Lower synth and file playback volume");
            _worldHud.SetCell(5, Icon.Speaker, "Volume +", level, "Raise synth and file playback volume");
            DrawGrooveAndScale();
            _worldHud.SetCell(8, muted ? Icon.Speaker : Icon.Mute, muted ? "Unmute" : "Mute", "Playback", "Mute synth and files", muted);
            _worldHud.SetCell(9, Icon.Back, "Audio", "Inputs", "Back to audio controls");
            DrawBeatSwitch();
        }

        void SelectPerformanceCell(int slot)
        {
            bool confirmed = _confirmSlot == slot && Time.unscaledTime < _confirmDeadline;
            _confirmSlot = -1;
            switch (slot)
            {
                case 0:
                case 1:
                    bool saved = !string.IsNullOrEmpty(_manualPerformance);
                    if (_arcaneSynth.LoopRecording || (!saved && slot == 1)) return;
                    if (saved && !confirmed)
                    {
                        _confirmSlot = slot;
                        _confirmDeadline = Time.unscaledTime + 4f;
                    }
                    else ManualPerformance(slot == 0);
                    break;
                case 2: _arcaneSynth.ToggleMetronome(); break;
                case 3: _arcaneSynth.ToggleCountIn(); break;
                case 4:
                case 5:
                    if (_volume > 0f) _headsetUnmutedVolume = _volume;
                    SetVolume((Mathf.RoundToInt(_volume * 100f) + (slot == 4 ? -10 : 10)) / 100f);
                    break;
                case 6: _arcaneSynth.CycleGroove(); break;
                case 7: _arcaneSynth.CycleScale(); break;
                case 8:
                    if (_volume > 0f) _headsetUnmutedVolume = _volume;
                    SetVolume(_volume > 0f ? 0f : _headsetUnmutedVolume);
                    break;
                case 9: _headsetPage = HeadsetPage.Audio; break;
                case 10: ToggleSynthBeat(); break;
            }
        }

        void OpenBeatEditor()
        {
            EnsureArcaneSynthSource();
            _headsetPage = HeadsetPage.Beats;
        }

        void DrawBeatSwitch()
        {
            bool on = _source == _arcaneSynth && _menuBeat;
            _worldHud.SetCell(10, on ? Icon.Pause : Icon.Play, "Beat", on ? "Pause" : "Play", "Toggle synth beat", on);
        }

        void DrawBeats()
        {
            _worldHud.BeginPage($"BEAT    /    {_arcaneSynth.GrooveName}    /    {LaneNames[_beatLane]}");
            for (int i = 0; i < PageSize; i++)
            {
                int step = _beatOffset + i;
                bool on = _menuPattern.IsOn(_beatLane, step);
                _worldHud.SetCell(i, on ? Icon.Check : Icon.Pulse, $"Step {step + 1}", on ? "On" : "Off",
                    $"Toggle {LaneNames[_beatLane]} on step {step + 1}", on);
            }
            _worldHud.SetCell(8, Icon.Wave, "Lane", LaneNames[_beatLane], "Cycle kick, snare, hat and bass");
            _worldHud.SetCell(9, Icon.Next, "Show", _beatOffset == 0 ? "9 to 16" : "1 to 8", "Switch between halves");
            DrawBeatSwitch();
            _playhead = -2;
            UpdateHeadsetPlayhead();
        }

        void UpdateHeadsetPlayhead()
        {
            if (_headsetPage != HeadsetPage.Beats) return;
            int step = _syncDelayMs > 0 ? _displayStep : _arcaneSynth.PlayingStep;
            int cursor = _source == _arcaneSynth && _arcaneSynth.BeatEnabled && step >= _beatOffset
                && step < _beatOffset + PageSize ? step - _beatOffset : -1;
            if (_playhead == cursor) return;
            _playhead = cursor;
            _worldHud.ShowPlayhead(cursor);
        }

        void DrawSetup()
        {
            _worldHud.BeginPage("SETUP    /    TAP TO CHANGE");
            _worldHud.SetCell(0, Icon.Target, "Distance", _distanceCm + " cm", "Cycle distance from 40 to 60 cm");
            _worldHud.SetCell(1, Icon.ChevronDown, "Drop", _dropCm + " cm", "Lower the deck below eye level");
            _worldHud.SetCell(2, Icon.Sliders, "Tilt", _tiltDegrees + "°", "Cycle panel tilt");
            _worldHud.SetCell(3, Icon.Grid, "Size", _sizePercent + "%", "Cycle control size");
            _worldHud.SetCell(4, Icon.Next, "Swipe", _swipeCm + " cm", "Shorter distance increases swipe sensitivity");
            _worldHud.SetCell(5, Icon.Wave, "Pointer", SmoothingNames[_smoothLevel], "Cycle aim smoothing");
            _worldHud.SetCell(6, Icon.Hand, "Air hand", _leftAirHand ? "Left" : "Right", "Hand for swiping and playing air harp");
            _worldHud.SetCell(7, Icon.Pulse, "Stats", _diagnostics ? "On" : "Off", "Show frame rate and visual delay", _diagnostics);
            _worldHud.SetCell(8, Icon.Auto, "Sync", _syncDelayMs + " ms", "Delay visuals in 25 ms steps to match audio");
            _worldHud.SetCell(9, Icon.Back, "Reset", "Controls", "Reset placement and gesture settings");
            _worldHud.SetCell(10, Icon.Pads, "Edit beat", "16 steps", "Switch to synth and edit the beat");
        }

        void SelectSetupCell(int slot)
        {
            switch (slot)
            {
                case 0: _distanceCm = _distanceCm >= 60 ? 40 : _distanceCm + 4; break;
                case 1: _dropCm = _dropCm >= 36 ? 16 : _dropCm + 5; break;
                case 2: _tiltDegrees = _tiltDegrees >= 34 ? 10 : _tiltDegrees + 6; break;
                case 3: _sizePercent = _sizePercent >= 120 ? 90 : _sizePercent + 10; break;
                case 4: _swipeCm = _swipeCm >= 14 ? 8 : _swipeCm + 2; break;
                case 5: _smoothLevel = (_smoothLevel + 1) % SmoothingNames.Length; break;
                case 6: _leftAirHand = !_leftAirHand; break;
                case 7: ToggleDiagnostics(); return;
                case 8: SetSyncDelay(_syncDelayMs >= 300 ? 0 : _syncDelayMs + 25); return;
                case 9:
                    _distanceCm = 48;
                    _dropCm = 26;
                    _tiltDegrees = 22;
                    _sizePercent = 100;
                    _swipeCm = 10;
                    _smoothLevel = 1;
                    _leftAirHand = false;
                    break;
                case 10: OpenBeatEditor(); return;
            }
            if (slot < 4 || slot == 9)
            {
                ApplyPlacement();
                _worldHud.TriggerSummonBloom();
                UserSettings.SetInt("hudDistance", _distanceCm);
                UserSettings.SetInt("hudDrop", _dropCm);
                UserSettings.SetInt("hudTilt", _tiltDegrees);
                UserSettings.SetInt("hudSize", _sizePercent);
            }
            if (slot >= 4)
            {
                _air = default;
                _handsPointer.Smoothing = _smoothLevel;
                UserSettings.SetInt("swipe", _swipeCm);
                UserSettings.SetInt("smoothing", _smoothLevel);
                UserSettings.SetInt("leftAirHand", _leftAirHand ? 1 : 0);
            }
        }
    }
}
