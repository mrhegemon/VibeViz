# Controls and gestures

The Unity player has 80 scenes. The browser player has 12 scenes and a separate immersive WebXR particle view. They use different gestures for changing what you see.

## Native headset

![Camera-aligned Unity preview of the headset controls](images/controls-preview.png)

The upper right shows the input detected on each side. A tracked hand takes precedence on that side, with an independently tracked controller as a fallback. The current scene and audio source sit above the controls. The three bars show bass, mids and treble. [Quest build 5](../releases.md) shows the exact Arcane Synth tempo and estimates the tempo for other inputs. The pad LEDs follow the last step triggered by the synth.

| Controls | What to do |
| --- | --- |
| Previous and Next | Step through the native scene collection. |
| ? | Select the question mark beside the title to show or hide the current scene description. It updates when the scene changes. |
| Palette and Backdrop | Cycle colors and surroundings. The smaller labels show the current choices. |
| Audio | Open the list and select the input you want. A check marks the active source. Use Back to cancel. Microphone and system capture can prompt for permission. |
| Feel | Cycle Calm, Normal and Live. Calm reduces flashing and disables beat bursts. |
| Pads and Beat | Open the eight drum and chord pads or start and stop the generated rhythm. These controls select Arcane Synth. |
| Recenter and Pin | Bring the controls and scene back, or lock the sculpture against accidental grabs. Recenter also unlocks the scene. |
| Hide and Privacy | Put the panel away or open the privacy policy in the browser. |

![Audio choices in a camera-aligned Unity preview](images/sources-preview.png)

The panel shows up to four inputs per page. Use the arrows on longer lists. **Open file** appears when a supported picker is available. The preview shows the choices on the capture host. On a headset, the available inputs depend on the platform.

Point at a button to see its hint, then pinch or pull a trigger. At close range, touch it and draw back before pressing again. A direct poke takes priority over the same hand’s ray. After tracking drops, open your fingers or release the trigger to re-arm.

**Controller vibration in Phase 7.** With **Pads** open, each live strike requests a pulse on the controller that played it. Close the deck to return to beat pulses. **Feel → Calm** turns vibration off in both modes. The [controller feedback](../VR-INSTRUMENTS.md#controller-feedback) still needs headset testing.

**Bring back the panel.** Hold your left palm toward your eyes for about 0.4 seconds. Turn away briefly to prepare for another summon. The controller Menu button also restores a hidden panel.

**Switch scenes.** Pinch with your right hand clear of the controls, sweep sideways at least 10 cm and release within half a second. A leftward swipe goes back. The right stick moves one scene per deflection. The left stick changes Feel.

**Play a note.** With Arcane Synth active, pinch and hold still in open space for about 0.3 seconds. Once the harp starts, move vertically for pitch and sideways for tone. A held note cannot turn into a scene change. Grab close to the sculpture instead to move it or use two hands to resize it.

## Native desktop and phone

Select the scene thumbnail or name to browse all 80 previews. A check marks the current scene and audio input. Play controls the synth beat or the current file. The speaker button restores the previous volume after mute. Phones use their hardware volume buttons. Open **Look** to adjust colors and intensity. **Help** opens **This scene**. Leave it open during Auto to follow the changes or select **Controls** to review the gestures.

![The Linux preview playing a four-bar loop](images/linux-looper.png)

Open **Audio → Synth pads** or press **K**. **Record** starts the beat and captures up to four bars. Press **L** to start or finish a take from the keyboard. Play the pads or drag across the Air Harp for pitch and up for brightness. See [overdubbing and undo](../VR-INSTRUMENTS.md#four-bar-looper).

![The Linux preview with an added kick on step 16 while a recorded loop plays](images/beat-editor.png)

In the [Phase 7 Linux preview](../releases.md), choose **Edit beat** on the deck or press **E** to open the [beat editor](../VR-INSTRUMENTS.md#beat-editor). On a phone the numbered ranges switch between groups of four or eight steps. Resizing or rotating keeps the last range you selected or the last step you edited in view. Short screens place play and pause in the header. **Pads** returns to the looper. The headset still uses the floating deck.

On a phone, tap the scene to hide or restore the dock. Drag to orbit and pinch to zoom outside AR. In creature scenes a drag touches the creatures. In AR, walk around or choose **Look → Recenter**. On desktop, hover for shortcut hints or see the [full keyboard list](../../README.md#controls).

## Browser and WebXR

Open **? Explain** before or during playback. On the web, the spectrum shows the scene’s 48 frequency bands. Try changing scenes to compare how each responds to the same music. Expand **What changes in WebXR?** before entering the immersive view.

Use **Open file**, **Play synth** or **Sources** on the first screen. A dropped file that needs a playback gesture stays available for one more tap. **O** opens Sources and **S** opens Scenes before or during playback. Tap the current track to switch inputs. Press Escape to return to the control that opened the panel.

![Browser source choices before playback](../media/web-sources.jpg)

The dock shows the selected scene and input. Choose **Pads** for the drum and chord deck. The compact toolbar uses **Color** and **Feel** to cycle settings. Open the menu at the top for the guide, theme and fullscreen when available. For the desktop harp, turn on **Air harp** or hold Shift while dragging.

In the immersive WebXR view, a quick left pinch or trigger selects the previous palette, and right selects the next one. Both strike a chord. With Arcane Synth, a tracked right hold starts the harp. Releasing, losing the pose or leaving the session ends the note.

## Test evidence and device checks

See the [screen review and test matrix](review.md) for current results. The panel images above are camera-aligned macOS Unity captures. See the [Quest 3 run](quest-3.md) for on-device panel images and the sleep and wake check. The [older device photos and simulator walkthroughs](index.md) predate this panel. The desktop player runs the button checks with virtual input. For portrait coverage, add `-uiHandheld -uiCaptureSize 390x844` to the development player's `-uiSelfTest` command. The browser tests simulate select events and pose loss. These checks cannot measure physical comfort or tracking accuracy.

On each target headset, record the OS and build, then verify the following.

1. Use each hand and each controller separately. Mix inputs if the runtime supports it. Cover one hand, then uncover it with fingers still pinched. Verify no action fires on return.
2. Poke once and slide sideways across a row. Check that only the first button fires. Repeat at a button boundary and with an aim ray pointed elsewhere.
3. Try a swipe in each direction, a stationary hold and a slow diagonal movement. Check that a sustained note never advances the scene. Interrupt a note with the system menu and confirm silence.
4. Reach all eight pads while seated, then standing. Grab and release the scene with either hand and with both. Verify Pin, Hide and palm recovery.
5. Check microphone denial and recovery, visual comfort in Calm, hand jitter, audio latency and frame timing. Report hardware results separately from simulator captures.
6. With Phase 7, compare slow and fast controller taps, then point and hold the trigger. Expect one pulse per accepted note on the correct side. Cross hands to reach opposite pads and switch one controller to hand tracking. Check that replay alone gives no pulse with **Pads** open. Close the deck to hear and feel the beat, then select **Calm**. Repeat after the system menu opens and closes.
