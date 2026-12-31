# Quest 3 first session

Download the [build 7 APK](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-7/VibeVision-Quest3-Controls-v7-DebugSigned.apk) and [SHA256SUMS](https://github.com/mrhegemon/VibeViz/releases/download/quest-build-7/SHA256SUMS) to the same folder. The APK is debug-signed for sideloading. The [release guide](../../docs/releases.md) lists the checksums, what changed and what still needs headset testing.

## Install build 7

Enable Developer Mode, connect the headset with a data cable, wake it and approve USB debugging. With Android platform tools installed, run the following in your download folder. If build 7 is already installed, skip to the [read-only check](#read-only-check-for-the-public-release).

```sh
grep 'VibeVision-Quest3-Controls-v7-DebugSigned.apk$' SHA256SUMS | sha256sum -c -
adb devices -l
```

Continue only if the hash passes and you see an authorized Quest 3. Replace `SERIAL` below with the identifier on **that row**, especially if another Android device is connected. The install updates the app in place. If the signature differs, stop and check the installed copy before removing anything.

```sh
adb -s SERIAL install -r VibeVision-Quest3-Controls-v7-DebugSigned.apk
```

To verify the install, run this from the repository root with Python 3.8 or newer.

```sh
python3 tools/quest/preflight.py --serial SERIAL --expected-code 7
```

## Five-minute check

Open **Vibe Vision** under **Unknown Sources**. Start seated with space for your hands. Sound can start immediately and scenes can flash. Use a low volume and **Feel → Calm** for reduced flashes. The synth is enough for this pass.

1. **Find the controls.** Point at **?**. Its hint should appear immediately, even during the first-run Calm notice. An upgrade can skip that notice. Open Explain, change scenes once and check that the text follows. Hide the panel, then face either open palm toward you for half a second. Expect one summon. Repeat with the other hand.
2. **Test Record and recovery first.** Open **Pads** and poke through **Record** once. Draw your finger back slowly. The label should stay **Finish**. Play **OCT**, then hold a right pinch in open air until you hear the harp. Open the Quest system menu during the take. Return to the app and release. Expect **Overdub** and a repeating take. The live harp should end, leaving only the recording and its natural decay. The scene should stay put.
3. **Lose tracking on purpose.** Move a pinched hand out of view, then bring it back still pinched and move across a pad. Expect no strike. Open your fingers, withdraw and tap again. Expect one hit. In open space, try a quick 10 cm right pinch-swipe and release within half a second. Expect one scene change. Try a steady hold instead. Expect a note.
4. **Try controllers.** Repeat the return test with a held trigger. If a controller wakes with **B** held, the scene should stay put until a fresh press. In **Normal**, compare a slow and a fast tap with each controller. Expect one pulse on the striking side and a stronger pulse on the faster tap. With **Pads** open, loop playback alone should feel quiet. **Calm** should stop vibration.
5. **Check timing and reach.** Watch the step lights against the audible beat for four bars. Note whether the lights lead, lag or drift. Reach both end pads and look around the busiest scene you tried. Repeat standing if comfortable. Note any hitch and the scene name.

For the new controls, bookmark a scene, find it under **Scenes → Favorites** and return to **Recent**. Open **Audio → Perform**, enable count-in, record two layers and save a copy. Change the backing beat with **Audio → Edit beat**. **Clear loop → Undo clear** should restore the layers and leave the edit alone. Relaunch and check that the edit survived, then load the earlier copy. Confirm that the original beat returns.

Try the defaults before adjusting **Setup**. Change one of distance, drop, size, tilt, swipe distance, pointer smoothing or air hand at a time. With **Stats** enabled, note FPS and p95 frame time. If visuals lead sound, increase **Sync** in 25 ms steps. Report fixed offset and gradual drift separately.

Record the build, OS, scene, seated or standing, input side, action, expected result, observed result and how often it happened. Leave out serial numbers and private audio. A perceived delay is useful to report even if you cannot measure milliseconds.

For a longer pass, use the [full device checklist](../../docs/ui/current.md#test-evidence-and-device-checks). The [instrument guide](../../docs/VR-INSTRUMENTS.md#four-bar-looper) covers overdub, undo and the difference between a held note and loop playback.

## Read-only check for the public release

With [build 7](../../docs/releases.md) installed, run the following command from the repository root with Python 3.8 or newer.

```sh
python3 tools/quest/preflight.py
```

The default check requires an authorized Quest 3 and the enabled package `com.mrhegemon.xrmusicviz` at version code **7** for the current Android user. It also reports the Android version, OS build, battery level and process status when available. A stopped app is fine.

- If multiple devices are connected, use `adb devices -l` to identify the Quest 3 locally. Pass `--serial SERIAL` to the script. Device selection fails before any shell command if the listing cannot identify the selected headset as a Quest 3.
- Use `--adb /path/to/adb` if platform tools are outside your PATH. To test a different build, supply its version code with `--expected-code`.
- Exit code 0 confirms the model and installed package checks. Exit code 1 means the check failed. Exit code 2 means the arguments need correction. Verify the download checksum separately.

The script never installs, launches or modifies an app. It keeps device IDs in memory for selection and leaves them out of its report. No logcat, screen captures, data uploads or output files are involved.

Run the offline tests with `python3 -B -m unittest discover -s tools/quest`. These simulate ADB and make no device connections.
