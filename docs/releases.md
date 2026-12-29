# Release downloads

[Phase 7 release notes](https://github.com/mrhegemon/VibeViz/releases/tag/quest-build-5) · [SHA-256 checksums for both downloads](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-5/SHA256SUMS)

| Platform | Download | What changed |
| --- | --- | --- |
| Quest 3 · build 5 | [Sideload APK · 39 MB](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-5/VibeVision-Quest3-Phase7-v5-DebugSigned.apk) | Velocity-sensitive controller pulses, exact synth tempo and updated pad lights |
| Linux x86-64 · Phase 7 | [Desktop preview · 40 MB](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-5/VibeVision-Phase7-Linux-x86_64.tar.gz) | The beat editor keeps the selected range or last edited step in view when the window changes size |

## Play a four-bar loop

Choose **Pads** on Quest or press **K** on Linux. Select **Record** and play the drum pads, chords or Air Harp. After four bars the pattern repeats. **Overdub** adds a layer, **Undo** cancels a take or removes the last layer, and **Clear** empties the loop. The loop keeps synth events in memory until you quit. It never captures microphone, file or system audio.

Choose **?** beside the scene title to see how each of the 80 scenes responds to sound. The synth can play on launch and some scenes flash. Choose **Calm** under **Feel** on Quest or **Look** on Linux to soften bright pulses.

## Quest 3 · build 5

Vibe Vision 1.0 is a debug-signed ARM64 APK for sideloading. **This build has only been tested offline.** Installation, hand tracking, audio latency and frame timing still need testing on a physical headset.

1. Enable Developer Mode on your Quest 3. Connect it by USB and approve debugging in the headset.
2. With Android platform tools installed, run this command from your download folder.

   ```sh
   adb install -r VibeVision-Quest3-Phase7-v5-DebugSigned.apk
   ```

3. Open **Vibe Vision** from **Unknown Sources** in the app library. Face your left palm toward you to show the panel.

Build 5 uses the same signing certificate and Android permissions as build 4. If Android reports a signature mismatch with an older install, back up local data before uninstalling it.

Open **Pads** and try a soft tap, then a fast strike. The app requests a stronger pulse on the controller that played the faster note. Loop playback alone leaves both controllers quiet while the deck is open. Close it for beat pulses or select **Feel → Calm** to turn vibration off. Physical strength and timing still need headset testing.

## Linux · Phase 7 desktop preview

Extract the archive and start the single-threaded OpenGL launcher from a terminal.

```sh
tar -xzf VibeVision-Phase7-Linux-x86_64.tar.gz
./VibeVision-Linux/Play
```

Press **E** to open the [16-step beat editor](https://mrhegemon.github.io/VibeViz/guide.html#beat-editor). Try a kick on step 16 and listen as the bar repeats. **Space** pauses or resumes playback. **Shift + J** cycles through the four grooves. Each keeps its edits until you quit.

**Clear beat** empties the grid. **Restore** brings back the preset. Both keep recorded loops intact. Press **K** to open the pads and **L** to start or finish a take. Play with **1–8** or drag across the Air Harp.

## Verification and terms

Both packages used Unity 6000.7.1f1 with development mode disabled in isolated project copies. The project stays pinned to 6000.3.14f1.

The Phase 7 source passed 105 EditMode tests, 6 PlayMode tests and 263 input checks across five window sizes. Edited playback matched manually timed hits at 44.1 and 48 kHz. The extracted Linux player kept steps 13–16 visible after widening and narrowing the window. These runs used software rendering on a virtual display. Testing on a physical GPU is pending.

[Controls](https://mrhegemon.github.io/VibeViz/guide.html#native) · [Privacy](https://mrhegemon.github.io/VibeViz/privacy.html) · [PolyForm Noncommercial License 1.0.0](https://polyformproject.org/licenses/noncommercial/1.0.0/) · [Linux libdecor notice](https://github.com/mrhegemon/VibeViz/blob/quest-build-5/docs/libdecor-license.txt)

## Building from source

GitHub Releases hosts the APK and Linux archive. Local build outputs stay out of Git. The menus below are under **XR Music Viz** in Unity.

| Target | Build menu | Local output | Application ID |
| --- | --- | --- | --- |
| Quest | Build Quest APK | `Builds/Quest/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz` |
| Pico | Build Pico APK | `Builds/Pico/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz.pico` |
| Android XR | Build Android XR APK | `Builds/AndroidXR/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz.xr` |
| Android phone AR | Build Android AR APK | `Builds/AndroidAR/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz.phone` |
| iOS | Build iOS Xcode Project or Build iOS Simulator Xcode Project | `Builds/iOS` or `Builds/iOSSimulator` | `com.mrhegemon.xrmusicviz` |

Menu builds are development builds. The published APK used the Quest batch builder with `-development 0 -questVersionCode 5`. The project uses the procedural Arcane Synth and includes no sample recordings. See the [build guide](BUILDING.md) for batch commands and additional targets, including desktop, visionOS and the macOS simulator.
