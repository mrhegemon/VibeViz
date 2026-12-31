# iOS AR (ARKit)

## December 28, 2026 · iPhone 17 Pro Simulator

The first export allowed only landscape and started ARKit on the simulator. ARKit reported that it had no camera configurations, and the assertion covered part of the dock. The updated simulator export starts in Flat mode. Physical iOS builds still initialize ARKit.

| Portrait launch | Audio |
| --- | --- |
| [![First launch on iPhone Simulator](images/ios-phone.jpg)](images/ios-phone.jpg) | [![Audio on iPhone Simulator](images/ios-audio.jpg)](images/ios-audio.jpg) |

![Landscape launch on iPhone Simulator](images/ios-wide.jpg)

We reviewed the first-run hint, dock, scene browser, Audio, Look, scene explanation and Controls at 1206 × 2622 and 2622 × 1206 on iOS 27. The app displayed Phosphor Chandelier and Arcane Synth. Both runs started in Flat mode and the ARKit assertion was gone. Audio offered Arcane Synth, Silent and Microphone. This simulator build predates the [Apple file picker](../BUILDING.md#audio-and-development-tools), which still needs verification. For a file on an iPhone, use the [browser player](../play.html).

The unsigned simulator app used the regenerated Unity data and orientation settings with the same compiled code. The landscape check restricted a second copy to landscape. Live rotation, microphone permission and camera placement on a physical device remain open.

See the [screen review](review.md) and [Unity handheld layouts](desktop-macos.md).

## December 5 archive

**When:** 5 Dec 2026, about 10:01am America/Los_Angeles  
**Device:** iPhone 17 Pro Simulator (`0C787016-987A-4D73-BB0F-28377A0FBE85`), iOS 27, booted on this Mac.  
**Build:** `IosBuild` with `-simulator 1`, then `xcodebuild` Debug for `iphonesimulator`. Installed with `simctl`. Not a physical iPhone.

The tour reported **Flat**, **1206×2622**, primary surface the on-screen panel. There is **no ARKit camera** in these frames. These PNGs predate the current lectern. The [Quest photo](quest-3.md) shows the headset panel from that period. The Simulator cannot show the camera background, so the app stays on a solid clear instead of a live room. Background starts at **Solid**, not Passthrough.

The loopback line is drawn on every panel shot, because the iOS backend is **unsupported** rather than idle. It ignores the top safe area, so it cuts across the Palette row: **Loopback [iOS]: unsupported — iOS / visionOS: system audio capture is unavailable for third-party apps.** Loopback was not selected (`loopback-selected: False`).

## On-screen panel

**Clip (dopamine-by-kv)**, **Crown Bars**, **Synthwave**, **Solid**, pin **free**, recenter **overhead**, Feel **Normal** with an empty meter.

![iOS Simulator on-screen panel](images/ios-ar/onscreen-panel.png)

## World HUD

Same rest state. Status text and the poke buttons overlap, same layout as the desktop world HUD. In the captured build a development console sits under the panel. It shows the error `Cannot get data on compressed samples for audio clip "dopamine-by-kv"` (Unity advises Decompress On Load) between repeated `Particle Velocity curves must all be in the same mode` errors. The audio importer and the particle velocity curves were changed after this capture. That console is the development player, not a product control.

![iOS Simulator world HUD](images/ios-ar/world-hud.png)

## Source

Next source: **Clip (elevation-by-damtaro)**.

![iOS source](images/ios-ar/source.png)

## Visual and palette

**Multi-Ring Spectrum**, palette **Ocean**.

![iOS visual and palette](images/ios-ar/visual-palette.png)

## Feel

Calm, Normal, and Live. The bars stay empty because the source is still the clip. The Normal frame is the same pixels as the visual/palette shot, because Feel was already Normal.

![Feel Calm](images/ios-ar/feel-calm.png)

![Feel Live](images/ios-ar/feel-live.png)

## Music meter

**Demo signal**, beat frame: **Normal  B###- M##-- T#---  120 bpm  BEAT**.

![iOS music meter](images/ios-ar/music-meter.png)

## Background

**Solid** to **Gradient**.

![iOS background](images/ios-ar/background.png)

## Recenter

**Place** ran. The row still reads **overhead**.

![iOS recenter](images/ios-ar/recenter.png)

## Loopback

The status line is the platform limit, not a capture. Source stays **Demo signal**.

![iOS loopback status](images/ios-ar/loopback-status.png)
