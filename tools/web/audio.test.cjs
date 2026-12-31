// Run with Node 22+. Use `node audio.test.cjs --webkit` for the WebKit pass.
// Loopback is important: WebKit's media loader can reject even valid blob:
// URLs when the document's origin is mocked by Playwright request routing.
const assert = require('node:assert/strict');
const servePlayer = require('./test-player.cjs');
const { test } = require('node:test');
const { chromium, webkit } = require('playwright');
const engine = process.argv.includes('--webkit') ? webkit : chromium;

// Generate half a second of a 1 kHz test signal to verify actual samples in
// the player's analyser, including the WebKit low-rate PCM case.
function tone(rate) {
  const wav = Buffer.alloc(44 + rate);
  wav.write('RIFF');
  wav.writeUInt32LE(wav.length - 8, 4);
  wav.write('WAVEfmt ', 8);
  wav.writeUInt32LE(16, 16);
  wav.writeUInt16LE(1, 20);
  wav.writeUInt16LE(1, 22);
  wav.writeUInt32LE(rate, 24);
  wav.writeUInt32LE(2 * rate, 28);
  wav.writeUInt16LE(2, 32);
  wav.writeUInt16LE(16, 34);
  wav.write('data', 36);
  wav.writeUInt32LE(wav.length - 44, 40);
  for (let i = 44; i < wav.length; i += 2) {
    wav.writeInt16LE(Math.round(1200 * Math.sin(Math.PI * (i - 44) * 1000 / rate)), i);
  }
  return wav;
}

test('audio picker, blocked first drop and live spectrum in ' + engine.name(), async t => {
  const url = await servePlayer(t);
  const args = engine === chromium ? ['--autoplay-policy=user-gesture-required'] : [];
  const browser = await engine.launch({args});
  t.after(() => browser.close());
  const errors = [];
  for (const touch of [true, false]) {
    const buffer = tone(touch ? 8000 : 44100);
    const viewport = touch ? {width:390, height:844} : {width:1280, height:800};
    const page = await browser.newPage({viewport, isMobile:touch, hasTouch:touch, reducedMotion:'reduce'});
    page.on('pageerror', e => errors.push(e.message));
    page.setDefaultTimeout(30000);
    const choose = selector => touch ? page.tap(selector) : page.click(selector);
    const pickFile = async selector => {
      const [picker] = await Promise.all([page.waitForEvent('filechooser'), choose(selector)]);
      await picker.setFiles({name:'tone.wav', mimeType:'audio/wav', buffer});
    };
    await page.addInitScript(bytes => {
      Object.defineProperty(navigator, 'mediaDevices', {value: {
        async getUserMedia() { throw new DOMException('Denied by test', 'NotAllowedError'); },
      }});
      window.inputEvents = [];
      document.addEventListener('click', event => {
        if (event.target.id === 'fileInput') window.inputEvents.push('picker');
      }, true);
      window.AudioContext = class extends AudioContext {
        constructor(...args) {
          super(...args);
          window.inputEvents.push('audio');
        }
        createAnalyser() {
          return window.fft = super.createAnalyser();
        }
        createMediaElementSource(element) {
          window.track = element;
          return super.createMediaElementSource(element);
        }
      };
      if (bytes) addEventListener('load', () => {
        // Deliver the drop without giving the document user activation.
        const dataTransfer = new DataTransfer();
        dataTransfer.items.add(new File([new Uint8Array(bytes)], 'tone.wav', {type:'audio/wav'}));
        document.dispatchEvent(new DragEvent('drop', {dataTransfer, bubbles:true}));
      });
    }, touch ? null : [...buffer]);
    await page.goto(url);
    if (touch) {
      // A cold audio device can take longer to initialize than a tap stays valid.
      const [picker] = await Promise.all([page.waitForEvent('filechooser'), choose('#startFile')]);
      await picker.setFiles([]);
      assert.deepEqual(await page.evaluate(() => window.inputEvents), ['picker', 'audio']);
      assert.equal(await page.isVisible('#startFile'), true);
      await choose('#startSources');
      assert.equal(await page.getAttribute('#srcSynth','aria-pressed'), 'false');
      await choose('#srcMic');
      await page.locator('#sourceStatus').filter({hasText:'Microphone permission denied'}).waitFor();
      assert.equal(await page.isVisible('#retrySource'), false);
      assert.equal(await page.evaluate(() => document.body.classList.contains('started')), false);
      await choose('#drawerSources [data-close]');
      await pickFile('#startFile');
    } else {
      await page.waitForSelector('#retrySource');
      assert.equal(await page.evaluate(() => document.body.classList.contains('started')), false);
      await choose('#retrySource');
    }
    await page.waitForFunction(() => document.getElementById('npTitle').textContent === 'tone');
    assert.equal(await page.evaluate(() => track.playbackRate), 1);
    assert.equal(await page.evaluate(() => track.duration), 0.5);
    await page.waitForFunction(() => {
      const bins = new Uint8Array(fft.frequencyBinCount);
      fft.getByteFrequencyData(bins);
      const peak = Math.max(...bins);
      const freq = bins.indexOf(peak) * fft.context.sampleRate / fft.fftSize;
      return peak > 80 && Math.abs(freq - 1000) < 30;
    });
    await choose('#btnPlayPause');
    assert.equal(await page.textContent('#btnPlayPause'), 'Play');
    await choose('#playingSource');
    await pickFile('#srcFile'); // Picking the same file again should resume it.
    await page.waitForSelector('#drawerSources', {state:'hidden'});
    assert.equal(await page.textContent('#btnPlayPause'), 'Pause');
    await choose('#btnSources');
    await choose('#srcSynth');
    assert.equal(await page.textContent('#npTitle'), 'Arcane Synth');
    await page.close();
  }
  assert.deepEqual(errors, []);
});
