# Controls and gestures

The Unity player has 80 scenes. The browser player has 12 scenes and a separate immersive WebXR particle view. They use different gestures for changing what you see.

The instructions below cover [Quest 3 build 7 and the Linux preview with shareable beats](../releases.md). The first two captures show the release panel. The newer screenshots below show the merged browser and Unity controls. See [capture notes](#capture-notes) for the differences.

## Native headset

![Camera-aligned Unity preview of the headset controls](images/controls-build7.png)

The upper right shows the input detected on each side. A tracked hand takes precedence on that side, with an independently tracked controller as a fallback. The current scene and audio source sit above the controls. The three bars show bass, mids and treble. The panel shows the exact Arcane Synth tempo and estimates the tempo for other inputs. The pad LEDs follow the last step triggered by the synth.

| Controls | What to do |
| --- | --- |
| Previous and Next | Step through the native scene collection. |
| ? | Select the question mark beside the title to show or hide the current scene description. It updates when the scene changes. |
| Palette and Backdrop | Cycle colors and surroundings. The smaller labels show the current choices. |
| Scenes | Browse groups or all 80 thumbnails. Mark the current scene as a favorite, open Favorites or revisit the last 12 under Recent. |
| Audio | The active input reads Selected. Pick an input or choose Done to go back. Only a deliberate choice should request microphone or capture permission. Compatible systems also offer File. |
| Audio → Perform | Adjust playback volume, mute, enable a metronome or count-in and save or load a performance. Confirm a load or overwrite within four seconds. |
| Audio → Edit beat | Choose a lane and toggle steps. Use Show to switch between the first and second eight steps. |
| Setup | Adjust distance, drop, tilt, size, swipe distance, pointer smoothing and air hand. Stats reports FPS and p95 frame time. Sync adjusts visual delay. |
| Feel | Cycle Calm, Normal and Live. Calm reduces flashing and disables beat bursts. |
| Pads and Beat | Open the eight drum and chord pads or start and stop the generated rhythm. These controls select Arcane Synth. |
| Recenter and Pin | Bring the controls and scene back, or lock the sculpture against accidental grabs. Recenter also unlocks the scene. |
| Hide and Privacy | Put the panel away or open the privacy policy in the browser. |

![Eight scene thumbnails with groups and page navigation in the headset panel](images/gallery-build7.png)

![Native Setup panel for reach, swipe distance, pointer smoothing and sync](images/xr-setup.png)

Start with **Distance** and **Drop**. Reach for a corner without leaning forward. If short movements change scenes accidentally, increase **Swipe**. If they do nothing, try a shorter distance. Only adjust **Sync** when the picture leads the sound.

![Headset performance page with Save copy, Load copy, metronome and count-in](images/xr-performance.png)

Open [the lane editor](images/xr-beats.png) to change the backing beat. [View all eight pads](images/headset-pads.png) to record a layer. The file option depends on the headset’s installed picker.

Point at a button to see its hint, then pinch or pull a trigger. At close range, touch it and draw back before pressing again. A direct poke takes priority over the same hand’s ray. After tracking drops, open your fingers or release the trigger to re-arm.

**Controller vibration.** With **Pads** open, each live strike requests a pulse on the controller that played it. Close the deck to return to beat pulses. **Feel → Calm** turns vibration off in both modes. The [controller feedback](../VR-INSTRUMENTS.md#controller-feedback) still needs headset testing.

**Bring back the panel.** Hold either open palm toward your eyes for about 0.4 seconds. Turn away briefly to prepare for another summon. The controller Menu button also restores a hidden panel. On a controller without Menu, release Select or the trigger and hold again for 0.6 seconds.

**Switch scenes.** Pinch with the selected air hand (right by default) clear of the controls, sweep sideways at least 10 cm by default and release within half a second. A leftward swipe goes back. The right stick moves one scene per deflection. The left stick changes Feel.

**Play a note.** With Arcane Synth active, pinch and hold still in open space for about 0.3 seconds. Once the harp starts, move vertically for pitch and sideways for tone. A held note cannot turn into a scene change. Grab close to the sculpture instead to move it or use two hands to resize it.

## Native desktop and phone

![Linux development player ready to record a four-bar loop over Mobius Ridge](images/linux-pads.png)

Open **Pads** in the dock, choose **Audio → Synth pads** or press **K**. **Record** starts the beat and captures up to four bars. Press **L** to start or finish a take from the keyboard. Play the pads or drag across the Air Harp for pitch and up for brightness. See [overdubbing and undo](../VR-INSTRUMENTS.md#four-bar-looper).

![The desktop beat editor showing the 16 steps of the Synthwave preset](images/linux-grid.png)

In the [Linux preview](../releases.md#linux-shareable-beats), choose **Edit beat** on the deck or press **E** to open the [beat editor](../VR-INSTRUMENTS.md#beat-editor). On a phone the numbered ranges switch between groups of four or eight steps. Resizing or rotating keeps the last range you selected or the last step you edited in view. Short screens place play and pause in the header. **Pads** returns to the looper. Quest build 7 also offers a lane editor.

![The Linux editor playing a shared beat with a new snare hit on step 16](images/linux-beat-remix.png)

**Remix a browser beat.** Copy a link from **Beats** in the browser. Press **Ctrl+V** in the Linux player to open it paused, then **J** to listen. Edit a step and choose **Copy remix** to reply. **Original** restores the incoming beat. Press **Esc** to return to your own session or choose **Keep beat** and confirm **Replace beat?** to update your autosave. [Try both versions](../../README.md#remix-a-browser-beat-on-linux).

Select the scene thumbnail or name to browse all 80 previews. A check marks the current scene and audio input. Play controls the synth beat or the current file. The speaker button restores the previous volume after mute. The Audio sheet also has a volume slider and visual delay. If the visuals arrive before the sound, increase the delay in 25 ms steps. Choose zero if the picture lags. Open **Look** to adjust colors and intensity. The question mark opens **This scene**. Leave it open during Auto to follow the changes or select **Controls** to review the gestures.

Use **Ctrl+F** to search the gallery, **Tab** and **Shift+Tab** to move through visible controls and **Escape** to close a panel. Use arrows and Space in the step grid. Open **Pads → Save & timing** to try recording aids and keep a manual copy. **Undo clear** restores the previous loop during this session. See [timing and storage](../VR-INSTRUMENTS.md#timing-and-storage).

![Explain beside Mobius Ridge in the landscape phone preview](images/phone-explain.png)

[Portrait dock](images/phone-laser.png) · [Landscape beat editor](images/phone-grid.png)

On a phone, use **Mute** in the dock or the hardware volume buttons. Tap the scene to hide or restore the dock. Drag to orbit and pinch to zoom outside AR. In creature scenes a drag touches the creatures. In AR, walk around or choose **Look → Recenter**. On desktop, hover for shortcut hints or see the [full keyboard list](../../README.md#controls).

## Browser and WebXR

[Try the launch set](https://lab.liambroza.com/VibeViz/play.html?scene=pulsar&palette=aurora&feel=calm&groove=synthwave) on a phone or computer. Tap **Play synth**, open **Pads** and compare **Root** with **5th**.

Select **Beats**, choose **Pads → Edit beat** or press **E** to [remix one bar](../guide.html#beats). On a phone, choose a lane and tap any of the 16 steps. On a wide screen, use the four rows. Use the arrows to move between steps and Space to toggle a hit. **Play beat** switches to Arcane Synth. Each groove keeps its pattern in this tab until you reload. **Clear** empties all four rows. **Undo** reverses an edit. **Reset** restores the groove preset.

**Copy link** in Beats includes the pattern, scale, scene, palette, intensity and groove. A beat link opens the editor silently. Change a hit and send a new link back using **Share** where available or paste it into a reply. **Original** restores the received beat. Use **Sets → Save set** to keep a named copy. Links omit the name, audio and live pad and harp performances.

[Phone start](../media/web-pulsar-phone.jpg) · [Desktop pads](../media/web-pulsar.jpg) · [Saved sets](../media/web-sets.jpg) · [Explain Mode](../media/web-explain.jpg)

Open **? Explain** before or during playback. On the web, the spectrum shows the scene’s 48 frequency bands. Try changing scenes to compare how each responds to the same music. Expand **What changes in WebXR?** before entering the immersive view.

Use **Open file**, **Play synth** or **Sources** on the first screen. A dropped file that needs a playback gesture stays available for one more tap. **O** opens Sources and **S** opens Scenes before or during playback. Tap the current track to switch inputs. Press Escape to return to the control that opened the panel.

![Browser source choices before playback](../media/web-sources.jpg)

The dock shows the selected scene and input. Choose **Pads** for the drum and chord deck. The compact toolbar uses **Color** and **Feel** to cycle settings. Open the menu at the top for the guide, theme and fullscreen when available. For the desktop harp, turn on **Air harp** or hold Shift while dragging.

Select **WebXR** for a [preview of the controls](../media/web-xr.jpg). In the headset, aim and pinch or press a trigger to use Help, Play or Pause and Exit VR. Away from the controls, a quick left pinch or trigger selects the previous palette, and right selects the next one. Both strike a chord. With Arcane Synth, a tracked right hold starts the harp. Releasing, losing the pose or leaving the session ends the note.

## Test evidence and device checks

Start with the [five-minute Quest 3 check](../../tools/quest/README.md#five-minute-check) for build 7. It includes the install and version checks and the expected result of opening the Quest menu during a take.

The [December 28 review](review.md) and [Quest 3 device check](quest-3.md) cover a different diagnostic build. That build regained focus after sleep and wake on an unworn headset. Record the headset model, OS version and app build. Run these checks while wearing the headset with build 7 installed.

1. Use each hand and each controller separately. Mix inputs if the runtime supports it. Cover one hand, then uncover it with fingers still pinched. Verify no action fires on return.
2. Poke once and slide sideways across a row. Check that only the first button fires. Repeat at a button boundary and with an aim ray pointed elsewhere.
3. Try a swipe in each direction, a stationary hold and a slow diagonal movement. Check that a sustained note never advances the scene. Interrupt a note with the system menu and confirm silence.
4. Reach all eight pads while seated, then standing. Grab and release the scene with either hand and with both. Verify Pin, Hide and palm recovery.
5. Check microphone denial and recovery, visual comfort in Calm, hand jitter, audio latency and frame timing. Report hardware results separately from simulator captures.
6. Compare slow and fast controller taps, then point and hold the trigger. Expect one pulse per accepted note on the correct side. Cross hands to reach opposite pads and switch one controller to hand tracking. Check that replay alone gives no pulse with **Pads** open. Close the deck to hear and feel the beat, then select **Calm**. Repeat after the system menu opens and closes.

## Capture notes

- The browser screenshots use the [local Chromium capture script](../../tools/web/capture-controls.cjs). The phone viewport is emulated. The WebXR image is the entry dialog before an immersive session. The four names in the Sets dialog are examples created for the capture.
- [Controls](images/controls-build7.png) and [Gallery](images/gallery-build7.png) are Unity previews from the [build 7 source](https://github.com/mrhegemon/VibeViz/tree/quest-build-7). The [older looper](images/linux-looper.png) and [edited beat](images/beat-editor.png) preserve the Phase 7 layout.
- The [local beat grid](images/linux-grid.png) and [incoming remix](images/linux-beat-remix.png) show the [packaged Linux preview](../releases.md#linux-shareable-beats) at 1280 × 800.
- The remaining native views use [the merged source](https://github.com/mrhegemon/VibeViz/tree/0c60a5531c01e5320b95787e11da1debd3b852a4) in a Unity 6000.7.1f1 Linux development build. The dock is 1440 × 900, the instruments 1280 × 800 and the simulated phone views 430 × 932 and 844 × 390. Quest build 7 and the older Phase 9 Linux preview predate the merged styling and landscape changes.
- The capture copy used the steady camera and the panel camera to keep menus framed. It stopped before switching audio inputs. Screens ran on a virtual display with software rendering and muted output. These images show placement and labels. They cannot establish tracking quality, physical reach, real-world room placement or speaker latency.
