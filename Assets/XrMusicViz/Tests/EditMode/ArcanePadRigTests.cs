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
            Poke("Loop clear");
            Assert.That(_synth.HasLoop || _synth.CanUndoLoop, Is.False);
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
