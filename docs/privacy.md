# Vibe Vision privacy policy

Vibe Vision has no account or app server. The app does not share camera or audio data with the developer or third parties. The operating system manages camera and microphone permissions, and you can revoke them in system settings.

## Audio

The microphone, and on Android and Quest the system-audio capture you accept in the system prompt, is analysed in memory to drive the visuals.

It is not recorded. It is not written to a file. It is not stored. It is not uploaded. There is no analytics identifier.

Closing the app drops the in-memory samples. You can use the built-in synth without a microphone. On Android the native file picker can copy an imported track to the app cache for playback. Clearing that cache removes the copy.

In native builds with Save & timing or Performance, the app saves the latest synth performance locally and lets you keep a separate manual copy. These contain pad events, harp pitch and filter settings, edited beats and synth choices. The looper never captures microphone, file or system audio. Neither save contains track paths. Older builds without these controls keep the performance only for the session.

Clear loop affects the current take. The saved copy remains until you replace it or clear the app's data. Favorites, recent scenes, timing and panel preferences are also local. The iOS and visionOS file picker can make a temporary copy for decoding.

## Website and browser player

The site host receives requests for the pages and media you open. Choosing internet radio connects your browser directly to the selected station, which receives your IP address and handles the request under its own policy. Microphone samples and files you select for local playback stay on your device.

The player stores your named sets, scene, palette, intensity, synth groove, theme and Sound Pads visibility in this browser’s local storage. A saved set can include a 16-step beat and scale. You can delete individual sets in **Sets**. Clearing site data removes all sets and preferences. Pause or switch away from the microphone to stop capture.

Shared links include the scene, palette, intensity and synth groove. Beat links also include the four rows of steps and the scale. Anyone with the link can see and remix these settings, and the site host receives them when the link opens. Links omit set names, sender IDs, audio, file paths, radio addresses and live pad or harp performances.

**Copy link** lets you paste a link into a message. **Share** passes the link to the app you choose on supported devices. You choose who receives a remix. Deleting a saved set leaves existing links usable.

## Native inputs

In Linux builds with beat links, Paste link or Ctrl+V reads the clipboard. The player checks the link locally. Copy link and Copy remix put the beat and visual settings on the clipboard. Open in browser sends those settings to the web player through your browser. A link passed on the command line may also appear in shell history or process listings.

The Unity app restores a built-in source, either Arcane Synth or Silent. It saves this choice locally. Microphone access, system audio and file playback require a new selection each session. If the Android or headset build offers system audio, you can choose another source or stop sharing in the system controls. The app runs without system audio.

## Camera and tracking

On compatible Android phones and iPhones, the camera provides the augmented reality view and helps the device place visuals. On compatible headsets, the operating system supplies passthrough and tracking. Vibe Vision uses tracking to place visuals and interpret gestures, where supported. The app does not transmit camera images or tracking data to the developer. The editor and development builds include diagnostic tools that can save screenshots with the AR camera view and log headset and hand positions on the device.

On compatible Android phones, the augmented reality view uses Google Play Services for AR (ARCore). Google collects account or device identifiers, AR usage, and performance and diagnostic data to operate and improve ARCore. Google's privacy policy governs how it processes those data. [Google Privacy Policy](https://policies.google.com/privacy) · [ARCore data use](https://developers.google.com/ar/develop/play-safety-label)

## Deletion requests

Nothing is retained by the developer for deletion. Clear site data or the native app’s data to remove local settings. Contact the relevant provider about requests sent to a radio service or site host.

## Audience and flashing visuals

Vibe Vision is intended for teens and adults ages 13 and up. Some scenes, including Hard Cut Burst and Bloom Nova, contain flashing lights.

## Permissions

Vibe Vision requests microphone access for live audio. On compatible phones it requests camera access for AR placement. Headsets with passthrough supply it through their XR runtime. Choose Arcane Synth or Silent and use the flat view where available to use the app with those permissions turned off.
