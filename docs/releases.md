# Release downloads

[**Quest 3 build 4** · APK · 39 MB](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-4/VibeVision-Quest3-Looper-v4-DebugSigned.apk) · [**Linux preview** · x86-64 · 40 MB](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-4/VibeVision-Phase5-Linux-x86_64.tar.gz) · [SHA-256 checksums](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-4/SHA256SUMS) · [GitHub release](https://github.com/mrhegemon/VibeViz/releases/tag/quest-build-4)

## Play a four-bar loop

Choose **Pads** on Quest or press **K** on Linux. Select **Record** and play the drum pads, chords or Air Harp. After four bars the pattern repeats. **Overdub** adds a layer, **Undo** cancels a take or removes the last layer, and **Clear** empties the loop. The loop keeps synth events in memory until you quit. It never captures microphone, file or system audio.

Choose **?** beside the scene title to see how each of the 80 scenes responds to sound. The synth can play on launch and some scenes flash. Choose **Calm** under **Feel** on Quest or **Look** on Linux to soften bright pulses.

## Quest 3 · build 4

Vibe Vision 1.0 is a debug-signed ARM64 APK for sideloading. **This build has only been tested offline.** Installation, hand tracking, audio latency and frame timing still need testing on a physical headset.

1. Enable Developer Mode on your Quest 3. Connect it by USB and approve debugging in the headset.
2. With Android platform tools installed, run this command from your download folder.

   ```sh
   adb install -r VibeVision-Quest3-Looper-v4-DebugSigned.apk
   ```

3. Open **Vibe Vision** from **Unknown Sources** in the app library. Face your left palm toward you to show the panel.

Builds 3 and 4 use the same signing certificate. If Android reports a signature mismatch with an older install, back up local data before uninstalling it.

## Linux · x86-64 desktop preview

Extract the archive and start the OpenGL launcher from a terminal.

```sh
tar -xzf VibeVision-Phase5-Linux-x86_64.tar.gz
./VibeVision-Linux/Play
```

Press **K** to open the deck and **L** to start or finish a take. Play the pads with **1–8** or drag across the Air Harp. The launcher uses single-threaded rendering for text clarity. This preview runs on a flat display.

## Verification and terms

Both packages used Unity 6000.7.1f1 in isolated project copies with development mode disabled. The project stays pinned to 6000.3.14f1. All 85 EditMode and 6 PlayMode tests passed. Offline audio checks matched loop playback across callback sizes at 44.1 and 48 kHz. The packaged Linux player recorded and replayed a loop on a virtual display.

[Controls](https://mrhegemon.github.io/VibeViz/guide.html#native) · [Privacy](https://mrhegemon.github.io/VibeViz/privacy.html) · [PolyForm Noncommercial License 1.0.0](https://polyformproject.org/licenses/noncommercial/1.0.0/) · [Linux libdecor notice](https://github.com/mrhegemon/VibeViz/blob/quest-build-4/docs/libdecor-license.txt)

## Building from source

GitHub Releases hosts the APK and Linux archive. Local build outputs stay out of Git. The menus below are under **XR Music Viz** in Unity.

| Target | Build menu | Local output | Application ID |
| --- | --- | --- | --- |
| Quest | Build Quest APK | `Builds/Quest/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz` |
| Pico | Build Pico APK | `Builds/Pico/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz.pico` |
| Android XR | Build Android XR APK | `Builds/AndroidXR/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz.xr` |
| Android phone AR | Build Android AR APK | `Builds/AndroidAR/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz.phone` |
| iOS | Build iOS Xcode Project or Build iOS Simulator Xcode Project | `Builds/iOS` or `Builds/iOSSimulator` | `com.mrhegemon.xrmusicviz` |

Menu builds are development builds. The published APK used the Quest batch builder with `-development 0 -questVersionCode 4`. The project uses the procedural Arcane Synth and includes no sample recordings. See the [build guide](BUILDING.md) for batch commands and additional targets, including desktop, visionOS and the macOS simulator.
