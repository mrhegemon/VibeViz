using UnityEngine.UIElements;
using XrMusicViz.Core;

namespace XrMusicViz.App.Ui
{
    public sealed partial class ScreenUi
    {
        static readonly string[] LaneNames = { "Kick", "Snare", "Hi-hat", "Bass" };
        readonly Button[] _cells = new Button[BeatPattern.Lanes * BeatPattern.Steps];
        readonly VisualElement[] _columns = new VisualElement[BeatPattern.Steps];
        readonly Button[] _pages = new Button[4];
        VisualElement _stepsSheet, _stepPages;
        Button _resetBeat, _clearBeat, _beatPads, _pasteBeat, _copyBeat, _originalBeat, _cancelBeat, _keepBeat;
        Label _beatHelp, _beatDetails, _copyCaption, _keepCaption;
        float _keepUntil;
        bool _showingPreview;
        UiIcon _stepsPlayIcon;
        Label _stepGroove, _beatTempo, _beatStatus, _takeStatus;
        BeatPattern _shownPattern;
        int _anchorStep, _pageSize, _playing = -1, _stepBpm = -1;
        bool _patternReady;

        public bool StepsOpen => IsShown(_stepsSheet);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public int StepsPerPage => _pageSize;
        public string BeatTempoText => _beatTempo.text;
#endif

        public void ToggleSteps()
        {
            _userHidden = false;
            _idle = 0f;
            OpenSheet(_stepsSheet, _padsButton, FillSteps, reuse: true);
            if (!StepsOpen) return;
            RefreshSteps();
            if (UnityEngine.InputSystem.Keyboard.current?.eKey.wasPressedThisFrame == true)
                MoveGrid(0, 0);
        }

        public void ShowIncomingBeat()
        {
            _keepUntil = 0;
            if (!StepsOpen) ToggleSteps();
            _anchorLane = 0;
            ShowPage(0);
            MoveGrid(0, 0);
        }

        void FillSteps(VisualElement sheet)
        {
            _stepGroove = DeckHeader(sheet, "Beat editor", "steps", "beat-groove", out _stepsPlayIcon);

            var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            sheet.Add(scroll);
            var body = scroll.contentContainer;
            var info = Box("xr-row", false);
            body.Add(info);
            _beatTempo = Text(info, "xr-title");
            _beatStatus = Text(info, "xr-beat-status");
            if (_state.CanShareBeats)
            {
                _beatDetails = Text(info, "xr-sub");
                _beatDetails.style.marginRight = 16;
            }
            _takeStatus = Text(info, "xr-sub");

            var split = Box("xr-deck-layout", false);
            body.Add(split);
            var grid = Box("xr-row", false);
            grid.AddToClassList("xr-steps");
            split.Add(grid);
            var labels = Box("xr-lanes", false);
            grid.Add(labels);
            Text(labels, "xr-step-number").text = "STEP";
            for (int lane = 0; lane < BeatPattern.Lanes; lane++)
            {
                var label = Text(labels, "xr-lane");
                label.text = LaneNames[lane];
                label.AddToClassList("xr-lane-" + lane);
            }

            for (int step = 0; step < BeatPattern.Steps; step++)
            {
                var column = Box("xr-step-column", false);
                grid.Add(column);
                _columns[step] = column;
                Text(column, "xr-step-number").text = (step + 1).ToString();
                for (int lane = 0; lane < BeatPattern.Lanes; lane++)
                {
                    int index = lane * BeatPattern.Steps + step;
                    var cell = Plain(() =>
                    {
                        _anchorLane = index / BeatPattern.Steps;
                        _anchorStep = index % BeatPattern.Steps;
                        Send(UiCommandType.ToggleStep, index);
                    }, "xr-step");
                    cell.name = "step-" + lane + "-" + step;
                    cell.tooltip = LaneNames[lane] + " step " + (step + 1);
                    cell.AddToClassList("xr-lane-" + lane);
                    cell.Add(Box("xr-step-dot", false));
                    column.Add(cell);
                    _cells[index] = cell;
                }
            }

            var tools = Box("xr-step-tools", false);
            split.Add(tools);
            _stepPages = Box("xr-row", false);
            tools.Add(_stepPages);
            for (int i = 0; i < _pages.Length; i++)
            {
                int page = i;
                var tab = Plain(() => ShowPage(page * _pageSize), "xr-pad-key");
                tab.name = "beat-page-" + page;
                _stepPages.Add(tab);
                _pages[i] = tab;
            }
            var actions = Box("xr-row", false);
            actions.AddToClassList("xr-step-actions");
            tools.Add(actions);
            _beatPads = IconButton(UiIcon.Kind.Pads, TogglePads, "xr-pad-key");
            _beatPads.name = "beat-pads";
            AddCaption(_beatPads, "Pads");
            actions.Add(_beatPads);
            _clearBeat = Plain(() => Send(UiCommandType.ClearPattern), "xr-pad-key");
            _clearBeat.name = "beat-clear";
            _clearBeat.text = "Clear beat";
            actions.Add(_clearBeat);
            _resetBeat = Plain(() => Send(UiCommandType.ResetPattern), "xr-pad-key");
            _resetBeat.name = "beat-restore";
            _resetBeat.text = "Reset to preset";
            actions.Add(_resetBeat);
            if (_state.CanShareBeats)
            {
                _originalBeat = BeatAction(actions, "original", "Original", () => Send(UiCommandType.OriginalBeat));
                _originalBeat.tooltip = "Restore the beat you received";
                _cancelBeat = BeatAction(actions, "cancel", "Cancel", () => CloseSheets());
                var share = Box("xr-row", false);
                share.AddToClassList("xr-beat-links");
                body.Add(share);
                _pasteBeat = BeatAction(share, "paste", "Paste link", () => Send(UiCommandType.PasteBeatLink), UiIcon.Kind.Paste);
                _copyBeat = BeatAction(share, "copy", "Copy link", () => Send(UiCommandType.CopyBeatLink), UiIcon.Kind.Copy);
                BeatAction(share, "web", "Open in browser", () => Send(UiCommandType.OpenBeatLink), UiIcon.Kind.External);
                _keepBeat = BeatAction(share, "keep", "Keep beat", ConfirmKeep, UiIcon.Kind.Check);
                _copyCaption = _copyBeat.Q<Label>();
                _keepCaption = _keepBeat.Q<Label>();
                SetPreviewControls(false);
            }
            _beatHelp = Text(body, "xr-sub");
            _beatHelp.style.whiteSpace = WhiteSpace.Normal;
            _beatHelp.style.marginTop = 6;
            if (!_state.CanShareBeats)
                _beatHelp.text = _handheld ? "Tap to add or remove a hit. Reset restores the groove's original beat." :
                    "Use arrows to move, Space to toggle a hit and Tab to change controls.";
            ShowPage(_anchorStep);
        }

