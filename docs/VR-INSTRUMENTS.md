# VR Musical Instruments, Beat Generators & Spatial Sound Pads

Design notes & implementation overview for playable music creation inside **Vibe Vision**, reviewed 28 Dec 2026.

## Why add playable instruments to a music visualizer?

Most XR visualizers are passive receivers (mic, local files, or radio). Adding lightweight, low-latency spatial instruments turns Vibe Vision from a passive light show into a **tactile audiovisual sanctuary** where every drum strike, chord pad, and mid-air arcane gesture immediately sculpts all 80 3D visualizations around you.

## Prior art & VR ergonomics benchmark

| App | Platform | What works brilliantly | Ergonomic lesson for Vibe Vision |
|---|---|---|---|
| **Virtuoso** | Quest / PCVR | Floating scale-locked pads (`Empads`), mid-air harp (`Oorgan`), waist-height curved instruments, built-in looper | Quantize every harmonic instrument to a musical scale so beginners never play a wrong note; curve pads around the body at relaxed forearm height. |
| **Paradiddle** | Quest / PCVR | Velocity-sensitive spatial drum kits, mixed-reality passthrough placement | Map fingertip/controller speed at impact to strike velocity and visual shockwave energy; keep strike cooldowns crisp (~140 ms) to avoid double triggers without losing rolls. |
| **PatchWorld / SynthVR** | Quest | Modular spatial synthesis & visual audio feedback right on the instrument | Make every pad visibly pulse, depress, and emit an expanding rune ring so hand-tracking users get clear visual confirmation even without controller haptics. |
| **Tribe XR / Electronauts** | Quest | Beat-quantized groove generators where users jam over an always-in-time rhythm | Ship built-in 16-step groove presets (`House`, `Synthwave`, `Breakbeat`, `Ambient`) so the room is musically alive the instant you open **Pads** or tap **Beat**. |

## What ships now in Vibe Vision

### 1. Real-Time Procedural DSP (`Assets/XrMusicViz/Runtime/Audio/ArcaneSynthInput.cs`)
- Zero-plugin, zero-allocation stereo PCM synthesizer running inside Unity (`OnAudioFilterRead`) and writing mono directly into Vibe Vision's `PcmRingBuffer` → `SpectrumAnalyzer` for the 80 native scenes.
- **16-Step Beat Generator:** 4 switchable groove presets (**House** 124 BPM, **Synthwave** 112 BPM, **Breakbeat** 130 BPM, **Ambient** 96 BPM) driving Kick, Snare, Hi-Hat, and Scale-locked Sub/Acid Bass.
- **8 Playable Sound Pads:**
  - Left 4 (amber): **KICK**, **SNARE**, **HAT**, **CLAP** (velocity-sensitive from hand/controller strike speed).
  - Right 4 (blue): **ROOT**, **3RD**, **5TH**, **OCT** lush detuned-saw & FM-shimmer triads locked to selectable scales (**A Minor Pentatonic**, **D Dorian**, **F Lydian**, **E Phrygian**).
- **Stereo Ping-Pong Delay Tail:** adds lush room-filling ambience to melodic chords and harp gestures.

### 2. Floating 3D Spatial Sound Pad Deck (`Assets/XrMusicViz/Runtime/App/Hands/ArcanePadRig.cs`)
- The pads form an arc below the floating controls. Select **Pads** to open or close the deck. Each pad has a separate touch and ray target. The gap between two pads should play no sound. Check the reach of the outer pads while seated and standing on each headset.
- Supports direct fingertip and controller strikes, far aim and pinch, and desktop keys `1`–`8`. Press `K` for the deck, `J` for the beat or `Shift+J` to cycle grooves.
- Displays a live **16-step LED sequencer arc** along the top edge and fires expanding golden shockwave rings + ember bursts on every hit.

[![Eight sound pads and the Unity panel in a scripted capture](assets/vr-synth-pads.png)](media/vr-synth-pads.mp4)

[Watch the scripted Unity demonstration](media/vr-synth-pads.mp4) · 14 seconds · Contains flashing lights

### 3. Hand and controller input

The native player samples the left and right sides independently. Each side uses tracked joints when available, then checks for a tracked controller. A steadier aim gets stronger smoothing than a fast motion. Pinching begins when the thumb and index tips are closer than 25 mm and releases at 35 mm, with valid device pinch signals considered separately.

- **Show the panel.** Hold either open palm toward your eyes for 420 ms. Turn it away for 160 ms before repeating. Losing a palm pose does not count as turning away.
- **Select.** Point and pinch or press a trigger. For a direct press, touch the button and withdraw by at least 12 mm. A nearby finger takes priority over a distant ray. Hovering shows what the control does.
- **Change scene.** Start a pinch in open air with your selected air hand (right by default), move at least 10 cm sideways and release within 500 ms. The panel shows a release cue once the motion qualifies. Each right-stick deflection also steps one scene.
- **Play the harp.** With Arcane Synth active, hold a right pinch steady in open air for 280 ms. Lift to raise pitch or move sideways to change the filter. Releasing a note leaves the scene in place.
- **Move or resize.** Grab near an unpinned sculpture. The second hand changes the grip to scaling without snapping the sculpture to a new center. Let go with one hand to continue moving it.

A pinch stays with its starting target until release. Interruption cancels a gesture. Test reach, latency and recovery on a physical headset before claiming tracking quality for that device.

