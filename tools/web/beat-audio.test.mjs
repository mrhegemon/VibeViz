import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { LANES, decodeBeat, encodeBeat } from '../../docs/web/beats.js';
import { GROOVES, SCALES, VibeAudioEngine } from '../../docs/web/synth.js';

const empty = { kick: 0, snare: 0, hat: 0, bass: 0 };

test('beat v1 preserves all 64 hits and scale, excluding unrelated properties', () => {
  assert.equal(encodeBeat(GROOVES[0]), '1.0.1111101044449249');
  assert.equal(encodeBeat({ ...empty, name: 'Private' }, 2), '1.2.0000000000000000');
  assert.deepEqual(decodeBeat('1.3.00018000ffff00af'),
    { kick: 1, snare: 0x8000, hat: 65535, bass: 175, scale: 3 });
  for (const scale of SCALES.keys()) {
    for (const lane of LANES) {
      for (let step = 0; step < 16; step++) {
        const pattern = { ...empty, [lane]: 1 << step };
        assert.deepEqual(decodeBeat(encodeBeat(pattern, scale)), { ...pattern, scale });
      }
    }
  }
});

test('beat v1 rejects unsupported versions, extra data and invalid masks or scales', () => {
  const token = encodeBeat(GROOVES[1]);
  for (const bad of [null, 0, [token], '', token.slice(1), token.slice(0, -1), token.toUpperCase(),
    '2' + token.slice(1), '1.4.' + token.slice(4), token + '0', token + '\n', token + '&file=secret',
    token.slice(0, -1) + 'z']) {
    assert.equal(decodeBeat(bad), null);
  }
  for (const bad of [-1, 1.5, 65536, NaN, undefined, '0']) {
    assert.throws(() => encodeBeat({ ...empty, snare: bad }), RangeError);
  }
  for (const bad of [-1, 4, NaN, '1']) assert.throws(() => encodeBeat(empty, bad), RangeError);
});

test('web presets match the native lane order, masks and tempos', () => {
  const source = readFileSync(new URL('../../Assets/XrMusicViz/Runtime/Audio/ArcaneSynthInput.cs', import.meta.url), 'utf8');
  const presets = [...source.matchAll(/new BeatPattern\(([^)]+)\)/g)].map(m => m[1].split(',').map(Number));
  const tempos = source.match(/GrooveBpms\s*=\s*\{([^}]+)\}/)[1].split(',').map(parseFloat);
  assert.deepEqual(LANES, ['kick', 'snare', 'hat', 'bass']);
  assert.deepEqual(GROOVES.map(groove => LANES.map(lane => groove[lane])), presets);
  assert.deepEqual(GROOVES.map(groove => groove.bpm), tempos);
});

test('editing and resetting a groove affects only that groove on this player and never starts audio', () => {
  const audio = new VibeAudioEngine();
  const pattern = audio.pattern;
  const remix = { ...pattern, kick: pattern.kick ^ 0x8000 };
  audio.setPattern(remix);
  remix.kick = 0;
  assert.equal(audio.pattern.kick, pattern.kick ^ 0x8000);
  assert.deepEqual(new VibeAudioEngine().pattern, pattern);
  assert.throws(() => audio.setPattern({ ...empty, bass: 65536 }), RangeError);
  audio.setGroove(0);
  audio.setPattern(empty);
  audio.setGroove(1);
  assert.equal(audio.pattern.kick, pattern.kick ^ 0x8000);
  audio.setPattern(null);
  assert.deepEqual(audio.pattern, pattern);
  audio.setGroove(0);
  assert.deepEqual(audio.pattern, empty);
  assert.equal(audio.ctx, null);
  assert.equal(audio.playing, false);
});

// Record scheduled voices and cancellations without a real audio device or timers.
function player(t) {
  const audio = new VibeAudioEngine();
  t.mock.method(globalThis, 'setInterval', () => ({}));
  t.mock.method(globalThis, 'clearInterval', () => {});
  audio.ctx = {
    currentTime: 0,
    createGain: () => ({
      hits: [],
      connect() { this.connected = true; },
      disconnect() { this.connected = false; },
    }),
  };
  audio.ensureContext = () => {};
  const events = [];
  for (const [i, method] of ['playKick', 'playSnare', 'playHat', 'playBassStep'].entries()) {
    audio[method] = (...args) => {
      const time = args.at(-2), output = args.at(-1);
      output.hits.push(LANES[i]);
      events.push({ lane: LANES[i], time });
    };
  }
  return { audio, events };
}

test('a decoded bar starts at bit zero, reaches step 16 and loops on every groove clock', t => {
  const { audio, events } = player(t);
  for (const [i, groove] of GROOVES.entries()) {
    audio.setGroove(i);
    audio.setPattern(decodeBeat('1.0.0001001001008000'));
    events.length = 0;
    audio.ctx.currentTime = 0;
    audio.useSynth();
    const duration = 15 / groove.bpm;
    for (let step = 0; step <= 16; step++) {
      audio.ctx.currentTime = 0.02 + step * duration;
      audio.scheduleAhead();
    }
    assert.deepEqual(events.map(hit => hit.lane), ['kick', 'snare', 'hat', 'bass', 'kick']);
    [0, 4, 8, 15, 16].forEach((step, idx) => {
      assert.ok(Math.abs(events[idx].time - (0.02 + step * duration)) < 1e-8);
    });
    audio.setBeatEnabled(false);
  }
});

test('edits replace only upcoming changed voices without shifting transport or delayed step lights', t => {
  const { audio } = player(t);
  const lights = [];
  audio.onStep = step => lights.push(step);
  audio.syncDelayMs = 100;
  audio.useSynth();
  audio.ctx.currentTime = 0.10;
  audio.scheduleAhead();
  const [sounding, future] = audio.queuedSteps.map(event => event.output);
  assert.deepEqual(future.hits, ['bass']);
  const cursor = () => [audio.currentStep, audio.nextStepTime, ...audio.queuedSteps.map(e => e.time)];
  const before = cursor();
  audio.setPattern({ ...empty, kick: 2, hat: 2 });
  const replacement = audio.queuedSteps[1].output;
  assert.equal(sounding.connected, true);
  assert.equal(future.connected, false);
  assert.deepEqual(replacement.hits, ['kick', 'hat']);
  audio.setPattern({ ...audio.pattern, snare: 0x8000 });
  assert.equal(replacement.connected, true);
  assert.deepEqual(cursor(), before);
  assert.deepEqual(lights, []);
  for (const time of [0.13, 0.27]) {
    audio.ctx.currentTime = time;
    audio.scheduleAhead();
  }
  assert.deepEqual(lights, [0, 1]);
  assert.equal(audio.features.step, 1);
});
