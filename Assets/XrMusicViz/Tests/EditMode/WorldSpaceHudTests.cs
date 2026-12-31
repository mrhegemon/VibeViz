using NUnit.Framework;
using UnityEngine;
using XrMusicViz.App.Hands;
using XrMusicViz.Core;
using Icon = XrMusicViz.App.Ui.UiIcon.Kind;
using Action = XrMusicViz.App.Hands.WorldSpaceHud.Action;
using Tip = XrMusicViz.App.Hands.HandsPointer.TipState;

namespace XrMusicViz.Tests
{
    public sealed class WorldSpaceHudTests
    {
        GameObject _host;
        WorldSpaceHud _panel;
        const float Dt = 1f / 72f;

        [SetUp]
        public void Attach()
        {
            _host = new GameObject("HUD fixture");
            _panel = new WorldSpaceHud();
            _panel.Attach(_host.transform, null);
            _panel.Root.SetPositionAndRotation(new Vector3(1, 1.3f, 0.5f), Quaternion.Euler(22, 15, 0));
        }

        [TearDown]
        public void Release()
        {
            _panel.Release();
            Object.DestroyImmediate(_host);
        }

        Tip Point(Action action, float depth = 0f) => new Tip
        {
            Position = _panel.GetButtonWorldPosition(action) + _panel.Root.forward * depth,
            IsHand = true,
            Tracked = true
        };

        Tip Aim(Action action)
        {
            var tip = Point(action, -0.3f);
            tip.AimOrigin = tip.Position;
            tip.AimDirection = _panel.Root.forward;
            tip.AimValid = true;
            return tip;
        }

        [Test]
        public void HeadAimChangesSceneOnceAndRequiresUninterruptedDwell()
        {
            var tip = Aim(Action.CycleVisual);
            var ray = new Ray(tip.AimOrigin, tip.AimDirection);
            for (int i = 0; i < 90; i++) Assert.AreEqual(Action.None, _panel.TickPoke(default, default, Dt, headRay: ray));
            // Losing focus or acquiring a hand cancels a pending dwell.
            _panel.TickPoke(default, default, Dt);
            for (int i = 0; i < 90; i++) Assert.AreEqual(Action.None, _panel.TickPoke(default, default, Dt, headRay: ray));
            _panel.TickPoke(tip, default, Dt, headRay: ray);
            for (int i = 0; i < 90; i++) Assert.AreEqual(Action.None, _panel.TickPoke(default, default, Dt, headRay: ray));
            int count = 0;
            for (int i = 0; i < 240; i++)
                if (_panel.TickPoke(default, default, Dt, headRay: ray) == Action.CycleVisual) count++;
            Assert.AreEqual(1, count);
            var back = Aim(Action.PreviousVisual);
            int backCount = 0;
            for (int i = 0; i < 150; i++)
                if (_panel.TickPoke(default, default, Dt, headRay: new Ray(back.AimOrigin, back.AimDirection)) == Action.PreviousVisual)
                    backCount++;
            Assert.AreEqual(1, backCount);
        }

        [Test]
        public void HeadAimCannotActivateOtherControls()
        {
            foreach (Action action in System.Enum.GetValues(typeof(Action)))
            {
                if (action == Action.None || action == Action.CycleVisual || action == Action.PreviousVisual) continue;
                var tip = Aim(action);
                var ray = new Ray(tip.AimOrigin, tip.AimDirection);
                for (int i = 0; i < 140; i++) Assert.AreEqual(Action.None, _panel.TickPoke(default, default, Dt, headRay: ray));
            }
        }

        [Test]
        public void SimulatorViewportAimCanReachPanelInFrontOfParkedController()
        {
            var next = _panel.GetButtonWorldPosition(Action.CycleVisual);
            var eye = _panel.Root.TransformPoint(new Vector3(0f, 0.03f, -0.54f));
            var controller = new Tip
            {
                Tracked = true,
                Position = _panel.Root.TransformPoint(new Vector3(0.3f, 0f, 0.05f)),
                AimValid = true,
                AimOrigin = _panel.Root.TransformPoint(new Vector3(0.3f, 0f, 0.02f)),
                AimDirection = (next - eye).normalized
            };
            _panel.TickPoke(default, controller, Dt);
            Assert.That(_panel.RightRayOnPanel, Is.False, "Hardware rays cannot select behind the grip.");
            _panel.SimulatorEye = eye;
            _panel.TickPoke(default, controller, Dt);
            Assert.That(_panel.RightRayOnPanel, Is.True);
            controller.Pinching = true;
            Assert.AreEqual(Action.CycleVisual, _panel.TickPoke(default, controller, Dt));
        }

