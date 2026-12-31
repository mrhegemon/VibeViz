# Loopback / system audio input

This guide covers the native Unity player. The [illustrations](loopback-audio/) show an earlier control layout.

## Goal

Open **Audio** and choose **System audio** to follow another app that allows playback capture. See the [current controls](ui/current.md) or compare the earlier [desktop sheet](ui/images/desktop-audio.jpg) and [headset panel](ui/images/sources-preview.png). The available choices depend on the device.

The first launch starts **Arcane Synth**. Choose **Silent** in the source list to animate without playback. Vibe Vision remembers the last of these two choices. Microphone, system audio and local files require explicit selection each session. The Unity project bundles no sample recordings.

## Architecture

```
Audio source list
  Arcane Synth → ArcaneSynthInput
  Silent → SyntheticInput
  Microphone → MicrophoneInput
  System audio (where available) → LoopbackInput → ILoopbackCapture (platform)
  Local file (after selection) → ClipInput

ILoopbackCapture → PcmRingBuffer (mono float) → LoopbackInput.ReadLatest → SpectrumAnalyzer.Process
```

| Piece | Path |
|---|---|
| `IAudioInput` wrapper | `Assets/XrMusicViz/Runtime/Audio/Loopback/LoopbackInput.cs` |
| Platform factory | `LoopbackCaptureFactory.cs` |
| PCM ring | `Assets/XrMusicViz/Runtime/Audio/PcmRingBuffer.cs` |
| Android / Quest native | `Assets/Plugins/Android/com/xrmusicviz/loopback/LoopbackCapture.java` |
| Status hook | `MusicVizApp.LoopbackHudLine` / `SelectLoopback()`. The on-screen controls show a notice, `System audio: <state>`, while Loopback is the source and capture is not running (`MusicVizApp.CurrentNotice`). The full line is read only by the UI capture tool and the PlayMode tests. The headset panel shows only the state in its Source value, for example `Loopback (capturing)` |

## Platform matrix

The Android and Quest rows describe what the code is written to do. No file in this repository records a successful capture on either, so treat both as unproven. Android and Quest builds still list the source, and picking it opens Android's screen-capture prompt. The [December 5 Quest 3 test](ui/quest-3.md) reached the consent prompt and recorded `awaiting permission`. The later diagnostic run left Arcane Synth selected.

| Platform | Adapter | Behaviour |
|---|---|---|
| **Android 10+ (API 29+)** | `AndroidLoopbackCapture` | MediaProjection consent → `AudioPlaybackCapture` → PCM ring. Apps may **opt out** of capture. |
| **Quest** | `QuestLoopbackCapture` | Same Android path with Quest-specific status strings. Best-effort; many titles opt out; headset OS may limit MediaProjection. Other Android devices, including Android XR, use `AndroidLoopbackCapture`. |
| **macOS** | `MacLoopbackCapture` | Best-effort via virtual devices (**BlackHole**, Soundflower, Loopback, Multi-Output / Aggregate). ScreenCaptureKit guidance below. |
| **iOS / visionOS** | `IosLoopbackCapture` | **Unsupported.** The adapter hides this source. |
| **Windows / Linux players** | No native adapter | **Unsupported.** The source stays out of the list. |
| **Editor** | `SimulatedLoopbackCapture` (or Mac if BlackHole is present) | Exercisable in Play Mode / tests; optional auto tone when nothing pushes PCM. |

## How to use

1. Select **Audio → System audio** on the dock or the floating panel. You can also cycle sources with **S** on desktop or **A** on the right Quest controller.
2. Grant the platform prompt (Android/Quest MediaProjection) or ensure a macOS virtual device is routed.
3. Play music in another app that does **not** opt out of capture.
4. Check the source label and meters. If a permission prompt or setup message appears, follow it before expecting movement from the other app. Select **Arcane Synth** or **Silent** to stop capture.

## macOS setup (BlackHole)

