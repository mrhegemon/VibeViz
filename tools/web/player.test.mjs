// Run with Node 22+ via `node --test tools/web/player.test.mjs`.
// No browser, audio device, network requests or media files are used.
import assert from 'node:assert/strict';
import test from 'node:test';
import { GROOVES, VibeAudioEngine } from '../../docs/web/synth.js';
import { PALETTES, SCENES } from '../../docs/web/scenes.js';
import { FEELS, settingsAt, indicesFor, readLink, shareLink, readSets } from '../../docs/web/sets.js';
import { createXrControls, hitControl, openSession } from '../../docs/web/xr-controls.js';
import { bindXrGestures } from '../../docs/web/xr-gestures.js';

const param = () => ({
  setTargetAtTime(value) { this.value = value; },
  setValueAtTime() {}, exponentialRampToValueAtTime() {}, linearRampToValueAtTime() {},
});

const node = () => ({
  outputs: [],
  connect(next) { this.outputs.push(next); },
  disconnect() { this.outputs.length = 0; },
  gain: param(), frequency: param(), delayTime: {}, pan: {}, Q: {},
  frequencyBinCount: 1024,
  getByteFrequencyData(data) { data.fill(0); },
  getFloatTimeDomainData(data) { data.fill(0); },
  start() {}, stop() {},
});

class MockContext {
  currentTime = 0;
  createBufferSource = node;
  sampleRate = 48000;
  destination = node();
  createBuffer() { return { getChannelData: () => [] }; }
  createGain = node;
  createDelay = node;
  createStereoPanner = node;
  createOscillator = node;
  createBiquadFilter = node;
  createAnalyser = node;
  createMediaStreamSource = node;
  createMediaElementSource(el) { return el.audioNode = node(); }
}

globalThis.window = { AudioContext: MockContext };
globalThis.document = {
  createElement: () => ({
    paused: true,
    async play() { this.paused = false; },
    pause() { this.paused = true; },
    removeAttribute(name) { delete this[name]; },
    load() {},
  }),
};

function mockMic() {
  const track = { stopped: false, stop() { this.stopped = true; } };
  const stream = { getTracks: () => [track] };
  navigator.mediaDevices = { getUserMedia: async () => stream };
  return { stream, track };
}

const file = () => new File([], 'example.wav');

test('changing the synth groove preserves live input and its measured tempo', async () => {
  const audio = new VibeAudioEngine();
  const { track } = mockMic();
  await audio.useMic();
  audio.estimatedBpm = 117;
  const title = audio.nowPlaying;
  audio.setGroove(3);
  assert.equal(audio.sourceMode, 'mic');
  assert.equal(audio.estimatedBpm, 117);
  assert.equal(audio.nowPlaying, title);
  assert.equal(track.stopped, false);
  audio.useSynth();
  assert.equal(audio.estimatedBpm, GROOVES[3].bpm);
  assert.match(audio.nowPlaying, /Ambient/);
});

test('microphone has no speaker path and pausing releases its track', async () => {
  const audio = new VibeAudioEngine();
  const { track } = mockMic();
  await audio.useMic();
  assert.deepEqual(audio.micNode.outputs, [audio.analyser]);
  assert.deepEqual(audio.analyser.outputs, []);
  assert.ok(audio.eqHigh.outputs.includes(audio.masterGain));
  assert.equal(await audio.togglePlayPause(), false);
  assert.equal(track.stopped, true);
  const resumed = mockMic();
  assert.equal(await audio.togglePlayPause(), true);
  audio.useSynth();
  assert.equal(resumed.track.stopped, true);
  assert.equal(audio.beatEnabled, true);
});

test('permission denial preserves the current source and late grants are discarded', async () => {
  const audio = new VibeAudioEngine();
  audio.useSynth();
  const { stream, track } = mockMic();
  navigator.mediaDevices.getUserMedia = async () => { throw new Error('denied'); };
  await assert.rejects(audio.useMic(), /denied/);
  assert.equal(audio.sourceMode, 'synth');
  assert.equal(audio.playing, true);
  const prompt = Promise.withResolvers();
  navigator.mediaDevices.getUserMedia = () => prompt.promise;
  const pending = audio.useMic();
  await audio.useLocalFile(file());
  prompt.resolve(stream);
  assert.equal(await pending, false);
  assert.equal(track.stopped, true);
  assert.equal(audio.sourceMode, 'file');
  assert.equal(audio.playing, true);
});

