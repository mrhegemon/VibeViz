using System;
using System.Collections.Generic;
using XrMusicViz.App.Ui;
using Icon = XrMusicViz.App.Ui.UiIcon.Kind;
using UnityEngine;
using XrMusicViz.Core;
using XrMusicViz.Visuals;

namespace XrMusicViz.App.Hands
{
    /// <summary>
    /// World-anchored control panel for headsets. It is placed in front of the user,
    /// a little below eye line and tilted back like a lectern, and stays put in the room.
    /// It is placed again by its Recenter button, and by FollowHead when the user has walked
    /// away from it or it sits far below eye line. Buttons are flat rounded plates that light
    /// on approach and press in when a fingertip or controller tip crosses the surface, or when
    /// a pinch (or a controller grip or trigger press) begins while that hand's or controller's
    /// aim ray is on one. Dots show each hand's tracked index fingertip, or each controller tip;
    /// while an aim ray is on the panel, a line and a cursor dot show where it lands.
    /// Built from generated meshes only: no primitives, so no colliders and no physics module.
    /// </summary>
    public sealed class WorldSpaceHud
    {
        public enum Action
        {
            None,
            OpenSources,
            PreviousVisual,
            CycleVisual,
            CyclePalette,
            CycleBackground,
            Recenter,
            TogglePin,
            CycleFeel,
            ToggleHide,
            OpenPrivacyPolicy,
            TogglePads,
            ToggleBeat,
            ToggleExplain,
            SelectSource,
            CloseSources,
            OpenTrack,
            PreviousSources,
            NextSources
        }

        struct Button
        {
            public Transform Root;
            public Transform Plate;
            public TextMesh Label;
            public Renderer Face;
            public Vector2 Half;
            public Action Action;
            public float CoolDown;
            public float Glow;
            public TextMesh Detail;
            public Renderer Symbol;
            public bool EnabledState;
            public int Appearance;
            public string Hint;
        }

        // Panel geometry in metres, panel-local: +x right, +y up, -z toward the user.
        const float PanelW = 0.406f;
        public const float PanelH = 0.262f;
        const float ExplanationH = 0.100f;
        const float ExplanationGap = 0.008f;
        const float BtnW = 0.087f;
        const float StepX = 0.096f;
        const float BtnH = 0.043f;
        const float HoverDepth = 0.07f;
        const float PressDepth = 0.003f;
        const float Distance = 0.50f;
        const float Drop = 0.21f;
        const float Tilt = 22f;

        static readonly Color PanelColor = new Color(0.074f, 0.078f, 0.094f);
        static readonly Color RimColor = new Color(0.31f, 0.31f, 0.34f);
        static readonly Color BtnColor = new Color(0.153f, 0.157f, 0.184f);
        static readonly Color BtnHover = new Color(0.32f, 0.28f, 0.22f);
        static readonly Color Accent = new Color(1f, 0.77f, 0.39f);
        static readonly Color ActiveColor = new Color(0.32f, 0.23f, 0.12f);
        static readonly Color LabelDim = new Color(0.79f, 0.78f, 0.76f);
        static readonly Color ValueText = new Color(0.99f, 0.97f, 0.92f);

        Transform _root;
        TextMesh _title, _scene, _source, _tempo;
        Transform _explanationCard;
        TextMesh _explanation;
        TextMesh _handsLine;
        TextMesh _notice;
        float _noticeLeft;
        string _gestureHint;
        string _visual;
        Renderer _preview;
        readonly Transform[] _meters = new Transform[3];
        readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();
        readonly HudIconMesh _icons = new HudIconMesh();
        Material _panelMat;
        Material _rimMat;
        Material _tipMat;
        Button[] _buttons = Array.Empty<Button>();
        Button[] _controls;
        Button[] _sourceButtons;
        const int PageSize = 4;
        IReadOnlyList<UiSource> _sources;
        int _firstSource;
        int _currentSource = -1;
        string _sceneHeading = "";
        readonly Dictionary<Icon, Mesh> _symbols = new Dictionary<Icon, Mesh>();
        public int SelectedSource { get; private set; } = -1;
        public bool SourcesVisible => _sources != null;
        Transform _leftTip;
        Transform _rightTip;
        Font _font;
        Mesh _btnMesh;
        Mesh _tipMesh;
        bool _visible = true;
        bool _userHidden;
        bool _placed;
        bool _surfaceVisible = true;
        float _bloom = 1f;

        public Transform Root => _root;
        public bool Visible => _visible;
        public bool UseArcaneRays { get; set; } = true;
        internal Vector3? SimulatorEye { get; set; }
        public bool LeftRayOnPanel { get; private set; }
        public Vector3 LeftRayWorldPos { get; private set; }
        public bool RightRayOnPanel { get; private set; }
        public Vector3 RightRayWorldPos { get; private set; }
        public Vector3 LastFiredWorldPos { get; private set; }

        public void TriggerSummonBloom() => _bloom = 0.25f;

        public Vector3 GetButtonWorldPosition(Action action)
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                if (_buttons[i].Action == action && _buttons[i].Root != null)
                    return _buttons[i].Root.position;
            }

