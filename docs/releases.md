# Release downloads

[Quest build 7 and Phase 9 release notes](https://github.com/mrhegemon/VibeViz/releases/tag/quest-build-7) · [SHA-256 checksums for both downloads](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-7/SHA256SUMS)

| Platform | Download | What changed |
| --- | --- | --- |
| Quest 3 · build 7 | [Sideload APK · 39 MB](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-7/VibeVision-Quest3-Controls-v7-DebugSigned.apk) | Browse 80 thumbnails, adjust reach and gestures, recover the panel with either palm and edit beats in the headset. |
| Linux x86-64 · Phase 9 | [Desktop preview · 40 MB](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-7/VibeVision-Phase9-Linux-x86_64.tar.gz) | Search with Ctrl+F, navigate the beat grid by keyboard, open local tracks and restore your performance after a restart. |

Check the SHA-256 for your download before installing. On Linux run `sha256sum` followed by the filename. If you downloaded both files and the checksum list to the same folder, run `sha256sum -c SHA256SUMS` there.

```text
e794cc63ce5029cf1da413df619a43f58d8c7dea02b398af519bf3c9545d0ced  VibeVision-Quest3-Controls-v7-DebugSigned.apk
016182ed71c426eba2b14ddf3893040bdd55c1da5dc23e48cb76c5534e64080d  VibeVision-Phase9-Linux-x86_64.tar.gz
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

## Linux · Phase 9 desktop preview

Extract the archive and start the OpenGL launcher from a terminal.

```sh
tar -xzf VibeVision-Phase9-Linux-x86_64.tar.gz
./VibeVision-Linux/Play
```

Press **E** to open the [16-step beat editor](https://mrhegemon.github.io/VibeViz/guide.html#beat-editor). Use the arrow keys and **Space** to toggle a kick on step 16, then listen as the bar repeats. **Clear beat** empties the grid and **Reset to preset** restores the current groove. Both leave recorded loops intact. Press **K** to open the pads and **L** to start or finish a take. Play with **1–8** or drag across the Air Harp.

To open a local MP3, WAV or Ogg file, install Zenity or KDialog in `/usr/bin` and choose **Audio → Open a file**. The synth runs without a file picker.

## Verification and terms

Both packages used Unity 6000.7.1f1 with development mode disabled in isolated project copies. The project stays pinned to 6000.3.14f1.

The release source passed 138 EditMode tests, 8 PlayMode tests and 264 input checks across four window sizes. Edited playback matched manually timed hits at 44.1 and 48 kHz. The extracted Linux player restored a recorded loop, edited beat and mute state after restart and opened a silent WAV through Zenity.

Linux tests used software rendering on a virtual display. The [Play launcher](../tools/linux/Play) limits Unity workers to address intermittent missing text on the test host. The beat editor heading rendered consistently across six launches with that setting. Physical GPU and speaker checks remain open.

[Controls](https://mrhegemon.github.io/VibeViz/guide.html#native) · [Privacy](https://mrhegemon.github.io/VibeViz/privacy.html) · [PolyForm Noncommercial License 1.0.0](https://polyformproject.org/licenses/noncommercial/1.0.0/) · [Linux libdecor notice](https://github.com/mrhegemon/VibeViz/blob/quest-build-7/docs/libdecor-license.txt)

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