        [Test]
        public void AimPoseWithoutJointsCanSelectButCannotPoke()
        {
            var ray = Aim(Action.CycleVisual);
            ray.RayOnly = true;
            _panel.TickPoke(default, ray, Dt);
            ray.Position = _panel.GetButtonWorldPosition(Action.CycleSource);
            Assert.AreEqual(Action.None, _panel.TickPoke(default, ray, Dt));
            ray.Pinching = true;
            Assert.AreEqual(Action.CycleVisual, _panel.TickPoke(default, ray, Dt));
        }

        [Test]
        public void AllButtonsHaveNonEmptyIconsAndReachableCenters()
        {
            int tested = 0;
            foreach (Action action in System.Enum.GetValues(typeof(Action)))
            {
                if (action == Action.None || action == Action.MenuCell) continue;
                Assert.That(_panel.TickPoke(default, Point(action, -0.03f), Dt), Is.EqualTo(Action.None));
                Assert.That(_panel.TickPoke(default, Point(action), Dt), Is.EqualTo(action));
                tested++;
            }

            int icons = 0;
            foreach (var mesh in _panel.Root.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.name != "Icon") continue;
                Assert.That(mesh.sharedMesh.vertexCount, Is.GreaterThan(0));
                icons++;
            }
            Assert.That(icons, Is.EqualTo(tested));
        }

        [Test]
        public void AudioPickerRequiresASecondGestureAndHidesUnavailableInputs()
        {
            _panel.TickPoke(default, Point(Action.CycleSource, -0.03f), Dt);
            Assert.AreEqual(Action.CycleSource, _panel.TickPoke(default, Point(Action.CycleSource), Dt));
            _panel.BeginPage("Audio");
            _panel.SetCell(4, Icon.Sliders, "Perform", "Mix / Save", "Open the mixer");
            _panel.SetCell(5, Icon.Folder, "File", "Open", "Open a file");
            var file = new Tip { Tracked = true, IsHand = true, Position = _panel.CellPosition(5) };
            var front = file;
            front.Position -= _panel.Root.forward * 0.03f;
            Assert.AreEqual(Action.None, _panel.TickPoke(default, Point(Action.CycleSource), Dt));
            _panel.TickPoke(default, front, Dt);
            Assert.AreEqual(Action.MenuCell, _panel.TickPoke(default, file, Dt));
            Assert.AreEqual(5, _panel.MenuSlot);

            _panel.BeginPage("Audio");
            _panel.SetCell(0, Icon.Mic, "Microphone", "Select", "Listen");
            _panel.TickPoke(default, front, Dt);
            Assert.AreEqual(Action.None, _panel.TickPoke(default, file, Dt));
            var ray = new Ray(_panel.CellPosition(0) - _panel.Root.forward * 0.3f, _panel.Root.forward);
            for (int i = 0; i < 140; i++)
                Assert.AreEqual(Action.None, _panel.TickPoke(default, default, Dt, headRay: ray));
            StringAssert.DoesNotContain("Next", _panel.Root.Find("Tracking").GetComponent<TextMesh>().text);
        }

        [Test]
        public void LongLabelsRespectPlateInsetsOnEitherPage()
        {
            string longName = new string('W', 80);
            _panel.SetStatus(80, 80, longName, longName, longName, "Passthrough", false, 125, "Normal");
            _panel.SetPadAndBeatState(true, true);
            _panel.ShowNotice(longName, 4);
            void CheckBounds()
            {
                foreach (var text in _panel.Root.GetComponentsInChildren<TextMesh>())
                {
                    if (text.text.Length == 0 || text.transform.parent.name != "Plate") continue;
                    var bounds = text.GetComponent<Renderer>().localBounds;
                    var plate = text.transform.parent.GetComponent<Renderer>().localBounds;
                    Assert.LessOrEqual(bounds.max.x + text.transform.localPosition.x, plate.max.x - 0.004f, text.text);
                }
            }
            CheckBounds();
            _panel.BeginPage("Audio");
            _panel.SetCell(0, Icon.Note, longName, longName, longName);
            CheckBounds();
        }