            return _root != null ? _root.position : Vector3.zero;
        }

        public void Attach(Transform parent, Material barMaterial)
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = barMaterial != null ? barMaterial.shader : Shader.Find("Unlit/Color");
            _panelMat = new Material(shader) { name = "Hud Panel" };
            _rimMat = new Material(shader) { name = "Hud Rim" };
            _tipMat = GlowHalos.SoftMaterial(barMaterial);

            _root = new GameObject("WorldSpaceHud").transform;
            _root.SetParent(parent, false);

            MakePlate("Panel", _root, PanelW + 0.002f, PanelH + 0.002f, 0.017f, RimColor, 0.0006f, _rimMat, 19);
            MakePlate("Panel Fill", _root, PanelW, PanelH, 0.016f, PanelColor, 0f, _panelMat, 20);

            const float left = -0.1875f;
            _title = CreateText("Title", _root, new Vector3(left, 0.114f, 0f), 0.0125f, TextAnchor.MiddleLeft);
            _title.color = Accent;
            _title.fontStyle = FontStyle.Bold;
            _handsLine = CreateText("Tracking", _root, new Vector3(-left, 0.114f, 0f), 0.0115f, TextAnchor.MiddleRight);
            _handsLine.color = LabelDim;

            _preview = MakePlate("Scene preview", _root, 0.072f, 0.045f, 0.006f, Color.white, -0.003f, _panelMat, 21);
            _preview.transform.localPosition = new Vector3(left + 0.036f, 0.075f, 0.002f);
            _scene = CreateText("Scene", _root, new Vector3(-0.103f, 0.085f, 0f), 0.021f, TextAnchor.MiddleLeft);
            _scene.fontStyle = FontStyle.Bold;
            _source = CreateText("Now playing", _root, new Vector3(-0.103f, 0.063f, 0f), 0.014f, TextAnchor.MiddleLeft);
            _source.color = LabelDim;
            _tempo = CreateText("Tempo", _root, new Vector3(0.132f, 0.063f, 0f), 0.012f, TextAnchor.MiddleRight);
            _tempo.color = Accent;
            for (int i = 0; i < _meters.Length; i++)
            {
                _meters[i] = MakePlate("Level " + i, _root, 0.007f, 0.022f, 0.002f, Accent, -0.003f, _panelMat, 21).transform;
            }

            _notice = CreateText("Hint", _root, new Vector3(0f, -0.118f, 0f), 0.0115f, TextAnchor.MiddleCenter);
            _notice.color = LabelDim;
            _notice.text = "";

            _explanationCard = MakePlate("Scene explanation", _root, PanelW, ExplanationH,
                0.014f, PanelColor, 0f, _panelMat, 20).transform;
            _explanationCard.localPosition = new Vector3(0f, (PanelH + ExplanationH) * 0.5f + ExplanationGap, 0.006f);
            _explanation = CreateText("Description", _explanationCard, new Vector3(left, 0f, -0.006f), 0.016f, TextAnchor.MiddleLeft);
            _explanationCard.gameObject.SetActive(false);

            _btnMesh = RoundedRect(BtnW, BtnH, 0.007f, Color.white);
            _controls = _buttons = new[]
            {
                MakeButton(0, "Previous", Action.PreviousVisual, Icon.Back, "Previous scene"),
                MakeButton(1, "Next", Action.CycleVisual, Icon.Forward, "Next scene"),
                MakeButton(2, "Palette", Action.CyclePalette, Icon.Palette, "Change the scene colors"),
                MakeButton(3, "Backdrop", Action.CycleBackground, Icon.Landscape, "Change the background"),
                MakeButton(4, "Audio", Action.OpenSources, Icon.Note, "Choose an audio source"),
                MakeButton(5, "Feel", Action.CycleFeel, Icon.Sliders, "Calm reduces flashes and turns vibration off"),
                MakeButton(6, "Pads", Action.TogglePads, Icon.Pads, "Show or hide the synth drum and chord pads"),
                MakeButton(7, "Beat", Action.ToggleBeat, Icon.Pulse, "Start or stop the synth beat"),
                MakeButton(8, "Recenter", Action.Recenter, Icon.Target, "Bring the panel back and reset the scene"),
                MakeButton(9, "Pin", Action.TogglePin, Icon.Lock, "Lock or unlock the scene position"),
                MakeButton(10, "Hide", Action.ToggleHide, Icon.EyeOff, "Show again with your left palm or Menu"),
                MakeButton(11, "Privacy", Action.OpenPrivacyPolicy, Icon.Privacy, "Open the privacy policy in your browser"),
                MakeButton(12, "Explain", Action.ToggleExplain, Icon.Help, "Explain this scene")
            };

            _tipMesh = RoundedRect(1f, 1f, 0.5f, Color.white);
            _leftTip = MakeTip("Left Tip", parent);
            _rightTip = MakeTip("Right Tip", parent);
            _leftRay = MakeRay("Left Ray", parent);
            _rightRay = MakeRay("Right Ray", parent);
            _leftCursor = MakeTip("Left Cursor", parent);
            _rightCursor = MakeTip("Right Cursor", parent);
            _headCursor = MakeTip("Head Cursor", parent);
        }

        public bool UserHidden => _userHidden;

        public void SetVisible(bool visible)
        {
            _surfaceVisible = visible;
            ApplyVisible();
        }

        public void SetUserHidden(bool hidden)
        {
            _userHidden = hidden;
            if (hidden) CloseSources();
            ApplyVisible();
        }

        public void ToggleUserHidden() => SetUserHidden(!_userHidden);

        public void ToggleExplanation()
        {
            bool open = !_explanationCard.gameObject.activeSelf;
            _explanationCard.gameObject.SetActive(open);
            SetDetail(Action.ToggleExplain, "", open);
            if (open) RefreshExplanation();
        }

        void RefreshExplanation()
        {
            // TextMesh has no automatic word wrapping. Break the short description only on a
            // scene change or on opening the panel, then fit the actual proportional glyphs.
            char[] text = VisualExplanations.For(_visual).ToCharArray();
            int start = 0, space = -1;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == ' ') space = i;
                if (i - start < 48 || space < start) continue;
                text[space] = '\n';
                start = space + 1;
            }
            _explanation.text = new string(text);
            _explanation.characterSize = 0.016f / 11.5f;
            Vector3 size = _explanation.GetComponent<Renderer>().localBounds.size;
            if (size.x > 0.364f || size.y > ExplanationH - 0.014f)
                _explanation.characterSize *= Mathf.Min(0.364f / size.x, (ExplanationH - 0.014f) / size.y);
        }

        void ApplyVisible()
        {
            _visible = _surfaceVisible && !_userHidden;
            if (_root != null) _root.gameObject.SetActive(_visible);
            if (!_visible)
            {
                _leftInput = _rightInput = default;
                ResetDwell();
                LeftOverPanel = RightOverPanel = LeftRayOnPanel = RightRayOnPanel = false;
                if (_leftRay != null) _leftRay.gameObject.SetActive(false);
                if (_rightRay != null) _rightRay.gameObject.SetActive(false);
                if (_leftCursor != null) _leftCursor.gameObject.SetActive(false);
                if (_rightCursor != null) _rightCursor.gameObject.SetActive(false);
                if (_leftTip != null) _leftTip.gameObject.SetActive(false);
                if (_rightTip != null) _rightTip.gameObject.SetActive(false);
            }
        }

        public void ShowNotice(string text, float seconds)
        {
            if (_notice == null) return;
            FitText(_notice, text ?? string.Empty, 0.012f, 0.370f);
            _noticeLeft = seconds;
        }

        public void RequestPlace() => _placed = false;
        public void SetGestureHint(string hint) => _gestureHint = hint;

        // TextMesh uses proportional glyphs. A character limit alone clips long tracks,
        // wide palette names and translated OS device names into the adjacent button.
        static void FitText(TextMesh text, string value, float height, float width)
        {
            // File names and device names can include newlines on some platforms.
            if (value != null && (value.Contains('\n') || value.Contains('\r')))
                value = value.Replace('\r', ' ').Replace('\n', ' ');
            if (text.text == value) return;
            text.text = value;
            text.characterSize = height / 11.5f;
            float actual = text.GetComponent<Renderer>().localBounds.size.x;
            if (actual > width) text.characterSize *= width / actual;
        }

        static void SetButtonText(ref Button b, string label, string detail, bool active)
        {
            b.EnabledState = active;
            float width = b.Half.x * 2f - 0.036f;
            float x = 0.028f - b.Half.x;
            bool twoLines = !string.IsNullOrEmpty(detail);
            b.Label.transform.localPosition = new Vector3(x, twoLines ? 0.0075f : 0f, -0.002f);
            FitText(b.Label, label, b.Half.x > 0.05f ? 0.015f : 0.0128f, width);
            FitText(b.Detail, detail, 0.0118f, width);
        }

        void SetDetail(Action action, string detail, bool active = false)
        {
            for (int i = 0; i < _controls.Length; i++)
            {
                ref Button b = ref _controls[i];
                if (b.Action != action) continue;
                if (action == Action.ToggleExplain)
                {
                    b.EnabledState = active;
                    b.Hint = active ? "Close scene explanation" : "Explain this scene";
                }
                else
                {
                    string label = action == Action.TogglePin ? (active ? "Unpin" : "Pin") : b.Label.text;
                    SetButtonText(ref b, label, detail, active);
                }
                break;
            }
        }

        // Create the second page only when requested. Reuse its four slots when paging
        // through local tracks so the number of renderers stays fixed.
        Button[] MakeSources()
        {
            return new[]
            {
                MakeButton(0, "Source 1", Action.SelectSource, Icon.Note, "", wide: true),
                MakeButton(2, "Source 2", Action.SelectSource, Icon.Note, "", wide: true),
                MakeButton(4, "Source 3", Action.SelectSource, Icon.Note, "", wide: true),
                MakeButton(6, "Source 4", Action.SelectSource, Icon.Note, "", wide: true),
                MakeButton(8, "Back", Action.CloseSources, Icon.Back, "Return without changing audio"),
                MakeButton(11, "Open file", Action.OpenTrack, Icon.Folder, "Choose a track on this device"),
                MakeButton(9, "Earlier", Action.PreviousSources, Icon.Back, "Previous audio inputs"),
                MakeButton(10, "More", Action.NextSources, Icon.Forward, "More audio inputs")
            };
        }

        void ShowPage(Button[] page)
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                ref Button b = ref _buttons[i];
                b.Root.gameObject.SetActive(false);
                b.CoolDown = b.Glow = 0f;
            }
            _buttons = page;
            foreach (Button b in _buttons) b.Root.gameObject.SetActive(true);
            ResetDwell();
        }

        public void OpenSources(IReadOnlyList<UiSource> sources, int current, bool canOpenTrack)
        {
            if (sources == null || sources.Count == 0) return;
            if (_explanationCard.gameObject.activeSelf) ToggleExplanation();
            _sources = sources;
            ShowPage(_sourceButtons ??= MakeSources());
            _currentSource = current;
            SelectedSource = -1;
            _firstSource = Mathf.Clamp(current, 0, sources.Count - 1) / PageSize * PageSize;
            _noticeLeft = 0;
            foreach (Button b in _buttons)
                if (b.Action == Action.OpenTrack) b.Root.gameObject.SetActive(canOpenTrack);
            RefreshSourcePage();
        }

        public void SetCurrentSource(int current)
        {
            if (_currentSource == current) return;
            _currentSource = current;
            if (SourcesVisible) RefreshSourcePage();
        }

        public void ChangeSourcePage(int step)
        {
            if (!SourcesVisible) return;
            _firstSource = Mathf.Clamp(_firstSource + step * PageSize, 0, (_sources.Count - 1) / PageSize * PageSize);
            RefreshSourcePage();
        }

        void RefreshSourcePage()
        {
            _title.text = _sources.Count <= PageSize ? "CHOOSE AUDIO" :
                $"CHOOSE AUDIO    /    {_firstSource / PageSize + 1} OF {(_sources.Count + PageSize - 1) / PageSize}";
            for (int i = 0; i < _buttons.Length; i++)
            {
                ref Button b = ref _buttons[i];
                if (b.Action == Action.PreviousSources) b.Root.gameObject.SetActive(_firstSource > 0);
                if (b.Action == Action.NextSources) b.Root.gameObject.SetActive(_firstSource + PageSize < _sources.Count);
                if (b.Action != Action.SelectSource) continue;
                int index = _firstSource + i;
                b.Root.gameObject.SetActive(index < _sources.Count);
                if (index >= _sources.Count) continue;
                UiSource source = _sources[index];
                Icon symbol = source.Kind switch
                {
                    UiSourceKind.Synth => Icon.Wave,
                    UiSourceKind.Microphone => Icon.Mic,
                    UiSourceKind.SystemAudio => Icon.System,
                    UiSourceKind.Silent => Icon.Mute,
                    _ => Icon.Note
                };
                bool active = index == _currentSource;
                b.Symbol.GetComponent<MeshFilter>().sharedMesh = SymbolMesh(active ? Icon.Check : symbol);
                b.Hint = source.Detail;
                SetButtonText(ref b, HudCopy.Fit(source.Title, 23), active ? "Selected" : source.Detail, active);
            }
        }

        public void CloseSources()
        {
            if (!SourcesVisible) return;
            _sources = null;
            ShowPage(_controls);
            _title.text = _sceneHeading;
        }

        public void SetPadAndBeatState(bool padsOpen, bool beatOn)
        {
            SetDetail(Action.TogglePads, padsOpen ? "Open" : "Closed", padsOpen);
            SetDetail(Action.ToggleBeat, beatOn ? "Playing" : "Off", beatOn);
        }

        public void SetStatus(int number, int total, string source, string visual, string palette, string background,
            bool pinned, int bpm, string feel)
        {
            if (_scene == null) return;
            if (_visual != visual)
            {
                _visual = visual;
                _sceneHeading = $"VIBE VISION    /    {number:00} OF {total}";
                if (!SourcesVisible) _title.text = _sceneHeading;
                FitText(_scene, HudCopy.Fit(visual, 28), 0.021f, 0.195f);
                if (_explanationCard.gameObject.activeSelf) RefreshExplanation();
                var thumb = Resources.Load<Texture2D>("Thumbs/" + HudCopy.ThumbnailKey(visual));
                _preview.enabled = thumb != null;
                if (thumb != null)
                {
                    _block ??= new MaterialPropertyBlock();
                    _block.Clear();
                    _block.SetTexture("_MainTex", thumb);
                    _preview.SetPropertyBlock(_block);
                }
            }
            FitText(_source, HudCopy.Fit(source, 27), 0.014f, 0.165f);
            _tempo.text = bpm > 0 ? bpm + " BPM" : "";
            SetDetail(Action.CyclePalette, HudCopy.Fit(palette, 11));
            SetDetail(Action.CycleBackground, HudCopy.Fit(background, 11));
            SetDetail(Action.CycleFeel, feel);
            SetDetail(Action.TogglePin, pinned ? "Locked" : "Movable", pinned);
        }

        public void SetLevels(AudioFeatures features)
        {
            if (features == null || !_visible) return;
            for (int i = 0; i < _meters.Length; i++)
            {
                float level = i == 0 ? features.Bass : i == 1 ? features.Mid : features.Treble;
                float height = 0.14f + 0.86f * Mathf.Clamp01(level);
                _meters[i].localPosition = new Vector3(0.104f + i * 0.011f, 0.075f + height * 0.011f, 0f);
                _meters[i].localScale = new Vector3(1f, height, 1f);
            }
        }

        /// <summary>
        /// While the HUD is visible, places the panel in front of the head once a head pose
        /// exists, and again after RequestPlace or when the user has walked away from it or it
        /// sits far below eye line (see the check below). Otherwise it does not follow: it stays
        /// anchored in the room. Name kept for callers.
        /// </summary>
        public void FollowHead(Camera head, Transform stage, float dt)
        {
            if (_root == null || head == null || !_visible) return;
            Vector3 eye = head.transform.position;
            // Stay anchored, but come back if the user has walked away from it or it was placed
            // while the headset sat on a desk (panel far below the current eye line).
            if (_placed)
            {
                Vector3 off = _root.position - eye;
                if (off.magnitude < 1.3f && off.y > -0.75f) return;
            }
            if (eye.sqrMagnitude < 1e-6f && head.transform.rotation == Quaternion.identity) return; // no pose yet

            Vector3 forward = Vector3.ProjectOnPlane(head.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            forward.Normalize();
            _root.position = eye + forward * Distance + Vector3.down * Drop;
            _root.rotation = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(Tilt, 0f, 0f);
            _placed = true;
        }

        public bool LeftOverPanel { get; private set; }
        public bool RightOverPanel { get; private set; }

        public Action TickPoke(in HandsPointer.TipState left, in HandsPointer.TipState right, float dt,
            bool blockLeft = false, bool blockRight = false, Ray? headRay = null)
        {
            LeftRayOnPanel = false;
            RightRayOnPanel = false;
            LeftOverPanel = RightOverPanel = false;
            if (!_visible || _root == null) return Action.None;

            if (_bloom < 0.999f && _root != null)
            {
                _bloom = Mathf.Lerp(_bloom, 1f, 1f - Mathf.Exp(-dt * 12f));
                _root.localScale = Vector3.one * _bloom;
            }
            else if (_root != null)
            {
                _root.localScale = Vector3.one;
            }

            bool headOnly = headRay.HasValue && !left.Tracked && !right.Tracked && !blockLeft && !blockRight;
            // Head dwell is limited to scene navigation, never an audio choice.
            UpdateTrackingLabel(left, right, headOnly && !SourcesVisible);
            ShowTip(_leftTip, left);
            ShowTip(_rightTip, right);

            // Resolve each pointer to one plate before any action can run. A close finger
            // overrides its ray, so the two cannot press different controls in the same frame.
            var l = Sample(blockLeft ? default : left, ref _leftInput, _leftRay, _leftCursor);
            var r = Sample(blockRight ? default : right, ref _rightInput, _rightRay, _rightCursor);
            LeftOverPanel = l.Over;
            RightOverPanel = r.Over;
            LeftRayOnPanel = l.Ray;
            RightRayOnPanel = r.Ray;
            LeftRayWorldPos = l.Hit;
            RightRayWorldPos = r.Hit;

            int focus = r.Button >= 0 ? r.Button : l.Button;
            bool dwell = false;
            if (headOnly && _bloom >= 0.9f)
                focus = HeadTarget(headRay.Value, dt, out dwell);
            else
                ResetDwell();
            if (_noticeLeft > 0f) _noticeLeft -= dt;
            if (_noticeLeft <= 0f)
            {
                string hint = SourcesVisible ? (focus >= 0 ? _buttons[focus].Hint : "Microphone and system audio may ask for permission")
                    : headOnly ? "Aim your head at Next or Previous for 1.5 seconds"
                    : !string.IsNullOrEmpty(_gestureHint) ? _gestureHint
                    : focus >= 0 ? _buttons[focus].Hint
                    : left.HeadAimed || right.HeadAimed ? "Aim with your head and pinch to select"
                    : left.IsHand || right.IsHand ? "Poke or pinch to select   ·   Left palm brings back controls"
                    : left.Tracked || right.Tracked ? "Aim and press trigger   ·   Right stick changes scenes"
                    : "Raise your hands or wake a controller";
                FitText(_notice, hint, 0.012f, 0.370f);
            }

            Action fired = Action.None;
            for (int i = 0; i < _buttons.Length; i++)
            {
                ref Button b = ref _buttons[i];
                b.CoolDown -= dt;
                bool hover = l.Button == i || r.Button == i || (headOnly && focus == i);
                bool click = (l.Button == i && l.Click) || (r.Button == i && r.Click) || (dwell && focus == i);
                if (click && b.CoolDown <= 0f && fired == Action.None)
                {
                    fired = b.Action;
                    if (fired == Action.SelectSource) SelectedSource = _firstSource + i;
                    LastFiredWorldPos = b.Root.position;
                    b.CoolDown = 0.24f;
                    b.Glow = 1f;
                }

                bool pressed = b.Glow > 0.38f;
                int appearance = (pressed ? 4 : 0) | (hover ? 2 : 0) | (b.EnabledState ? 1 : 0);
                if (b.Appearance != appearance)
                {
                    b.Appearance = appearance;
                    bool utility = b.Action is Action.Recenter or Action.TogglePin or Action.ToggleHide
                        or Action.OpenPrivacyPolicy or Action.CloseSources;
                    bool primary = b.Action is Action.PreviousVisual or Action.CycleVisual
                        or Action.OpenSources or Action.OpenTrack;
                    Color face = b.EnabledState ? ActiveColor : utility ? PanelColor : BtnColor;
                    SetMeshColor(b.Face, pressed ? Accent : hover ? BtnHover : face);
                    SetMeshColor(b.Symbol, pressed ? PanelColor : hover || primary || b.EnabledState ? Accent : LabelDim);
                    b.Label.color = pressed ? PanelColor : primary && !hover ? Accent : ValueText;
                    b.Detail.color = pressed ? PanelColor : b.EnabledState ? Accent : LabelDim;
                    float push = pressed ? 0.002f : hover ? -0.004f : -0.002f;
                    b.Plate.localPosition = new Vector3(0f, 0f, push);
                }
                b.Glow = Mathf.Max(0f, b.Glow - dt * 4f);
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            NearestDepth = Mathf.Max(l.Depth, r.Depth);
            if (fired != Action.None) Debug.Log("XR Music Viz HUD pressed " + fired);
#endif
            return fired;
        }

        int _tracking = -1;
        void UpdateTrackingLabel(in HandsPointer.TipState left, in HandsPointer.TipState right, bool headOnly)
        {
            int Code(in HandsPointer.TipState tip) => !tip.Tracked ? 0 : tip.IsHand ? 1 : 2;
            string Name(in HandsPointer.TipState tip) => !tip.Tracked ? "—" : tip.IsHand ? "Hand" : "Controller";
            int tracking = headOnly ? -2 : 3 * Code(left) + Code(right);
            if (_tracking == tracking) return;
            _tracking = tracking;
            _handsLine.text = headOnly ? "Head aim · Next / Previous"
                : tracking == 0 ? "Waiting for input" : $"L   {Name(left)}      R   {Name(right)}";
            _handsLine.color = tracking == 0 ? Accent : LabelDim;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public float NearestDepth { get; private set; }
#endif

        struct PointerState
        {
            public bool Armed, Pinched;
        }

        struct HitTest
        {
            public int Button;
            public bool Click, Over, Ray;
            public Vector3 Hit;
            public float Depth;
        }

        PointerState _leftInput, _rightInput;

        bool OnPanel(Vector3 p)
        {
            if (Mathf.Abs(p.x) > PanelW * 0.5f) return false;
            if (Mathf.Abs(p.y) <= PanelH * 0.5f) return true;
            return _explanationCard.gameObject.activeSelf && p.y > PanelH * 0.5f &&
                   p.y <= PanelH * 0.5f + ExplanationGap + ExplanationH;
        }

        HitTest Sample(in HandsPointer.TipState tip, ref PointerState state, LineRenderer ray, Transform cursor)
        {
            var result = new HitTest { Button = -1, Depth = float.NegativeInfinity };
            Vector3 p = _root.InverseTransformPoint(tip.Position);
            bool overSurface = tip.Tracked && !tip.RayOnly && OnPanel(p);
            bool near = overSurface && p.z >= -HoverDepth && p.z < 0.05f;
            int far = RayButton(near ? default : tip, ray, cursor, out result.Ray, out result.Hit);
            result.Over = near || result.Ray;
            result.Button = near ? FindButton(p) : far;
            if (overSurface) result.Depth = p.z;

            // Remain disarmed through a slide, source switch or loss of tracking.
            // The finger must retract at least 12 mm before another poke can fire.
            if (!tip.Tracked || tip.Reacquired || tip.PinchCanceled || _bloom < 0.9f)
            {
                state = new PointerState { Pinched = tip.Pinching };
                return result;
            }
            if (tip.Pinching)
            {
                result.Click = !state.Pinched && result.Ray;
                state.Armed = false;
            }
            else if (p.z < -0.012f)
            {
                state.Armed = true;
            }
            else if (p.z >= -PressDepth)
            {
                result.Click = state.Armed && near;
                state.Armed = false;
            }
            state.Pinched = tip.Pinching;
            return result;
        }

        int FindButton(Vector3 point)
        {
            // 2 mm of forgiveness leaves a 3 mm dead zone between adjacent targets.
            const float edge = 0.002f;
            for (int i = 0; i < _buttons.Length; i++)
            {
                ref Button b = ref _buttons[i];
                if (!b.Root.gameObject.activeSelf) continue;
                Vector3 d = point - b.Root.localPosition;
                if (Mathf.Abs(d.x) < b.Half.x + edge && Mathf.Abs(d.y) < b.Half.y + edge) return i;
            }
            return -1;
        }

        LineRenderer _leftRay;
        LineRenderer _rightRay;
        Transform _leftCursor;
        Transform _rightCursor;
        Transform _headCursor;
        int _dwellButton = -1;
        float _dwellTime;

        void ResetDwell()
        {
            _dwellButton = -1;
            _dwellTime = 0f;
            if (_headCursor != null && _headCursor.gameObject.activeSelf) _headCursor.gameObject.SetActive(false);
        }

        // Head-only input cannot switch audio, dismiss the panel, or open external links.
        // Holding still fires once. Leave the target to arm it again.
        int HeadTarget(Ray ray, float dt, out bool click)
        {
            click = false;
            Vector3 origin = _root.InverseTransformPoint(ray.origin);
            Vector3 direction = _root.InverseTransformDirection(ray.direction);
            if (origin.z >= -0.03f || direction.z <= 0.05f || -origin.z > 3f * direction.z)
            {
                ResetDwell();
                return -1;
            }
            Vector3 p = origin - direction * (origin.z / direction.z);
            if (!OnPanel(p))
            {
                ResetDwell();
                return -1;
            }
            int button = FindButton(p);
            if (button >= 0 && _buttons[button].Action != Action.CycleVisual &&
                _buttons[button].Action != Action.PreviousVisual) button = -1;
            if (_dwellButton != button) _dwellTime = 0f;
            _dwellButton = button;
            const float duration = 1.5f;
            if (button >= 0 && _dwellTime < duration)
            {
                _dwellTime += Mathf.Clamp(dt, 0f, 0.1f);
                click = _dwellTime >= duration;
            }
            _headCursor.gameObject.SetActive(true);
            _headCursor.position = _root.TransformPoint(new Vector3(p.x, p.y, -0.008f));
            _headCursor.rotation = _root.rotation;
            _headCursor.localScale = Vector3.one * Mathf.Lerp(0.008f, 0.022f, _dwellTime / duration);
            return button;
        }

        /// <summary>Index of the button an aim ray hits, or -1. Draws the ray and cursor while on the panel.</summary>
        int RayButton(in HandsPointer.TipState tip, LineRenderer line, Transform cursor, out bool onPanel, out Vector3 hitWorld)
        {
            onPanel = false;
            hitWorld = Vector3.zero;
            int hit = -1;
            if (_root != null && _visible && tip.Tracked && tip.AimValid)
            {
                Vector3 o = _root.InverseTransformPoint(tip.AimOrigin);
                Vector3 d = _root.InverseTransformDirection(tip.AimDirection);
                // Meta Simulator's Point & Click supplies a viewport direction but
                // parks the grip behind the lectern. Keep direct pokes authoritative.
                if (o.z >= -0.03f && SimulatorEye.HasValue)
                    o = _root.InverseTransformPoint(SimulatorEye.Value);
                // A ray counts only when it points toward the panel and its origin is a few
                // centimetres or more in front of it. Pokes are separate and use the tip position.
                if (d.z > 0.05f && o.z < -0.03f)
                {
                    float t = -o.z / d.z;
                    Vector3 p = o + d * t;
                    if (t < 3f && OnPanel(p))
                    {
                        onPanel = true;
                        hit = FindButton(p);
                        hitWorld = _root.TransformPoint(new Vector3(p.x, p.y, -0.004f));
                        line.positionCount = 2;
                        line.SetPosition(0, tip.AimOrigin);
                        line.SetPosition(1, hitWorld);
                        cursor.position = hitWorld;
                        cursor.rotation = _root.rotation;
                        float s = tip.Pinching ? 0.007f : 0.011f;
                        cursor.localScale = new Vector3(s, s, s);
                    }
                }
            }

            bool showLegacy = onPanel && !UseArcaneRays;
            if (line.gameObject.activeSelf != showLegacy) line.gameObject.SetActive(showLegacy);
            if (cursor.gameObject.activeSelf != showLegacy) cursor.gameObject.SetActive(showLegacy);
            return hit;
        }

        LineRenderer MakeRay(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = _rimMat;
            lr.useWorldSpace = true;
            lr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.0008f), new Keyframe(1f, 0.0025f));
            lr.colorGradient = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(new Color(0.7f, 1f, 0.95f), 0f), new GradientColorKey(new Color(0.7f, 1f, 0.95f), 1f) },
                alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 1f) }
            };
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
            return lr;
        }

        void ShowTip(Transform t, in HandsPointer.TipState tip)
        {
            if (t == null) return;
            bool on = _visible && tip.Tracked && !tip.RayOnly;
            if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            if (!on) return;
            t.position = tip.Position;
            Camera cam = Camera.main;
            if (cam != null) t.rotation = Quaternion.LookRotation(t.position - cam.transform.position, Vector3.up);
            float s = tip.Pinching ? 0.018f : 0.012f;
            t.localScale = new Vector3(s, s, s);
        }

        Transform MakeTip(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = _tipMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _tipMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetMeshColor(r, new Color(0.7f, 1f, 0.95f, 0.9f));
            go.SetActive(false);
            return go.transform;
        }

        Mesh SymbolMesh(Icon icon)
        {
            if (_symbols.TryGetValue(icon, out Mesh mesh)) return mesh;
            _symbols[icon] = mesh = _icons.Build(icon);
            _owned.Add(mesh);
            return mesh;
        }

        Button MakeButton(int slot, string label, Action action, Icon icon, string hint, bool wide = false)
        {
            // The question mark belongs to the scene header, outside the fixed 4 x 3 grid.
            bool header = action == Action.ToggleExplain;
            float width = header ? BtnH : wide ? BtnW + StepX : BtnW;
            var anchor = new GameObject("Btn_" + label).transform;
            anchor.SetParent(_root, false);
            anchor.localPosition = header ? new Vector3(0.166f, 0.075f, 0f)
                : new Vector3((slot % 4 - (wide ? 1f : 1.5f)) * StepX, 0.019f - slot / 4 * 0.050f, 0f);

            var plate = new GameObject("Plate").transform;
            plate.SetParent(anchor, false);
            plate.gameObject.AddComponent<MeshFilter>().sharedMesh = header || wide ? RoundedRect(width, BtnH, 0.007f, Color.white) : _btnMesh;
            var face = plate.gameObject.AddComponent<MeshRenderer>();
            face.sharedMaterial = _panelMat;
            face.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            face.sortingOrder = 21;
            SetMeshColor(face, BtnColor);

            var glyph = new GameObject("Icon").transform;
            glyph.SetParent(plate, false);
            glyph.localPosition = new Vector3(header ? 0f : 0.015f - width * 0.5f, 0f, -0.002f);
            glyph.localScale = Vector3.one * (header ? 0.026f : 0.019f);
            glyph.gameObject.AddComponent<MeshFilter>().sharedMesh = SymbolMesh(icon);
            var symbol = glyph.gameObject.AddComponent<MeshRenderer>();
            symbol.sharedMaterial = _panelMat;
            symbol.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            symbol.sortingOrder = 22;
            SetMeshColor(symbol, Accent);

            TextMesh text = CreateText(label + " Label", plate, new Vector3(-0.012f, 0f, -0.002f), 0.0125f, TextAnchor.MiddleLeft);
            text.text = "";
            text.color = ValueText;
            text.fontStyle = FontStyle.Bold;
            TextMesh detail = CreateText("State", plate, new Vector3(0.028f - width * 0.5f, -0.0075f, -0.002f), 0.0118f, TextAnchor.MiddleLeft);
            detail.text = "";

            var button = new Button
            {
                Root = anchor, Plate = plate, Label = text, Detail = detail, Symbol = symbol, Face = face,
                Half = new Vector2(width, BtnH) * 0.5f, Action = action, Hint = hint, Appearance = -1
            };
            if (!header) SetButtonText(ref button, label, "", false);
            return button;
        }

        Renderer MakePlate(string name, Transform parent, float w, float h, float r, Color color, float z, Material mat, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, 0.006f + z);
            // Sprites/Default reads raw vertex colours. Material properties use the
            // project colour space, so match them explicitly on linear projects.
            Color vertex = QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
            go.AddComponent<MeshFilter>().sharedMesh = RoundedRect(w, h, r, vertex);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.sortingOrder = order;
            return mr;
        }

        static MaterialPropertyBlock _block; // lazy: Unity forbids creating it during MonoBehaviour construction

        static void SetMeshColor(Renderer r, Color c)
        {
            if (r == null) return;
            _block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(_block);
            _block.SetColor("_Color", c);
            r.SetPropertyBlock(_block);
        }

        /// <summary>Rounded rectangle in the XY plane facing -Z, with UVs for the soft-dot shader.</summary>
        Mesh RoundedRect(float w, float h, float radius, Color color)
        {
            const int seg = 6;
            radius = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f);
            var verts = new System.Collections.Generic.List<Vector3> { Vector3.zero };
            Vector2[] centers =
            {
                new Vector2(w * 0.5f - radius, h * 0.5f - radius),
                new Vector2(-w * 0.5f + radius, h * 0.5f - radius),
                new Vector2(-w * 0.5f + radius, -h * 0.5f + radius),
                new Vector2(w * 0.5f - radius, -h * 0.5f + radius)
            };
            for (int c = 0; c < 4; c++)
            {
                for (int s = 0; s <= seg; s++)
                {
                    float a = (c * 90f + s * 90f / seg) * Mathf.Deg2Rad;
                    verts.Add(new Vector3(centers[c].x + Mathf.Cos(a) * radius, centers[c].y + Mathf.Sin(a) * radius, 0f));
                }
            }

            int n = verts.Count - 1;
            var tris = new int[n * 3];
            for (int i = 0; i < n; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = 1 + (i + 1) % n;
                tris[i * 3 + 2] = 1 + i;
            }

            var uvs = new Vector2[verts.Count];
            var cols = new Color[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                uvs[i] = new Vector2(verts[i].x / w + 0.5f, verts[i].y / h + 0.5f);
                cols[i] = color;
            }

            var mesh = new Mesh { name = "Rounded Rect" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.colors = cols;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            _owned.Add(mesh);
            return mesh;
        }

        public void Release()
        {
            foreach (var obj in _owned) CreatureDraw.DestroyOwned(obj);
            _owned.Clear();
            _symbols.Clear();
            GlowHalos.Release(_tipMat);
            if (_panelMat != null) CreatureDraw.DestroyOwned(_panelMat);
            if (_rimMat != null) CreatureDraw.DestroyOwned(_rimMat);
        }

        TextMesh CreateText(string name, Transform parent, Vector3 localPos, float height, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = _font;
            mesh.anchor = anchor;
            mesh.alignment = anchor == TextAnchor.MiddleRight ? TextAlignment.Right : anchor == TextAnchor.MiddleCenter ? TextAlignment.Center : TextAlignment.Left;
            // High font size, tiny character size: crisp glyphs at arm's length. height is line height in metres.
            mesh.fontSize = 96;
            mesh.characterSize = height / 11.5f;
            mesh.richText = false;
            mesh.color = ValueText;
            mesh.text = name;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sortingOrder = 22;
            if (_font != null && _font.material != null)
            {
                renderer.sharedMaterial = _font.material;
            }

            return mesh;
        }

        /// <summary>Screen rect of the world HUD in top-left GUI space, for screenshot crops.</summary>
        public bool TryScreenRect(Camera cam, float padding, out Rect guiRect)
        {
            guiRect = default;
            if (cam == null || _root == null || !_visible) return false;

            Renderer[] renderers = _root.GetComponentsInChildren<Renderer>();
            if (renderers == null || renderers.Length == 0) return false;

            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            bool any = false;
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                Bounds bounds = r.bounds;
                for (int xi = -1; xi <= 1; xi += 2)
                for (int yi = -1; yi <= 1; yi += 2)
                for (int zi = -1; zi <= 1; zi += 2)
                {
                    Vector3 world = bounds.center + Vector3.Scale(bounds.extents, new Vector3(xi, yi, zi));
                    Vector3 screen = cam.WorldToScreenPoint(world);
                    if (screen.z <= 0.01f) continue;
                    any = true;
                    minX = Mathf.Min(minX, screen.x);
                    minY = Mathf.Min(minY, screen.y);
                    maxX = Mathf.Max(maxX, screen.x);
                    maxY = Mathf.Max(maxY, screen.y);
                }
            }

            if (!any || maxX - minX < 8f || maxY - minY < 8f) return false;
            guiRect = new Rect(minX - padding, Screen.height - maxY - padding, maxX - minX + 2f * padding, maxY - minY + 2f * padding);
            return true;
        }
    }
}
