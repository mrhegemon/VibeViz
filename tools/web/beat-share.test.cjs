const assert = require('node:assert/strict');
const { test } = require('node:test');
const { chromium, webkit } = require('playwright');
const servePlayer = require('./test-player.cjs');

const engine = process.argv.includes('--webkit') ? webkit : chromium;
const step = (lane, index) => `.beat-step[data-lane="${lane}"][data-step="${index}"]`;

// Never open a system share sheet or touch the user's clipboard.
function observePlayer(touch) {
  window.AudioContext = class extends AudioContext {
    constructor(...args) { super(...args); window.audioStarted = true; }
  };
  Object.defineProperties(navigator, {
    mediaDevices: {value: {getUserMedia: async () => { window.micRequested = true; throw Error('Denied'); }}},
    clipboard: {value: {writeText: async url => {
      if (touch) throw new DOMException('Denied', 'NotAllowedError');
      window.copied = url;
    }}},
    share: {value: async data => {
      if (window.cancelShare) throw new DOMException('Canceled','AbortError');
      window.shared = data;
    }},
  });
}

async function checkTargets(page, expectedSteps) {
  assert.equal(await page.locator('.beat-step:visible').count(), expectedSteps);
  const bad = await page.locator('#beatDialog :is(button,select):visible').evaluateAll(controls =>
    controls.filter(el => {
      const {width,height,left,right,top,bottom} = el.getBoundingClientRect();
      return width < 43.9 || height < 43.9 || left < -0.5 || right > innerWidth + 0.5 ||
        top < -0.5 || bottom > innerHeight + 0.5;
    }).map(el => el.id || el.getAttribute('aria-label')));
  assert.deepEqual(bad, []);
}

test('trade a 16-step beat across two listener profiles in ' + engine.name(), async t => {
  const base = await servePlayer(t);
  const browser = await engine.launch();
  t.after(() => browser.close());
  const errors = [];
  async function listener(touch) {
    const viewport = touch ? {width:320, height:568} : {width:1280, height:800};
    const page = await browser.newPage({viewport, hasTouch:touch, isMobile:touch, reducedMotion:'reduce'});
    page.on('pageerror', e => errors.push(e.message));
    await page.addInitScript(observePlayer, touch);
    return page;
  }
  const phone = await listener(true);
  const desktop = await listener(false);
  const settings = '?scene=pulsar&palette=aurora&feel=calm&groove=house';
  const pressed = (page, lane) => page.getAttribute(step(lane, 15), 'aria-pressed');
  const silent = page => page.evaluate(() => !window.audioStarted && !window.micRequested);
  await phone.goto(base + settings + '&token=private#secret');
  await phone.tap('#btnBeats');
  await checkTargets(phone, 16);
  await phone.selectOption('#beatScale', '2');
  await phone.tap(step('kick', 15));
  assert.equal(await pressed(phone, 'kick'), 'true');
  await phone.tap('#beatUndo');
  assert.equal(await pressed(phone, 'kick'), 'false');
  await phone.tap(step('kick', 15));
  await phone.tap('#beatLanes button[data-lane="snare"]');
  await phone.setViewportSize({width:568, height:320});
  await checkTargets(phone, 16);
  await phone.setViewportSize({width:667, height:375});
  await phone.waitForSelector(step('snare', 15));
  await checkTargets(phone, 16);
  await phone.setViewportSize({width:390, height:844});
  await phone.tap('#copyBeatLink');
  await phone.waitForSelector('#beatLink:visible');
  const original = await phone.inputValue('#beatLink');
  // Bit 15 of the House kick mask is set. Only the explicit settings survive.
  assert.equal(original, base + settings + '&beat=1.2.9111101044449249');
  await phone.tap('#shareBeat');
  assert.equal(await phone.evaluate(() => window.shared.url), original);
  await phone.evaluate(() => {window.cancelShare = true;});
  await phone.tap('#shareBeat');
  assert.match(await phone.textContent('#beatStatus'),/canceled/i);
  assert(await phone.isHidden('#beatLink'));
  await phone.selectOption('#beatGroove', 'ambient');
  assert.equal(await pressed(phone, 'kick'), 'false');
  await phone.selectOption('#beatGroove', 'house');
  assert.equal(await pressed(phone, 'kick'), 'true');
  await phone.tap('#beatClear');
  assert(await phone.isHidden('#beatLink'));
  assert.equal(await phone.locator('.beat-step[aria-pressed="true"]').count(), 0);
  await phone.tap('#beatUndo');
  assert.equal(await pressed(phone, 'snare'), 'false');
  assert.equal(await phone.getAttribute(step('snare', 4), 'aria-pressed'), 'true');
  assert(await silent(phone));

  await desktop.goto(original);
  await desktop.waitForSelector('#beatDialog[open]');
  await checkTargets(desktop, 64);
  assert(await silent(desktop));
  assert.equal(await desktop.evaluate(() => localStorage.length), 0);
  assert.equal(await desktop.inputValue('#beatGroove'), 'house');
  assert.equal(await desktop.inputValue('#beatScale'), '2');
  assert.equal(await pressed(desktop, 'kick'), 'true');
  await desktop.click('#saveBeat');
  await desktop.fill('#setName', 'Private copy');
  await desktop.click('#saveSet');
  await desktop.selectOption('#setGroove','synthwave');
  await desktop.click('#closeSets');
  await desktop.keyboard.press('e');
  await desktop.click('#beatPlay');
  await desktop.waitForSelector('.beat-step.playing');
  await desktop.focus(step('snare', 14));
  await desktop.keyboard.press('ArrowRight');
  await desktop.keyboard.press('Space');
  assert.equal(await pressed(desktop, 'snare'), 'true');
  await desktop.click('#copyBeatLink');
  const remix = await desktop.evaluate(() => window.copied);
  assert.equal(remix, base + settings + '&beat=1.2.9111901044449249');
  await desktop.click('#beatOriginal');
  assert.equal(await pressed(desktop, 'kick'), 'true');
  assert.equal(await pressed(desktop, 'snare'), 'false');
  await desktop.click('#beatPlay');
  await desktop.keyboard.press('Escape');
  assert.equal(await desktop.textContent('#btnPlayPause'), 'Play');
  await desktop.keyboard.press('e');
  await desktop.click('#beatReset');
  assert.equal(await pressed(desktop, 'kick'), 'false');
  await desktop.goto(base);
  await desktop.click('#btnSets');
  await desktop.click('#savedSets .copy-set');
  assert.equal(await desktop.evaluate(() => window.copied),original);
  await desktop.click('#savedSets .load-set');
  await desktop.click('#btnBeats');
  assert.equal(await desktop.inputValue('#beatScale'), '2');
  assert.equal(await pressed(desktop, 'kick'), 'true');
  assert.equal(await pressed(desktop, 'snare'), 'false');
  assert(await silent(desktop));

  // Open the reply in the first listener's profile, then reopen the older link.
  for (const [url, snare] of [[remix, 'true'], [original, 'false']]) {
    await phone.goto(url);
    await phone.waitForSelector('#beatDialog[open]');
    assert.equal(await pressed(phone, 'kick'), 'true');
    await phone.tap('#beatLanes button[data-lane="snare"]');
    assert.equal(await pressed(phone, 'snare'), snare);
    assert(await silent(phone));
  }
  await phone.goto(base + settings + '&beat=9.0.0000000000000000');
  assert(await phone.isHidden('#beatDialog'));
  assert(await silent(phone));
  assert.deepEqual(errors, []);
});