        [Test]
        public void SynthPadsAreDistinctAndTheGapsDoNotTrigger()
        {
            var pads = new ArcanePadRig();
            try
            {
                pads.Attach(_host.transform, null);
                pads.FollowHud(_panel.Root);
                pads.SetVisible(true);
                void CheckTarget(Vector3 position, bool over)
                {
                    var tip = new Tip { Tracked = true, Position = position, IsHand = true };
                    pads.Tick(default, tip, null, null, null, Dt);
                    Assert.AreEqual(over, pads.RightOverPads, "direct touch at " + position);
                    tip.RayOnly = tip.AimValid = true;
                    tip.AimOrigin = pads.Root.TransformPoint(Vector3.back * 0.44f);
                    tip.AimDirection = (position - tip.AimOrigin).normalized;
                    pads.Tick(default, tip, null, null, null, Dt);
                    Assert.AreEqual(over, pads.RightRayOnPads, "aim at " + position);
                }

                for (int i = 0; i < ArcanePadRig.PadCount; i++)
                {
                    Vector3 center = pads.GetPadWorldPosition(i);
                    CheckTarget(center, true);
                    if (i == 0 || i == 4) continue; // The groove switch lies between drums and chords.
                    CheckTarget((center + pads.GetPadWorldPosition(i - 1)) * 0.5f, false);
                }
                CheckTarget(pads.Root.Find("BeatGrooveChip").position, true);
            }
            finally { pads.Release(); }
        }

        [Test]
        public void MenuReusesGridAndNeverFiresTheUnderlyingHomeControls()
        {
            _panel.BeginPage("Scenes");
            for (int i = 0; i < 12; i++)
            {
                _panel.SetCell(i, Icon.Grid, "Step", "On", "Toggle", true);
                var tip = new Tip { Tracked = true, IsHand = true, Position = _panel.CellPosition(i) };
                var front = tip;
                front.Position -= _panel.Root.forward * .03f;
                Assert.AreEqual(Action.None, _panel.TickPoke(front, default, Dt));
                Assert.AreEqual(Action.MenuCell, _panel.TickPoke(tip, default, Dt));
                Assert.AreEqual(i, _panel.MenuSlot);
            }

            _panel.BeginPage("Favorites");
            _panel.SetCell(0, Icon.Bookmark, "Favorite", "This scene", "Save it");
            var empty = new Tip { Tracked = true, IsHand = true, Position = _panel.CellPosition(10) };
            _panel.TickPoke(Point(Action.ToggleHide, -.02f), default, Dt);
            Assert.AreEqual(Action.None, _panel.TickPoke(empty, default, Dt));
            _panel.ClosePage();
            Assert.AreEqual(Action.None, _panel.TickPoke(empty, default, Dt));
            _panel.TickPoke(Point(Action.ToggleHide, -.02f), default, Dt);
            Assert.AreEqual(Action.ToggleHide, _panel.TickPoke(empty, default, Dt));
        }

        [Test]
        public void GalleryHoldsItsTitleWhenSceneChangesAndFeedbackClearsExplain()
        {
            string scene = VisualCatalogContract.Entries[0].DisplayName;
            _panel.BeginPage("Favorites");
            _panel.SetCell(0, Icon.Check, scene, "", scene, true, scene);
            _panel.SetStatus(1, 60, "Arcane Synth", scene, "Ocean", "Stars", false, 124, "Normal");
            var title = _panel.Root.Find("Title").GetComponent<TextMesh>();
            Assert.AreEqual("Favorites", title.text);
            _panel.SetStatusStrip("72 FPS");
            var strip = _panel.Root.Find("Feedback");
            float y = strip.localPosition.y;
            _panel.ToggleExplanation();
            Assert.That(strip.localPosition.y, Is.GreaterThan(y + .10f));
            _panel.SetStatusStrip("");
            Assert.IsFalse(strip.gameObject.activeSelf);
            _panel.ClosePage();
            StringAssert.Contains("SCENE 01", title.text);
        }

