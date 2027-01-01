#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using XrMusicViz.Audio;
using XrMusicViz.Core;

namespace XrMusicViz.App
{
    /// <summary>
    /// "-uiSelfTest" on a development desktop player: drives the on-screen controls with a virtual mouse and
    /// keyboard and touchscreen, logs UI-SELFTEST lines and quits with 0 when every check passed. It proves that input
    /// reaches the controls in a built app, which calling the handlers directly would not.
    /// </summary>
    public sealed partial class MusicVizApp
    {
        Mouse _testMouse;
        Keyboard _testKeyboard;
        readonly List<string> _testFailures = new List<string>();
        int _testChecks;

        partial void StartSelfTest()
        {
            if (HasArg("-uiSelfTest")) StartCoroutine(RunSelfTest());
        }

        IEnumerator RunSelfTest()
        {
            // The player remembers the size its last run closed at, and captures leave odd ones behind.
            CaptureSize(out int width, out int height);
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(2f);
            if (_ui == null)
            {
                Debug.LogError("UI-SELFTEST FAIL: no on-screen controls on this surface");
                Application.Quit(1);
                yield break;
            }

            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _testMouse = InputSystem.AddDevice<Mouse>("SelfTestMouse");
            _testKeyboard = InputSystem.AddDevice<Keyboard>("SelfTestKeyboard");
            ChooseVisual(0);
            CheckDock();

            yield return Click("next");
            Check(_visualIndex == 1, "next button steps forward, now " + _visualIndex);
            yield return Click("previous");
            Check(_visualIndex == 0, "previous button steps back, now " + _visualIndex);

            yield return Click("auto");
            Check(_autoCycle, "auto turns on");
            yield return Click("help");
            Check(_ui.Explaining && _ui.ExplainedSceneText == VisualExplanations.For(_visual.Name),
                "the question mark explains the current scene");
            _autoTimer = AutoCycleSeconds + 6f;
            yield return null;
            yield return null;
            Check(_visualIndex == 1 && _ui.ExplainedSceneText == VisualExplanations.For(_visual.Name),
                "the explanation follows auto-advance");
            yield return Click("auto");
            Check(!_autoCycle, "auto turns off");
            yield return Click("previous");
            Check(_visualIndex == 0 && _ui.ExplainedSceneText == VisualExplanations.For(_visual.Name),
                "the explanation follows manual selection");
            yield return Click("help-controls");
            Check(_ui.SheetOpen && !_ui.Explaining, "Controls opens the gesture guide");
            yield return Click("help-close");
            Check(!_ui.SheetOpen, "the help close button returns to the dock");
            yield return Press(Key.Slash);
            Check(_ui.Explaining, "the question mark key opens the explanation");
            yield return Press(Key.Escape);
            Check(!_ui.SheetOpen, "Esc closes the explanation");

            yield return Click("chip");
            Check(_ui.BrowserOpen, "scene chip opens the browser");
            yield return Click("favorite-0");
            yield return Click("filter-Favorites");
            Check(_favorites[0] && _ui.BrowserOpen && _ui.TryScreenPoint("tile-0", out _) &&
                !_ui.TryScreenPoint("tile-3", out _), "favorite filter shows the bookmarked scene");
            yield return Click("filter-Recent");
            Check(_ui.TryScreenPoint("tile-1", out _), "recent scenes include the last auto-advanced scene");
            yield return Click("filter-All");
            yield return Click("filter-Fractals");
            Check(!_ui.TryScreenPoint("tile-0", out _), "a category hides unrelated scenes");
            yield return Click("filter-All");
            yield return Click("tile-3");
            Check(_visualIndex == 3 && !_ui.BrowserOpen, "browser tile picks scene 3 and closes, now " + _visualIndex);

            yield return Click("look");
            Check(_ui.SheetOpen, "look button opens its sheet");
            yield return Click("palette-2");
            Check(_paletteIndex == 2, "palette swatch picks palette 2, now " + _paletteIndex);
            float yawBefore = _orbitYawGoal;
            Vector2 scenePoint = FindScenePoint();
            string under = _ui.PickedAt(scenePoint);
            yield return ClickAt(scenePoint);
            Check(!_ui.SheetOpen && Mathf.Abs(_orbitYawGoal - yawBefore) < 0.5f,
                $"a click on the scene closes the sheet (under the click: '{under}', sheet open: {_ui.SheetOpen}, view turned {_orbitYawGoal - yawBefore:0.0})");

            Check(_source == _arcaneSynth && _arcaneSynth.BeatEnabled, "the synth starts without a recording");
            yield return Click("play");
            Check(!_arcaneSynth.BeatEnabled, "pause stops the generated beat");
            yield return Click("play");
            Check(_arcaneSynth.BeatEnabled, "play resumes the generated beat");
            float audibleVolume = _state.Volume;
            yield return Click("mute");
            Check(_volume == 0f, "mute silences the audio output");
            yield return Click("mute");
            Check(Mathf.Approximately(_volume, audibleVolume), "unmute restores the listener's volume");
            AudioFailure("Cannot decode track. Try MP3, WAV or OGG.", true);
            yield return null;
            Check(_state.AudioError && _ui.TryScreenPoint("retry-audio", out _), "decoder error exposes retry");
            yield return Click("use-synth");
            Check(!_state.AudioError && _source == _arcaneSynth, "Use synth recovers without a picker");
            yield return Click("source");
            yield return Click("source-close");
            Check(!_ui.SheetOpen, "the audio close button returns to the dock");
            yield return Click("source");
            yield return Click("synth-pads");
            Check(_ui.PadsOpen, "the audio input sheet opens the synth deck");
            yield return Click("loop-record");
            Check(_arcaneSynth.LoopRecording && _arcaneSynth.BeatEnabled, "record starts the four-bar loop");
            yield return Click("pad-4");
            yield return Click("loop-record");
            Check(_arcaneSynth.HasLoop && !_arcaneSynth.LoopRecording, "finish commits the chord layer");
            yield return Press(Key.L);
            yield return Click("air-harp");
            yield return Click("loop-record");
            yield return Click("loop-undo");
            Check(_arcaneSynth.HasLoop && !_arcaneSynth.CanUndoLoop, "undo removes only the harp overdub");
            yield return CheckBeatEditor();
            yield return Click("loop-clear");
            Check(!_arcaneSynth.HasLoop && !_arcaneSynth.LoopRecording, "clear empties the deck");
            yield return Click("loop-undo");
            Check(_arcaneSynth.HasLoop, "undo clear restores the take");
            yield return Click("pad-options");
            yield return Click("metronome");
            yield return Click("count-in");
            Check(_arcaneSynth.Metronome && _arcaneSynth.CountInEnabled, "recording aids switch on independently");
            yield return Click("save-performance");
            yield return Click("metronome");
            yield return Click("load-performance");
            Check(!_arcaneSynth.Metronome, "load waits for confirmation");
            yield return Click("load-performance");
            Check(_arcaneSynth.Metronome && _arcaneSynth.HasLoop, "load restores the saved loop and settings");
            yield return Click("back-to-pads");
            yield return Press(Key.K);
            Check(!_ui.SheetOpen, "K closes the deck");
            yield return Press(Key.E);
            Check(_ui.StepsOpen, "E opens the beat editor");
            int scene = _visualIndex;
            var beat = _arcaneSynth.Pattern;
            yield return Press(Key.LeftArrow);
            yield return Press(Key.Space);
            Check(_visualIndex == scene && _arcaneSynth.Pattern == beat.Toggle(BeatPattern.Bass, 14),
                "arrows and space edit the grid without changing scenes");
            yield return Press(Key.Space);
            Check(beat == _arcaneSynth.Pattern, "a second keyboard press restores the step");
            yield return Press(Key.Escape);
            Check(!_ui.SheetOpen, "Esc closes the beat editor");
            yield return Click("source");
            yield return Click("input-Silent");
            Check(BuiltInSourceKey() == "silent" && !_arcaneSynth.IsRunning, "Silent stops the speaker output");
            yield return Press(Key.E);
            Check(_ui.StepsOpen && _source == _arcaneSynth && _ui.BeatTempoText == (int)_arcaneSynth.Bpm + " BPM",
                "E from Silent selects the synth and shows its exact tempo");
            yield return Press(Key.E);
            Check(!_ui.SheetOpen, "E closes the grid");
            yield return Click("source");
            yield return Click("input-Silent");
            yield return Click("source");
            yield return Click("input-Synth");
            Check(BuiltInSourceKey() == "synth" && _arcaneSynth.IsRunning, "the synth resumes from the source list");

            yield return Click("source");
            Check(_ui.SheetOpen, "source button opens its sheet");
            yield return Press(Key.Escape);
            Check(!_ui.SheetOpen, "Esc closes the sheet");
            yield return CheckLocalAudio();

            yield return Press(Key.Tab);
            Check(!_ui.BrowserOpen && _ui.FocusedControl == "chip", "Tab focuses the scene chip");
            yield return Press(Key.Enter);
            Check(_ui.BrowserOpen, "Enter opens the focused gallery");
            yield return Press(Key.Escape);
            Check(!_ui.BrowserOpen && _ui.FocusedControl == "chip", "Escape restores the opener");
            yield return Press(Key.LeftCtrl, Key.F);
            Check(_ui.BrowserOpen && _ui.FocusedControl == "scene-search", "Ctrl+F focuses scene search");
            yield return Press(Key.Escape);

            int before = _visualIndex;
            yield return Press(Key.RightArrow);
            Check(_visualIndex == before + 1, "right arrow steps forward, now " + _visualIndex);

            yawBefore = _orbitYawGoal;
            yield return Drag(new Vector2(Screen.width * 0.4f, Screen.height * 0.7f), new Vector2(Screen.width * 0.6f, Screen.height * 0.7f));
            Check(Mathf.Abs(_orbitYawGoal - yawBefore) > 5f, "dragging the scene orbits it");

            yield return Click("hide");
            yield return new WaitForSecondsRealtime(0.8f);
            Check(!_ui.DockVisible, "hide button puts the controls away");
            yield return Press(Key.H);
            yield return new WaitForSecondsRealtime(0.4f);
            Check(_ui.DockVisible, "H brings them back");

            if (_state.CanShareBeats) yield return CheckBeatLinks();

            InputSystem.RemoveDevice(_testMouse);
            InputSystem.RemoveDevice(_testKeyboard);
            if (_testFailures.Count == 0) Debug.Log($"UI-SELFTEST PASS {_testChecks}/{_testChecks}");
            else Debug.LogError($"UI-SELFTEST FAIL {_testChecks - _testFailures.Count}/{_testChecks}: {string.Join("; ", _testFailures)}");
            yield return null;
            Application.Quit(_testFailures.Count == 0 ? 0 : 1);
        }