## Four-bar looper

The current native player has one active loop and a separate saved copy. On a headset choose **Pads**. On a flat screen choose **Pads** in the dock, **Audio → Synth pads** or press **K**. The deck switches to Arcane Synth.

1. Choose **Record** or press **L**. This also starts the beat if paused. Play any of the eight pads. Play the Air Harp with a steady pinch with the selected air hand on a headset or drag across the on-screen strip for pitch and up for brightness.
2. Listen as the loop repeats after four bars. **Finish** or **L** closes the take early and leaves the remaining steps empty. A second pass can start anywhere in the cycle.
3. Choose **Overdub** to add a layer while the existing pattern plays. **Undo** cancels a take in progress or removes the most recent completed layer. An empty take leaves the previous undo available. **Clear loop** empties the deck without changing the beat. Use **Undo clear** before starting a new layer to restore your loop.

### Timing and storage

The synth sounds live inputs immediately. The [loop](../Assets/XrMusicViz/Core/PerformanceLoop.cs) stores events on the next sixteenth note, with 16 steps per bar. A pad can play once per step at the most recent recorded velocity. Different pads can share a step. The harp has one voice. Your live gesture takes priority, and a new harp pass replaces only the steps you play. The clock follows groove changes and advances inside the audio callback.

Closing the deck leaves playback running. Pausing the beat or switching sources finishes the take and freezes the loop. Returning to the synth resumes it. Quest build 7 and the Linux preview automatically save the current synth performance on the device. Choose **Save & timing** on the deck or **Audio → Perform** on the headset to save a separate copy, enable the metronome or count four beats before recording. Confirm a load or overwrite by selecting it again within four seconds. Finish recording first. A save includes the merged pad and harp performance, all four patterns and synth settings. Undo history lasts only for this session. Browser sets, imported tracks and live audio remain separate.

If the picture arrives before the sound, increase visual delay in **Audio** or headset **Setup → Sync** in 25 ms steps. This delays analysis and step indicators while leaving live input and the audio clock alone. If the picture already lags, use zero. Test with the speakers or headphones you intend to play through.

## Beat editor

The on-screen editor changes the repeating one-bar backing beat. The four-bar looper records your performance separately. Both follow the same audio clock, even if recording started partway through a bar.

1. Open **Pads → Edit beat** or press **E**. Tap a cell in the kick, snare, hi-hat or bass row. A filled cell with a dark dot plays when the white marker reaches its column. The bass row follows the groove’s existing pitch sequence.
2. On a narrower screen, use the numbered ranges to choose a group of steps. The underline tracks playback across groups. Resizing or rotating keeps the last selected range or edited step in view. You can pause to edit or make changes live. A hit takes effect the next time its step comes around.
3. Select the groove name to cycle through the four presets and start the beat. Each groove has its own editable copy. **Clear beat** empties the current grid. **Reset to preset** brings back the original pattern. Neither action affects the four-bar loop or its undo history.
4. Select **Pads** or press **K** to go back to the deck and play over your beat. Closing the sheet leaves playback alone. The current builds keep these edits with your performance.

Use arrows and Space on the keyboard to move and toggle cells. On a headset, choose **Audio → Edit beat**. **Lane** changes instruments and **Show** switches between steps 1–8 and 9–16.

The [pattern](../Assets/XrMusicViz/Core/BeatPattern.cs) stores 64 switches in a single value. The [synth](../Assets/XrMusicViz/Runtime/Audio/ArcaneSynthInput.cs) applies edits between audio callbacks. At zero visual delay, the editor marker and the pad LEDs on Quest show the last step triggered by the synth. Actual speaker and display timing depend on the device.

In the [Linux preview with shareable beats](releases.md#linux-shareable-beats), press **Ctrl+V** to preview a browser beat on its own. Your four-bar loop stays separate. [Remix and send back the bar](../README.md#remix-a-browser-beat-on-linux) without replacing your saved performance.

## Controller feedback

In [Quest 3 build 7](releases.md), open **Pads** and try a gentle tap, then a faster strike. The [pad rig](../Assets/XrMusicViz/Runtime/App/Hands/ArcanePadRig.cs) uses the same velocity for the note and its [controller pulse](../Assets/XrMusicViz/Runtime/App/Hands/ControllerHaptics.cs). A distant trigger press also works. Holding the trigger or touching the same pad during its 140 ms cooldown cannot repeat the pulse. If both controllers hit the same pad on the same frame, the left controller supplies the velocity and receives the pulse request.

With the deck open, only live pad hits request vibration. A tracked hand can play without vibrating a controller on that side. The backing beat, loop playback, harp and transport controls stay quiet on both controllers. Close the deck to return to beat pulses. Choose **Feel → Calm** to turn off both forms of vibration.

The app requests amplitudes from 0.16 to 0.72 and durations from 18 to 40 ms. These are starting values for headset testing. Physical strength, timing and support still need verification on a headset.

## Remaining instrument roadmap

1. Check the pads, controller pulses and playback marker on a physical headset before expanding the editing surface. Follow the [device checklist](ui/current.md#test-evidence-and-device-checks).
2. Test real-surface pad placement with explicit player choice, space for the curved deck and loop controls, and a way back to the floating deck if tracking fails.
3. Explore optional BLE-MIDI and network OSC output for external instruments.