        Button BeatAction(VisualElement row, string id, string caption, System.Action run, UiIcon.Kind? icon = null)
        {
            var button = icon.HasValue ? IconButton(icon.Value, run, "xr-pad-key") : Plain(run, "xr-pad-key");
            button.name = "beat-" + id;
            if (icon.HasValue) AddCaption(button, caption);
            else button.text = caption;
            row.Add(button);
            return button;
        }

        void SetPreviewControls(bool preview)
        {
            _showingPreview = preview;
            _keepUntil = 0;
            Show(_beatPads, !preview);
            Show(_resetBeat, !preview);
            Show(_pasteBeat, !preview);
            Show(_originalBeat, preview);
            Show(_cancelBeat, preview);
            Show(_keepBeat, preview);
            _stepGroove.parent.SetEnabled(!preview);
            _stepGroove.parent.Q<UiIcon>().Icon = preview ? UiIcon.Kind.Lock : UiIcon.Kind.Auto;
            _copyCaption.text = preview ? "Copy remix" : "Copy link";
            Select(_copyBeat, preview);
            _root.EnableInClassList("xr-deck-focus", DeckFillsScreen);
        }

        void ConfirmKeep()
        {
            if (UnityEngine.Time.unscaledTime < _keepUntil)
            {
                Send(UiCommandType.KeepBeat);
                MoveGrid(0, 0);
            }
            else _keepUntil = UnityEngine.Time.unscaledTime + 5f;
        }

        void RefreshLinks()
        {
            if (_showingPreview != _state.PreviewingBeat) SetPreviewControls(_state.PreviewingBeat);
            bool confirm = _showingPreview && UnityEngine.Time.unscaledTime < _keepUntil;
            _keepCaption.text = confirm ? "Replace beat?" : "Keep beat";
            Select(_keepBeat, confirm);
            _originalBeat.SetEnabled(_state.Pattern != _state.OriginalBeat);
            _beatHelp.text = confirm ? "Press again to replace this groove in autosave. Your loop and manual save stay intact."
                : !string.IsNullOrEmpty(_state.Notice) ? _state.Notice
                : _showingPreview ? "J plays or pauses. Edit a step, then copy your remix to send it back. Esc discards the preview."
                : "Ctrl+V to preview a beat. Ctrl+C copies the grid and look. Loops and recordings stay on this device.";
        }