test('failed file keeps previous audio and switching to the mic releases the file', async t => {
  const audio = new VibeAudioEngine();
  const revoke = t.mock.method(URL, 'revokeObjectURL');
  await audio.useLocalFile(file());
  const first = audio.mediaEl;
  const original = document.createElement;
  t.mock.method(document, 'createElement', () => ({
    ...original(),
    async play() { throw new Error('invalid file'); },
  }));
  await assert.rejects(audio.useLocalFile(file()), /invalid file/);
  assert.equal(audio.mediaEl, first);
  assert.equal(audio.playing, true);
  assert.equal(revoke.mock.callCount(), 1);
  mockMic();
  await audio.useMic();
  assert.equal(first.paused, true);
  assert.equal(first.src, undefined);
  assert.equal(revoke.mock.callCount(), 2);
  assert.equal(audio.mediaEl, null);
  await audio.togglePlayPause();
  assert.equal(first.paused, true);
});

test('a non-CORS fallback cannot bypass the graph for later files', async t => {
  const audio = new VibeAudioEngine();
  const original = document.createElement;
  t.mock.method(document, 'createElement', () => ({
    ...original(),
    async play() {
      if (this.src.startsWith('https:') && this.crossOrigin) throw new Error('CORS');
      this.paused = false;
    },
  }));
  await audio.useRadioUrl('https://example.invalid/station');
  const fallback = audio.mediaEl;
  assert.equal(audio.radioCorsFallback, true);
  await audio.useLocalFile(file());
  assert.equal(fallback.paused, true);
  assert.equal(audio.radioCorsFallback, false);
  assert.deepEqual(audio.mediaEl.audioNode.outputs, [audio.eqLow]);
  assert.equal(await audio.togglePlayPause(), false);
  assert.equal(await audio.togglePlayPause(), true);
});

test('EQ bypass silences gain changes while preserving slider settings', () => {
  const audio = new VibeAudioEngine();
  audio.ensureContext();
  audio.setEq('low', 5);
  assert.equal(audio.eqLow.gain.value, 5);
  audio.setEqBypassed(true);
  assert.equal(audio.eqLow.gain.value, 0);
  audio.setEqBypassed(false);
  assert.equal(audio.eqLow.gain.value, 5);
});

function xrFixture(controls) {
  const handlers = new Map();
  const session = {
    visibilityState: 'visible',
    addEventListener(type, handler) { handlers.set(type, handler); },
  };
  const joint = {};
  const hand = { handedness: 'right', hand: new Map([['index-finger-tip', joint]]) };
  const grip = { handedness: 'right', gripSpace: {} };
  const viewer = { transform: { position: { x: 0, y: 1.5, z: 0 }, matrix: [0, 0, -1] } };
  const space = {};
  const pose = { transform: { position: { x: 0, y: 1.3, z: -0.2 } } };
  const frame = {
    getJointPose(j, s) { assert.equal(j, joint); assert.equal(s, space); return pose; },
    getPose(g, s) { assert.equal(g, grip.gripSpace); assert.equal(s, space); return pose; },
  };
  const notes = [], steps = [];
  const audio = { sourceMode: 'synth', playing: true, setAirHarp(...args) { notes.push(args); } };
  const update = bindXrGestures(session, space, audio, direction => steps.push(direction), () => audio.pointer, controls);
  const emit = (type, inputSource, timeStamp = 0) => handlers.get(type)({ inputSource, timeStamp, removed: [inputSource] });
  return { emit, session, hand, grip, audio, notes, steps, pose, frame, tick: t => update(t, frame, viewer) };
}

test('WebXR commits one step per quick select and none after cancellation', () => {
  const { emit, hand, grip, steps, notes } = xrFixture();
  for (const source of [{ handedness: 'left' }, hand]) {
    emit('selectstart', source);
    emit('select', source, 140);
    emit('selectend', source);
    emit('select', source, 150);
  }
  emit('selectstart', grip);
  emit('selectend', grip);
  assert.deepEqual(steps, [-1, 1]);
  assert.deepEqual(notes, []);
});

