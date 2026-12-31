using NUnit.Framework;
using UnityEngine;
using XrMusicViz.App.Hands;
using XrMusicViz.Audio;
using Tip = XrMusicViz.App.Hands.HandsPointer.TipState;

namespace XrMusicViz.Tests
{
    public sealed class ArcanePadRigTests
    {
        const float Dt = 1f / 72f;
        GameObject _host;
        ArcanePadRig _rig;
        ArcaneSynthInput _synth;

        [SetUp]
        public void Attach()
        {
            _host = new GameObject("Pad fixture");
            _rig = new ArcanePadRig();
            _rig.Attach(_host.transform, null);
            _rig.Root.SetPositionAndRotation(new Vector3(1f, 1.2f, 0.5f), Quaternion.Euler(36f, 15f, 0f));
            _rig.SetVisible(true);
            _synth = new ArcaneSynthInput();
            _synth.Start();
        }

        [TearDown]
        public void Release()
        {
            _synth.Stop();
            _rig.Release();
            Object.DestroyImmediate(_host);
        }

        TextMesh Label(string control) => _rig.Root.Find(control + "/Label").GetComponent<TextMesh>();

        Tip Point(string control, float depth = 0f)
        {
            var target = _rig.Root.Find(control);
            return new Tip { Tracked = true, IsHand = true, Position = target.position + depth * target.forward };
        }

        Tip Aim(string control, bool pinch)
        {
            var tip = Point(control, -0.3f);
            tip.AimValid = true;
            tip.AimOrigin = tip.Position;
            tip.AimDirection = _rig.Root.Find(control).forward;
            tip.Pinching = pinch;
            return tip;
        }

        void Tick(Tip left = default, Tip right = default) => _rig.Tick(left, right, _synth, null, null, Dt);

        void Poke(string control)
        {
            Tick(Point(control, -0.025f));
            Tick(Point(control));
        }

        Tip Controller(string control, float depth, float speed = 0f)
        {
            var tip = Point(control, depth);
            tip.IsHand = false;
            tip.Velocity = Vector3.forward * speed;
            return tip;
        }

        [Test]
        public void StrikeVelocitiesFollowAcceptedNotesOnEachSideForOneFrame()
        {
            Tick(Controller("Pad_ROOT", -0.025f), Controller("Pad_KICK", -0.025f));
            var slow = Controller("Pad_ROOT", 0f);
            var fast = Controller("Pad_KICK", 0f, 8f);
            Tick(slow, fast);
            Assert.That(_rig.LeftStrikeVelocity, Is.EqualTo(0.65f));
            Assert.That(_rig.RightStrikeVelocity, Is.EqualTo(1.1f));
            Tick(slow, fast);
            Assert.That(_rig.LeftStrikeVelocity + _rig.RightStrikeVelocity, Is.Zero, "held");
            Tick(Controller("Pad_ROOT", -0.025f), Controller("Pad_KICK", -0.025f));
            Tick(slow, fast);
            Assert.That(_rig.LeftStrikeVelocity + _rig.RightStrikeVelocity, Is.Zero, "cooldown");
            for (int i = 0; i < 12; i++) Tick(Controller("Pad_KICK", -0.025f), Controller("Pad_KICK", -0.025f));
            Tick(Controller("Pad_KICK", 0f, 0.5f), fast);
            Assert.That(_rig.LeftStrikeVelocity, Is.EqualTo(0.875f).Within(0.0001f));
            Assert.That(_rig.RightStrikeVelocity, Is.Zero, "same pad generates one note");
            _rig.SetVisible(false);
            Assert.That(_rig.LeftStrikeVelocity, Is.Zero);
        }

        [Test]
        public void TriggerPulsesOnceAndProgrammedPlaybackNeverReportsAStrike()
        {
            var ray = Aim("Pad_HAT", false);
            ray.IsHand = false;
            Tick(Controller("Loop record", -0.025f), ray);
            ray.Pinching = true;
            Tick(Controller("Loop record", 0f), ray);
            Assert.That(_synth.LoopRecording);
            Assert.That(_rig.LeftStrikeVelocity, Is.Zero);
            Assert.That(_rig.RightStrikeVelocity, Is.Positive);
            Tick(default, ray);
            Assert.That(_rig.RightStrikeVelocity, Is.Zero);
            _rig.TriggerPadVisual(2, _synth, null);
            Assert.That(_rig.LeftStrikeVelocity + _rig.RightStrikeVelocity, Is.Zero);
            _synth.StepDeterministic(16f * 60f / _synth.Bpm + 0.1f);
            Tick(default, ray);
            Assert.That(_synth.HasLoop);
            Assert.That(_rig.LeftStrikeVelocity + _rig.RightStrikeVelocity, Is.Zero);
        }

