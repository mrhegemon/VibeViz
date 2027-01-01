using System;
using UnityEngine;
using UnityEngine.UIElements;
using XrMusicViz.Core;

namespace XrMusicViz.App.Ui
{
    public sealed partial class ScreenUi
    {
        static readonly string[] PadNames = { "Kick", "Snare", "Hat", "Clap", "Root", "3rd", "5th", "Octave" };
        static readonly string[] CountLabels = { "", "COUNT IN   1", "COUNT IN   2", "COUNT IN   3", "COUNT IN   4" };
        readonly VisualElement[] _loopBeats = new VisualElement[16];
        VisualElement _padsSheet, _harpStrip;
        Label _loopStatus;
        Button _record, _undo, _clear;
        Button _metronome, _countIn, _savePerformance, _loadPerformance;
        UiCommandType _confirm;
        float _confirmUntil;
        Label _groove;
        UiIcon _padsPlayIcon;
        bool _shortDeck;
        bool DeckFillsScreen => (_shortDeck && (PadsOpen || StepsOpen)) || (StepsOpen && _state.PreviewingBeat);
        int _harpPointer = -1;
        int _litBeat = -1;

        public Action<bool, float, float> HarpChanged { private get; set; }
        public bool PadsOpen => IsShown(_padsSheet);

        public void TogglePads()
        {
            _userHidden = false;
            _idle = 0f;
            OpenSheet(_padsSheet, _padsButton, FillPads);
        }

        // On a short display the transport moves into the header so the grid and pads stay reachable.
        Label DeckHeader(VisualElement sheet, string title, string id, string grooveName, out UiIcon playIcon)
        {
            sheet.AddToClassList("xr-deck");
            var groove = IconButton(UiIcon.Kind.Auto, () => Send(UiCommandType.CycleGroove), "xr-groove");
            groove.name = grooveName;
            var label = Text(groove, "xr-groove-name");
            var play = IconButton(UiIcon.Kind.Play, () => Send(UiCommandType.PlayPause), "xr-primary");
            play.name = id + "-play";
            play.AddToClassList("xr-deck-play");
            playIcon = play.Q<UiIcon>();
            AddHeader(sheet, title, id, groove, play);
            return label;
        }

