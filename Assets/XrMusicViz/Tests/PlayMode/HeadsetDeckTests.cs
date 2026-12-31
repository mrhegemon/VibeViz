#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using XrMusicViz.App;
using XrMusicViz.App.Hands;
using XrMusicViz.Audio;
using XrMusicViz.Core;
using Action = XrMusicViz.App.Hands.WorldSpaceHud.Action;
using Tip = XrMusicViz.App.Hands.HandsPointer.TipState;

namespace XrMusicViz.Tests
{
    public sealed class HeadsetDeckTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        bool _previous;

        [SetUp]
        public void IsolateSettings()
        {
            _previous = UserSettings.Disabled;
            UserSettings.Disabled = true;
        }

        [TearDown]
        public void RestoreSettings() => UserSettings.Disabled = _previous;

        [UnityTest]
        public IEnumerator RightPalmReopensDeckAndMenuActionsReachLiveSceneAndSynth()
        {
            var cameraObject = new GameObject("Deck test camera") { tag = "MainCamera" };
            cameraObject.AddComponent<Camera>();
            var root = new GameObject("Deck test");
            try
            {
                var app = root.AddComponent<MusicVizApp>();
                yield return null;
                object Field(string name) => typeof(MusicVizApp).GetField(name, Private).GetValue(app);
                var hud = (WorldSpaceHud)Field("_worldHud");
                var pointer = (HandsPointer)Field("_handsPointer");
                var synth = (ArcaneSynthInput)Field("_arcaneSynth");
                var head = Camera.main;
                var tick = typeof(MusicVizApp).GetMethod("TickHandsUx", Private);
                var select = typeof(MusicVizApp).GetMethod("SelectHeadsetCell", Private);
                void Frame(Tip tip)
                {
                    pointer.SetVirtualOverride(true, default, tip);
                    tick.Invoke(app, new object[] { head, 1f / 72f });
                }
                void Open(Action action)
                {
                    var point = hud.GetButtonWorldPosition(action);
                    var tip = new Tip { Tracked = true, IsHand = true, Position = point - hud.Root.forward * .03f };
                    Frame(tip);
                    tip.Position = point;
                    Frame(tip);
                    Frame(default);
                }
                void Cell(int slot) => select.Invoke(app, new object[] { slot });
                string Page() => Field("_headsetPage").ToString();

                hud.SetVisible(true);
                hud.SetUserHidden(true);
                var palm = new Tip
                {
                    Tracked = true, IsHand = true, Position = head.transform.position + Vector3.forward * .4f,
                    PalmPosition = head.transform.position + Vector3.forward * .36f, PalmNormal = Vector3.back
                };
                for (int i = 0; i < 60; i++) Frame(palm);
                Assert.IsTrue(hud.Visible);
                Frame(default);
                Open(Action.OpenScenes);
                Assert.AreEqual("Groups", Page());
                Cell(9); // Mark current scene.
                Cell(6);
                Assert.AreEqual("Gallery", Page());
                CollectionAssert.AreEqual(new[] { (int)Field("_visualIndex") }, (IList)Field("_galleryItems"));
                Cell(0);
                Assert.AreEqual("Home", Page());

                Open(Action.CycleSource);
                Assert.AreEqual("Audio", Page());
                Cell(4);
                Assert.AreEqual("Performance", Page());
                Cell(4);
                float level = (float)Field("_volume");
                Cell(8);
                Assert.AreEqual(0f, Field("_volume"));
                Cell(8);
                Assert.AreEqual(level, Field("_volume"));
                Cell(0); // Save an initial copy without confirmation.
                var saved = synth.Pattern;
                synth.ToggleStep(BeatPattern.Kick, 0);
                Cell(1);
                Assert.AreNotEqual(saved, synth.Pattern, "First tap must not replace live edits");
                Cell(1);
                Assert.AreEqual(saved, synth.Pattern, "Second tap confirms load");
                Cell(9);
                Cell(8);
                Assert.AreEqual("Beats", Page());
                Cell(8); // Snare
                Cell(9); // Steps 9–16
                Cell(7);
                Assert.AreEqual(saved.Toggle(BeatPattern.Snare, 15), synth.Pattern);

                hud.SetUserHidden(true);
                Frame(default);
                Assert.AreEqual("Home", Page());
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(cameraObject);
            }
            yield return null;
        }
    }
}
#endif