        [Test]
        public void HeldControllerTriggerMustReturnToNeutralAfterTrackingDrops()
        {
            var filter = new PointerFilter();
            var ray = Aim("Pad_CLAP", false);
            ray.IsHand = false;
            void Frame(float trigger)
            {
                var sample = new PointerSample { Tip = ray };
                sample.SetControllerPress(trigger, false);
                Tick(default, filter.Step(sample, Dt, null));
            }

            Frame(0f);
            Frame(0f);
            Frame(0.9f);
            Assert.That(_rig.RightStrikeVelocity, Is.Positive);
            Tick(default, filter.Step(default, Dt, null));
            for (int i = 0; i < 20; i++)
            {
                Frame(0.9f);
                Assert.That(_rig.RightStrikeVelocity, Is.Zero, "returning held, even past cooldown");
            }
            Frame(0.1f);
            Frame(0.9f);
            Assert.That(_rig.RightStrikeVelocity, Is.Positive);
        }

        [Test]
        public void BlockedScriptedAndInterruptedHitsCannotPulse()
        {
            var hover = Controller("Pad_SNARE", -0.025f);
            var contact = Controller("Pad_SNARE", 0f);
            Tick(hover);
            _rig.Tick(contact, default, _synth, null, null, Dt, blockLeft: true);
            Assert.That(_rig.LeftStrikeVelocity, Is.Zero);
            Tick(hover);
            _rig.Tick(contact, default, _synth, null, null, Dt, allowInput: false);
            Assert.That(_rig.LeftStrikeVelocity, Is.Zero);
            Tick(hover);
            contact.Reacquired = true;
            Tick(contact);
            Assert.That(_rig.LeftStrikeVelocity, Is.Zero);
        }

        [Test]
        public void RecordCapturesSimultaneousPadAndShowsBarPlaybackAndPause()
        {
            _synth.SetBeatEnabled(false);
            Tick(Point("Loop record", -0.025f), Point("Pad_ROOT", -0.025f));
            Assert.That(Label("Loop record").text, Is.EqualTo("RECORD"));
            Tick(Point("Loop record"), Point("Pad_ROOT"));
            Assert.That(_synth.BeatEnabled && _synth.LoopRecording);
            Assert.That(Label("Loop record").text, Is.EqualTo("FINISH"));
            Assert.That(Label("Loop status").text, Is.EqualTo("REC 1/4"));
            for (int bar = 2; bar <= 4; bar++)
            {
                _synth.StepDeterministic(4f * 60f / _synth.Bpm + 0.001f);
                Tick(Point("Loop record"));
                Assert.That(Label("Loop status").text, Is.EqualTo($"REC {bar}/4"));
            }
            Poke("Loop record");
            Assert.That(_synth.HasLoop && !_synth.LoopRecording);
            Assert.That(Label("Loop record").text, Is.EqualTo("OVERDUB"));
            Assert.That(Label("Loop status").text, Is.EqualTo("PLAY 4/4"));
            _synth.SetBeatEnabled(false);
            Tick();
            Assert.That(Label("Loop status").text, Is.EqualTo("PAUSED"));
            Poke("Loop record");
            Assert.That(_synth.BeatEnabled && _synth.LoopRecording);
            Poke("Loop undo");
            Assert.That(_synth.HasLoop && !_synth.LoopRecording);
            Assert.AreEqual("CLEAR LOOP", Label("Loop clear").text);
            Poke("Loop clear");
            Assert.That(!_synth.HasLoop && _synth.UndoClear);
            Assert.AreEqual("UNDO CLEAR", Label("Loop undo").text);
            Poke("Loop undo");
            Assert.That(_synth.HasLoop && !_synth.UndoClear);
        }

        [Test]
        public void CountInHasOneCancelTargetAndProtectsTheExistingTake()
        {
            _synth.ToggleLoopRecording();
            _synth.TriggerPad(4);
            _synth.ToggleLoopRecording();
            _synth.ToggleCountIn();
            Poke("Loop record");
            Assert.AreEqual("CANCEL", Label("Loop record").text);
            Assert.AreEqual("UNDO", Label("Loop undo").text);
            Poke("Loop clear");
            Poke("Loop undo");
            Assert.That(_synth.CountInBeats, Is.Positive);
            Poke("Loop record");
            Assert.That(_synth.HasLoop && !_synth.LoopRecording);
        }

