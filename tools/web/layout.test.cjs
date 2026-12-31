// Run the full responsive matrix separately from the quick player tests.
const assert = require('node:assert/strict');
const { test } = require('node:test');
const { chromium, webkit } = require('playwright');
const servePlayer = require('./test-player.cjs');

const desktop = [
  [320,568], [399,620], [460,730], [720,700], [840,630], [900,650], [920,720],
  [944,685], [1000,818], [1024,768], [1140,680], [1150,740], [1280,800], [1440,900], [1920,1080],
];
const touch = [
  [320,568], [360,640], [375,667], [390,844], [412,915], [430,932], [485,701], [512,720],
  [530,375], [568,320], [600,360], [667,375], [690,333], [701,399], [750,333], [768,1024],
  [820,1180], [844,390], [932,430], [940,670], [960,701], [1024,768], [1280,720], [1366,1024], [1920,1080],
];

function measure() {
  const errors = [];
  const targets = 'button, .hud-top a, input';
  const panels = '.drawer.open, .hud-bottom, .hud-top, #explainPanel, #setsDialog, .title, .scene-label strong';
  for (const el of document.querySelectorAll(targets + ', ' + panels)) {
    const box = el.getBoundingClientRect();
    if (!box.width || getComputedStyle(el).visibility === 'hidden') continue;
    const label = el.id || el.className || el.tagName;
    if (box.left < -0.5 || box.right > innerWidth + 0.5) errors.push(label + ' horizontal overflow');
    // Drawers and dialogs have their own vertical scrolling.
    if (!el.closest('.drawer,#setsDialog,#explainPanel') &&
        (box.top < -0.5 || box.bottom > innerHeight + 0.5)) errors.push(label + ' vertical overflow');
    if (el.matches(targets) && (box.width < 43.9 || box.height < 43.9)) errors.push(label + ' small target');
    if (el.scrollWidth > el.clientWidth + 2) errors.push(label + ' clipped');
  }
  return errors;
}

for (const engine of [chromium, webkit]) {
  test('player controls at 40 viewport and pointer combinations in ' + engine.name(), async t => {
    const url = await servePlayer(t);
    const browser = await engine.launch();
    t.after(() => browser.close());
    const errors = [];
    for (const hasTouch of [false, true]) {
      const page = await browser.newPage({hasTouch, reducedMotion:'reduce'});
      page.on('pageerror', e => errors.push(e.message));
      await page.goto(url);
      await page.evaluate(() => document.fonts.ready);
      const check = async selector => {
        await page.waitForSelector(selector, {state:'visible'});
        for (const [width, height] of hasTouch ? touch : desktop) {
          await page.setViewportSize({width,height});
          for (const error of await page.evaluate(measure)) {
            errors.push([selector, hasTouch ? 'touch' : 'mouse', width, height, error]);
          }
        }
      };
      await check('#startFile');
      await page.click('#startSources');
      await check('#drawerSources');
      await page.keyboard.press('Escape');
      await page.click('#btnStart');
      await page.click('#btnPlayPause');
      await check('#playingSource');
      await page.click('#btnPadsToggle');
      await check('#padDeck');
      await page.click('#btnExplain');
      await check('#explainPanel');
      await page.click('#closeExplain');
      await page.click('#btnAudio');
      await check('#drawerAudio');
      await page.click('#btnBrowse');
      await check('#drawerScenes');
      await page.click('#btnSets');
      await check('#setsDialog');
      await page.close();
    }
    assert.deepEqual(errors, []);
  });
}