test('WebXR accepts a controller with an emulated grip for taps and moving harp holds', () => {
  const xr = xrFixture();
  xr.pose.emulatedPosition = true;
  xr.emit('selectstart', xr.grip);
  xr.tick(16);
  xr.emit('select', xr.grip, 50);
  xr.emit('selectend', xr.grip, 50);
  assert.deepEqual(xr.steps, [1]);
  assert.deepEqual(xr.notes, []);

  xr.emit('selectstart', xr.grip, 100);
  xr.tick(380);
  xr.pose.transform.position.y += 0.3;
  xr.tick(430);
  xr.emit('select', xr.grip, 470);
  xr.emit('selectend', xr.grip, 470);
  assert.deepEqual(xr.notes.map(note => note[0]), [true, true, false]);
  assert.ok(xr.notes[1][1] > xr.notes[0][1]);
  assert.deepEqual(xr.steps, [1]);

  // A canceled estimated grip must not commit a tap.
  xr.emit('selectstart', xr.grip, 500);
  xr.tick(520);
  xr.emit('selectend', xr.grip, 540);
  assert.deepEqual(xr.steps, [1]);
});

test('WebXR cancels an estimated fingertip, a lost grip or a tracked grip falling back to estimation', () => {
  for (const cause of ['estimated finger', 'lost grip', 'lost tracking']) {
    const xr = xrFixture();
    const source = cause === 'estimated finger' ? xr.hand : xr.grip;
    xr.pose.emulatedPosition = true;
    xr.emit('selectstart', source);
    xr.tick(16);
    if (cause === 'lost tracking') xr.pose.emulatedPosition = false;
    xr.tick(300);
    if (cause === 'lost grip') xr.frame.getPose = () => null;
    else xr.pose.emulatedPosition = true;
    xr.tick(320);
    xr.pose.emulatedPosition = false;
    xr.tick(340);
    xr.emit('select', source, 360);
    assert.deepEqual(xr.notes.map(note => note[0]), source === xr.hand ? [] : [true, false], cause);
    assert.deepEqual(xr.steps, []);
  }
});

test('WebXR right pinch and trigger hold modulate a head-relative harp without a chord on release', () => {
  for (const input of ['hand', 'grip']) {
    const xr = xrFixture();
    const source = xr[input];
    xr.emit('selectstart', source);
    xr.tick(279);
    assert.equal(xr.notes.length, 0);
    xr.tick(280);
    assert.equal(xr.notes[0][0], true);
    assert.ok(Math.abs(xr.notes[0][1] - 0.2) < 0.001);
    assert.ok(Math.abs(xr.notes[0][2] - 0.72) < 0.001);
    xr.pose.transform.position = { x: 0, y: 2, z: 1 };
    xr.tick(310);
    assert.deepEqual(xr.notes[1], [true, 1, 0]);
    xr.emit('select', source, 350);
    xr.emit('selectend', source);
    assert.equal(xr.notes.length, 3);
    assert.equal(xr.notes.at(-1)[0], false);
    assert.deepEqual(xr.steps, []);
  }
});

test('WebXR releases only its own note on tracking, source, visibility or session loss', () => {
  for (const cause of ['tracking', 'audio', 'visibilitychange', 'inputsourceschange', 'end', 'pointer']) {
    const xr = xrFixture();
    xr.emit('selectstart', xr.hand);
    xr.tick(300);
    if (cause === 'tracking') xr.frame.getJointPose = () => null;
    else if (cause === 'audio') xr.audio.sourceMode = 'mic';
    else if (cause === 'pointer') xr.audio.pointer = true;
    else {
      if (cause === 'visibilitychange') xr.session.visibilityState = 'visible-blurred';
      xr.emit(cause, xr.hand);
    }
    xr.tick(320);
    xr.emit('select', xr.hand, 360);
    assert.deepEqual(xr.notes.map(note => note[0]), cause === 'pointer' ? [true] : [true, false], cause);
    assert.deepEqual(xr.steps, []);
  }
});

test('WebXR leaves external audio selected and cannot start the harp over it', () => {
  const xr = xrFixture();
  xr.audio.sourceMode = 'file';
  xr.emit('selectstart', xr.grip);
  xr.tick(350);
  xr.emit('selectend', xr.grip);
  assert.deepEqual(xr.notes, []);
  assert.equal(xr.audio.sourceMode, 'file');
});

const playerUrl = 'https://example.org/VibeViz/play.html';

