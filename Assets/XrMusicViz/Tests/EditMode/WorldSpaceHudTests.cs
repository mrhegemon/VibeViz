using NUnit.Framework;
using UnityEngine;
using XrMusicViz.App.Hands;
using XrMusicViz.Core;
using XrMusicViz.App.Ui;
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
            ray.Position = _panel.GetButtonWorldPosition(Action.OpenSources);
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
                if (action is Action.None or Action.CloseSources or Action.SelectSource or Action.OpenTrack
                    or Action.PreviousSources or Action.NextSources) continue;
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

        static UiSource[] Inputs() => new[]
        {
            new UiSource { Title = "Arcane Synth", Detail = "Generated beat and sound pads", Kind = UiSourceKind.Synth },
            new UiSource { Title = "Silent", Detail = "Animate without sound", Kind = UiSourceKind.Silent },
            new UiSource { Title = "Microphone", Detail = "Reacts to the room", Kind = UiSourceKind.Microphone },
            new UiSource { Title = "System audio", Detail = "Reacts to what this device plays", Kind = UiSourceKind.SystemAudio },
            new UiSource { Title = new string('W', 80), Detail = "Local file", Kind = UiSourceKind.Track }
        };

        Action Press(Action action)
        {
            _panel.TickPoke(default, Point(action, -0.03f), Dt);
            return _panel.TickPoke(default, Point(action), Dt);
        }

        [Test]
        public void AudioPickerSelectsOnlyVisibleSourcesAndRequiresASecondGesture()
        {
            Assert.AreEqual(Action.OpenSources, Press(Action.OpenSources));
            _panel.OpenSources(Inputs(), 0, canOpenTrack: true);
            Assert.AreEqual(Action.None, _panel.TickPoke(default, Point(Action.SelectSource), Dt));
            Assert.AreEqual(Action.OpenTrack, Press(Action.OpenTrack));
            Assert.AreEqual(Action.NextSources, Press(Action.NextSources));
            Vector3 unused = _panel.Root.Find("Btn_Source 2").position;
            _panel.ChangeSourcePage(1);
            Assert.IsFalse(_panel.Root.Find("Btn_Source 2").gameObject.activeSelf);
            var tip = new Tip { Tracked = true, IsHand = true, Position = unused - _panel.Root.forward * 0.03f };
            _panel.TickPoke(default, tip, Dt);
            tip.Position = unused;
            Assert.AreEqual(Action.None, _panel.TickPoke(default, tip, Dt));
            Assert.AreEqual(Action.SelectSource, Press(Action.SelectSource));
            Assert.AreEqual(4, _panel.SelectedSource);
            Assert.AreEqual(Action.PreviousSources, Press(Action.PreviousSources));
            _panel.ChangeSourcePage(-1);
            Assert.AreEqual(Action.CloseSources, Press(Action.CloseSources));
            _panel.CloseSources();
            Assert.IsFalse(_panel.SourcesVisible);
            Assert.AreEqual(Action.CycleVisual, Press(Action.CycleVisual));
        }

        [Test]
        public void HiddenPickerAndHeadAimCannotChangeInput()
        {
            _panel.OpenSources(Inputs(), 0, canOpenTrack: false);
            Assert.IsFalse(_panel.Root.Find("Btn_Open file").gameObject.activeSelf);
            Assert.AreEqual(Action.None, Press(Action.OpenTrack));
            var tip = Aim(Action.SelectSource);
            var ray = new Ray(tip.AimOrigin, tip.AimDirection);
            for (int i = 0; i < 140; i++) Assert.AreEqual(Action.None, _panel.TickPoke(default, default, Dt, headRay: ray));
            Assert.AreEqual(-1, _panel.SelectedSource);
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
            _panel.OpenSources(Inputs(), 4, canOpenTrack: true);
            CheckBounds();
            _panel.ChangeSourcePage(-1);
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
            tip.Position = Point(Action.OpenSources, -0.025f).Position;
            _panel.TickPoke(default, tip, Dt);
            tip.Position = Point(Action.OpenSources).Position;
            Assert.That(_panel.TickPoke(default, tip, Dt), Is.EqualTo(Action.OpenSources));
            Assert.That(_panel.RightOverPanel && !_panel.RightRayOnPanel);
            tip = Aim(Action.OpenPrivacyPolicy);
            tip.Pinching = true;
            Assert.That(_panel.TickPoke(default, tip, Dt, blockRight: true), Is.EqualTo(Action.None));
            Assert.That(_panel.RightOverPanel, Is.False);
        }
    }
}