        [Test]
        public void RayPinchCannotSlideToClearOrToggleTwice()
        {
            Tick(default, Aim("Loop record", false));
            Assert.That(_rig.RightOverPads && _rig.RightRayOnPads);
            Assert.That(_rig.Hint, Does.Contain("Record"));
            Tick(default, Aim("Loop record", true));
            _synth.TriggerPad(1);
            Tick(default, Aim("Loop record", true));
            Tick(default, Aim("Loop clear", true));
            Assert.That(_synth.LoopRecording);
            Tick(default, Aim("Loop record", false));
            Tick(default, Aim("Loop record", true));
            Assert.That(_synth.HasLoop);
            Tick(default, Aim("Loop clear", false));
            Tick(default, Aim("Loop clear", true));
            Assert.That(_synth.HasLoop, Is.False);
        }

        [Test]
        public void PushingThroughRecordCannotFinishTheTakeOnTheWayBack()
        {
            Poke("Loop record");
            Assert.That(_synth.LoopRecording);
            Tick(Point("Loop record", 0.06f));
            Assert.That(_rig.LeftOverPads, Is.False);
            Tick(Point("Loop record", 0.02f));
            Tick(Point("Loop record"));
            Assert.That(_synth.LoopRecording);
            Poke("Loop record");
            Assert.That(_synth.LoopRecording, Is.False);
        }

        [TestCase("Pad_KICK")]
        [TestCase("Pad_OCT")]
        public void ControllerBehindCurvedPadMustWithdrawBeforeStrikingAgain(string pad)
        {
            Tick(default, Controller(pad, 0.08f));
            Tick(default, Controller(pad, 0.02f));
            Assert.That(_rig.RightStrikeVelocity, Is.Zero, "approach from behind");
            Tick(default, Controller(pad, -0.025f));
            Tick(default, Controller(pad, 0f));
            Assert.That(_rig.RightStrikeVelocity, Is.Positive);
            for (int i = 0; i < 16; i++) Tick(default, Controller(pad, 0.06f));
            Tick(default, Controller(pad, 0.02f));
            Assert.That(_rig.RightStrikeVelocity, Is.Zero, "return after cooldown");
            Tick(default, Controller(pad, -0.025f));
            Tick(default, Controller(pad, 0f));
            Assert.That(_rig.RightStrikeVelocity, Is.Positive);
        }

        [Test]
        public void SlidingFromUndoAcrossTheGapDoesNotClearTheSavedLayer()
        {
            Poke("Loop record");
            _synth.TriggerPad(1);
            Poke("Loop record");
            Poke("Loop record");
            Poke("Loop undo");
            var gap = Point("Loop undo");
            gap.Position = Vector3.Lerp(gap.Position, Point("Loop clear").Position, 0.5f);
            Tick(gap);
            Assert.That(_rig.LeftOverPads, Is.False);
            Tick(Point("Loop clear"));
            Assert.That(_synth.HasLoop);
            Poke("Loop clear");
            Assert.That(_synth.HasLoop, Is.False);
        }

        [Test]
        public void PanelOwnershipScriptedInputAndNullSynthCannotStartATake()
        {
            var hover = Point("Loop record", -0.025f);
            var press = Point("Loop record");
            Tick(hover, hover);
            _rig.Tick(press, press, _synth, null, null, Dt, blockLeft: true, blockRight: true);
            Assert.That(_rig.LeftOverPads || _rig.RightOverPads || _synth.LoopRecording, Is.False);
            Tick(hover);
            _rig.Tick(press, default, _synth, null, null, Dt, allowInput: false);
            Tick(press);
            Assert.That(_synth.LoopRecording, Is.False);
            _rig.Tick(default, Aim("Loop record", true), null, null, null, Dt);
            Assert.That(_rig.RightOverPads || _rig.RightRayOnPads, Is.False);
        }

        [Test]
        public void DirectPadBeatsAnUnrelatedLoopRayAndReadoutIsNotAButton()
        {
            var tip = Aim("Loop record", false);
            tip.Position = Point("Pad_CLAP", -0.025f).Position;
            Tick(tip);
            tip.Position = Point("Pad_CLAP").Position;
            Tick(tip);
            Assert.That(_rig.LeftOverPads && !_rig.LeftRayOnPads);
            Assert.That(_rig.Hint, Does.Contain("clap"));
            Assert.That(_synth.LoopRecording, Is.False);
            Poke("Loop status");
            Assert.That(_rig.LeftOverPads, Is.False);
        }
    }
}
