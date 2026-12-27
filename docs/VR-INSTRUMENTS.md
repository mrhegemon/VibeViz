# VR Musical Instruments, Beat Generators & Spatial Sound Pads

Design notes & implementation overview for playable music creation inside **Vibe Vision**, reviewed 26 Dec 2026.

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
- Zero-plugin, zero-allocation stereo PCM synthesizer running inside Unity (`OnAudioFilterRead`) and writing mono directly into Vibe Vision's `PcmRingBuffer` → `SpectrumAnalyzer` (all 80 scenes react with zero latency!).
- **16-Step Beat Generator:** 4 switchable groove presets (**House** 124 BPM, **Synthwave** 112 BPM, **Breakbeat** 130 BPM, **Ambient** 96 BPM) driving Kick, Snare, Hi-Hat, and Scale-locked Sub/Acid Bass.
- **8 Playable Sound Pads:**
  - Left 4 (warm amber-crimson runes): **KICK**, **SNARE**, **HAT**, **CLAP** (velocity-sensitive from hand/controller strike speed).
  - Right 4 (luminous teal-gold runes): **ROOT**, **3RD**, **5TH**, **OCT** lush detuned-saw & FM-shimmer triads locked to selectable scales (**A Minor Pentatonic**, **D Dorian**, **F Lydian**, **E Phrygian**).
- **Stereo Ping-Pong Delay Tail:** adds lush room-filling ambience to melodic chords and harp gestures.

### 2. Floating 3D Spatial Sound Pad Deck (`Assets/XrMusicViz/Runtime/App/Hands/ArcanePadRig.cs`)
- Anchors ergonomically in a **gentle curved semi-circle** directly below the World HUD (tilted toward the wrists to prevent shoulder fatigue).
- Supports direct fingertip and controller strikes, far aim and pinch, and desktop keys `1`–`8`. Press `K` for the deck, `J` for the beat or `Shift+J` to cycle grooves.
- Displays a live **16-step LED sequencer arc** along the top edge and fires expanding golden shockwave rings + ember bursts on every hit.

### 3. Hand and controller input

The native player samples the left and right sides independently. Each side uses tracked joints when available, then checks for a tracked controller. A steadier aim gets stronger smoothing than a fast motion. Pinching begins when the thumb and index tips are closer than 25 mm and releases at 35 mm, with valid device pinch signals considered separately.

- **Show the panel.** Hold your left palm toward your eyes for 420 ms. Turn it away for 160 ms before repeating. Losing a palm pose does not count as turning away.
- **Select.** Point and pinch or press a trigger. For a direct press, touch the button and withdraw by at least 12 mm. A nearby finger takes priority over a distant ray. Hovering shows what the control does.
- **Change scene.** Start a right pinch in open air, move at least 10 cm sideways and release within 500 ms. The panel shows a release cue once the motion qualifies. Each right-stick deflection also steps one scene.
- **Play the harp.** With Arcane Synth active, hold a right pinch steady in open air for 280 ms. Lift to raise pitch or move sideways to change the filter. Releasing a note leaves the scene in place.
- **Move or resize.** Grab near an unpinned sculpture. The second hand changes the grip to scaling without snapping the sculpture to a new center. Let go with one hand to continue moving it.

A pinch stays with its starting target until release. Interruption cancels a gesture. Test reach, latency and recovery on a physical headset before claiming tracking quality for that device.

## Four-bar looper

The native Unity player now has one loop per session. On a headset choose **Pads**. On a flat screen choose **Audio input → Synth pads** or press **K**. The deck switches to Arcane Synth.

1. Choose **Record** or press **L**. This also starts the beat if paused. Play any of the eight pads. Play the Air Harp with a steady right pinch on a headset or drag across the on-screen strip for pitch and up for brightness.
2. Listen as the loop repeats after four bars. **Finish** or **L** closes the take early and leaves the remaining steps empty. A second pass can start anywhere in the cycle.
3. Choose **Overdub** to add a layer while the existing pattern plays. **Undo** cancels a take in progress or removes the most recent completed layer. An empty take leaves the previous undo available. **Clear** removes the entire loop and its undo history.

### Timing and storage

The synth sounds live inputs immediately. The [loop](../Assets/XrMusicViz/Core/PerformanceLoop.cs) stores events on the next sixteenth note, with 16 steps per bar. A pad can play once per step at the most recent recorded velocity. Different pads can share a step. The harp has one voice. Your live gesture takes priority, and a new harp pass replaces only the steps you play. The clock follows groove changes and advances inside the audio callback.

Closing the deck leaves playback running. Pausing the beat or switching sources finishes the take and freezes the loop. Returning to the synth resumes it. The loop contains pad and harp settings in memory only. It disappears on exit and stays separate from browser sets, files and microphone audio.

## Remaining instrument roadmap

1. Add an optional four-row, 16-step editor for kick, snare, hi-hat and bass.
2. Test controller haptics based on strike velocity and allow players to place pads on detected surfaces.
3. Explore optional BLE-MIDI and network OSC output for external instruments.
