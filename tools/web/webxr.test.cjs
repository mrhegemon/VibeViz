const { test } = require('node:test');
const assert = require('node:assert/strict');
const { chromium } = require('playwright');
const servePlayer = require('./test-player.cjs');

// Simulate the session and projection matrices. The player still compiles the
// actual particle shaders and draws both views in Chromium's WebGL context.
function installSession() {
  const identity = new Float32Array([1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]);
  window.stats = {calls:0, ended:0, eyes:[]};
  class Session extends EventTarget {
    visibilityState = 'visible';
    inputSources = [{ handedness: 'right', targetRaySpace: {} }];
    ray = identity.slice();
    framePoses = { getPose: () => ({ transform: { matrix: this.ray } }) };
    select(x) {
      this.ray[12] = x;
      this.ray[13] = -0.385;
      for (const type of ['selectstart', 'select', 'selectend']) {
        this.dispatchEvent(Object.assign(new Event(type), {
          inputSource: this.inputSources[0], frame: this.framePoses,
        }));
      }
    }
    async end() {
      window.stats.ended++;
      this.dispatchEvent(new Event('end'));
    }
    updateRenderState(state) { this.renderState = state; }
    async requestReferenceSpace(mode) {
      if (window.stats.calls === 2 || mode === 'local-floor') throw Error('invalid space');
      return {mode};
    }
    requestAnimationFrame(fn) { this.frame = fn; }
    draw() {
      const views = ['left','right'].map(eye => ({
        eye, projectionMatrix:identity, transform:{inverse:{matrix:identity}},
      }));
      this.frame(performance.now(), {...this.framePoses, getViewerPose:() => ({views})});
      return this.renderState.baseLayer.gl.getError();
    }
  }
  window.XRWebGLLayer = class {
    constructor(session, gl) {
      this.framebuffer = null;
      this.gl = gl;
    }
    getViewport(view) {
      window.stats.eyes.push(view.eye);
      return {x:view.eye === 'left' ? 0 : 150, y:0, width:150, height:150};
    }
  };
  WebGLRenderingContext.prototype.makeXRCompatible = async () => {};
  Object.defineProperty(navigator, 'xr', {value:{
    isSessionSupported:async () => true,
    requestSession:async () => {
      if (++window.stats.calls === 1) throw Error('denied');
      window.session = new Session();
      return window.session;
    },
  }});
}

test('WebXR denial, failed reference space, stereo draw and paused re-entry', async t => {
  const url = await servePlayer(t);
  const browser = await chromium.launch({args:['--enable-unsafe-swiftshader']});
  t.after(() => browser.close());
  const page = await browser.newPage({viewport:{width:1280, height:720}, hasTouch:true, reducedMotion:'reduce'});
  const errors = [];
  page.on('pageerror', e => errors.push(e.message));
  await page.addInitScript(installSession);
  await page.goto(url);
  await page.waitForSelector('#btnVr.vr-ready');
  async function enterVr() {
    await page.tap('#btnVr');
    await page.tap('#enterVr');
  }
  for (const reason of [/denied/, /invalid space/]) {
    await enterVr();
    await page.locator('#vrStatus').filter({hasText:reason}).waitFor();
    await page.tap('#closeVr');
    assert(await page.isVisible('#btnStart'));
  }
  assert.equal(await page.evaluate(() => window.stats.ended), 1);
  await enterVr();
  await page.waitForSelector('#vrDialog', {state:'hidden'});
  assert(await page.isVisible('#btnStart'), 'entering from preview should remain silent');
  assert.equal(await page.locator('#toast.show').count(), 0);
  assert.equal(await page.evaluate(() => window.session.draw()), 0);
  // The particle scene and its viewer-relative controls both draw for each eye.
  assert.deepEqual(await page.evaluate(() => window.stats.eyes), ['left','right','left','right']);
  await page.evaluate(() => window.session.select(-0.36));
  assert.equal(await page.evaluate(() => window.session.draw()), 0);
  await page.evaluate(() => window.session.select(0));
  await page.waitForSelector('body.started');
  assert.equal(await page.textContent('#btnPlayPause'), 'Pause');
  await page.evaluate(() => window.session.select(0));
  await page.waitForFunction(() => document.querySelector('#btnPlayPause').textContent === 'Play');
  await page.evaluate(() => window.session.select(0.36));
  assert.equal(await page.evaluate(() => window.stats.ended), 2);
  await enterVr();
  await page.waitForFunction(() => window.stats.calls === 4 && window.session.frame !== undefined);
  await page.evaluate(() => window.session.end());
  await page.waitForSelector('#btnVr:enabled');
  assert.equal(await page.textContent('#btnPlayPause'), 'Play');
  assert.deepEqual(errors, []);
});
