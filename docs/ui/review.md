# Vibe Vision screen review

28 December 2026 · [Controls and gestures](current.md) · [Browser guide](../guide.html) · [Native guide](desktop-macos.md) · [Earlier builds](index.md)

The two biggest problems were losing the chosen sound and losing space for the scene. A file could look broken when the browser needed a fresh tap to begin playback. Opening every music control at once left little space for the artwork on short screens. The updated player opens silently and offers **Open file**, **Play synth** and **Sources**. The instrument deck opens on demand.

## What changed

| Surface | Problem | Current behavior |
| --- | --- | --- |
| [Browser launch](../media/web-phone.jpg) | Starting the synth first made it hard to discover other audio choices. | Choose a file directly, open Sources with O or browse with S before playing. Calm stays available at launch. |
| [Sources](../media/web-sources.jpg) | A restricted first play looked like a bad file. A failed switch could start the synth. | Keep the selected file for a retry. Separate playback permission, decode, timeout and microphone errors. Preserve a working track during an unsuccessful switch. Stop the microphone when leaving it. |
| [Playback](../media/web-desktop.jpg) | The dock, scene and status text competed at narrow widths. | Group navigation and playback above scene and sound tools. Wrap the controls and use the measured panel size and safe area to position the scene. Select the current track to reopen Sources. |
| Pads, EQ and sync | The deck took up space while hidden behind a panel. EQ could appear to work on streams without analysis. | One tap returns to Pads. EQ, delay and level controls have distinct states. Streams without analysis say so and disable EQ. |
| Scenes, Explain and Sets | Long lists, close buttons and keyboard focus could get lost. | Keep selected scenes marked. Explain follows scene changes. Closing a panel restores focus. Saved links keep the four visual and groove settings without an audio path. |
| Home, library, guide, platforms and privacy | The number of scenes, input options and video sources differed across platforms. | Show 12 playable web scenes and 80 native thumbnails. Label the separate WebXR view and scripted footage. Explain permissions and local storage. |
| [Unity desktop](../media/ui-desktop.jpg) and [handheld](../media/ui-phone.jpg) | Spacing, accent colors and compact labels made actions hard to distinguish. | Align the scene, transport and Audio controls. Keep amber for Play and selected options. Shorten labels on compact layouts. Move the volume slider to Audio when needed on desktop. |
| [Unity Audio](images/desktop-audio.jpg) | A late file load could replace a more recent choice. | Keep the active track until decoding succeeds. Cancel obsolete requests. Report permission and file errors in the player. |
| [Unity gallery](../media/ui-browser.jpg), Look and Help | Uneven rows, tight edges and long text made large selections awkward. | Fit two to five columns to the view. Group palette and backdrop options. Scroll explanations separately from the Help tabs and Close button. |
| Native phone rotation | The iOS export inherited a landscape-only setting even though the desktop preview could show a portrait dock. | Enable upright portrait and landscape for the iOS and Android AR exports. Restore the previous portrait flag after building. |
| [Headset panel](images/controls-preview.png) and [Audio](images/sources-preview.png) | Cycling inputs could lead to an unwanted permission prompt. Pad boundaries overlapped. | Select an input by name, page through longer lists or go Back. Separate the pad hit targets and leave a gap. Keep utility actions below scene and sound controls. |
| [visionOS prototype](../../visionOS/Phosphor/Preview/room.jpg) | Effect selection, placement and sound controls needed to work before and inside the room. | Choose a scene, read its description and mute before opening. Change size, place or move the effect and close the room. This separate app plays its bundled demo. |

## Verification

| Run | Result and limits |
| --- | --- |
| Chromium and WebKit | 40 viewport and pointer combinations per engine, from 320 × 568 to 1920 × 1080. Launch, Sources, playback, Pads, Explain, EQ, Scenes and Sets passed checks for overflow, clipped default labels and 44 px controls. |
| Browser audio | Both engines detected the 1 kHz signal at the analyser from 8 kHz and 44.1 kHz PCM WAVs. Repeated file selection and a dropped file requiring a second tap passed. Microphone and radio failure paths use test doubles or local fixtures. |
| Additional formats | MP3, M4A, raw AAC, FLAC, WAV and Ogg Vorbis reached the analyser on both engines at phone and desktop sizes. One WebKit touch run opened FLAC paused at zero. Five repeats passed. The cause of the first pause is still unknown. The player now checks for an immediate pause before replacing the current source. The full rerun passed 24 of 24 combinations. |
| Site and renderer | Verified project-relative links, all 12 explanations and the 80 native entries. Exercised filters, dialogs, saved links, keyboard controls and motion preferences. The four updated films decoded with H.264 video and AAC audio. |
| WebXR | A simulated session with real WebGL covered denial, reference-space failure and fallback, both views, exit and paused re-entry. Gesture tests include tracking loss and interrupted holds. |
| Unity on macOS | [187 virtual input checks across five layouts](desktop-macos.md#reproduce-the-checks). Imported a silent WAV, rejected an invalid file and switched away during a pending import. Reviewed the first-run hint, dock, gallery, Look, Audio and both Help tabs. |
| Unity runtime | All six PlayMode tests passed with graphics enabled, including the quiet and loud sweep of all 80 scenes. The final EditMode and PlayMode runs both exited cleanly. |
| Unity orientation settings | Applied the profiles in an isolated editor project. iOS and ARCore enabled portrait and both landscape directions. Android XR, Quest, PICO and the default setup kept portrait disabled. |
| Unity headset controls | 91 EditMode tests passed, including direct and ray selection at all eight pad centers and misses in the gaps. Panel images use a camera aligned to the Unity panel on macOS. Available inputs reflect the host. |
| [Quest 3](quest-3.md) | The final diagnostic build rendered [Controls](images/quest3-controls.png) and [Audio](images/quest3-audio.png) on device. The same process regained OpenXR focus after sleep and wake. The test used a mono panel camera without a wearer or compositor capture. |
| XREAL Android XR puck | An isolated Android WebView loaded the packaged player at 1024 × 640 CSS pixels and opened Sources offscreen. The window never received focus or a display surface. The file dialog, visible rendering and native OpenXR controls remain unverified on the puck. The temporary app was removed. |
| [iPhone 17 Pro Simulator](ios-ar.md) | The exported app initially obscured the dock with an ARKit assertion. After disabling XR startup for Simulator, seven states in each orientation rendered without the assertion. The landscape run used a landscape-only copy. |
| Apple Vision Pro Simulator | The visionOS 27 room controls UI test passed with muted launch, room entry and exit, effect and size changes, explanation, mute, placement and repositioning. |
| Source and media checks | EngineFreeChecks, PlayerChecks and PromoAudioChecks passed. Platform compilation checks cover conditional code and cannot establish device behavior. |

Reproduce the [browser checks and captures](../../tools/web/README.md). For a panel-only capture, launch the Unity development player with `-uiCapture <folder> -uiCapturePanelOnly -uiCaptureQuit`. The [landscape film](../media/vision-reel.mp4) uses browser and scripted Unity footage. The [portrait film](../media/vision-portrait.mp4) shows the browser at phone size.

## Still to verify on hardware

- Try the system file picker, a real microphone grant and revocation, an interrupted track, and return from background. Check the phone camera and placement on an AR-capable device.
- Run the [seated and standing headset checks](current.md#test-evidence-and-device-checks) with hands and controllers. Check outer pad reach, text contrast against passthrough, tracking loss, latency and comfort. An aligned panel image cannot establish these.
- Check station availability, EQ fallback and audio routing on the intended network and output device.