test('every catalog combination survives local storage and sharing by identifier', () => {
  for (const [scene, visual] of SCENES.entries())
  for (const [palette, colors] of PALETTES.entries())
  for (const [feel, intensity] of FEELS.entries())
  for (const [groove, beat] of GROOVES.entries()) {
    const settings = settingsAt(scene, palette, feel, groove);
    assert.deepEqual(settings, {
      scene: visual.id, palette: colors.name.toLowerCase(),
      feel: intensity.name.toLowerCase(), groove: beat.name.toLowerCase(),
    });
    const saved = { name: 'My set', ...settings };
    const [loaded] = readSets(JSON.stringify([saved]));
    assert.deepEqual(loaded, saved);
    const link = new URL(shareLink(playerUrl, loaded));
    assert.deepEqual(readLink(link.search), { scene, palette, feel, groove });
  }
});

test('shared URLs include only player location and four canonical settings', () => {
  const href = 'https://user:secret@example.org/VibeViz/play.html?scene=laser&token=abc#private';
  const set = {
    name: 'Private name', scene: 'pulsar', palette: 'Okabe-Ito', feel: 'Live', groove: 'Ambient',
    file: 'local.wav', source: 'mic', volume: 0.8,
  };
  assert.equal(shareLink(href, set), playerUrl + '?scene=pulsar&palette=okabe-ito&feel=live&groove=ambient');
  assert.throws(() => shareLink(href, { ...set, scene: 'laser&source=mic' }), TypeError);
  assert.throws(() => shareLink(href, { feel: 'live' }), TypeError);
});

test('legacy and partial links override only recognized controls', () => {
  const missing = { scene: -1, palette: -1, feel: -1, groove: -1 };
  assert.deepEqual(readLink(''), missing);
  assert.deepEqual(readLink('?scene=mobius&palette=Ocean&feel=Calm'), { ...missing, scene: 2, palette: 1, feel: 0 });
  assert.deepEqual(readLink('?scene=bad&palette=%&intensity=Live&groove=HOUSE'), { ...missing, feel: 2, groove: 0 });
  assert.deepEqual(readLink('?feel=normal&intensity=live&groove=unknown'), { ...missing, feel: 1 });
  assert.deepEqual(indicesFor({ scene: ['laser'], palette: 0, feel: null, groove: {} }), missing);
});

test('saved sets ignore malformed input and keep the first valid row per trimmed name', () => {
  for (const json of [null, '', '{', 'null', '1', '{}', '"text"']) assert.deepEqual(readSets(json), []);
  const values = { scene: 'laser', palette: 'ocean', feel: 'normal', groove: 'breakbeat' };
  const set = { name: 'Night', ...values };
  const longest = { ...set, name: 'x'.repeat(48) };
  const rows = [
    null, {}, 42, { name: 'Night' }, { ...set, groove: '' }, { ...set, scene: 'unknown' },
    { ...set, name: '   ' }, { ...set, name: 42 }, { ...set, name: 'x'.repeat(49) },
    { ...set, name: ' Night ', palette: 'OCEAN', source: 'mic', file: 'secret.wav' },
    { ...set, name: 'niGHT', groove: 'ambient' }, longest,
  ];
  assert.deepEqual(readSets(JSON.stringify(rows)), [set, longest]);
});

test('preparing an audio context or declining an input never auto-starts a beat', async () => {
  const audio = new VibeAudioEngine();
  audio.ensureContext();
  navigator.mediaDevices = { getUserMedia: async () => { throw new Error('denied'); } };
  await assert.rejects(audio.useMic(), /denied/);
  assert.equal(audio.playing, false);
  assert.equal(audio.clockTimer, null);
  assert.deepEqual(audio.queuedSteps, []);
});

for (const fps of [60, 20, 15, 10, 0]) {
  test('audio clock keeps 112 BPM for one minute at ' + fps + ' FPS', t => {
    const audio = new VibeAudioEngine();
    const onsets = [], shown = [];
    const interval = t.mock.method(globalThis, 'setInterval', () => ({}));
    t.mock.method(globalThis, 'clearInterval', () => {});
    t.mock.method(audio, 'playKick', (_, time) => onsets.push(time));
    audio.onStep = step => { if (step >= 0) shown.push(step); };
    audio.useSynth();
    assert.equal(interval.mock.callCount(), 1);
    const [pulse, period] = interval.mock.calls[0].arguments;
    let frame = 1;
    for (let ms = 0; ms <= 60000; ms += period) {
      audio.ctx.currentTime = ms / 1000;
      pulse();
      while (frame * 1000 <= fps * ms) {
        audio.tick(Math.min(0.05, 1 / fps));
        frame++;
      }
    }
    assert.deepEqual(shown, Array.from({ length: 448 }, (_, i) => i % 16));
    const expected = shown.flatMap((step, i) => GROOVES[1].kick & (1 << step) ? [0.02 + i * 60 / 448] : []);
    const heard = onsets.filter(time => time <= 60);
    assert.equal(heard.length, expected.length);
    heard.forEach((time, i) => assert.ok(Math.abs(time - expected[i]) < 1e-8));
    audio.setBeatEnabled(false);
  });
}