        // Keep each hit at least 44 points wide, even when the safe area changes on rotation.
        void LayoutDeck(float width, float height)
        {
            _shortDeck = height < 600;
            _root.EnableInClassList("xr-deck-focus", DeckFillsScreen);
            // Leave room for a side column of controls on landscape phones.
            bool split = height < 480 && width >= 660;
            _root.EnableInClassList("xr-split-deck", split);
            int size = width >= (split ? 1080 : 930) ? 16 : width >= 540 ? 8 : 4;
            _stepsSheet.style.width = (size == 16 ? 886 : size == 8 ? 512 : 388) + (split ? 140 : 0);
            if (_pageSize == size) return;
            _pageSize = size;
            _stepsSheet.EnableInClassList("xr-wide-steps", size > 4);
            if (_stepPages != null) ShowPage(_anchorStep);
        }

        void ShowPage(int step)
        {
            // Keep the last chosen range or edited cell through a round trip like 13–16 → 9–16 → 13–16.
            _anchorStep = step;
            int first = step / _pageSize * _pageSize;
            Show(_stepPages, _pageSize < BeatPattern.Steps);
            for (int i = 0; i < _pages.Length; i++)
            {
                int start = i * _pageSize;
                Show(_pages[i], start < BeatPattern.Steps);
                if (start >= BeatPattern.Steps) continue;
                _pages[i].text = (start + 1) + "–" + (start + _pageSize);
                Select(_pages[i], start == first);
            }
            for (int i = 0; i < _columns.Length; i++)
            {
                Show(_columns[i], i >= first && i < first + _pageSize);
                _columns[i].EnableInClassList("xr-beat-gap", i != first && i % 4 == 0);
            }
            MarkPlayingPage();
        }

        // The cursor follows audio, but never scroll the page out from under a finger.
        void MarkPlayingPage()
        {
            if (_pageSize == BeatPattern.Steps) return;
            for (int i = 0; i < _pages.Length; i++)
                _pages[i].EnableInClassList("xr-playing-page", _playing >= 0 && i == _playing / _pageSize);
        }

        void RefreshSteps()
        {
            _stepGroove.text = _state.Groove;
            if (_stepBpm != _state.Bpm)
            {
                _stepBpm = _state.Bpm;
                _beatTempo.text = _stepBpm + " BPM";
            }
            _stepsPlayIcon.Icon = _state.Paused ? UiIcon.Kind.Play : UiIcon.Kind.Pause;
            if (_state.CanShareBeats) RefreshLinks();
            _beatStatus.text = _state.PreviewingBeat ? (_state.Pattern == _state.OriginalBeat ? "Shared beat" : "Remix")
                : _state.PatternEdited ? "Edited" : "Preset";
            if (_state.CanShareBeats) _beatDetails.text = _pageSize == 4 ? _state.BeatSummary : _state.BeatDetails;
            _takeStatus.text = _state.Paused ? "Paused" : _state.LoopRecording ? "Recording" :
                _state.HasLoop ? "Looping" : "Playing";

            if (!_patternReady || _shownPattern != _state.Pattern)
            {
                _keepUntil = 0;
                for (int i = 0; i < _cells.Length; i++)
                {
                    int lane = i / BeatPattern.Steps;
                    int step = i % BeatPattern.Steps;
                    bool on = _state.Pattern.IsOn(lane, step);
                    if (!_patternReady || on != _shownPattern.IsOn(lane, step))
                        _cells[i].EnableInClassList("xr-hit", on);
                }
                _shownPattern = _state.Pattern;
                _patternReady = true;
                _clearBeat.SetEnabled(!_shownPattern.IsEmpty);
            }
            _resetBeat.SetEnabled(_state.PatternEdited);

            int playing = _state.Paused ? -1 : _state.PlayingStep;
            if (_playing == playing) return;
            if (_playing >= 0) _columns[_playing].RemoveFromClassList("xr-playing");
            if (playing >= 0) _columns[playing].AddToClassList("xr-playing");
            _playing = playing;
            MarkPlayingPage();
        }
    }
}