1. Install [BlackHole](https://existential.audio/blackhole/) (2ch is enough).
2. Open **Audio MIDI Setup** → create a **Multi-Output Device** that includes **BlackHole** + your speakers/headphones (so you can still hear music).
3. Set that Multi-Output Device as the Mac system output.
4. Launch Vibe Vision and choose **System audio**. The adapter picks a Microphone device whose name contains `BlackHole` / `Soundflower` / `Loopback` / `Multi-Output` / `Aggregate`.

### ScreenCaptureKit (guidance)

On macOS 13+, **ScreenCaptureKit** can capture system or per-app audio with user consent (`SCContentFilter` + `SCStream` audio). A production native `.mm` helper would:

1. Request screen-recording permission (System Settings → Privacy).
2. Create an `SCStream` with audio enabled and video disabled (or minimal).
3. Convert buffers to mono float PCM and push into `PcmRingBuffer`.

This repo ships the **BlackHole virtual-device path** as the working best-effort code path; ScreenCaptureKit remains the preferred longer-term native option when a helper is added.

## Android / Quest notes

- Consent uses a translucent `LoopbackPermissionActivity` declared in `Assets/Plugins/Android/AndroidManifest.xml`.
- The manifest declares `RECORD_AUDIO`, `MODIFY_AUDIO_SETTINGS`, `FOREGROUND_SERVICE`, `FOREGROUND_SERVICE_MEDIA_PROJECTION` and `POST_NOTIFICATIONS`. After consent, `LoopbackCaptureService` starts in the foreground, then MediaProjection builds the capture. Device QA is still required.
- The phone AR manifest declares `CAMERA`. The Android XR APK and Play AAB request missing `HAND_TRACKING` permission only in an immersive session. This request is independent of system audio consent.
- Capture matches `USAGE_MEDIA` / `USAGE_GAME` / `USAGE_UNKNOWN`. DRM / opted-out players produce silence without failing the analyzer.
- Quest: same plugin; expect more opt-outs and possible MediaProjection gaps — Loopback is optional, never required.

## Other sources

On iOS and visionOS, choose **Arcane Synth**, **Silent** or **Microphone**. File selection depends on a [supported picker](BUILDING.md#audio-and-development-tools). The Linux preview uses Zenity or KDialog. The new iOS and visionOS bridge still needs testing in Xcode. Android copies the chosen file to the app cache.

## Privacy

Loopback PCM is analysed **on device** only (same as mic). It is not recorded, stored, or uploaded. Android shows the system MediaProjection disclosure; macOS relies on the user’s own virtual-device routing.

## Tests

| Suite | Coverage |
|---|---|
| EditMode `LoopbackAudioInputTests` | Ring buffer, synthetic PCM → analyzer, permission denial mock, iOS unsupported, source independence, HUD formatter |
| PlayMode `LoopbackPlayModeTests` | `SelectLoopback`, source cycle with Loopback, Silent and Microphone, denial HUD string |

## Illustrations

These are drawn mock-ups, not captures. They show the intended wording and predate the current controls, so the status lines and key hints in them are out of date.

| File | What it shows |
|---|---|
| [`loopback-audio/hud-loopback-capturing.svg`](loopback-audio/hud-loopback-capturing.svg) | Flat HUD with Loopback selected and capturing |
| [`loopback-audio/hud-loopback-permission.svg`](loopback-audio/hud-loopback-permission.svg) | Permission / consent status line |
| [`loopback-audio/platform-matrix.svg`](loopback-audio/platform-matrix.svg) | Platform support matrix at a glance |
| [`loopback-audio/source-cycle.svg`](loopback-audio/source-cycle.svg) | `[S]` source cycle including Loopback |

## Related

- Repo README section **Loopback / system audio**
- Plan backlog: `docs/PLAN.md` §4 (system audio spike)
- Coord: `internal/asap-upgrade-coord.md` (Loopback owns Audio/; avoid Visuals/ and hands)