        IEnumerator CheckBeatLinks()
        {
            // Exercise the same import and export path without using a person's clipboard.
            const string link = "https://lab.liambroza.com/VibeViz/play.html?scene=pulsar&palette=aurora&feel=calm&groove=house&beat=1.2.9111101044449249";
            string saved = _arcaneSynth.SavePerformance();
            string manual = _manualPerformance;
            string current = CurrentBeatUrl();
            PreviewBeat(link + "&beat=invalid");
            Check(!_arcaneSynth.BeatPreviewActive && CurrentBeatUrl() == current, "invalid link leaves session alone");
            PreviewBeat(link);
            yield return null;
            Check(_ui.StepsOpen && !_arcaneSynth.BeatEnabled && !_arcaneSynth.HasLoop && CurrentBeatUrl() == link,
                "shared beat opens paused on its own");
            yield return Press(Key.J);
            yield return Click("step-0-1");
            Check(_arcaneSynth.BeatEnabled && CurrentBeatUrl() == link.Replace("9111", "9113"),
                "remix changes only the second kick");
            yield return Click("beat-original");
            Check(CurrentBeatUrl() == link, "original restores the received bar");
            yield return Click("beat-keep");
            Check(_arcaneSynth.BeatPreviewActive, "keep needs a second press");
            yield return Press(Key.Escape);
            Check(!_ui.SheetOpen && CurrentBeatUrl() == current && _arcaneSynth.SavePerformance() == saved,
                "Escape restores the original session");
            PreviewBeat(link);
            yield return Click("beat-keep");
            Check(_arcaneSynth.BeatPreviewActive, "a pending confirmation cannot carry across imports");
            yield return Click("beat-keep");
            Check(!_arcaneSynth.BeatPreviewActive && CurrentBeatUrl() == link && _manualPerformance == manual,
                "confirmed beat keeps the imported grid and preserves the manual copy");
        }

