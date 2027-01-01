// Capture the actual browser player, including its non-immersive WebXR information panel.
const {chromium} = require('playwright');
const {mkdirSync} = require('node:fs');
const path = require('node:path');

const docs = path.resolve(__dirname, '../../docs');
const output = path.resolve(process.argv[2] || path.join(docs, 'media'));
const base = 'https://vibeviz.invalid/VibeViz/';

async function capture(browser, phone) {
  const page = await browser.newPage({
    viewport: phone ? {width:360, height:640} : {width:1280, height:720},
    deviceScaleFactor: phone ? 2 : 1, isMobile: phone, hasTouch: phone,
    serviceWorkers:'block', permissions:[], locale:'en-US'
  });
  const failures = [];
  page.on('pageerror', e => failures.push(e.message));
  await page.route('**/*', async route => {
    const url = route.request().url();
    const file = path.resolve(docs, url.slice(base.length).split(/[?#]/)[0]);
    if (!url.startsWith(base) || !file.startsWith(docs + path.sep)) {
      failures.push('Unexpected request: ' + url);
      return route.abort();
    }
    try {
      await route.fulfill({path:file});
    } catch (error) {
      failures.push(error.message);
      await route.abort();
    }
  });
  const open = async params => {
    await page.goto(base + 'play.html?' + params);
    await page.evaluate(() => document.fonts.ready);
  };
  const shot = async name => {
    // Let the canvas respond to the new dock or panel insets.
    await page.mouse.move(1, 1);
    await page.evaluate(async () => {
      for (let i = 0; i < 24; i++) await new Promise(requestAnimationFrame);
    });
    if (failures.length) throw Error(failures.join('\n'));
    const file = path.join(output, 'web-' + name + '.jpg');
    await page.screenshot({path:file, quality:95, animations:'disabled'});
    console.log(file);
  };

  if (phone) {
    await open('scene=mobius&palette=aurora&feel=calm&groove=ambient');
    await shot('phone');
  } else {
    await open('scene=laser&palette=ocean');
    await page.click('#startSources');
    await shot('sources');

    await open('scene=mobius&palette=synthwave&groove=synthwave');
    await page.click('#btnStart');
    await page.locator('#npSub').filter({hasText:'112 BPM'}).waitFor();
    await shot('desktop');
    await page.click('#btnVr');
    await shot('xr');
    await page.click('#closeVr');

    await open('scene=crown&palette=ember&feel=normal&groove=breakbeat');
    await page.click('#btnStart');
    if (await page.getAttribute('#btnPadsToggle', 'aria-expanded') !== 'true') await page.click('#btnPadsToggle');
    await page.locator('.hex-pad').first().waitFor();
    await shot('pads');

    await open('scene=chandelier&palette=aurora&feel=calm&groove=ambient');
    await page.click('#btnStart');
    await page.click('#btnExplain');
    await shot('explain');
    await page.click('#closeExplain');
    await page.click('#btnSets');
    for (const [name,scene,palette,feel,groove] of [
      ['Slow orbit','chandelier','aurora','calm','ambient'],
      ['Last train','laser','ocean','normal','house'],
      ['Sunset','crown','ember','normal','breakbeat'],
      ['Neon ribbon','mobius','synthwave','calm','synthwave']
    ]) {
      await page.selectOption('#setScene', scene);
      await page.selectOption('#setPalette', palette);
      await page.selectOption('#setFeel', feel);
      await page.selectOption('#setGroove', groove);
      await page.fill('#setName', name);
      await page.click('#saveSet');
    }
    await page.click('#closeSets');
    await page.click('#btnSets');
    await shot('sets');
  }
  // Show the silent launch on a phone and the same set playing on desktop.
  await open('scene=pulsar&palette=aurora&feel=calm&groove=synthwave');
  if (!phone) {
    await page.click('#btnStart');
    if (await page.getAttribute('#btnPadsToggle', 'aria-expanded') !== 'true') await page.click('#btnPadsToggle');
    await page.locator('.hex-pad').first().waitFor();
  }
  // Let the newest sound history fill all 52 ridges.
  await page.waitForTimeout(3000);
  await shot(phone ? 'pulsar-phone' : 'pulsar');
  // The guide pairs the shared House bar with a phone reply on the snare.
  await page.setViewportSize(phone ? {width:390,height:844} : {width:1280,height:800});
  await open('scene=pulsar&palette=aurora&feel=calm&groove=house&beat=1.0.9111101044449249');
  await page.click('#beatPlay');
  if (phone) {
    await page.click('#beatLanes [data-lane="snare"]');
    await page.click('.beat-step[data-lane="snare"][data-step="15"]');
  }
  await page.waitForTimeout(3000);
  await shot(phone ? 'beat-phone' : 'beat');
  await page.close();
}

(async () => {
  mkdirSync(output, {recursive:true});
  const browser = await chromium.launch({args:['--mute-audio']});
  try {
    for (const phone of [true,false]) await capture(browser, phone);
  } finally {
    await browser.close();
  }
})().catch(e => { console.error(e); process.exitCode = 1; });
