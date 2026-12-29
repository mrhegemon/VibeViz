# Native desktop and handheld controls

Choose the scene name to browse all 80 scenes. The filters update the count at the top. Use **Prev** or **Next** to step through the collection. **Auto** changes scenes on a beat after 28 seconds. **Help** opens a description that follows the selected scene. Choose **Controls** in that panel for shortcuts and gestures.

![Desktop player with the current scene and audio controls](../media/ui-desktop.jpg)

## Choose audio

Open **Audio** beside the play button. The check marks the active source.

- **Arcane Synth** plays the generated beat. **Silent** keeps the animation moving without sound.
- **Open audio file** appears when the system offers a supported picker. Choose MP3, WAV or Ogg. The previous source stays active until the file decodes. Choosing another input cancels the pending switch. Choose the file again to resume paused playback.
- **Microphone** listens to the room. **System audio** appears on supported platforms. On macOS, set up a [virtual audio device](../LOOPBACK.md) first.
- Use the volume slider on a wide desktop or open **Audio** for the slider in a small window. On a phone, use the hardware volume controls.

![The Audio sheet with Arcane Synth selected, the local file picker and volume slider](images/desktop-audio.jpg)

## Browse and adjust

![Native scene browser with a highlighted selection](../media/ui-browser.jpg)

Select **Look** to change the palette, backdrop and intensity. For softer pulses, choose **Calm** under **Feel**. Drag the scene to orbit and scroll or pinch to zoom in a flat window. In creature scenes the primary drag interacts with the creatures, so use the right mouse button to orbit. In AR, move around the sculpture or select **Recenter** in Look.

![Unity handheld layout preview showing the dock, audio choices and Look controls](../media/ui-phone.jpg)

## Reproduce the checks

These are Unity 6000.3.14f1 development player captures on macOS. The portrait and landscape views use handheld layout mode in the same player. Available sources reflect the Mac. Phone hardware, the system file dialog and AR camera tracking need separate checks.

Build **XR Music Viz → Build Desktop Windowed Player**. From the project root, launch one test at a time. Leave the window in front and avoid moving the pointer while the virtual mouse, keyboard and touchscreen drive the player. If another app takes focus, Unity can miss clicks. Check for the pass line in each log.

```sh
app="$PWD/Builds/Desktop/XRMusicViz.app"
for size in 1280x800 390x844 844x390; do
  case "$size" in
    1280x800) handheld="" ;;
    *) handheld="-uiHandheld" ;;
  esac
  log="$PWD/Builds/ui-$size-$$.log"
  open -n -W "$app" --args -screen-width "${size%x*}" -screen-height "${size#*x}" \
    -screen-fullscreen 0 -force-metal -uiSelfTest -uiCaptureSize "$size" $handheld -logFile "$log" &&
    grep 'UI-SELFTEST PASS' "$log" || break
done
```

The self-test exercises navigation, gallery filters, Help, Look, playback, the loop deck, beat editing and dock visibility. It loads a temporary silent WAV and checks that a corrupt file leaves the previous source playing and a late import cannot override a newer selection.

To capture the controls, choose Arcane Synth before closing the player. This command saves nine screens and a manifest without requesting microphone access. The set includes the first-run hint, gallery, Look, Audio, synth pads, beat editor, both Help tabs and dock.

```sh
open -n -W "$PWD/Builds/Desktop/XRMusicViz.app" --args \
  -uiCapture "$PWD/Builds/UiScreens/landscape" -uiCaptureScreensOnly -uiCaptureQuit \
  -uiHandheld -uiCaptureSize 844x390
```

The following results are from the December 28, 2026 macOS development player before the loop deck and beat editor checks were added. Window dimensions are in pixels.

| Layout | Window | Virtual input checks |
| --- | --- | --- |
| Handheld portrait | 390 × 844 | 37/37 |
| Handheld landscape | 844 × 390 | 37/37 |
| Tablet portrait | 1024 × 1366 | 37/37 |
| Desktop | 1600 × 900 | 37/37 |
| Wide desktop | 2450 × 1280 | 39/39, including mute and restore |

### Layout review