        void CheckDock()
        {
            Rect safe = Screen.safeArea;
            Check(_ui.TryDockRect(out Rect dock) && dock.xMin >= safe.xMin && dock.xMax <= safe.xMax
                && dock.yMin >= Screen.height - safe.yMax && dock.yMax <= Screen.height - safe.yMin,
                $"dock fits inside safe area at {Screen.width} × {Screen.height}");
        }

        IEnumerator CheckLocalAudio()
        {
            // The native picker belongs to the OS. Exercise the rest of the real import path with silent PCM.
            string path = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid() + ".wav");
            yield return LoadUserTrack(path, ++_audioRequest);
            Check(_source == _arcaneSynth && !string.IsNullOrEmpty(_audioError),
                "an unreadable file shows an error and leaves the previous source playing");
            try
            {
                const int bytes = 48000 * 2;
                using (var writer = new BinaryWriter(File.Create(path)))
                {
                    writer.Write("RIFF".ToCharArray()); writer.Write(bytes + 36);
                    writer.Write("WAVEfmt ".ToCharArray()); writer.Write(16);
                    writer.Write((short)1); writer.Write((short)1);
                    writer.Write(48000); writer.Write(96000);
                    writer.Write((short)2); writer.Write((short)16);
                    writer.Write("data".ToCharArray()); writer.Write(bytes);
                    writer.Write(new byte[bytes]);
                }
                int synth = _sources.IndexOf(_arcaneSynth);
                var pending = StartCoroutine(LoadUserTrack(path, ++_audioRequest));
                ChooseSource(synth);
                yield return pending;
                Check(_source == _arcaneSynth && _audioError == null, "a late file cannot replace a newer input");
                yield return LoadUserTrack(path, ++_audioRequest);
                Check(_source is ClipInput { IsRunning: true } && _audioError == null,
                    "a local WAV decodes and starts playback");
                PlayPause();
                ChooseSource(_sourceIndex);
                Check(_source is ClipInput { Paused: false }, "reselecting a paused file resumes it");
                yield return null;
                CheckDock();
                ChooseSource(synth);
            }
            finally
            {
                File.Delete(path);
            }
        }

