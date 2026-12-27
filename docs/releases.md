# Release downloads

## Quest 3 with Explain Mode

[**Download the Quest 3 APK (39 MB)**](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-3/VibeVision-Quest3-Explain-v3-DebugSigned.apk) · [Release notes](https://github.com/mrhegemon/VibeViz/releases/tag/quest-build-3) · [SHA-256 checksum](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-3/SHA256SUMS) · [PolyForm Noncommercial License 1.0.0](https://polyformproject.org/licenses/noncommercial/1.0.0/)

Vibe Vision 1.0 (build 3) is a debug-signed ARM64 APK for sideloading. It passed offline checks for hand gestures, audio sync and all 80 scene explanations. Installation, tracking accuracy, latency and performance still need testing on a physical headset. Some scenes contain flashing lights.

1. Enable Developer Mode on your Quest 3. Connect it to your computer by USB and approve debugging in the headset.
2. With Android platform tools installed, run the following command from the folder containing the download.

   ```sh
   adb install -r VibeVision-Quest3-Explain-v3-DebugSigned.apk
   ```

3. Open **Vibe Vision** from **Unknown Sources** in the app library. Face your left palm toward you to open the panel. Select **?** beside the scene title to see how the music drives the motion. The explanation follows you as you change scenes.

Builds 2 and 3 use the same signing certificate. If Android reports a signature mismatch with an older install, back up any local data before uninstalling it.

[Headset controls](https://mrhegemon.github.io/VibeViz/guide.html#native) · [Privacy](privacy.md) · [Audio sources and licensing](LICENSING.md)

## Building from source

GitHub Releases hosts the APK. Local build outputs stay out of Git. The menus below are under **XR Music Viz** in Unity.

| Target | Build menu | Local output | Application ID |
| --- | --- | --- | --- |
| Quest | Build Quest APK | `Builds/Quest/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz` |
| Pico | Build Pico APK | `Builds/Pico/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz.pico` |
| Android XR | Build Android XR APK | `Builds/AndroidXR/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz.xr` |
| Android phone AR | Build Android AR APK | `Builds/AndroidAR/XRMusicViz.apk` | `com.mrhegemon.xrmusicviz.phone` |
| iOS | Build iOS Xcode Project or Build iOS Simulator Xcode Project | `Builds/iOS` or `Builds/iOSSimulator` | `com.mrhegemon.xrmusicviz` |

Menu builds are development builds. The published APK used the Quest batch builder with `-development 0 -questVersionCode 3`. The project uses the procedural Arcane Synth and includes no sample recordings. See the [build guide](BUILDING.md) for batch commands and additional targets, including desktop, visionOS and the macOS simulator.
