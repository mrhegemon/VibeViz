# Vibe Vision website

The published site is plain HTML, CSS and browser modules in [docs](../../docs). GitHub Pages can serve that folder from a project URL without a build. Keep all internal links relative. No files in the Unity audio directory are needed.

## Preview

From the repository root run `python3 -m http.server 4317 --bind 127.0.0.1 --directory docs`. Open [the homepage](http://127.0.0.1:4317/) or [a sample set](http://127.0.0.1:4317/play.html?scene=mobius&palette=synthwave&feel=calm&groove=ambient). A web server is needed for ES module imports.

- `web/scenes.js` defines the 12 IDs and six palettes. `web/showcase.js` assigns the featured looks. `web/flow.js` draws the Mobius particle sheet used both on the homepage and in the player.
- `web/sets.js` validates named sets stored under `vibevision.web.sets.v1` in local storage. **Sets** (`B`) lets you save, load, delete or copy a link. Copying a link also works before saving. Apply, Save set and loading a saved set commit settings. Closing the preview restores the most recent commit. The preview suspends Auto until the dialog closes.
- Links include only `scene` (ID), `palette` (name), `feel` (calm, normal, live) and `groove` (house, synthwave, breakbeat, ambient). Partial links still work. The player accepts `intensity` when `feel` is absent. Valid values override the corresponding preferences without starting audio or requesting permissions.
- `web/library.js` filters the web collection and the native names in `scenes.html`. The tests compare all native names and groups against Unity. The browser version of Mandelbulb is called Mandelbulb Halo.
- The home preview starts silently, pauses outside the viewport and uses a stationary first frame when reduced motion is requested. The sound button enables the existing Arcane Synth.

## Playback and immersive controls

Run `node tools/web/player.test.mjs` from the repository root. The tests drive a simulated audio clock and verify the scheduled events and step indicators over one minute, including when rendering stops entirely. They also check that a silent input loses the old BPM and Calm still detects a pulse. Device latency and glitches caused by OS background throttling need a listening test.

In a compatible headset, enter WebXR from a silent start and again with a playing source. Verify that no new sound starts on entry, the Particle Chandelier appears and its Help, Play/Pause and Exit VR controls respond to a pinch or trigger with either hand. A cancelled press should do nothing. With the synth playing, check right-hand harp holds outside the controls and return to the original web scene.

## Scene explanations

Edit the shape, sound and listening tip for each browser scene in `docs/web/explanations.js`. The player reuses the renderer’s existing 48 bands for the graph. The WebXR view has its own entry.

The 80 native captions come from `Assets/XrMusicViz/Core/VisualExplanations.cs`. After editing a caption or changing a Unity thumbnail, run `dotnet run --project tools/EngineFreeChecks -- --export-explanations` from the repository root. Commit the generated `docs/web/native-explanations.js` and any updated images in `docs/media/native/`. The web tests compare both with their Unity sources.

## Check and regenerate

Use Node 22.15 or newer. With the preview running, open another terminal at the repository root.

```sh
cd tools/web
npm ci
npx playwright install chromium
npm test
npm run capture
```

The tests run offline after installation. They serve the site from a simulated project subdirectory, deny microphone access with a stub and use a silent WAV. They do not contact stations. The capture command needs the preview server. It writes the 12 WebP scene images, the hero fallback and the 1200 × 630 share image. To use a different preview URL, pass it with a trailing slash, e.g. `npm run capture -- http://127.0.0.1:8000/docs/`.

From the repository root, run `python3 tools/media/build_reels.py` with FFmpeg and ffprobe to regenerate the two edits and the video posters. The inputs are existing simulator videos in `docs/media`. The [media notes](../../docs/marketing/LAUNCH.md) list the sources and cuts.

## Manual checks before publishing

Play both films with sound. Verify Escape closes the player and the preview resumes only when enabled. Test portrait touch, keyboard focus, a real microphone grant and revocation, local file drop, radio fallback, and WebXR entry and exit on a compatible device. Confirm that the social preview points to the intended Pages host before publishing to another domain.

For a standalone copy, run `python3 tools/web/package_site.py` from the repository root. Serve the contents of `Builds/Preview/vibe-vision-site.zip` from a static web server. The archive includes the website, its videos and the project and font licenses. The rest of the Unity repository stays out of the archive.
