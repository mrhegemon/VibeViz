# Quest 3

## December 28, 2026

The revised Unity panel ran on a USB-connected Quest 3 in immersive mode. The diagnostic APK used a separate application ID. The installed APK matched the build by SHA-256. The test removed that package, verified the original packages remained and returned the device to sleep.

| Check | Observation |
| --- | --- |
| Launch and wake | The same process returned to `XR_SESSION_STATE_FOCUSED` after sleep and wake. The captured startup and resume logs contained no `XR_ERROR` or Unity exceptions. |
| Display | Three one-second samples after wake reported 72/72 fps. This short capture cannot establish sustained performance. |
| Audio options | The device listed Arcane Synth, Silent, Microphone and System audio, plus Open file. Arcane Synth remained selected. |

![Main panel captured on Quest 3](images/quest3-controls.png)

![Audio picker captured on Quest 3](images/quest3-audio.png)

The development player opened each panel through its capture command. These 1200 × 800 images use a single Unity camera aligned to the panel and omit the headset compositor and passthrough. The headset was unworn. The file dialog, permission prompts, physical trigger, pinch, hand reach and comfort still need the [wearer checks](current.md#test-evidence-and-device-checks).

## December 5 archive

**Device:** Quest 3 `2G0YC1ZF8G02NG` (eureka), Android 14, connected over USB.  
**Build:** `Builds/Quest/XRMusicViz.apk` from this branch, installed with `metavr app install` on 5 Dec 2026 (America/Los_Angeles).  
**Launch:** `metavr app launch com.mrhegemon.xrmusicviz --cold-start --wait-for-idle` reported the package focused. An earlier `am start` with only `LAUNCHER` left the activity paused behind another panel.

## World HUD

Passthrough photo already in the repo. The early panel shows Source **Clip (elevation-by-damtaro)**, Visual **Crown Bars**, Palette **Ocean**, Backdrop **Passthrough**, a meter line under those rows, and plates **Source**, **Visual**, **Palette**, **Backdrop**, **Normal** (the Feel plate), **Recenter**, and **Pin**. Hands are in frame. This is not one of the black game-view files below.

![Quest world HUD in passthrough](images/quest-world-hud.jpg)

## Game-view tour

This tour is **not** a worn-headset capture. Metacam and `screencap` while the package was focused returned a black frame. Unity's own screenshots of the eye buffer were black too. Passthrough is an OpenXR composition layer, and the clear color does not include that layer. The same limit is called out for Meta XR Simulator frames. These shots are not simulator frames either. They are empty game-view files from the connected headset.

The tour did run. `manifest.txt` pulled from `/sdcard/Download/xrmusicviz-ui/` records:

| State | What the HUD was set to |
|---|---|
| Mode | **Immersive**, 4128×2208, primary surface world HUD |
| On-screen panel / world HUD | Source **Clip (dopamine-by-kv)**, **Crown Bars**, **Synthwave**, background **Passthrough**, Feel **Normal**, meter empty |
| Source | **Clip (elevation-by-damtaro)** |
| Visual / palette | **Multi-Ring Spectrum**, **Ocean** |
| Feel | Calm, then Normal, then Live (meter still empty on the clip) |
| Music meter | **Demo signal**, `Normal  B###- M##-- T#---  144 bpm  BEAT` (`music-beat-frame: True`) |
| Background | **Passthrough** → **Gradient** |
| Recenter | `PlaceStage` |
| Loopback | Selected. **Loopback [Quest]: awaiting permission — Waiting for MediaProjection consent…** |

The panel copy matches the desktop shots. Quest-only differences in that manifest: mode Immersive, boot background Passthrough, loopback waiting on MediaProjection, and a higher demo BPM (144 vs 60) because the beat window differed.

The black PNGs are not embedded. Putting eleven identical black frames in the page would not show the UI.

Meta XR Simulator was the system OpenXR runtime. It was not deactivated (`metavr xrsim runtime deactivate` needs an administrator password in this session). No simulator framebuffer was recorded for Quest. A simulator frame would also omit composition layers and would have to be labeled as a simulator frame.