        [Test]
        public void SizeAndPlacementApplyAtNextHeadPoseAndKeepPokeAligned()
        {
            var camera = _host.AddComponent<Camera>();
            camera.transform.position = Vector3.up * 1.6f;
            _panel.SetPlacement(.56f, .21f, 16f, 1.2f);
            _panel.FollowHead(camera, null, Dt);
            _panel.TickPoke(default, default, Dt);
            Assert.That(_panel.Root.position.z, Is.EqualTo(.56f).Within(.001f));
            Assert.That(_panel.Root.position.y, Is.EqualTo(1.39f).Within(.001f));
            Assert.That(_panel.Root.eulerAngles.x, Is.EqualTo(16f).Within(.001f));
            Assert.That(_panel.Root.localScale.x, Is.EqualTo(1.2f).Within(.001f));
            _panel.TickPoke(default, Point(Action.OpenSetup, -.03f), Dt);
            Assert.AreEqual(Action.OpenSetup, _panel.TickPoke(default, Point(Action.OpenSetup), Dt));
        }

        [Test]
        public void ExplanationFollowsAllScenesAndClosesWithoutBlockingTheHeader()
        {
            var description = _panel.Root.Find("Scene explanation/Description").GetComponent<TextMesh>();
            Assert.That(description.gameObject.activeInHierarchy, Is.False);
            var tip = Aim(Action.ToggleExplain);
            _panel.TickPoke(default, tip, Dt);
            tip.Pinching = true;
            Assert.That(_panel.TickPoke(default, tip, Dt), Is.EqualTo(Action.ToggleExplain));
            _panel.ToggleExplanation();
            Assert.That(description.gameObject.activeInHierarchy, Is.True);
            var scenes = VisualCatalogContract.Entries;
            for (int i = 0; i < scenes.Length; i++)
            {
                string scene = scenes[i].DisplayName;
                _panel.SetStatus(i + 1, scenes.Length, "Arcane Synth", scene, "Ocean", "Stars", false, 124, "Normal");
                Assert.That(description.text, Is.Not.Empty, scene);
                Assert.That(description.text.Replace('\n', ' '), Is.EqualTo(VisualExplanations.For(scene)), scene);
                var size = description.GetComponent<Renderer>().localBounds.size;
                Assert.That(size.x, Is.LessThanOrEqualTo(0.365f), scene);
                Assert.That(size.y, Is.LessThanOrEqualTo(0.087f), scene);
            }
            _panel.ToggleExplanation();
            Assert.That(description.gameObject.activeInHierarchy, Is.False);
            _panel.TickPoke(Point(Action.PreviousVisual, -0.02f), default, Dt);
            Assert.That(_panel.TickPoke(Point(Action.PreviousVisual), default, Dt), Is.EqualTo(Action.PreviousVisual));
        }

        [Test]
        public void FirstRunNoticeYieldsToExplainAndGestureHintsAndResumesWhenIdle()
        {
            var hint = _panel.Root.Find("Hint").GetComponent<TextMesh>();
            const string notice = "To reduce flashing, tap Feel until it reads Calm.";
            _panel.ShowNotice(notice, 2f * Dt);
            _panel.TickPoke(default, default, Dt);
            Assert.That(hint.text, Is.EqualTo(notice));

            var ray = Aim(Action.ToggleExplain);
            _panel.TickPoke(default, ray, Dt);
            Assert.That(hint.text, Is.EqualTo("Explain this scene"));
            _panel.ToggleExplanation();
            _panel.TickPoke(default, ray, Dt);
            Assert.That(hint.text, Is.EqualTo("Close scene explanation"));

            _panel.SetGestureHint("Release for next scene");
            _panel.TickPoke(default, default, Dt);
            Assert.That(hint.text, Is.EqualTo("Release for next scene"));
            _panel.SetGestureHint(string.Empty);
            _panel.TickPoke(default, default, Dt);
            Assert.That(hint.text, Is.EqualTo(notice));
            _panel.TickPoke(default, default, Dt);
            Assert.That(hint.text, Is.EqualTo("Raise your hands or wake a controller"));
        }