        IEnumerator CheckBeatEditor()
        {
            var original = _arcaneSynth.Pattern;
            yield return Click("edit-beat");
            Check(_ui.StepsOpen && !_ui.PadsOpen && _arcaneSynth.HasLoop, "the beat editor leaves the take playing");
            yield return Click("step-0-0");
            Check(_arcaneSynth.Pattern == original.Toggle(BeatPattern.Kick, 0), "step 1 toggles only the kick");
            var touch = InputSystem.AddDevice<Touchscreen>("SelfTestTouch");
            var beforeTap = _arcaneSynth.Pattern;
            yield return Tap(touch, "step-1-1", 1);
            Check(_ui.StepsOpen && _arcaneSynth.Pattern == beforeTap.Toggle(BeatPattern.Snare, 1),
                "a touchscreen tap toggles only the snare");
            yield return Tap(touch, "step-1-1", 2);
            Check(_arcaneSynth.Pattern == beforeTap, "a second tap restores the cell");
            InputSystem.RemoveDevice(touch);
            string transport = _ui.DockVisible ? "play" : "steps-play";
            yield return Click(transport);
            int paused = _arcaneSynth.PlayingStep;
            int size = _ui.StepsPerPage;
            int targets = 0;
            for (int first = 0; first < BeatPattern.Steps; first += size)
            {
                if (first > 0) yield return Click("beat-page-" + first / size);
                yield return null;
                for (int lane = 0; lane < BeatPattern.Lanes; lane++)
                for (int step = first; step < first + size; step++)
                {
                    string id = "step-" + lane + "-" + step;
                    if (_ui.TryScreenPoint(id, out var point) && _ui.PickedAt(point) == id) targets++;
                }
            }
            Check(targets == BeatPattern.Steps * BeatPattern.Lanes, $"{targets} step targets reachable, {size} steps per page");
            // In portrait, check the page choice before editing. In landscape, narrow around the edited cell.
            bool handheld = HasArg("-uiHandheld");
            if (handheld && size == 4) yield return RotateBeatEditor();
            yield return Click("step-3-15");
            if (handheld && size > 4) yield return RotateBeatEditor();
            var edited = original.Toggle(BeatPattern.Kick, 0).Toggle(BeatPattern.Bass, 15);
            Check(_arcaneSynth.Pattern == edited && !_arcaneSynth.BeatEnabled && _arcaneSynth.PlayingStep == paused,
                "step 16 toggles bass without resuming playback");
            yield return Click(transport);
            yield return Click("beat-groove");
            Check(!_arcaneSynth.PatternEdited && _state.Bpm == (int)_arcaneSynth.Bpm, "the next groove has its own beat and exact tempo");
            for (int i = 0; i < 3; i++) yield return Click("beat-groove");
            Check(_arcaneSynth.Pattern == edited, "the edited groove survives a round trip");
            yield return Click("beat-clear");
            Check(_arcaneSynth.Pattern.IsEmpty && _arcaneSynth.HasLoop, "clear beat preserves the loop");
            yield return Click("beat-restore");
            Check(_arcaneSynth.Pattern == original && _arcaneSynth.HasLoop, "restore recovers the preset and keeps the take");
            yield return Click("beat-pads");
            Check(_ui.PadsOpen && !_ui.StepsOpen, "Pads returns to the loop deck");
        }