test('lookahead respects speaker delay, skips suspended time and cancels queued sounds', async () => {
  const audio = new VibeAudioEngine();
  audio.syncDelayMs = 100;
  audio.useSynth();
  audio.ctx.currentTime = 0.11;
  audio.scheduleAhead();
  assert.equal(audio.features.step, -1);
  audio.ctx.currentTime = 0.13;
  audio.scheduleAhead();
  assert.equal(audio.features.step, 0);
  audio.ctx.currentTime = 80;
  audio.scheduleAhead();
  const pending = audio.queuedSteps;
  assert.ok(pending.length && pending.length < 3);
  assert.ok(pending.every(({ time }) => time >= 80));
  const output = pending[0].output;
  audio.setGroove(2);
  assert.deepEqual(output.outputs, []);
  const changed = audio.queuedSteps[0].output;
  await audio.useLocalFile(file());
  assert.deepEqual(changed.outputs, []);
  assert.equal(audio.clockTimer, null);
  assert.equal(audio.queuedSteps.length, 0);
});

test('silence clears stale BPM and Calm still measures external tempo without flashes', async () => {
  const audio = new VibeAudioEngine();
  audio.setGroove(2);
  audio.useSynth();
  mockMic();
  await audio.useMic();
  for (let i = 0; i < 3600; i++) {
    audio.ctx.currentTime = i / 60;
    assert.equal(audio.tick(1 / 60, 0.4, true).bpm, null);
  }
  audio.analyser.getByteFrequencyData = data => data.fill(Math.round(audio.ctx.currentTime * 60) % 30 < 3 ? 255 : 0);
  for (let i = 0; i < 180; i++) {
    audio.ctx.currentTime = 60 + i / 60;
    const frame = audio.tick(1 / 60, 0.1, true);
    assert.equal(frame.bassHit, false);
    assert.equal(frame.pulse, 0);
  }
  assert.equal(audio.features.bpm, 120);
  audio.analyser.getByteFrequencyData = data => data.fill(0);
  audio.ctx.currentTime = 67;
  assert.equal(audio.tick(1 / 60).bpm, null);
  audio.estimatedBpm = 126;
  await audio.useLocalFile(file());
  assert.equal(audio.tick(1 / 60).bpm, null);
});

test('WebXR ray selects viewer-relative help, transport and exit only inside each button', () => {
  const aim = (x, y = -0.38, z = 1) => hitControl([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, z, 0, x, y, 0, 1]);
  assert.equal(aim(-0.36), 'help');
  assert.equal(aim(0), 'playback');
  assert.equal(aim(0.36), 'exit');
  for (const miss of [aim(0, 0), aim(0.18), aim(3), aim(0, -0.38, -1), hitControl(null)]) {
    assert.equal(miss, null);
  }
});

test('WebXR controls consume their own gesture and only commit on matching release', () => {
  let target = 'playback';
  const actions = [];
  const xr = xrFixture({ hit: () => target, activate: action => actions.push(action) });
  xr.emit('selectstart', xr.hand);
  xr.tick(500);
  xr.emit('select', xr.hand, 600);
  xr.emit('selectstart', xr.hand);
  target = 'exit';
  xr.emit('select', xr.hand, 200);
  xr.emit('selectstart', xr.hand);
  xr.emit('selectend', xr.hand);
  assert.deepEqual(actions, ['playback']);
  assert.deepEqual(xr.steps, []);
  assert.deepEqual(xr.notes, []);
  target = null;
  xr.emit('selectstart', xr.hand);
  xr.tick(300);
  xr.audio.playing = false;
  xr.tick(320);
  assert.equal(xr.notes.at(-1)[0], false);
  xr.emit('selectstart', xr.hand);
  xr.tick(600);
  assert.equal(xr.notes.length, 2);
});