        [Test]
        public void TouchOnlyControllerCannotHideItsOnlyControlsWithoutARecoveryMethod()
        {
            var tip = Point(Action.ToggleHide);
            tip.IsHand = false;
            tip.PokeOnly = true;
            var front = tip;
            front.Position -= .025f * _panel.Root.forward;
            _panel.TickPoke(front, default, Dt);
            Assert.AreEqual(Action.None, _panel.TickPoke(tip, default, Dt));
            _panel.TickPoke(front, default, Dt);
            tip.HasMenu = true;
            Assert.AreEqual(Action.ToggleHide, _panel.TickPoke(tip, default, Dt));
        }

        [Test]
        public void NoSecondPressOnSlideOrTrackingReturn()
        {
            var next = Point(Action.CycleVisual);
            var back = Point(Action.PreviousVisual);
            _panel.TickPoke(Point(Action.CycleVisual, -0.02f), default, Dt);
            Assert.That(_panel.TickPoke(next, default, Dt), Is.EqualTo(Action.CycleVisual));
            Assert.That(_panel.TickPoke(back, default, Dt), Is.EqualTo(Action.None));
            _panel.TickPoke(default, default, Dt);
            back.Reacquired = true;
            Assert.That(_panel.TickPoke(back, default, Dt), Is.EqualTo(Action.None));
            back.Reacquired = false;
            Assert.That(_panel.TickPoke(back, default, Dt), Is.EqualTo(Action.None));
            _panel.TickPoke(Point(Action.PreviousVisual, -0.02f), default, Dt);
            Assert.That(_panel.TickPoke(back, default, Dt), Is.EqualTo(Action.PreviousVisual));
        }

        [Test]
        public void BetweenButtonsAndThroughTheBackCannotPress()
        {
            var gap = Point(Action.ToggleBeat);
            gap.Position = Vector3.Lerp(gap.Position, Point(Action.TogglePads).Position, 0.5f);
            _panel.TickPoke(default, Point(Action.ToggleBeat, -0.02f), Dt);
            Assert.That(_panel.TickPoke(default, gap, Dt), Is.EqualTo(Action.None));
            Assert.That(_panel.TickPoke(default, Point(Action.ToggleBeat, 0.08f), Dt), Is.EqualTo(Action.None));
            Assert.That(_panel.TickPoke(default, Point(Action.ToggleBeat), Dt), Is.EqualTo(Action.None));
        }

        [Test]
        public void PinchFiresOnceAndCannotJumpToAnotherButton()
        {
            var tip = Aim(Action.CyclePalette);
            _panel.TickPoke(tip, default, Dt);
            tip.Pinching = true;
            Assert.That(_panel.TickPoke(tip, default, Dt), Is.EqualTo(Action.CyclePalette));
            Assert.That(_panel.LeftRayOnPanel && _panel.LeftOverPanel);
            tip = Aim(Action.CycleBackground);
            tip.Pinching = true;
            Assert.That(_panel.TickPoke(tip, default, Dt), Is.EqualTo(Action.None));
            tip.Pinching = false;
            _panel.TickPoke(tip, default, Dt);
            tip.Pinching = true;
            Assert.That(_panel.TickPoke(tip, default, Dt), Is.EqualTo(Action.CycleBackground));
            _panel.SetUserHidden(true);
            Assert.That(_panel.LeftRayOnPanel || _panel.LeftOverPanel, Is.False);
        }

        [Test]
        public void DirectTouchBeatsAnUnrelatedRayAndGrabBlocksInput()
        {
            var tip = Aim(Action.OpenPrivacyPolicy);
            tip.Position = Point(Action.CycleSource, -0.025f).Position;
            _panel.TickPoke(default, tip, Dt);
            tip.Position = Point(Action.CycleSource).Position;
            Assert.That(_panel.TickPoke(default, tip, Dt), Is.EqualTo(Action.CycleSource));
            Assert.That(_panel.RightOverPanel && !_panel.RightRayOnPanel);
            tip = Aim(Action.OpenPrivacyPolicy);
            tip.Pinching = true;
            Assert.That(_panel.TickPoke(default, tip, Dt, blockRight: true), Is.EqualTo(Action.None));
            Assert.That(_panel.RightOverPanel, Is.False);
        }
    }
}
