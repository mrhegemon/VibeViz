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
      this.frame(performance.now(), {getViewerPose:() => ({views})});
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
  for (const reason of [/denied/, /invalid space/]) {
    await page.tap('#btnVr');
    await page.waitForSelector('#btnVr:enabled');
    assert.match(await page.textContent('#toast'), reason);
    assert(await page.isVisible('#btnStart'));
  }
  assert.equal(await page.evaluate(() => window.stats.ended), 1);
  await page.tap('#btnVr');
  await page.waitForSelector('body.started');
  assert.equal(await page.locator('#toast.show').count(), 0);
  assert.equal(await page.evaluate(() => window.session.draw()), 0);
  assert.deepEqual(await page.evaluate(() => window.stats.eyes), ['left','right']);
  await page.evaluate(() => window.session.end());
  await page.tap('#btnPlayPause');
  await page.tap('#btnVr');
  await page.waitForFunction(() => window.stats.calls === 4 && window.session.frame !== undefined);
  await page.evaluate(() => window.session.end());
  await page.waitForSelector('#btnVr:enabled');
  assert.equal(await page.textContent('#btnPlayPause'), 'Play');
  assert.deepEqual(errors, []);
});