        void FillPads(VisualElement sheet)
        {
            _groove = DeckHeader(sheet, "Four-bar loop", "pads", "groove", out _padsPlayIcon);

            var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            sheet.Add(scroll);
            sheet.AddToClassList("xr-pads");
            var split = Box("xr-deck-layout", false);
            scroll.Add(split);
            var body = Box("xr-pad-bank", false);
            split.Add(body);
            _loopStatus = Text(body, "xr-heading");
            var timeline = Box("xr-row", false);
            body.Add(timeline);
            _litBeat = -1;
            for (int i = 0; i < _loopBeats.Length; i++)
            {
                var beat = Box("xr-loop-beat", false);
                if (i % 4 == 0 && i != 0) beat.style.marginLeft = 8;
                timeline.Add(beat);
                _loopBeats[i] = beat;
            }

            Button Key(VisualElement parent, string id, UiCommandType command, int index = 0)
            {
                var key = Plain(() => Send(command, index), "xr-pad-key");
                key.name = id;
                parent.Add(key);
                return key;
            }

            _confirm = UiCommandType.None;
            var pads = Box("xr-pad-panel", false);
            var options = Box("xr-pad-panel", false);
            body.Add(pads);
            body.Add(options);
            Show(options, false);
            var controls = Box("xr-row", false);
            pads.Add(controls);
            _record = Key(controls, "loop-record", UiCommandType.ToggleLoopRecording);
            _record.AddToClassList("xr-record");
            _undo = Key(controls, "loop-undo", UiCommandType.UndoLoop);
            _undo.text = "Undo";
            _clear = Key(controls, "loop-clear", UiCommandType.ClearLoop);
            _clear.text = "Clear loop";

            for (int i = 0; i < PerformanceLoop.Pads; i += 4)
            {
                var row = Box("xr-row", false);
                pads.Add(row);
                for (int j = i; j < i + 4; j++)
                {
                    var pad = Key(row, "pad-" + j, UiCommandType.StrikePad, j);
                    pad.text = PadNames[j];
                    pad.AddToClassList(i == 0 ? "xr-drum" : "xr-chord");
                }
            }

            var harp = Box("xr-harp-bank", false);
            split.Add(harp);
            _harpStrip = Box("xr-harp", true);
            _harpStrip.name = "air-harp";
            harp.Add(_harpStrip);
            Text(_harpStrip, "xr-title").text = "Air Harp";
            Text(_harpStrip, "xr-sub").text = "Drag across for pitch and up for brightness";
            _harpStrip.RegisterCallback<PointerDownEvent>(e =>
            {
                if (_harpPointer >= 0 || e.button != 0) return;
                _harpPointer = e.pointerId;
                _harpStrip.CapturePointer(e.pointerId);
                Select(_harpStrip, true);
                MoveHarp(e.localPosition);
                e.StopPropagation();
            });
            _harpStrip.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId == _harpPointer) MoveHarp(e.localPosition);
            });
            _harpStrip.RegisterCallback<PointerUpEvent>(e => { if (e.pointerId == _harpPointer) ReleaseHarp(); });
            _harpStrip.RegisterCallback<PointerCancelEvent>(e => { if (e.pointerId == _harpPointer) ReleaseHarp(); });
            _harpStrip.RegisterCallback<PointerCaptureOutEvent>(e => { if (e.pointerId == _harpPointer) ReleaseHarp(); });
            var links = Box("xr-row", false);
            harp.Add(links);
            var edit = IconButton(UiIcon.Kind.Grid, ToggleSteps, "xr-pad-key");
            edit.name = "edit-beat";
            AddCaption(edit, _handheld ? "Edit beat" : "Edit beat  (E)");
            links.Add(edit);
            Button settings = null;
            settings = Plain(() => ToggleOptions(true), "xr-pad-key");
            settings.name = "pad-options";
            settings.text = "Save & timing";
            links.Add(settings);
            var help = Text(harp, "xr-sub");
            help.style.whiteSpace = WhiteSpace.Normal;
            help.style.marginTop = 6;
            help.text = "Record up to four bars. Overdub adds a layer. Undo cancels a take or removes the last layer.";

            Text(options, "xr-heading").text = "RECORDING";
            var timing = Box("xr-row", false);
            options.Add(timing);
            _metronome = Key(timing, "metronome", UiCommandType.ToggleMetronome);
            _countIn = Key(timing, "count-in", UiCommandType.ToggleCountIn);
            Text(options, "xr-sub").text = "Count in adds four beats before recording.";
            Text(options, "xr-heading").text = "SAVED PERFORMANCE";
            var slot = Box("xr-row", false);
            options.Add(slot);
            _savePerformance = Plain(() => ConfirmPerformance(UiCommandType.SavePerformance), "xr-pad-key");
            _savePerformance.name = "save-performance";
            slot.Add(_savePerformance);
            _loadPerformance = Plain(() => ConfirmPerformance(UiCommandType.LoadPerformance), "xr-pad-key");
            _loadPerformance.name = "load-performance";
            slot.Add(_loadPerformance);
            var detail = Text(options, "xr-sub");
            detail.style.whiteSpace = WhiteSpace.Normal;
            detail.text = "Your beat and loop autosave here. Save a separate copy before experimenting. Loading it replaces your current performance.";
            var back = Plain(() => ToggleOptions(false), "xr-synth-link");
            back.name = "back-to-pads";
            back.text = "Back to pads";
            options.Add(back);
            RefreshPads();

            void ToggleOptions(bool show)
            {
                ReleaseHarp();
                _confirm = UiCommandType.None;
                Show(pads, !show);
                Show(harp, !show);
                Show(options, show);
                scroll.scrollOffset = Vector2.zero;
                if (_keyFocus != null) FocusKey(show ? _metronome : settings);
            }
        }

        void ConfirmPerformance(UiCommandType action)
        {
            if (_state.HasSavedPerformance && (_confirm != action || Time.unscaledTime >= _confirmUntil))
            {
                _confirm = action;
                _confirmUntil = Time.unscaledTime + 4f;
                return;
            }
            _confirm = UiCommandType.None;
            Send(action);
        }

        void MoveHarp(Vector3 local)
        {
            var bounds = _harpStrip.contentRect;
            HarpChanged?.Invoke(true, Mathf.InverseLerp(bounds.xMin, bounds.xMax, local.x),
                Mathf.InverseLerp(bounds.yMax, bounds.yMin, local.y));
        }

        public void ReleaseHarp()
        {
            if (_harpPointer < 0) return;
            int id = _harpPointer;
            _harpPointer = -1;
            if (_harpStrip.HasPointerCapture(id)) _harpStrip.ReleasePointer(id);
            Select(_harpStrip, false);
            HarpChanged?.Invoke(false, 0.5f, 0.5f);
        }

        void RefreshPads()
        {
            bool recording = _state.LoopRecording;
            int count = Mathf.Clamp(_state.CountInBeats, 0, 4);
            bool busy = recording || count > 0;
            _record.text = count > 0 ? "Cancel" : recording ? "Finish" : _state.HasLoop ? "Overdub" : "Record";
            _record.EnableInClassList("xr-recording", busy);
            _undo.text = _state.UndoClear ? "Undo clear" : "Undo";
            _undo.SetEnabled(count == 0 && (_state.CanUndoLoop || _state.UndoClear));
            _clear.SetEnabled(count == 0 && (recording || _state.HasLoop));
            _metronome.text = _state.Metronome ? "Metronome on" : "Metronome off";
            _countIn.text = _state.CountIn ? "Count in on" : "Count in off";
            Select(_metronome, _state.Metronome);
            Select(_countIn, _state.CountIn);
            _countIn.SetEnabled(!busy);
            if (Time.unscaledTime >= _confirmUntil || busy) _confirm = UiCommandType.None;
            _savePerformance.text = _confirm == UiCommandType.SavePerformance ? "Confirm overwrite" : "Save copy";
            _loadPerformance.text = _confirm == UiCommandType.LoadPerformance ? "Confirm load" : "Load copy";
            _savePerformance.SetEnabled(!busy);
            _loadPerformance.SetEnabled(!busy && _state.HasSavedPerformance);
            _groove.text = _state.Groove;
            _padsPlayIcon.Icon = _state.Paused ? UiIcon.Kind.Play : UiIcon.Kind.Pause;
            _loopStatus.text = count > 0 ? CountLabels[count] : recording ? "RECORDING" : !_state.HasLoop ? "READY" :
                _state.Paused ? "PAUSED" : "LOOPING";
            int beat = recording || _state.HasLoop ? _state.LoopStep / 4 : -1;
            if (_litBeat == beat) return;
            if (_litBeat >= 0) Select(_loopBeats[_litBeat], false);
            if (beat >= 0) Select(_loopBeats[beat], true);
            _litBeat = beat;
        }
    }
}
