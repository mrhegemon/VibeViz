# Vibe Vision review and delivery plan

The [current controls guide](ui/current.md) covers Quest build 7 and the Phase 9 Linux preview. The [28 December screen review](ui/review.md) documents earlier web, desktop, handheld and headset tests, including a separate Quest diagnostic build. The [player guide](guide.html) explains how to choose an input and restore playback after a browser permission prompt.

## What to build next

**Let a friend finish your four bars.** Today you can share the look and groove from the browser, or save a performance on one native device. The missing step is letting another person hear your exact pattern, change a single hit and send it back. Start with one 16-step bar. A working exchange between two browsers is more valuable than a larger catalog that still leaves every take on one device.

Try the current boundary with [Pulsar Ridge in Calm](https://lab.liambroza.com/VibeViz/play.html?scene=pulsar&palette=aurora&feel=calm&groove=synthwave). Play the synth, tap a chord, choose **Sets → Copy link**, then open the link in a second browser. The recipient gets the scene, palette, intensity and groove. The chord stays behind. The [platform guide](compare.html) covers what ships today.

### Proposed work after the build 7 checks

| Priority | Surface | Experience to prototype | How to tell it works |
| --- | --- | --- | --- |
| 1 | Browser and mobile | Add one editable bar to Sets. Give the phone a thumb-sized step grid, **Undo** and a native share action with a copy-link fallback. Let the recipient hear it, edit one step and save a new version. | Two people trade a beat on phones without a login. Rotation keeps the selected lane and step. A recipient opens in silence and can return to the original. Old four-setting links still work. |
| 2 | Native Unity | Add named takes with a timestamp and a short audition. Let Linux export an event-only performance file. Preview an import before choosing **Save as new**. Build out to four bars, chords and harp after the one-bar exchange works. | A fresh profile plays the same strikes at the same steps. Reject corrupt or newer files without changing the active take, automatic save or manual copy. |
| 3 | Desktop | Make a second window for the audience. Keep the mixer and upcoming scene on the laptop. Send just the visual to a projector, and cue a switch at the next bar of the synth. | The audience never sees a picker or menu. The player can cancel the cue, recover after unplugging the projector and return to one window without losing the beat. |
| 4 | Quest and other headsets | Teach reach through a short call-and-response. Put the pads at a comfortable height, echo a three-hit pattern, then show a swipe trail and let either palm restore the panel. Offer a seated, one-controller path. | On a worn headset, compare time to first clean loop, missed notes and accidental scene changes against build 7. A tracking interruption releases every note. No calibration is required to skip directly to listening. |
| 5 | WebXR | Keep the current particle view as the reliable first stop. After measuring frame time, try one second scene such as Pulsar Ridge. Preview the next scene in a stereo panel and let the listener recenter while seated. | Both eyes show the same selection. Switch on a synth bar without restarting audio. Exiting or refusing VR restores the original 2D scene and playback state. Keep the single-view path if frame times regress. |

### Smallest useful release

1. **One bar, two listeners.** Define a versioned pattern for kick, snare, hi-hat and bass. Reuse the groove as the tempo source. Check that a browser and Unity agree about lane order, bit order and the first downbeat for every groove. Use the existing [web sets](web/sets.js), [beat pattern](../Assets/XrMusicViz/Core/BeatPattern.cs) and [native save format](../Assets/XrMusicViz/Core/SynthPerformance.cs) as references.
2. **Separate sharing from storage.** Keep existing links valid. Include only explicit musical settings and events. Leave audio, filenames, recordings, device IDs and local preset names on the sender’s device. For a native-only scene, offer a labeled browser substitute and preserve the original ID when saving a copy.
3. **Test the handoff.** Start on a phone, change a kick on step 16, open the result on a laptop and reply with a different snare. Replay both versions. The original must remain unchanged. Allow cancellation at each step.
4. **Verify hardware in parallel.** Run [phase 13](#13-device-and-listener-checks) before promising hand accuracy, passthrough, immersive performance or measured audio latency. Keep room-anchored instruments and real-time shared spaces behind those checks.

## Earlier review

Baseline [7884f84](https://github.com/mrhegemon/VibeViz/tree/7884f84). The app has two different entry points. The Unity project has 80 scenes. The browser has 12 interpretations, a working synth and a separate WebXR particle view. The first visit should make it easy to see something interesting, play it with sound and return to the same scene.

## What the review found

| Priority | Evidence in the baseline | Response |
| --- | --- | --- |
| High | The browser microphone passed through an analyzer connected to the output. Playing or pausing the beat could leave the UI out of sync. | Fixed the signal path and playback status. Test that a paused microphone track stops and that a late permission grant is discarded. |
| High | The homepage combined 80 native visuals, 12 browser scenes and immersive VR. The WebXR renderer actually draws its own particle view. | Separate the collections and the [platform guide](compare.html). Keep the simulator label next to each set of native films. |
| High | [StoreIdentifiers.cs](../Assets/XrMusicViz/Core/StoreIdentifiers.cs) and the listing guides linked to a previous repository. The privacy page omitted web radio and Android imports. | Corrected the links and documented local storage, radio connections and file caching. |
| Medium | Tab intercepted focus traversal. [The renderer](web/scenes.js) read CSS variables once per projected point. The gallery had no route into a chosen scene. | Restore standard focus navigation, read layout once per frame and launch by scene ID and palette. |
| Before distribution | The original Unity project included seven third-party recordings, one captured thumbnail and a promo recording clock that ran during warm-up. | See milestones 2 and 3. |

## 1. Rebuilt website and browser player

- Show moving artwork from the visual engine immediately. Let people stop it. Start sound only on a deliberate action. Keep a still for reduced motion and for browsers without the required graphics features.
- Give all 12 web scenes a preview and a direct link to the corresponding instrument. Make the 80 native names searchable by group. Explain which features work in each runtime, and label simulator footage.
- Cut a landscape trailer and a vertical short from the existing captures using the synth soundtrack. Keep the original clips available. Keep development recordings outside the site.
- Test the path from gallery to performance with keyboard, touch-sized layouts, fresh preferences, stored preferences, denied permissions and a local file. Check all public links and media from a project subdirectory. Keep GitHub Pages serving docs/ without a build.

**Verification.** [Web test and capture instructions](../tools/web/README.md) include the launch, audio routing and keyboard tests. The native checks now run on .NET 8. Chromium layout checks do not replace the physical tests below.

## 2. Reproducible native builds and audio

The [native checks](../README.md#tests) use Unity **6000.3.14f1** and .NET **8**. Re-run them on the exact source and packages intended for distribution.

| Area | Change | Evidence from the Linux verification run |
| --- | --- | --- |
| Startup | Arcane Synth is the default. Silent drives visuals without playback. Both choices persist across temporary inputs. A file, microphone or system input needs a new selection. | PlayMode covers both built-ins, legacy silent settings and unavailable tracks. Three separate desktop launches started with Arcane Synth, Silent and Arcane Synth in sequence. |
| Recording rights | Removed the seven third-party samples, scene bindings and automatic imports. Gallery capture uses a generated signal. See the [recording inventory](LICENSING.md) for historical versions. | Source, packed asset and output scans run on release builds. A test file with a WAV extension in a nested StreamingAssets folder stopped a real Android XR build. |
| Promo sync | The first 12 updates warm up an isolated synth and analyzer. The renderer then advances 1,600 stereo sample frames per 30 fps image at 48 kHz. | Two full VR synth renders had 420 images and 672,000 identical stereo frames apiece. The .NET check also matched two 22-second takes with extra callbacks and reads. Existing website footage predates this change. |
| Player behavior | Both Android XR formats carry a profile-specific build flag. The phone and Android XR Play bundles can share an application ID. The picker requires a supported backend. Capture switches and pose logging are limited to development and editor runs. | The APK and AAB were built locally with a debug signing certificate. Inspect the final merged manifest, permissions and certificate before submission. |
| Gallery | Repaired the eight wire visuals and four fractals. Added a blank-image check during capture. Fixed the inherited cubemap setting and imported 80 thumbnails as 2D textures. | All 80 scene names and resource keys were checked. Unity loaded each 320 × 200 texture. Missing or duplicate entries block a scripted release. |
| Tests | Run the three .NET checks, EditMode, PlayMode and both UI layouts. | 48 EditMode and 6 PlayMode tests passed. Both desktop and handheld layouts passed 20 input checks in a desktop player. |

**Outstanding before release.** The Linux editor used flat rendering and simulated inputs. It logged missing native OpenXR support and an editor search-index exception during capture. Confirm tracking, camera, permission prompts, file selection and audio latency on hardware. Check signing, Apple exports and the merged Android permissions, including any added by XR packages. The owner still needs to review copies of the retired recordings in repository history.

## Controls and gesture update

The [interaction guide](ui/current.md) covers the redesigned player, headset panel and gesture tests. The desktop build now excludes headset startup settings that caused Unity serialization errors on Linux. An earlier Linux run passed 72 EditMode cases, 6 PlayMode cases, 27 desktop input checks and 25 portrait input checks in the Linux player. The browser tests cover WebXR input lifecycles with simulated events. Headset comfort, aiming and timing still need the hardware pass below.

## 3. Prove the hardware experience

Start with one current Quest build and one phone. Record device, OS, commit, frame-time percentiles, worn comfort, hand reach, controller fallback, microphone permission denial and recovery, interruption/resume, and a full scene tour. Check Calm during scene transitions and bright passages. Only promote device claims backed by that matrix. Hold store submission until the [release checklist](store/release.md) and signing checks pass.

## 4. Give people a reason to return

The browser player now supports [saved sets and shareable links](guide.html#sets). It stores named sets locally. Links reproduce the scene, palette, intensity and synth groove without including the name, audio or file paths.

The moderated test is still pending. Check whether a new listener can start a scene, save a set, switch audio and reopen the set without instructions. Verify that a second listener can open the link and reproduce all four settings. Profiling on a worn headset is still pending before expanding WebXR beyond its single view. Defer shared rooms until one device can replay the same set reliably.

The [browser test](../tools/web/site.test.cjs) now opens a copied link in a separate, empty browser profile. It checks silent entry, all four controls, isolation from the sender’s paused file and set library, and the recipient’s ability to save and reopen the set after changing all four preferences. Observing two people attempt the task remains a separate usability check.

## 5. Play and layer a four-bar loop

The [four-bar looper](VR-INSTRUMENTS.md#four-bar-looper) first shipped in [Quest 3 build 4 and the Phase 5 Linux preview](https://github.com/mrhegemon/VibeViz/releases/tag/quest-build-4). Open **Audio input → Synth pads** or press **K** on desktop. Select **Record**, play a few pads or drag across the Air Harp, and wait for the pattern to repeat. Try **Overdub**, **Undo** and **Clear**. On a headset the same controls sit below the floating pads.

The Phase 5 looper stored musical events for one session. The [current native builds](releases.md) save events across launches. They exclude audio and keep the performance out of browser set links.

### What the offline checks establish

- The [audio checks](../tools/PromoAudioChecks/PerformanceLoopChecks.cs) compare replay with manually triggered input on all four grooves at 44.1 and 48 kHz. The loop shares the synth’s sample clock. Changing callback size from 127 to 2,048 frames produced identical samples. The warmed recording, overdub and playback check measured zero managed bytes over 1,440,000 stereo frames on .NET 8.
- Unity tests cover touches, ray pinches, held inputs, accidental slides toward Clear and an overdub that crosses the end of a loop. The Linux development player passed 38 desktop and 36 portrait input checks with simulated mouse and keyboard input. The packaged Linux player also recorded and replayed a pad hit on a virtual display.
- The [optional scene sweep](../README.md#tests) exposed one managed allocation per update in Room Surfaces. After caching the plane manager, the calibrated profiler counted zero main-thread allocation events in the measured update method across 80 scenes and 48,000 ticks. These measurements exclude drawing, tracking and the rest of the Unity frame.

## 6. Edit the backing beat

The [beat editor](VR-INSTRUMENTS.md#beat-editor) first shipped in the [Phase 6 Linux preview](https://github.com/mrhegemon/VibeViz/releases/tag/linux-phase-6). Press **E** or use **Audio input → Synth pads → Edit beat**. The grid is available on flat screens. Quest uses the floating deck and four-bar looper.

The grid controls one bar of kick, snare, hi-hat and bass. It shares the synth clock with the four-bar looper. The Phase 6 player kept groove edits until exit. Its **Clear beat** and **Restore** actions left recorded layers alone. The current builds [save edits with your performance](#11-return-to-a-performance). The synth readout uses the selected groove’s exact tempo. Quest build 5 brings the tempo readout to the headset and updates the pad LEDs to follow the last triggered step. Speaker and display timing still need a headset check.

### What the offline checks establish

- The [audio tests](../tools/PromoAudioChecks/BeatPatternChecks.cs) compared edited playback with manually timed hits as the beat wrapped from step 16 to 1 and the loop wrapped from step 64 to 1. All four grooves matched at 44.1 and 48 kHz with 127- and 2,048-frame callbacks. A warmed .NET pass measured zero managed bytes for 4,096 edits and audio callbacks.
- The [Unity tests](../Assets/XrMusicViz/Tests/EditMode/BeatPatternTests.cs) cover the original masks, separate per-groove edits, pause, restore and invalid cells. Eight offline renders of unedited grooves matched the build 4 source at both sample rates.
- The [Linux input checks](../Assets/XrMusicViz/Runtime/App/MusicVizApp.UiSelfTest.cs) reached all 64 cells at five window sizes. They exercise the playhead while paused, switching grooves, returning to the pads, editing during loop playback, simulated taps and switching from Silent. The virtual display cannot measure physical touch, speaker delay or tracking. One software-rendered Linux launch showed broken text. Six follow-up launches had legible labels, including with a reused shader cache. Check repeat launches on a physical GPU before promoting the preview.

## 7. Controller feedback and placement checks

The [Phase 7 release](https://github.com/mrhegemon/VibeViz/releases/tag/quest-build-5) paired Quest 3 build 5 with the Phase 7 Linux preview. It adds [controller feedback](VR-INSTRUMENTS.md#controller-feedback), keeps the beat editor on the selected steps through a resize and improves how Room Surfaces follows detected planes.

- **Pads.** A live strike requests one short pulse on the controller that played the note. Faster strikes request a stronger pulse. Opening the deck suppresses the usual beat vibration so a recorded loop cannot mask a live hit. **Feel → Calm** turns vibration off.
- **Beat editor.** Rotating or resizing keeps the last selected range or edited step in view. A round trip through a wider layout used to move steps 13–16 back to an earlier page.
- **Room Surfaces.** The bars now use the detected plane’s world center directly. The old code applied the plane transform twice. Rows are removed when their surface becomes too small or merges into another plane.

### What the offline checks establish

The [pad tests](../Assets/XrMusicViz/Tests/EditMode/ArcanePadRigTests.cs) cover direct and aimed strikes, overlapping inputs, interrupted tracking, holds and cooldowns. The [controller tests](../Assets/XrMusicViz/Tests/EditMode/ControllerHapticsTests.cs) exercise the pulse requests with simulated output. The [surface tests](../Assets/XrMusicViz/Tests/EditMode/RoomSurfaceVisualTests.cs) use synthetic table and wall bounds under a translated and rotated tracking origin.

The [handheld player checks](../README.md#tests) rotate the window in both directions and test all four hit targets in the final column. They also check that pausing and rotating leave the beat edits and playback position intact. The Linux development player passed 263 input checks across five window sizes.

Unity passed 105 EditMode and 6 PlayMode tests. The simulated controller output recorded no managed allocations over 4,096 updates after warm-up. A sweep of all 80 scenes recorded zero main-thread allocation events in 48,000 measured scene updates. These checks exclude hardware output and rendering.

Both downloads used Unity 6000.7.1f1 in isolated copies with development mode disabled. The project still pins 6000.3.14f1. Quest build 5 uses the same debug signing certificate and Android permissions as build 4. The APK passed offline checks and still needs a headset test.

## 8. Recover cleanly after an interruption

**Quest 3 build 6** was an internal test of interruption recovery. Repeat the [headset session](../tools/quest/README.md) with build 7. Start a take, strike a chord, hold a harp note and open the system menu. On return, listen for the recorded phrase and check that the live note has ended. This one exercise tests the looper, gesture cancellation and the headset's handling of focus.

- A finger that passes through a pad or **Record** must withdraw in front of the deck before another direct press. A held pinch or trigger cannot become a poke when tracking returns.
- Controller shortcuts follow the tracked controller on each side. After reconnection, a held button needs a release and a new press. An open left palm can summon the panel while Quest reserves the gesture.
- Hover and gesture hints take priority over the first-run Calm notice. The notice resumes when the panel is idle.
- Losing OpenXR input focus ends live input even if Android keeps the app running. It closes the current take, releases grabs, cancels pending swipes and stops controller pulses. Playback can resume with the recorded layer intact.

### What the offline checks establish

Unity passed 112 EditMode and 7 PlayMode tests, including a simulated overlay interrupting a take, a swipe and a grab. All 80 scenes completed 48,000 measured updates in total with zero main-thread allocation events. The Linux development player passed 53 input checks each at 1600 × 900 and 390 × 844 on a virtual display. The [read-only ADB check](../tools/quest/preflight.py) passed seven simulated tests, including a second device on the same computer.

The non-development ARM64 APK passed signature and audio checks and has the same certificate and permissions as build 5. It uses Unity 6000.7.1f1 in an isolated copy. The project stays pinned to 6000.3.14f1. These checks leave real OpenXR focus transitions, controller pulses, physical reach, audio latency and rendered frame times unverified.

## 9. Timing and recovery

The [UI review](ui/gaps.md) recorded the Phase 8 failures. Web Audio now schedules ahead independently of rendering. A simulated minute at 112 BPM stays on time at 60, 20, 15 and 10 FPS and with rendering stopped. New inputs reset tempo history. Calm can suppress visual flashes without suppressing the estimate. Native **Undo clear** recovers a cleared performance. Mute and volume remain reachable on narrow screens. Permission and decoder failures offer a recovery action.

## 10. Responsive controls

The browser has a touch-friendly file action, a short landscape layout, trapped drawer focus and reversible Sets previews. Native desktop uses **Ctrl+F** to search and **Tab** to move between controls. The beat grid accepts arrows and Space. Short, wide screens place the explanation beside the scene. Phones preserve first-use guidance after the AR disclosure and expose room scanning and fallback status. [File import](BUILDING.md) depends on each platform’s available picker.

## 11. Return to a performance

Favorites, 12 recent scenes, a steady flat camera and visual delay are device preferences. [Pads](VR-INSTRUMENTS.md#timing-and-storage) adds a metronome and four-beat count-in. The device keeps the latest synth performance and a separate manual copy. Loading or replacing the manual slot takes two actions. No audio samples or file paths enter those saves. Browser links still contain only scene, palette, intensity and groove.

## 12. Headset controls

[Quest build 7](releases.md) adds a thumbnail gallery, explicit source choice, a performance page, beat editing, either-palm recovery, adjustable placement, smoothing, swipe distance and air hand. Stats reports FPS and the 95th percentile of recent frame times. Sync delays visual analysis and the beat marker in 25 ms steps. WebXR explains its separate particle scene before entry and draws Help, playback and Exit VR controls for both eyes.

Build 7 passed 138 EditMode and 8 PlayMode tests. The Linux development player passed 264 input checks across four window sizes. The sweep covered 600 updates in each of 80 scenes with zero main-thread allocation events in the measured calls. It excludes rendering, GPU work and speaker latency.

Use [the release tag](https://github.com/mrhegemon/VibeViz/tree/quest-build-7) for the source of both published binaries. The merge into main also includes the parallel OpenXR input and landscape layout changes. That integration passed 151 EditMode tests, 8 PlayMode tests and 292 input checks on Linux. The browser checks covered 40 layouts in each of Chromium and WebKit, low sample rate WAV playback and simulated WebXR entry and exit.

## 13. Device and listener checks

Start with the [build 7 headset session](../tools/quest/README.md), then use the [platform acceptance checks](ui/gaps.md#platform-checks). Linux builds and simulated tests cannot establish physical timing, tracking accuracy or comfort. Use the [Quest 3 build 7 and Phase 9 Linux downloads](releases.md) for the next round of testing.

| Where | Next check | Evidence to collect |
| --- | --- | --- |
| Quest 3 | Play a complete loop seated and standing. Compare soft and fast strikes with each controller. Switch to hands, try Calm and interrupt a take with the system menu. Test the [gesture checklist](ui/current.md#test-evidence-and-device-checks), Explain, passthrough and recovery. | Build and OS, pulse strength and timing, missed or duplicate inputs, reach, jitter, stuck notes, speaker-to-display delay and frame-time percentiles over the full scene tour. |
| Pico, Android XR and XREAL | Confirm first frame, controllers, hand permissions, background choices and recovery with only Select. | Actual bindings, usable fallback and whether the offered passthrough mode works. |
| WebXR | Start from silence and again during playback. Use Help, Pause and Exit with each input and cancel entry. | Original scene, source and playback state on return. |
| Other desktops and Apple | Test file choice, cancellation, decoding, denied mic and keyboard input on macOS and Windows. Export iOS and visionOS with Xcode. Check gaze, pinch and resizing in the visionOS window. | OS, focus, targeting, native picker and permission outcomes. |
| Phone | Test camera placement and plane acquisition in Room Surfaces, deny and retry microphone access, import a local file, then record and clear a layer by touch. | Device, OS, permission behavior, real touch targets and what happens on resume. |
| Two listeners | Ask one person to create a set while playing a private file and send a link. Have the other reopen it, describe the settings and keep their own copy. Avoid hints on the first attempt. | Which actions required help, whether audio started unexpectedly and whether the two sets match. |
| Beat editor | Try changing orientation with the last page selected. Ask a listener to edit the backing beat and clear it while keeping a recorded loop. | Confirm that all rows remain reachable and the listener can distinguish **Clear beat**, **Reset to preset** and **Clear loop**. Verify physical reach on the headset pages. |
| Release | Recheck the pinned Unity toolchain, store signing, permissions, Apple exports, device results and the [recording history](LICENSING.md). | [Submission checklist](store/release.md) for each target. The local debug signature is for sideloading. |

Keep the pads attached to the panel until a headset can verify plane acquisition, permissions, tracking loss and clearance for the curved deck and loop controls. The Room Surfaces fix does not enable Quest scene access. MIDI and OSC remain optional. Shared rooms and more immersive browser scenes remain deferred pending the checks in phase 4.
