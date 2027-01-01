# Vibe Vision website

The published site is plain HTML, CSS and browser modules in [docs](../../docs). GitHub Pages can serve that folder from a project URL without a build. Keep all internal links relative. No files in the Unity audio directory are needed.

## Preview

From the repository root run `python3 -m http.server 4317 --bind 127.0.0.1 --directory docs`. Open [the homepage](http://127.0.0.1:4317/) or [a sample set](http://127.0.0.1:4317/play.html?scene=mobius&palette=synthwave&feel=calm&groove=ambient). A web server is needed for ES module imports.

- `web/scenes.js` defines the 12 IDs and six palettes. `web/showcase.js` assigns the featured looks. `web/flow.js` draws the Mobius particle sheet used both on the homepage and in the player.
- `web/sets.js` validates named sets stored under `vibevision.web.sets.v1` in local storage. **Sets** (`B`) lets you save, load, delete or copy a link. Copying a link also works before saving. Apply, Save set and loading a saved set commit settings. Closing the preview restores the most recent commit. The preview suspends Auto until the dialog closes.
- Set links use `scene` (ID), `palette` (name), `feel` (calm, normal, live) and `groove` (house, synthwave, breakbeat, ambient). An optional `beat` adds one bar and its scale. Partial links still work. The player accepts `intensity` when `feel` is absent. Valid values override the corresponding preferences without starting audio or requesting permissions.
- `web/library.js` filters the web collection and the native names in `scenes.html`. The tests compare all native names and groups against Unity. The browser version of Mandelbulb is called Mandelbulb Halo.
- The home preview starts silently, pauses outside the viewport and uses a stationary first frame when reduced motion is requested. The sound button enables the existing Arcane Synth.

## Beat links

Open [a House remix](http://127.0.0.1:4317/play.html?scene=pulsar&palette=aurora&feel=calm&groove=house&beat=1.0.9111101044449249) with the preview server running. A beat link opens **Beats** (`E`) silently. The editor always includes a pattern when sharing. Sets include it for a custom beat, a nondefault scale or a received beat. The groove supplies the tempo. The player reads a beat only when the URL contains exactly one recognized `groove` and one valid `beat` parameter.

[`web/beats.js`](../../docs/web/beats.js) encodes `version.scale.masks`. In `1.0.1111101044449249`, version 1 uses scale index 0 (A Min Pent) and four 16-bit masks in the same lane order as [Unity](../../Assets/XrMusicViz/Core/BeatPattern.cs). Each mask takes four lowercase hexadecimal digits. The low bit is step 1. The House preset has kick `1111`, snare `1010`, hi-hat `4444` and bass `9249`. The remix changes the kick to `9111` by adding step 16. Scale indices run from 0 to 3. Preserve the order of the scale entries for version 1.

## Playback and immersive controls

Run `node tools/web/player.test.mjs` from the repository root. The tests drive a simulated audio clock and verify the scheduled events and step indicators over one minute, including when rendering stops entirely. They also check that a silent input loses the old BPM and Calm still detects a pulse. Device latency and glitches caused by OS background throttling need a listening test.

In a compatible headset, enter WebXR from a silent start and again with a playing source. Verify that no new sound starts on entry, the Particle Chandelier appears and its Help, Play/Pause and Exit VR controls respond to a pinch or trigger with either hand. A cancelled press should do nothing. With the synth playing, check right-hand harp holds outside the controls and return to the original web scene.

## Scene explanations

Edit the shape, sound and listening tip for each browser scene in `docs/web/explanations.js`. The player reuses the renderer’s existing 48 bands for the graph. The WebXR view has its own entry.

The 80 native captions come from `Assets/XrMusicViz/Core/VisualExplanations.cs`. After editing a caption or changing a Unity thumbnail, run `dotnet run --project tools/EngineFreeChecks -- --export-explanations` from the repository root. Commit the generated `docs/web/native-explanations.js` and any updated images in `docs/media/native/`. The web tests compare both with their Unity sources.

## Check playback and layouts

Use Node 22.15 or newer. These tests serve local copies of the player. No preview server, microphone permission or public radio connection is needed.

```sh
cd tools/web
npm ci
npx playwright install chromium webkit
npm test
npm run test:devices
```

- `npm test` checks the beat format, scheduling, a two-listener remix, the scene catalog, shared settings, input gestures, audio picker and the complete site under a project subdirectory. It exercises keyboard focus, the compact menu, a denied microphone, failed imports, playback and mute, sets, dialogs and both galleries.
- `npm run test:devices` repeats the beat exchange in WebKit and adds WebKit audio, the Chromium and WebKit layout matrix and simulated WebXR in Chromium. Each engine checks eight states across 15 mouse and 25 touch layouts. The WebXR test exercises failed entry, reference space fallback, real shader compilation, drawing two views and returning with audio paused.
- The audio test passes 8 kHz and 44.1 kHz PCM files through the picker or a blocked drop and checks the 1 kHz peak at the analyser. A moving playback clock alone can hide a silent file. The test also selects the same file twice, then returns to the synth.
- The [screen review](../../docs/ui/review.md) separates simulation from hardware checks.

## Refresh player screenshots

From the repository root, run `node tools/web/capture-controls.cjs Builds/DocsWeb` to review the JPEGs, or omit the directory to write to `docs/media`. The script uses the installed Playwright Chromium and serves requests directly from local files. It runs in fresh browser profiles with muted output and uses only the built-in synth for playback. Two portrait captures show silent sets at 360 × 640 CSS pixels, saved at 720 × 1280. Seven desktop views use 1280 × 720. Two more show the shared beat at 1280 × 800 and its snare remix at 780 × 1688. The Pulsar Ridge pair shows the same set before and after starting the synth. WebXR shows the entry information on a flat screen. Scenes animate live, so individual frames will vary.

## Regenerate the site media

Start the [preview server](#preview) in another terminal. From the repository root, use the installed browser dependencies, FFmpeg with H.264 and AAC, ffprobe and cwebp.

```sh
cd tools/web
npm run capture
node player-film.cjs
node capture-controls.cjs
cd ../..
python3 tools/media/build_reels.py
python3 tools/web/package_site.py
```

`capture.cjs` and `player-film.cjs` accept the site root as their first argument, including the trailing slash. For another port use `npm run capture -- http://127.0.0.1:8000/docs/` and `node player-film.cjs http://127.0.0.1:8000/docs/`.

`capture.cjs` writes 12 WebP scene images, the hero fallback and the 1200 × 630 share image. `player-film.cjs` opens a local recording of the project’s Arcane Synth, analyses it offline and steps the browser at 30 fps. It writes the phone, desktop and Sources stills to `docs/media` and keeps frame sequences and intermediate clips in `Builds/Preview`. Run `capture-controls.cjs` last to replace the film stills with current player screenshots. The reel builder combines those clips with the scripted Unity hand-controls capture. See the [media notes](../../docs/marketing/LAUNCH.md) for the cuts and source labels.

## Manual checks before publishing

Send the House remix from one phone to another. Check silent entry, a new snare hit, rotation, Undo, Original and a reply with a new link. Reopen both URLs. Confirm the original still matches the sender’s beat. Try cancelling the system share sheet and blocking clipboard access. Verify a named set can restore the edited bar after a reload.

Play both films with sound. Verify Escape closes the player and the preview resumes only when enabled. Test portrait touch, keyboard focus, a real microphone grant and revocation, local file drop, radio fallback, and WebXR entry and exit on a compatible device. Confirm that the social preview points to the intended Pages host before publishing to another domain.

For a standalone copy, run `python3 tools/web/package_site.py` from the repository root. Serve the contents of `Builds/Preview/vibe-vision-site.zip` from a static web server. The archive includes the website, its videos and the project and font licenses. The rest of the Unity repository stays out of the archive.
