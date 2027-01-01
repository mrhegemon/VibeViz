# Vibe Vision

![Vibe Vision — See your sound](docs/media/vibe-vision.jpg)

**[Explore the site](https://lab.liambroza.com/VibeViz/) · [Play in the browser](https://lab.liambroza.com/VibeViz/play.html) · [Quest 3 and Linux downloads](https://lab.liambroza.com/VibeViz/#downloads) · [Project review and roadmap](docs/NEXT.md)**

**[Play a mountain range](https://lab.liambroza.com/VibeViz/play.html?scene=pulsar&palette=aurora&feel=calm&groove=synthwave)** on your phone or computer. Choose **Play synth → Pads** and tap **Root**, then **5th**. Follow the peaks of your chord as they drift through Pulsar Ridge. The link opens silently in Calm mode. Some scenes still flash.

| Where to start | What you can do |
| --- | --- |
| [Phone or desktop browser](https://lab.liambroza.com/VibeViz/play.html) | Play 12 scenes, open a local file or try the synth. Edit a 16-step beat and send a friend a remix link. |
| [Linux x86-64](docs/releases.md#linux-shareable-beats) | Remix a browser beat and send back a link. Explore 80 scenes and record a four-bar performance on this device. |
| [Quest 3 build 7](tools/quest/README.md) | Sideload the APK for the native gallery, adjustable panel and spatial pads. This build still needs a worn-headset test. |
| [WebXR](docs/ui/current.md#browser-and-webxr) | Enter one immersive Particle Chandelier scene from a compatible headset browser. The browser’s audio and palette carry over. |
| [Other native targets](docs/BUILDING.md) | Build the Unity project for other desktops, phones and headsets. Availability and hardware checks vary by target. |

[See the controls](docs/compare.html) · [What to build next](docs/NEXT.md#what-to-build-next) · [Launch copy and screenshots](docs/marketing/LAUNCH.md)

## Browser quick start

The [player](https://lab.liambroza.com/VibeViz/play.html) opens silently. Choose how to start.

| Control | What happens |
| --- | --- |
| **Open file** | Pick a track on this device. You can also drop a file on the canvas. If the browser requires another tap, choose **Play** to use the same file. |
| **Play synth** | Start Arcane Synth. Open **Pads** or press **1–8** to play drums and chords. |
| **Sources** or **O** | Choose the microphone, a radio station, a direct stream URL, a file or the synth. During playback, the track name also opens Sources. |

Local files and microphone audio stay on the device. Pause to stop the microphone. Radio connects to the selected station. If a station blocks analysis, the player uses demo motion and disables EQ.

![Browser player with Mobius Ridge and the two-row desktop dock](docs/media/web-desktop.jpg)

[Phone view](docs/media/web-phone.jpg) · [Explain Mode](docs/media/web-explain.jpg) · [Saved sets](docs/media/web-sets.jpg) · [WebXR entry](docs/media/web-xr.jpg)

- **Browse** by selecting the scene name or pressing **S**, even before starting audio. Drag to orbit. Scroll to zoom. Some scenes flash. Choose **Calm** to soften their response.
- **Explain** or **?** shows how the scene responds to the music, with a live 48-band spectrum. Try the arrows to compare two scenes.
- **Beats** or **E** opens a [one-bar editor](docs/guide.html#beats). Choose **Play beat**, select **Kick** on a phone and tap step **16**. Send the result with **Share** or **Copy link**. A friend can open it silently, change a snare hit and send back a new link. **Original** restores the received beat.
- **Sets** or **B** previews a scene, palette, intensity and synth groove. Choose **Apply** to keep your changes or **Cancel** to undo the preview. **Save set** keeps a named copy in this browser. Saving or sharing a custom beat includes its pattern and scale. Links omit names, audio and live pad or harp performances. [Sharing guide](docs/guide.html#sets)
- **WebXR** explains the separate particle view before you enter VR. Aim at Help, Play, Pause or Exit VR and pinch or pull the trigger. Away from the controls, tap a trigger or pinch to play a chord and change palette. Left goes back, right goes forward. With Arcane Synth, hold right for about 0.3 seconds and move vertically to play the harp.

Run `python3 -m http.server 4317 --bind 127.0.0.1 --directory docs` and visit [localhost](http://127.0.0.1:4317/) for a local preview. See the [player guide](docs/guide.html), [screen review](docs/ui/review.md) and [web checks and media capture](tools/web/README.md).

## Watch the controls

| Video | What you’ll see |
| --- | --- |
| [Player and headset tour](docs/media/vision-reel.mp4) · 21.43 s | A local file, a scene change and the native Unity panel with scripted input |
| [Phone layout](docs/media/vision-portrait.mp4) · 10.70 s | The browser at 360 × 640, captured at double resolution |
| [Hand controls](docs/media/hand-controls.mp4) · 12 s | Scripted Unity interaction with the panel and scene |
| [Sound pads](docs/media/vr-synth-pads.mp4) · 14 s | Scripted Unity preview of the eight-pad deck, sequencer and Air Harp |

All four cuts use the project’s Arcane Synth audio. The scripted Unity clips show an earlier layout. They contain flashing lights.

## Native Unity app

[Quest 3 build 7 APK](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-7/VibeVision-Quest3-Controls-v7-DebugSigned.apk) · [Linux x86-64 preview with shareable beats](https://github.com/mrhegemon/VibeViz/releases/download/linux-beat-links/VibeVision-BeatLinks-Linux-x86_64.tar.gz) · [Installation and SHA-256 checksums](docs/releases.md)

Both builds restore your latest synth performance, keep a separate saved copy and offer **Undo clear** for the four-bar looper. Select **?** beside the scene title to see how each of the 80 scenes reacts to sound. Quest build 7 adds a thumbnail gallery, adjustable gestures and beat editing. The APK is debug-signed for sideloading and still needs testing on a headset. The Linux preview adds [beat links](#remix-a-browser-beat-on-linux) alongside keyboard navigation, local file selection and visual delay controls.

The [controls guide](docs/ui/current.md) covers both downloads. The images below show the merged Unity development player on Linux. The phone layout is simulated and the headset instrument is shown through a flat camera.

![Phosphor Chandelier above the Linux player dock with scene, audio, volume and instrument controls](docs/ui/images/linux-dock.png)

Choose **Audio** beside Play to select an input. **Look** changes the palette, backdrop and intensity. Use **Ctrl+F** to search the scene gallery. Press **K** for pads or **E** for the grid.

![Eight native headset pads and four-bar recording controls in a flat Unity preview](docs/ui/images/headset-pads.png)

[Portrait layout](docs/ui/images/phone-laser.png) · [Landscape beat editor](docs/ui/images/phone-grid.png) · [Headset setup](docs/ui/images/xr-setup.png) · [Save and timing controls](docs/ui/images/xr-performance.png)

The [SwiftUI and RealityKit prototype](visionOS/Phosphor/README.md) has its own room controls and bundled demo. It runs separately from the Unity app.

<details>
<summary>Earlier Meta XR Simulator recordings and scene gallery</summary>

![Hand mandalas and braided two-hand scaling tether over Mobius Ridge](docs/assets/arcane-tether.png)

### Feature Videos (Meta XR Simulator, 30 fps with live Arcane Synth audio)

| Video | Format | Highlights |
|---|---|---|
| [Main Dynamic Trailer](docs/media/quest-sim-reel.mp4) (`22 s`) | 16:9 `1280×720` | Natural camera orbit across 6 scenes, World HUD pokes, Eldritch hand mandalas, Sound Pads, two-hand tether & Air Harp |
| [Arcane Hands & World UI](docs/media/arcane-hands-ui.mp4) (`12 s`) | 16:9 `1280×720` | Left palm-up HUD summon bloom, curved golden casting rays, pinch-flick scene cast & braided two-hand scaling tether |
| [Pulsr-Inspired 3D Scenes Showcase](docs/media/pulsr-scenes.mp4) (`15 s`) | 16:9 `1280×720` | Full-bleed beauty orbit of all 6 Pulsr scenes (`Pulsar Ridge`, `Mobius Ridge`, `Vinyl Grooves`, `Radar Sweep`, `Spectral Totem`, `Wave Ducks`) |
| [Portrait Mobile Store Preview](docs/media/store-portrait-preview.mp4) (`12 s`) | 9:16 `720×1280` | Vertical Apple App Store & Google Play preview across 4 scenes |

![Scenes](docs/media/scenes.jpg)

![Scene browser](docs/media/ui-browser.jpg)

</details>

## Unity quick start

1. Open the project in Unity **6000.3.14f1** (Unity 6.3). Packages import on first open, which needs network access.
2. Open `Assets/Scenes/Main.unity` and press **Play**. A fresh launch shows Phosphor Chandelier and plays Arcane Synth. Open the source list and select **Silent** for animated visuals without sound. The next run restores your last built-in choice from Unity PlayerPrefs. Neither choice needs a microphone.
3. Press **Ctrl+F** to search scenes, **→** and **←** to step through them. If keys do nothing in the editor, click the Game view first.

If an OpenXR runtime is active on your machine (the Meta XR Simulator, for example), Play starts the headset mode instead. There are no on-screen controls in that mode, so Tab, H and Esc do nothing, the mouse does not orbit. The world panel and the other keys below still work. To get the desktop view, switch that runtime off, turn off **Initialize XR on Startup** for Standalone in XR Plug-in Management (Apply Project Setup turns it back on), or use the desktop window player.

To build a standalone desktop app, use **XR Music Viz > Build Desktop Windowed Player**. On macOS the result is `Builds/Desktop/XRMusicViz.app` (on Windows `Builds/Desktop/XRMusicViz.exe`). Menu builds enable development tools. Pass `-development 0` or `-storeBuild 1` to a batch build for a release player. All builds use generated sound. Read [Music and licence](#music-and-licence) before you share one.

## Controls

These controls cover [Quest 3 build 7 and the Linux preview with shareable beats](docs/releases.md) and the other native targets in the source tree. The [browser guide](docs/guide.html#shortcuts) covers the web player.

### Desktop

Click the scene name in the dock to browse, step through scenes or enable auto-advance. The dock shows the current audio source, tempo and bass, mid and treble meters. Arcane Synth reports its exact tempo. Other inputs use the analyzer’s estimate. Click the source name to change inputs. Open **Look** to change palette, backdrop and feel, recenter the view or pick a random scene.

Play/pause toggles the synth beat or pauses an imported track. Volume controls their speaker output. The speaker button mutes and restores the previous level. When a local track is playing and there are at least two files, wider windows also show previous and next track buttons. Use the question mark to explain the current scene or select **Controls** to review gestures.

The dock fades away after 6 seconds without mouse movement and returns when you move the mouse. The hide button, or **H**, puts it away until you press **H** or click the **Controls** button that appears at the bottom right when you move the mouse. The dock stays up while a panel is open.

| Mouse | |
|---|---|
| Drag | Orbit the scene with either button (creature scenes: right button only) |
| Scroll | Zoom |
| Hover, or hold left button | Touch creature scenes. Hovering is a light touch and holding is full strength. In the four flock scenes hovering pushes the creatures away and holding pulls them toward the pointer. Lumen Trail only draws while the button is held |

| Key | Action |
|---|---|
| `→` `V` / `←` `,` | Next / previous scene |
| `Ctrl+F` | Search scenes by name or group |
| `Tab` / `Shift+Tab` | Move between controls. Enter activates the focused control. Esc closes the panel and returns focus. |
| Arrows and Space in the grid | Move one step or row and toggle the focused cell |
| `?` or `/` | Show or hide the current scene explanation |
| `A` | Auto-advance on or off. The next scene starts on the first beat after 28 s, or at 34 s if no beat comes. With the Calm feel there are no beats, so it is always 34 s |
| `Space` | Pause or resume the generated beat or current track. From another source, return to the last imported track if available |
| `S` | Next audio source |
| `P` | Next palette |
| `B` | Next backdrop |
| `[` `]` | Previous / next feel: Calm, Normal, Live |
| `R` | Reset the view |
| `H` | Hide or show the controls |
| `Esc` | Close the open panel |
| `G` | Pin or unpin the stage (headset and AR) |
| `T` | Switch between passthrough and the Solid backdrop (headset and AR) |
| `K` | Open or close the synth deck |
| `E` | Open or close the beat editor on a flat screen |
| `Ctrl+V` / `Ctrl+C` | On Linux, preview a copied beat link / copy the current beat from the editor |
| `L` | Start or finish a four-bar loop or overdub |
| `J` / `Shift+J` | Toggle the 16-step Beat Generator / cycle groove (`House`, `Synthwave`, `Breakbeat`, `Ambient`) |
| `1`–`8` | Strike the 8 Arcane Sound Pads (`1–4` drums, `5–8` scale-locked synth chords) |

### Edit a beat

In the [Linux preview](docs/releases.md#linux-shareable-beats), press **E** or choose **Pads → Edit beat**. Each column is a sixteenth note. Tap a cell to turn a kick, snare, hi-hat or bass hit on or off. Try adding a kick on step 16 and listen as the bar repeats. Switch grooves by selecting the groove name. Each groove keeps its edits with your saved performance.

**Clear beat** silences the four rows. **Reset to preset** restores the current groove. Both leave recorded loops intact. On Quest, choose **Audio → Edit beat**. Use **Lane** and **Show** to reach every step. See the [beat editor guide](docs/VR-INSTRUMENTS.md#beat-editor).

### Remix a browser beat on Linux

[Install the Linux preview](docs/releases.md#linux-shareable-beats) or [launch a link from the terminal](docs/BUILDING.md#linux-preview). Quest build 7 and the older Phase 9 Linux player support local editing only.

1. In the [browser beat editor](docs/guide.html#beats), choose **Copy link**. In Unity, press **Ctrl+V** from the main screen or **E → Paste link**. The beat opens paused.
2. Select **Play** or press **J**. Click a cell or use the arrow keys and **Space** to change a hit. **Original** restores the incoming pattern.
3. Choose **Copy remix** (**Ctrl+C**) and paste the new link into your reply. **Open in browser** lets you check it first. To send your own beat, use **E → Copy link**.
4. **Cancel** or **Esc** restores your session. To keep the remix, choose **Keep beat**, then **Replace beat?** within five seconds. This updates the selected groove, scale and look. Your four-bar loop and manual save stay intact.

The link carries one 16-step bar of kick, snare, hi-hat and bass, plus the groove, scale, scene, palette and intensity. Native-only scenes appear as **Pulsar Ridge** in the browser. Your local scene stays selected. Audio, filenames, pad strikes and harp recordings stay on your device. This Linux preview uses the browser’s bass notes. Earlier Linux saves keep their grids, but some bass steps will sound different.

![Linux preview playing a browser beat with a new snare hit on step 16 and Copy remix ready](docs/ui/images/linux-beat-remix.png)

[Play the original](https://lab.liambroza.com/VibeViz/play.html?scene=pulsar&palette=aurora&feel=calm&groove=house&beat=1.2.9111101044449249) or [hear the added snare on step 16](https://lab.liambroza.com/VibeViz/play.html?scene=pulsar&palette=aurora&feel=calm&groove=house&beat=1.2.9111901044449249). Both open paused in the browser.

### Four-bar looper

Choose **Pads** in the dock or headset. You can also use **Audio → Synth pads** on a flat screen. Press **Record**, play pads or drag across the Air Harp, then listen as the four bars repeat. Choose **Overdub** to add another layer. **Undo** cancels the current take or removes the last layer. **Clear loop** empties the loop. **Undo clear** restores it until you start another take. Closing the deck keeps it playing.

Use **Pads → Save & timing** or **Audio → Perform** in a headset to enable the metronome, add a four-beat count-in or keep a separate saved copy. Loading and replacing a copy require a second selection. The app automatically restores your last synth performance on this device. It saves events and settings without recording audio or keeping file paths. [Privacy details](docs/privacy.md).

See [loop timing and controls](docs/VR-INSTRUMENTS.md#four-bar-looper).

The scene browser filters by group (All, Spectrum, Waves, Light, Fractals, Creatures, Mobiles) and has a shuffle button. Bookmark scenes for **Favorites** or use **Recent** for the last 12. Outside the gallery and focused controls, arrow keys step through all 80 scenes. Use **Look** for steady camera on flat screens and diagnostics. In **Audio**, increase visual delay if the picture leads the speakers.

Calm, Normal and Live scale how strongly the scenes react. Calm switches off the beat-triggered bursts and cuts and drops every other reaction to 45%, so pick it if flashing lights bother you. It tones the flashing down but does not remove all of it. The first-run hint says so.

### Phone

The iOS and Android AR builds support upright portrait and landscape. Tap the audio source beside Play to change inputs. The [iPhone Simulator run](docs/ui/ios-ar.md) covered Arcane Synth, Silent and Microphone. The [Apple file picker](docs/BUILDING.md#audio-and-development-tools) still needs verification. If the native picker is unavailable, open a file in the [web player](https://lab.liambroza.com/VibeViz/play.html). Select **Look** for colors and intensity or the question mark for scene details and gestures.

Tap the scene to hide or show the controls. They also fade away by themselves after a few seconds, so a tap often brings them back. A tap while the browser or a sheet is open only closes it. Without AR, drag to orbit and pinch to zoom. In the creature scenes a one-finger drag touches the creatures, so only the pinch moves the view there. In AR the scene is placed in front of the camera when the app starts and stays fixed in the room as you move the phone. **Look > Recenter** brings it back in front of you and unpins it.

### Headset

The [Quest 3 first session guide](tools/quest/README.md) covers installation of build 7, verifies the installed version and walks through recovery from the system menu.

Use **Scenes** for thumbnails, recent scenes and favorites. Choose **Audio** for sources, saved performances and beats. In **Setup**, adjust distance, drop, tilt, size, swipe distance, smoothing and which hand plays the harp. **Stats** shows recent FPS and frame times. **Sync** delays visuals by 0–300 ms in 25 ms steps.

The **Vibe Vision** panel sits below eye level. Poke a button with your fingertip or controller tip, or aim at it and pinch, squeeze the grip or press the trigger. Pull back before the next poke. The bottom line describes the focused button. The upper right shows tracking for each hand or controller.

![Unity preview of the new Scenes, Setup and playback controls](docs/ui/images/controls-build7.png)

*Build 7 preview from a Linux development player with a camera aligned to the panel.*

The merged source also includes head aim. If only your head is tracked, aim the dot at **Next** or **Previous** for 1.5 seconds. The dot grows as you hold still. Look away before selecting the same button again. Only those two buttons respond to head aim.

On PICO and Android XR, you can decline hand tracking and still use a tracked controller. When the PICO emulator supplies a pinch without a working hand direction, aim with your head and pinch to select the highlighted button. Android XR asks for scene access when **Room Surfaces** first needs planes. If you decline, the scene uses its built-in surfaces.

![Quest 3 panel with a scene thumbnail, audio meters and twelve labeled controls](docs/ui/images/quest3-controls.png)

*Earlier Quest 3 diagnostic build, captured on-device without a wearer. Build 7 still needs headset testing. [Audio picker](docs/ui/images/quest3-audio.png) · [Device run and limits](docs/ui/quest-3.md)*

The panel stays where it is in the room. It moves back in front of you when you press **Recenter**, when you are more than 1.3 m from it, or when it is more than 75 cm below your eyes. The scene hangs about 1.2 m above your eyes and a little ahead, so you can see it without looking straight up. You can grab the scene with a pinch (hands) or the grip or trigger (controllers) when your fingertip or controller is within about 0.55 m sideways and 0.75 m up or down of its centre, and two hands scale it between 0.45 and 2.4 times. At the default placement the centre is about 1.2 m above your eyes. **Pin** switches grabbing off. **Recenter** unpins the scene and puts it back overhead.

| Controller / Hand | Action |
|---|---|
| Either open palm toward your eyes | Hold for 0.42 s to bring the panel back. Turn your palm away before summoning it again. |
| Pinch and short swipe (right by default) | In open space, move 10 cm sideways and release within half a second. Left goes back one scene and right goes forward. |
| Steady pinch (right by default) | With Arcane Synth active, hold in open space for about 0.28 s to start the harp. Move vertically for pitch and sideways for tone. Release to stop. |
| Two hands on the scene | Pinch near the scene with both hands. Spread or bring them together to resize. |
| Right thumbstick | Move left or right to step through scenes. Return to center before the next step. |
| Left thumbstick | Move up or down to cycle feel between Calm, Normal and Live. |
| Right A / B | Next source / next scene |
| Left X / Y | Next palette / next backdrop |
| Menu (left controller) | Bring the panel back if it is hidden, otherwise put the scene back overhead. The scene does not move while it is pinned |

![Updated headset panel and eight sound pads in a scripted Unity capture](docs/assets/vr-synth-pads.png)

Each side prefers a tracked hand and can fall back to a tracked controller. After losing tracking, release a held pinch or trigger before trying again. A pinch that begins over the panel, a pad or the sculpture stays with it until release.

On Quest, each live pad hit requests a [pulse](docs/VR-INSTRUMENTS.md#controller-feedback) on the controller that played it. Faster strikes request stronger pulses. Close **Pads** to return to beat pulses. **Feel → Calm** turns vibration off. Physical feedback still needs a headset test.

**Audio** opens the input list and marks the selected source. Choose **File** where supported or **Done** to go back. Selecting microphone or system audio may request capture permission. **Beat** toggles the synth rhythm. **Pads** opens the eight-pad instrument. Use **Audio → Perform** for mute and volume, or use the headset volume buttons. See the [interaction guide](docs/ui/current.md) and [instrument notes](docs/VR-INSTRUMENTS.md).

## Scenes

| Group | Scenes |
|---|---|
| **Spectrum** | Crown Bars, Multi-Ring Spectrum, Spectrogram Canopy, Pillar Field, Synthwave Canopy, Hard-Cut Burst, Radial Bars, Spectrogram Panel, Kaleidoscope Fan, Skyline Equalizer, Crystal Garden, Room Surfaces, Light EQ, Vinyl Grooves, Radar Sweep |
| **Waves** | Ripple Terrain, Dual-Hub Wave Bridge, Jagged Neon Ribbons, Spiral Ribbons, Tiered Halos, Circular Wave Halo, Sphere Wave Cage, Aurora Ribbon Bloom, Wave Curtain, Aurora Veil, Ripple Pool, Silk Waves, Phosphor Scope, Halftone Pulse, Ink Marble, Rotating Corridor, Morph Wire, Flow Warp, Pulsar Ridge, Mobius Ridge |
| **Light** | Orbital Particle Orb, Pulse Starburst, Bloom Nova, Stem Band Layers, Feedback Trail Vortex, Particle Cascade Canopy, Spiral Galaxy, Resonance Orb, Portal Rings, Mandala, Beat Fireworks, Laser Hall, Flow Storm, Electric Star, Cosmic Gate, Tesla Magi, Flashlights |
| **Fractals** | Aestrethra, Mandelbulb, Mandelbox, Julia Orb |
| **Creatures** | Filament Meadow, Crimson Branch, Tendril Quartet, Lumen Trail, Wire Terrain, Neural Veil, Tónandi Grove, Spore Flock, Lantern School, Kite Swarm, Firefly Drift, Wave Ducks |
| **Mobiles** | Crystal Drops, Helix Lanterns, Pendulum Crown, Arc Lattice, Lotus Canopy, Comet Halo, Rain Veil, Gyro Gimbal, Constellation Mobile, Chroma Flower, Phosphor Chandelier, Spectral Totem |

**Phosphor Chandelier** wraps a crystal fixture in three loops of light. The current waveform leaves fading traces in space. Bass opens the loops and sends a pulse through the drops, while treble adds glints. Walk around it in XR or drag to orbit on a flat screen.

Within a group the scenes are listed in catalog order. The browser and the arrow keys use that order across all six groups, so the groups are mixed.

The creature scenes react to a mouse, a finger, hands or controllers. In a headset the stage hangs about 2 m above your head, so you reach up to touch the creature scenes and the higher ones are out of reach. Tónandi Grove is the exception: it stands on the floor around you, in a headset and in phone AR. See the [gap analysis](docs/GAP-ANALYSIS.md). The pages under [docs/tonandi](docs/tonandi/README.md) describe the first version of the Tónandi scenes, and their sizes and ranges are out of date.

Six palettes (Synthwave, Ocean, Ember, Aurora, Okabe-Ito, Mono) and up to five backdrops apply to every scene. Okabe-Ito is built from the Okabe-Ito colour-blind-friendly set. All devices offer Solid, Gradient, Synthwave and Stars. Phone AR and headsets with a compatible camera provider add Passthrough. The generic PICO build starts with Gradient when the runtime lacks that provider.

The app remembers scene, palette, backdrop, feel, volume, auto-advance and your last built-in audio choice. Switching to a microphone, system audio or a file leaves the saved synth or silent choice in place. Live capture and imported files require a new selection each session.

## Audio

| Source | Where it works |
|---|---|
| **Arcane Synth** (built-in procedural VR instrument) | Everywhere (including store builds — zero external audio files). Real-time stereo 48 kHz 16-step Beat Generator (`House`, `Synthwave`, `Breakbeat`, `Ambient`), 8 playable Sound Pads (`KICK`, `SNARE`, `HAT`, `CLAP` + scale-locked chords `ROOT`, `3RD`, `5TH`, `OCT` across 4 scales), and mid-air Arcane Harp. Feeds the 48-band analyzer directly |
| Local file | Choose a file in Audio on Windows, macOS, Linux with Zenity or KDialog, compatible Android devices, iOS, visionOS or the editor. See [platform checks](docs/BUILDING.md). MP3, WAV and Ogg files play on a loop for the current session |
| **Silent** | A generated 120 bpm signal drives the visuals without playing sound |
| Microphone | Choose the microphone to listen to the room when the OS allows it. A denial leaves your existing source active |
| System audio (loopback) | macOS through a virtual device such as BlackHole. It is read through the microphone API, so macOS microphone access applies. In the macOS editor it feeds the analyzer a simulated 220 Hz tone, with no sound, unless such a device is present. Other editors always use the tone. Unproven on Android and Quest (a Quest 3 reached the permission prompt and nothing after it is recorded), although the source is still offered there. Not offered on iOS, visionOS, Windows or Linux |

For isolated editor and development runs, pass `-audioSource synth` or `-audioSource silent`. These switches bypass saved preferences for that run. Release players omit the switches and capture tools.

The analyzer runs a 2048-sample FFT on the newest audio each frame and groups it into 48 log-spaced bands from 40 Hz to 16 kHz. It applies automatic gain, detects beats separately in the bass, mid and treble ranges, tracks a loudness envelope and estimates tempo from the gaps between bass beats. The tempo is folded into 80 to 160 bpm, so a slow track reads as its double.

### Loopback / system audio

Setup and platform limits are in [docs/LOOPBACK.md](docs/LOOPBACK.md). That page calls Quest best effort, and its platform matrix image labels Android as supported. No file in this repository records a successful capture of real system audio on any platform, so treat all of it as unproven.

## Platforms

| Target | Build menu | Output | State |
|---|---|---|---|
| Desktop window | Build Desktop Windowed Player | `Builds/Desktop/XRMusicViz.app` (macOS) or `Builds/Desktop/XRMusicViz` (Linux) | Both UI layouts passed in a Linux player. An earlier version ran on macOS |
| Quest 3 | Build Quest APK | `Builds/Quest/XRMusicViz.apk` | An earlier version ran its test tour on a Quest 3 (5 Dec 2026). A headset capture from that day shows the panel working in passthrough ([image](docs/ui/images/quest-world-hud.jpg)). The rule that moves the panel back to you came after that capture. The scenes, analyzer and look have changed too, and none of that has been run on a headset |
| Pico | Build Pico APK | `Builds/Pico/XRMusicViz.apk` | Khronos OpenXR, application id `com.mrhegemon.xrmusicviz.pico`, target SDK 34. No Pico SDK is vendored. No run on a Pico headset is recorded |
| Android AR | Build Android AR APK | `Builds/AndroidAR/XRMusicViz.apk` | Application id `com.mrhegemon.xrmusicviz.phone`, target SDK 36, then the build restores Quest. An earlier version started in the Android XR emulator. No run on a phone is recorded |
| Android XR | Build Android XR APK | `Builds/AndroidXR/XRMusicViz.apk` | The APK uses `com.mrhegemon.xrmusicviz.xr`. The Play bundle uses the phone ID. Both built locally with target SDK 34. An earlier build closed before drawing the UI on an XREAL Android XR puck. Retest on hardware |
| iOS device | Build iOS Xcode Project | `Builds/iOS` | No run on an iPhone is recorded |
| iOS Simulator | Build iOS Simulator Xcode Project | `Builds/iOSSimulator` | Uses the [flat phone layout](docs/ui/ios-ar.md) without ARKit startup. Device builds keep ARKit enabled |
| visionOS | Build visionOS Xcode Project | `Builds/visionOS` | Windowed only, and the menu item builds for the simulator. An earlier version ran in the Apple Vision Pro simulator |
| Meta XR Simulator | Build macOS Simulator Player | `Builds/Simulator/XRMusicViz.app` | `docs/NOTES.md` records an undated pass for this build with the Meta XR Simulator runtime active. No run is described |

All menus are under **XR Music Viz**. Commands for batch builds, the flags they take and the launch steps for a Quest are in [docs/BUILDING.md](docs/BUILDING.md).

For store artifacts and submission steps for Quest, PICO, Google Play and iOS, see the [store release guide](docs/store/release.md).

- Menu builds are development builds. Batch builds are development builds unless you pass `-development 0` or `-storeBuild 1`. Release builds verify source audio, packed assets and the output package. Phone AR, Android XR, and Pico switch application id for that build only, then restore Quest (`com.mrhegemon.xrmusicviz`, target SDK 34). The Android XR Google Play bundle uses the phone app ID on a dedicated track, while the local Android XR APK keeps its own ID. Nothing here is store-ready: Android APKs are signed with Unity's default debug keystore, and the iOS and visionOS projects use automatic signing with the team set in `ProjectSetup.cs`. The macOS player's ad hoc signature does not survive the build; see BUILDING.md.
- Android AR, Android XR, and Pico restore the Quest OpenXR profile and the Quest launcher manifest when the build finishes. The Quest batch method also runs Apply Project Setup first.
- Install on a Quest in developer mode with `metavr app install Builds/Quest/XRMusicViz.apk`.
- **XR Music Viz > Apply Project Setup** sets player settings, the XR loaders and OpenXR features, applies the app icons (visionOS keeps Unity's placeholder) and updates `Assets/Scenes/Main.unity`. It creates the `Bar` and `TexturedUnlit` materials if they are missing and leaves existing ones alone. It is safe to run again, and each run overwrites hand-edited values for the settings it sets. **Apply App Icons** reassigns the icons. **Apply Apple Platform Capabilities** writes the microphone and camera usage strings into the iOS player settings and the matching project fields. iOS, visionOS and macOS builds also merge them into `Info.plist` after the build.

## Tests

Run `python3 -B -m unittest discover -s tools/quest` to test the [Quest version check](tools/quest/README.md) with simulated ADB responses. No device connection is needed.

Engine-free checks need the .NET 8 SDK:

```bash
dotnet run --project tools/EngineFreeChecks
dotnet run --project tools/PlayerChecks
dotnet run --project tools/PromoAudioChecks -c Release
```

These checks cover the catalog and thumbnails, HUD, placement, manifests, audio policy, simulation and analysis. PlayerChecks parses platform-specific C# branches. PromoAudioChecks compares two generated WAVs, including a run with extra callbacks and reads. It also compares the looper and edited beats with manual input across all four grooves, two sample rates and two audio buffer sizes. It checks that the four voices are distinct and that clearing and restoring a beat work at bar and loop boundaries. Run the final package scan described in [Licensing](docs/LICENSING.md) after signing.

Unity EditMode tests cover the audio inputs, FFT, beat detector, shader compilation and simulations. PlayMode runs the real app, exercises synth and silent selection and visits every visual. Run both with graphics enabled for the rendering tests.

```bash
/Applications/Unity/Hub/Editor/6000.3.14f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -logFile tests.log
```

```bash
/Applications/Unity/Hub/Editor/6000.3.14f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults play.xml -logFile play.log
```

Add `-visualSweepCsv /absolute/path/visual-sweep.csv` to the PlayMode command to measure each scene after 90 warm-up ticks. Each row summarizes 600 calls to the scene's update function, including CPU time percentiles and main-thread allocation events. Empty allocation fields indicate an unavailable counter. These synthetic updates exclude rendering, headset tracking and audio output.

A development desktop player can drive its own on-screen controls with a virtual mouse, keyboard and touchscreen. It sets its own window size, logs `UI-SELFTEST PASS` with the number of checks and exits with 0 when every check passed. On a failed check it logs `UI-SELFTEST FAIL` and exits with 1. It exists only in development players and the editor, and needs an on-screen control panel. The beat checks include simulated taps. Real touch still needs a device.

On macOS, launch the [windowed player](docs/ui/desktop-macos.md#reproduce-the-checks) in the foreground. Keep its window active until it closes. Background windows can miss simulated clicks even when keyboard shortcuts work. Check the log for the test result because `open` reports the launch status.

```bash
log="$PWD/Builds/ui-selftest-$$.log"
open -n -W "$PWD/Builds/Desktop/XRMusicViz.app" --args -uiSelfTest -logFile "$log" &&
  grep 'UI-SELFTEST PASS' "$log"
```

Add `-uiCaptureSize 390x844 -uiHandheld` after `-uiSelfTest` for portrait or `-uiCaptureSize 844x390 -uiHandheld` for landscape. The handheld test resizes the window twice to check the last page of the beat editor. Use a display that can fit both orientations. Use `-uiCaptureSize 740x820` for the intermediate grid. To save screenshots of the controls, run the player with `-uiCapture <folder> -uiCaptureQuit`, and optionally `-uiCaptureSize 390x844 -uiHandheld` for a phone.

To render every scene to images (needs a GPU, so no `-nographics`, and no `-quit` either: the capture exits the editor itself with 0 on success, 1 on an error and 2 if it stalls):

```bash
/Applications/Unity/Hub/Editor/6000.3.14f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath . -executeMethod XrMusicViz.EditorTools.GalleryCapture.CaptureFromBatch -galleryDir Builds/Gallery
```

Gallery capture feeds the same generated signal to each scene. By default it writes five images per scene, three stills framed on the scene (`-galleryFrames` sets how many), the app's own flat-screen view and the view of a headset user looking up at it. It also writes one `report.json` with renderer, triangle and particle counts, tick time and allocations. Add `-galleryThumbs Assets/XrMusicViz/Resources/Thumbs` to write the scene browser thumbnails, and `-galleryOnly 0,5,12` to render only some scenes.

Native promo capture runs 12 warm-up frames before recording. Each image then advances one offline synth by exactly 1,600 stereo sample frames at 48 kHz. Render into fresh folders. To check sync on the pinned editor, set `UNITY` to its executable and run the following from the repository root.

```bash
for take in 1 2; do
  "$UNITY" -batchmode -projectPath "$PWD" -executeMethod XrMusicViz.EditorTools.PromoReelCapture.CaptureFromBatch \
    -promoReel "$PWD/Builds/Take$take" -promoClip vr-synth -promoFrames 48 -logFile "$PWD/take$take.log"
done
python3 tools/media/check_sync.py Builds/Take1 Builds/Take2
```

Omit `-promoFrames` to render the entire clip. Keep graphics enabled and let capture exit Unity. For the current site edits, follow the [browser and native capture steps](tools/web/README.md).

To render dynamic 30 fps simulator promo &amp; feature videos with 48 kHz stereo audio (`soundtrack.wav` + `frame_*.png`) from the standalone macOS Simulator player (`XR Music Viz > Build macOS Simulator Player`):

```bash
"Builds/Simulator/XRMusicViz.app/Contents/MacOS/Vibe Vision" -promoReel /tmp/vibe-reel -promoClip reel -promoQuit
```

Available `-promoClip` modes: `reel` (22 s overview across 6 scenes), `arcane-hands` (12 s Eldritch hand UI &amp; two-hand tether), `vr-synth` (14 s 8-pad Sound Deck, 16-step Beat Generator &amp; Air Harp), `pulsr-scenes` (15 s beauty showcase of all 6 Pulsr scenes), and `portrait-store` (12 s 720×1280 9:16 mobile store preview).

To redraw the app icon: `python3 tools/icon/make_icon.py Assets/XrMusicViz/Icon` (needs Pillow and numpy). It writes six PNGs: icon-1024, icon-android-legacy, icon-adaptive-background, icon-adaptive-foreground, icon-round and icon-macos.

## Layout

```
Assets/
  Scenes/Main.unity    the only scene
  Plugins/             Android loopback class and manifest, Apple privacy files
  XR/                  loader and settings assets
  XrMusicViz/
    Core/        engine-free code: analysis, the catalog, layout rules, creature and flock simulations
    Runtime/
      App/       app flow, on-screen controls (Ui/), headset panel and hands (Hands/)
      Audio/     synth, silent signal, microphone, local files, loopback
      Look/      palettes, backdrops, floor
      Visuals/   one file per scene (the four flocks share FlockVisuals.cs), plus shared drawing helpers
    Icon/        app icons
    Materials/
    Resources/   shaders, materials, UI styles and scene thumbnails
    Editor/      project setup, builds, captures
    Tests/
tools/         engine-free checks, the icon generator, SimGallery (renders the creature simulations to image frames)
docs/
```

## Privacy

Microphone and system audio are analysed on the device. The last four seconds sit in a memory buffer that new audio overwrites. The captured audio is never written to disk or sent anywhere. Opening a local file on Android can copy that track into the app cache. The browser saves settings and named sets locally. It fetches site assets and connects to a station when you choose radio. Unity saves your scene, palette, backdrop, feel, volume, auto-advance, built-in source and first-run hint in PlayerPrefs. Favorites, recent scenes, timing, panel preferences and synth performances also stay on this device. Android and Quest declare `RECORD_AUDIO`. The Quest manifest does not declare `CAMERA`. The phone AR manifest does. iOS includes a Privacy Manifest with tracking off and no collected data types. The listing policy, the deletion note, and the age-rating note are in [docs/privacy.md](docs/privacy.md).

In phone AR the camera image is drawn behind the scene. The app does not read camera frames in code or send them anywhere, and ARCore and ARKit use the camera for tracking. The screenshot switches (`-uiCapture`, `-captureDir`, an Android intent extra and a `ui-capture.request` file) save screen images to disk, and in AR those include the camera view.

On Android and Quest, system audio goes through Android's own capture prompt. On macOS it comes from a virtual input device that you install. The phone AR build also asks for camera access. The inspected Quest 3 build 7 manifest includes microphone, audio settings, media projection, notifications, Bluetooth, internet, OpenXR and hand tracking permissions. The Unity clip loader uses UnityWebRequest for local files. Development builds can also list the build machine's IP addresses in `boot.config` and accept Unity profiler and debugger connections. The published APK has development mode disabled.

## Music and licence

The Unity project uses generated audio. Seven third-party development recordings were removed from the current source tree because the repository lacked complete permissions. Historical versions still contain them. See the [recording inventory and release checks](docs/LICENSING.md).

The app code uses the [PolyForm Noncommercial License 1.0.0](LICENSE).

## More

- [Gap analysis](docs/GAP-ANALYSIS.md): what is weak or missing, app-wide and per scene
- [Building](docs/BUILDING.md): batch builds, flags and the Quest launch steps
- [Licensing](docs/LICENSING.md), [privacy](docs/privacy.md), [releases](docs/releases.md), and [loopback audio](docs/LOOPBACK.md)
- [UI screen audit](docs/ui/index.md): notes for seven devices, with screenshots from 5 Dec 2026 for desktop, iOS and visionOS (editor and simulator frames), taken before the current controls
- [Plan](docs/PLAN.md) and [notes](docs/NOTES.md): original design and history; parts are out of date
- [References](docs/REFERENCES.md): projects we learned from. No code is copied from them
- [VR instruments &amp; sound pad design](docs/VR-INSTRUMENTS.md): Arcane Synth architecture, ergonomics benchmark, and roadmap
- [Store release guide](docs/store/release.md) &amp; [Meta Horizon store listing](docs/horizon-submit.md): store copy, character-checked metadata, trailers, and submission steps
- [Competitor review](docs/COMPETITORS.md), [current UI review](docs/ui/current.md), [launch prep](docs/marketing/LAUNCH.md)
- Promo site &amp; GitHub Pages sources: [`docs/index.html`](docs/index.html)

