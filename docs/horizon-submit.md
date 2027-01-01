# Horizon store listing

Draft copy and submission notes for the Meta Horizon app with package ID `com.mrhegemon.xrmusicviz`.

This page does not log in, does not upload a build, and does not submit the app. Button labels are the ones in Meta's publish docs as of 9 Dec 2026.

The [privacy policy](https://github.com/mrhegemon/VibeViz/blob/main/docs/privacy.md) is publicly readable.

## Listing copy

Use this draft after checking each feature on a worn headset with the signed store candidate. The [build 7 download](releases.md) is a debug-signed sideload. The [new screenshots](marketing/LAUNCH.md#screenshot-selections) show Unity previews. Replace those with device captures for submission.

### Name

```
Vibe Vision
```

### Short description

```
Play a chord and watch the peaks roll through Pulsar Ridge. Explore 80 music-reactive scenes on Quest, build a beat with eight pads and layer four bars of drums, chords and air harp. Start with the built-in synth or let the visuals follow your microphone.
```

### Long description

```
Play a mountain range. Strike a chord on the spatial pads and watch a new ridge rise in front of you. Keep the same beat running and switch to Laser Hall. Choose the question mark to learn what each scene does with the bass, mids and treble.

Explore 80 scenes and six palettes. Face either open palm toward you to bring back the panel. Adjust its distance and tilt in Setup. Point and pinch or use a controller to select a scene. With the synth running, hold a pinch in open space to play the air harp.

Build a rhythm in the 16-step editor, then record four bars on the pads. Add another layer, undo an accidental clear or keep a copy of your performance on the headset.

Start with Arcane Synth, choose Silent for motion without sound or use the microphone to follow the room. Microphone access is optional. Some scenes flash. Calm reduces intensity and turns off beat bursts. Flashes can still occur.
```

### Category

```
Apps
```

Primary genre **Media**. Media app type **Music & Audio**.

### Age

```
13+ / Teen
```

On age-group self-certification choose **Teens and Adults (13+)**. This is not a kids app. Do not choose **Children (under 13)**. Do not choose **Mixed Ages** for this build. That group has to call the Get Age Category API, and this app does not.

### Comfort

```
Moderate
```

Do not select **Comfortable**. No worn session is on record, so do not claim a lower comfort rating.

### Microphone permission reason

Paste this if the form asks why `RECORD_AUDIO` is in the manifest, and paste it again into **Notes for the Reviewer**.

```
RECORD_AUDIO lets the visuals follow room sound when the user selects Microphone. The app analyzes microphone samples in memory on the headset and discards them. Arcane Synth and Silent work without permission. On supported devices, system audio requires a separate opt-in. The looper saves synth events and settings on the device and excludes microphone and system audio.
```

### Leave these out of every field

- Do not claim there is no flashing, and do not answer a questionnaire that way. Hard Cut Burst and Bloom Nova flash with the beat. Calm lowers intensity and disables beat bursts, but does not eliminate all flashing.
- Do not claim the sample tracks are included, and do not claim they are CC0. A store build leaves them out and starts with Arcane Synth. The tags are in [LICENSING.md](LICENSING.md).
- Loopback is optional. Do not claim the app needs other apps' audio.
- Specify the input when describing storage. Microphone samples stay in memory. A file chosen for playback may be cached. Synth saves contain notes, beats and settings. See the [privacy policy](privacy.md#audio).

### Store trailers & feature clips (26 Dec 2026)

All clips below were rendered with the built-in procedural **Arcane Synth** (zero uncleared sample audio):

- Main landscape trailer (22 s, `1280×720`): `docs/media/quest-sim-reel.mp4` (master: `Builds/Promo/vibe-vision-dynamic-reel.mp4`)
- Eldritch Hand UI & Two-Hand Tether (12 s, `1280×720`): `docs/media/arcane-hands-ui.mp4`
- VR Synth, Beat Generator & 8-Pad Sound Deck (14 s, `1280×720`): `docs/media/vr-synth-pads.mp4`
- Pulsr-Inspired 3D Scenes Showcase (15 s, `1280×720`): `docs/media/pulsr-scenes.mp4`
- Note: these are Meta XR Simulator renders; replace or supplement with a worn Quest 3 passthrough capture before claiming live passthrough footage in store trailers.

## Clicks

Use the existing **Vibe Vision** app in the developer dashboard.

1. Open [https://developers.meta.com/vr/manage/](https://developers.meta.com/vr/manage/) and sign in with the Meta account that administers the developer org.
2. Click **My Apps**, then click **Vibe Vision**. If setting up a fresh publisher account that owns the app, create a Meta Horizon Store app called `Vibe Vision`.
3. Confirm the app is in the intended organization.
4. Open **Distribution** to find the release channels.
5. Upload the release-signed Quest APK to **Alpha** for device validation.
6. Open the app's listing after the build is ready for review.
7. In the left-side navigation, expand **Distribution** and click **App Submissions**.
8. If there is no submission row, click **Create New**.
9. Click the submission, then click the **App Metadata** tab.
10. Click **Name**. Paste the name, the short description, and the long description. Click **Save Changes**.
11. Click **Categorization**. Set **Category** to **Apps**. Set the primary genre to **Media**, and the Media app type to **Music & Audio**.
12. Click **Specs**. Set **Comfort Level** to **Moderate**. Click **Save Changes**.
13. Click **Details**. In **Privacy Policy**, paste the public https URL of the hosted privacy page. Click **Save Changes**.
14. Click **Assets** only when you have separate store art that matches Meta's asset guidelines. Click **Save Changes** if you add any. The PNG in this repo is not that upload.
15. Click **Content Rating**. Enter the **Developer Contact Email** you share with IARC, and complete the questionnaire. Where it asks about flashing lights or patterns, do not answer that there are none. Click **Save Changes**.
16. After a production build is attached, click **My Apps**, click the app, and in **App Product Detail Page** click **Production Build**. In **Age Group Self-Certification**, choose **Teens and Adults (13+)**. Click **Confirm age group**.
17. Click **Distribution**, then **Builds**, and open the build. **Package Name** must read `com.mrhegemon.xrmusicviz`.
18. On the pricing step, choose free or paid yourself. This page does not set a price.
19. Open the **Submission** tab. Paste the microphone reason into **Notes for the Reviewer**. If a permission prompt asks for the `RECORD_AUDIO` use case, paste the same reason there. Click **Save Changes**.
20. Click **Submit for Review** only after the privacy URL loads in a browser with no login.

Step 16 and step 17 happen only once a build is on the app. This page does not upload one. Do not upload a phone or Android XR package to this Horizon app.

### Where the privacy URL goes

It goes in **App Metadata**, on **Details**, in the field labeled **Privacy Policy**.

Paste the [public Vibe Vision privacy policy](https://github.com/mrhegemon/VibeViz/blob/main/docs/privacy.md) and verify it opens without signing in.

See the [store release guide](store/release.md) for PICO, Google Play and iOS.

## Icon

![Square icon, a ring of spectrum bars around an amber disc](store/icon-1024.png)

`docs/store/icon-1024.png` is an original 1024×1024 PNG drawn for this repo. Unity's iOS App Store icon is assigned in the project settings. Check the Media section in the Horizon dashboard for the listing artwork it requires.