test('WebXR cancels half-initialized sessions and leaves existing playback unchanged', async () => {
  const audio = new VibeAudioEngine();
  const xr = { requestSession: async () => { throw new Error('denied'); } };
  const fail = async () => { throw new Error('WebGL unavailable'); };
  await assert.rejects(openSession(xr, fail), /denied/);
  assert.equal(audio.started, false);
  let ended = 0;
  xr.requestSession = async () => ({ end() { ended++; } });
  await audio.useLocalFile(file());
  const original = audio.mediaEl;
  await assert.rejects(openSession(xr, fail), /WebGL unavailable/);
  assert.equal(ended, 1);
  assert.equal(audio.mediaEl, original);
  assert.equal(audio.playing, true);
});

test('WebXR draws controls for both eyes and refreshes the texture only when needed', async t => {
  const labels = [];
  const paint = { clearRect() {}, fillRect() {}, fillText(text) { labels.push(text); } };
  t.mock.method(document, 'createElement', () => ({ getContext: () => paint }));
  const draws = [], uploads = [], views = [];
  const gl = new Proxy({
    getProgramParameter() { return true; },
    texImage2D() { uploads.push(labels.splice(0)); },
    viewport(x) { views.push(x); },
    drawArrays(type, first, count) { draws.push(count); },
  }, { get(target, prop) { return target[prop] ?? (() => {}); } });
  const viewer = {};
  const audio = { playing: false };
  let ended = false;
  const session = { visibilityState: 'visible', inputSources: [], async end() { ended = true; } };
  const controls = createXrControls(gl, session, viewer, audio, () => { audio.playing = !audio.playing; });
  const layer = { getViewport: eye => ({ x: eye.x, y: 0, width: 128, height: 128 }) };
  const frame = { getViewerPose(space) {
    assert.equal(space, viewer);
    return { views: [0, 128].map(x => ({ x, transform: { inverse: { matrix: [] } } })) };
  } };
  controls.draw(frame, layer);
  controls.draw(frame, layer);
  assert.deepEqual(draws, [4, 4, 4, 4]);
  assert.deepEqual(views, [0, 128, 0, 128]);
  assert.deepEqual(uploads, [['Help', 'Play', 'Exit VR']]);
  await controls.activate('help');
  await controls.activate('playback');
  controls.draw(frame, layer);
  assert.equal(uploads.length, 2);
  assert.ok(uploads[1].includes('Particle Chandelier'));
  assert.ok(uploads[1].includes('Pause'));
  await controls.activate('playback');
  assert.equal(audio.playing, false);
  await controls.activate('exit');
  assert.equal(ended, true);
});

test('named beat sets keep the scale and pattern while links strip unrelated data', () => {
  const set = { ...settingsAt(1,3,0,0), beat:'1.2.9111101044449249' };
  const row = {name:'Private copy', ...set};
  const [saved] = readSets(JSON.stringify([{...row, file:'demo.wav', source:'radio'}]));
  assert.deepEqual(saved,row);
  const url = shareLink('https://user:password@example.org/VibeViz/play.html?beat=old&token=private#test',saved);
  assert.equal(url,playerUrl + '?scene=pulsar&palette=aurora&feel=calm&groove=house&beat=' + set.beat);
  assert.deepEqual(readLink(new URL(url).search),{ scene:1, palette:3, feel:0, groove:0, beat:set.beat });
});

test('malformed or ambiguous beats leave valid visual settings usable', () => {
  const beat = '1.0.0000000000000000';
  const values = { ...settingsAt(1,3,0,0), name:'Bar', beat };
  assert.equal(readLink('?groove=house&beat=' + beat).beat,beat);
  for (const query of ['?beat=' + beat, '?groove=bad&beat=' + beat, '?groove=house&groove=ambient&beat=' + beat,
    '?groove=house&beat=' + beat + '&beat=' + beat, '?groove=house&beat=1.0.00']) {
    const parsed = readLink(query + '&scene=pulsar');
    assert.equal(parsed.scene,1);
    assert.equal(parsed.beat,undefined);
  }
  for (const bad of [null, 0, {}, [beat], beat + '?', '2' + beat.slice(1)]) {
    const broken = {...values, beat:bad};
    assert.throws(() => shareLink(playerUrl, broken), TypeError);
    assert.deepEqual(readSets(JSON.stringify([broken,values])),[values]);
  }
});