| Screen | What to verify |
| --- | --- |
| First launch and dock | Phosphor Chandelier and the active input fit. The scene and audio controls sit on two rows in portrait. The amber play button stays distinct from the source selector. |
| Scenes | The current scene is checked. Resizing fills the available width with two to five columns. The six filters and All remain reachable. |
| Audio | The menu shows a check beside the active source. Cancelling the picker leaves playback unchanged. File errors provide a next step. |
| Look | The palette labels remain visible. Narrow layouts divide four backdrops into two balanced rows. Scroll for Recenter, Shuffle and Privacy on short displays. |
| Help | The current explanation updates during Auto. Both tabs and Close stay visible while the content scrolls independently. |
| Hidden controls | Press H or tap the scene to restore the dock. A tap outside an open sheet closes it without also hiding the dock. |

## Earlier captures from December 2026

These screenshots record older builds for comparison. The current dock replaces their control rows and the app now launches on Arcane Synth.

**When:** 5 Dec 2026, about 9:19am America/Los_Angeles  
**How:** Unity editor Game view, Play mode, **Flat**, **1600×900**. Meta XR Simulator was the system OpenXR runtime; this capture left that runtime in place and did not start XR, so the view is the windowed panel, not an immersive session.  
**Build:** the editor player at the time, not a separate `Builds/Desktop/XRMusicViz.app` launch.

**Built player, 8 Dec 2026:** `Builds/Desktop/XRMusicViz.app` from `DesktopWindowBuild` was launched on macOS. Run with `-uiSelfTest`, it drove the on-screen controls with a virtual mouse and keyboard and passed all 15 checks, in the desktop layout and with `-uiHandheld`. The screenshots below are older and show the previous panel.

The on-screen panel is the primary control. The world HUD is the same actions as poke buttons in front of the camera. Shots isolate one surface. These PNGs predate the current controls. The headset world HUD is the Quest photo in [quest-3.md](quest-3.md).

### On-screen panel

Title reads **XR Music Viz · on-screen Flat**. Rows: Source, Visual, Palette, Background, Pin, Recenter, Feel. Footer: `S` source, `V` next, `,` previous, `P` palette, `B` background, `G` pin, `R` recenter, `[` `]` feel.

Rest state after boot: source **Clip (dopamine-by-kv)**, visual **Crown Bars**, palette **Synthwave**, background **Solid**, pin **free**, recenter **overhead**, feel **Normal** with an empty meter (`B---- M---- T----  -- bpm`). The bundled clip had not filled the meter yet.

![On-screen panel at rest](images/desktop-macos/onscreen-panel.png)

### World HUD

Same rest state, drawn as a world-space panel. Status text (source, visual, palette, background, Solid / free, the meter) shares the panel with the hint "Recenter places it overhead" and the buttons **Source**, **Visual**, **Palette**, **Background**, **Recenter**, and **Pin**. The lines overlap. That is how the mesh sits in this Game view, not a crop error.

![World HUD](images/desktop-macos/world-hud.png)

### Source

**Next** on Source moved from `dopamine-by-kv` to **Clip (elevation-by-damtaro)**. There is no separate picker window. The Source row is the picker.

![Source row after Next](images/desktop-macos/source.png)

### Visual catalog and palette

**Next** on Visual and Palette: **Multi-Ring Spectrum**, palette **Ocean**. The catalog is the visual list behind those buttons (45 visuals when this was captured). This shot is that control, not a contact sheet of every visual.

![Visual and palette](images/desktop-macos/visual-palette.png)

### Feel

The Feel row is the name plus the meter. **Cycle** walks Calm → Normal → Live. These three frames are still on the clip, so the bars stay empty. The words change.

![Feel Calm](images/desktop-macos/feel-calm.png)

![Feel Normal](images/desktop-macos/feel-normal.png)

![Feel Live](images/desktop-macos/feel-live.png)

### Music meter

Switched to **Demo signal** and waited for a beat frame. The row reads **Normal  B###- M#--- T#---  60 bpm  BEAT**. The manifest recorded `music-beat-frame: True` and `music-bpm: 60`.

![Music meter on a beat](images/desktop-macos/music-meter.png)

### Background

**Next** moved background from **Solid** to **Gradient**. The row is the control. This crop does not include the dome.

![Background Gradient](images/desktop-macos/background.png)

### Recenter

**Place** calls the same recentering as the `R` key. The row stays **overhead**. Pin stays **free**.

![Recenter](images/desktop-macos/recenter.png)

### Loopback

**Loopback** was selected. Under the panel: **Loopback [Simulated]: capturing — Simulated loopback capturing.** The editor uses the simulated backend when no BlackHole device is required for the tour. Source row reads **Loopback**.

![Loopback status](images/desktop-macos/loopback-status.png)
