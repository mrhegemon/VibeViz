# Release downloads

| Platform | Download | Release and verification |
| --- | --- | --- |
| [Linux x86-64 · shareable beats](#linux-shareable-beats) | [Desktop preview · 39.6 MB](https://github.com/mrhegemon/VibeViz/releases/download/linux-beat-links/VibeVision-BeatLinks-Linux-x86_64.tar.gz) | [Linux release notes](https://github.com/mrhegemon/VibeViz/releases/tag/linux-beat-links) · [Linux SHA256SUMS](https://github.com/mrhegemon/VibeViz/releases/download/linux-beat-links/SHA256SUMS) |
| [Quest 3 · build 7](#quest-3--build-7) | [Sideload APK · 39 MB](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-7/VibeVision-Quest3-Controls-v7-DebugSigned.apk) | [Quest release notes](https://github.com/mrhegemon/VibeViz/releases/tag/quest-build-7) · [Quest and Phase 9 SHA256SUMS](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-7/SHA256SUMS) |

The Linux preview can open a browser beat and send back a remix. Quest build 7 supports local editing. The APK is unchanged.

Run `sha256sum` followed by the filename and compare the result with the matching line below. Both releases use the name `SHA256SUMS` for different lists. Keep each list beside its own download.

```text
4352a246daa4d9c5dff13e9b447162e9ce7f497a6e987832aa4d59ebbdb7ba38  VibeVision-BeatLinks-Linux-x86_64.tar.gz
e794cc63ce5029cf1da413df619a43f58d8c7dea02b398af519bf3c9545d0ced  VibeVision-Quest3-Controls-v7-DebugSigned.apk
```

## Play a four-bar loop

The synth can play on launch and some scenes flash. Start at low volume. Choose **Calm** under **Feel** on Quest or **Look** on Linux to soften bright pulses. Select **?** beside the scene title to explore how each scene responds to sound.

Choose **Pads** on Quest or press **K** on Linux. Select **Record** and play the drum pads, chords or Air Harp. After four bars the pattern repeats. **Overdub** adds a layer, **Undo** cancels a take or removes the last layer, and **Clear loop** empties the loop. Select **Undo clear** before starting a new layer to recover it.

Both players save your latest synth performance on this device, including beat edits. Choose **Audio → Perform** on Quest or **Pads → Save & timing** on Linux for a metronome, a four-beat count-in or a separate saved copy. The saves contain synth events and settings. They exclude audio and file paths.

## Quest 3 · build 7

Vibe Vision 1.0 is a debug-signed ARM64 APK for sideloading. **This build has only been tested offline.** Installation, tracking, haptics, audio latency and frame timing still need testing on a physical headset.

1. Enable Developer Mode on your Quest 3. Connect it by USB and approve debugging in the headset.
2. With Android platform tools installed, run these commands in the download folder. Replace `SERIAL` with the identifier of the authorized Quest 3 shown by the first command.

   ```sh
   adb devices -l
   adb -s SERIAL install -r VibeVision-Quest3-Controls-v7-DebugSigned.apk
   ```

3. Open **Vibe Vision** from **Unknown Sources** in the app library. Face either open palm toward you for half a second to show the panel. Choose **Scenes** to explore the gallery or **Setup** to adjust panel placement, pointer smoothing and swipe distance.

Build 7 uses the same signing certificate and Android permissions as build 5. If Android reports a signature mismatch, check your existing installation and back up local data before uninstalling anything.

In **Audio → Edit beat**, use **Lane** to change instruments and **Show** to reach the second eight steps. If visuals lead the sound, increase **Setup → Sync** in 25 ms steps. Follow the [five-minute headset check](../tools/quest/README.md) to test gestures, controller pulses and recovery during recording.

## Linux shareable beats

Extract the archive and start the OpenGL launcher from a terminal.

```sh
tar -xzf VibeVision-BeatLinks-Linux-x86_64.tar.gz
./VibeVision-Linux/Play
```

1. Open [a beat in the browser](https://lab.liambroza.com/VibeViz/play.html?scene=pulsar&palette=aurora&feel=calm&groove=house&beat=1.2.9111101044449249) and choose **Copy link**.
2. Press **Ctrl+V** in the Linux player. The beat opens paused with the four-bar loop set aside. Press **J** to play. Click the snare on step 16.
3. Choose **Copy remix** and paste the link into your reply. **Open in browser** lets you check it first. Compare your result with [the example remix](https://lab.liambroza.com/VibeViz/play.html?scene=pulsar&palette=aurora&feel=calm&groove=house&beat=1.2.9111901044449249).
4. **Original** resets the grid to the incoming beat. **Esc** leaves the preview and restores your session. To keep the remix, choose **Keep beat**, then **Replace beat?** within five seconds. This updates the groove, scale and look while preserving your four-bar loop and manual copy.

![Linux editor playing the remix with a snare on step 16](ui/images/linux-beat-remix.png)

Beat links include one bar, the groove, scale, scene, palette and intensity. Audio, pad strikes, harp parts and four-bar loops stay on the device. Native-only scenes appear as Pulsar Ridge in the browser. The Linux preview now matches the browser’s bass pitches, so some older saved beats will sound different. See the [terminal launch example](BUILDING.md#linux-preview).

Press **E** to open the [16-step beat editor](https://lab.liambroza.com/VibeViz/guide.html#beat-editor). Use the arrow keys and **Space** to toggle a kick on step 16, then listen as the bar repeats. **Clear beat** empties the grid and **Reset to preset** restores the current groove. Both leave recorded loops intact. Press **K** to open the pads and **L** to start or finish a take. Play with **1–8** or drag across the Air Harp.

To open a local MP3, WAV or Ogg file, install Zenity or KDialog in `/usr/bin` and choose **Audio → Open a file**. The synth runs without a file picker.

## Linux · Phase 9 desktop preview

[Previous Linux archive · 40 MB](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-7/VibeVision-Phase9-Linux-x86_64.tar.gz) · [Previous release notes](https://github.com/mrhegemon/VibeViz/releases/tag/quest-build-7)

Phase 9 supports local editing and predates beat links. Extract it in a separate directory because both Linux archives use the folder `VibeVision-Linux`.

```text
016182ed71c426eba2b14ddf3893040bdd55c1da5dc23e48cb76c5534e64080d  VibeVision-Phase9-Linux-x86_64.tar.gz
```

## Verification and terms

The current downloads used Unity 6000.7.1f1 with development mode disabled in isolated project copies. The project stays pinned to 6000.3.14f1.

The Linux development player passed 80 interface checks at 1280 × 800. The packaged preview opened and returned a beat, restored the previous session on cancel and retained a confirmed edit after restart. Chromium and WebKit replayed the remix in mobile layouts. Offline audio checks covered 44.1 and 48 kHz and compared the bass pitches on all 16 steps across four scales.

The earlier Quest build 7 and Linux Phase 9 source passed 138 EditMode tests, 8 PlayMode tests and 264 input checks across four window sizes. Edited playback matched manually timed hits at 44.1 and 48 kHz. The extracted Phase 9 player restored a recorded loop, edited beat and mute state after restart and opened a silent WAV through Zenity.

Linux tests used software rendering on a virtual display. The [Play launcher](../tools/linux/Play) limits Unity workers to address intermittent missing text on the test host. Physical GPU and speaker checks remain open.

[Controls](https://lab.liambroza.com/VibeViz/guide.html#native) · [Privacy](https://lab.liambroza.com/VibeViz/privacy.html) · [PolyForm Noncommercial License 1.0.0](https://polyformproject.org/licenses/noncommercial/1.0.0/) · [Linux libdecor notice](https://github.com/mrhegemon/VibeViz/blob/linux-beat-links/docs/libdecor-license.txt)

## Building from source

GitHub Releases hosts the APK and Linux archive. Local build outputs stay out of Git. The menus below are under **XR Music Viz** in Unity.

| Target | Build menu | Local output | Application ID |
| --- | --- | --- | --- |
| Quest | Build Quest APK | `Builds/Quest/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz` |
| Pico | Build Pico APK | `Builds/Pico/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz.pico` |
| Android XR | Build Android XR APK | `Builds/AndroidXR/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz.xr` |
| Android phone AR | Build Android AR APK | `Builds/AndroidAR/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz.phone` |
| iOS | Build iOS Xcode Project or Build iOS Simulator Xcode Project | `Builds/iOS` or `Builds/iOSSimulator` | `com.mrhegemon.xrmusicviz` |

Menu builds are development builds. The published APK used the Quest batch builder with `-development 0 -questVersionCode 7`. The project uses the procedural Arcane Synth and includes no sample recordings. See the [build guide](BUILDING.md) for batch commands and additional targets, including desktop, visionOS and the macOS simulator.