        IEnumerator RotateBeatEditor()
        {
            int width = Screen.width, height = Screen.height;
            yield return ResizeBeatEditor(height, width);
            yield return ResizeBeatEditor(width, height);
        }

        IEnumerator ResizeBeatEditor(int width, int height)
        {
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            float deadline = Time.realtimeSinceStartup + 3f;
            while ((Screen.width != width || Screen.height != height) && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null; // Let the UI panel lay out the new page before picking.
            yield return null;
            int targets = 0;
            for (int lane = 0; lane < BeatPattern.Lanes; lane++)
            {
                string id = "step-" + lane + "-15";
                if (_ui.TryScreenPoint(id, out var point) && _ui.PickedAt(point) == id) targets++;
            }
            Check(Screen.width == width && Screen.height == height && _ui.StepsOpen && targets == BeatPattern.Lanes,
                $"step 16 stays reachable in all rows at {width}x{height}, {_ui.StepsPerPage} steps per page");
        }

        /// <summary>A screen point over the scene rather than a control, searched from high up and left of centre outwards.</summary>
        Vector2 FindScenePoint()
        {
            for (float y = 0.9f; y > 0.1f; y -= 0.05f)
            {
                for (float x = 0.5f; x > 0.05f; x -= 0.1f)
                {
                    var point = new Vector2(Screen.width * x, Screen.height * y);
                    if (!_ui.IsPointerOverUi(point)) return point;
                }
            }

            // A short screen can leave only the sheet's thin outer margin exposed.
            return new Vector2(2f, Screen.height * 0.85f);
        }

        void Check(bool ok, string what)
        {
            _testChecks++;
            Debug.Log("UI-SELFTEST " + (ok ? "ok: " : "failed: ") + what);
            if (!ok) _testFailures.Add(what);
        }

        IEnumerator Click(string control)
        {
            _ui.NoteActivity();
            yield return new WaitForSecondsRealtime(0.4f);   // fade in and lay out
            if (!_ui.TryScreenPoint(control, out Vector2 point))
            {
                Check(false, "control '" + control + "' is on screen");
                yield break;
            }

            yield return ClickAt(point);
        }

        IEnumerator Tap(Touchscreen device, string control, int id)
        {
            yield return null;
            if (!_ui.TryScreenPoint(control, out var point))
            {
                Check(false, "touch target '" + control + "' is on screen");
                yield break;
            }
            device.MakeCurrent();
            var state = new TouchState { touchId = id, position = point, phase = UnityEngine.InputSystem.TouchPhase.Began };
            InputSystem.QueueStateEvent(device, state);
            yield return null;
            yield return null;
            state.phase = UnityEngine.InputSystem.TouchPhase.Ended;
            InputSystem.QueueStateEvent(device, state);
            yield return null;
            yield return null;
        }

        IEnumerator ClickAt(Vector2 point)
        {
            yield return Send(new MouseState { position = point });
            yield return Send(new MouseState { position = point }.WithButton(MouseButton.Left));
            yield return Send(new MouseState { position = point });
        }

        IEnumerator Drag(Vector2 from, Vector2 to)
        {
            yield return Send(new MouseState { position = from });
            Vector2 last = from;
            for (int i = 0; i <= 8; i++)
            {
                Vector2 point = Vector2.Lerp(from, to, i / 8f);
                yield return Send(new MouseState { position = point, delta = point - last }.WithButton(MouseButton.Left));
                last = point;
            }

            yield return Send(new MouseState { position = to });
        }

        IEnumerator Send(MouseState state)
        {
            _testMouse.MakeCurrent();
            InputSystem.QueueStateEvent(_testMouse, state);
            yield return null;
            yield return null;
        }

        IEnumerator Press(params Key[] keys)
        {
            _testKeyboard.MakeCurrent();
            InputSystem.QueueStateEvent(_testKeyboard, new KeyboardState(keys));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_testKeyboard, new KeyboardState());
            yield return null;
            yield return null;
        }
    }
}
#endif
