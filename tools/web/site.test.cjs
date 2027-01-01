const assert = require('node:assert/strict');
const {chromium} = require('playwright');
const path = require('node:path');
const fs = require('node:fs');
const base = 'https://vibeviz.invalid/VibeViz/';
const root = path.resolve(__dirname,'../../docs') + '/';

function silence() {
  const wav = Buffer.alloc(44 + 8000);
  wav.write('RIFF', 0);
  wav.writeUInt32LE(36 + 8000, 4);
  wav.write('WAVEfmt ', 8);
  wav.writeUInt32LE(16, 16);
  wav.writeUInt16LE(1, 20);
  wav.writeUInt16LE(1, 22);
  wav.writeUInt32LE(8000, 24);
  wav.writeUInt32LE(16000, 28);
  wav.writeUInt16LE(2, 32);
  wav.writeUInt16LE(16, 34);
  wav.write('data', 36);
  wav.writeUInt32LE(8000, 40);
  return wav;
}

function observeAudio() {
  window.AudioContext = class extends AudioContext {
    constructor(...args) { super(...args); window.audioStarted = true; }
  };
}

(async () => {
  const browser = await chromium.launch({headless: true});
  try {
    const errors = [];
    const missing = new Set();
    async function localContext(reducedMotion) {
      const context = await browser.newContext({serviceWorkers:'block', reducedMotion});
      context.setDefaultTimeout(4500);
      context.on('page', tab => tab.on('pageerror', e => { errors.push(e.message); console.error(e.message); }));
      await context.addInitScript(() => {
        Object.defineProperty(navigator, 'mediaDevices', {value:{getUserMedia: async () => {
          window.micRequested = true;
          throw new DOMException('Simulated denial', 'NotAllowedError');
        }}});
      });
      await context.route('**/*', async route => {
        const url = route.request().url();
        if (!url.startsWith(base)) { errors.push('Blocked ' + url); return route.abort(); }
        const file = path.resolve(root, url.substring(base.length).split(/[?#]/)[0]);
        if (!file.startsWith(root) || !fs.existsSync(file)) { missing.add(url); return route.fulfill({status:404,body:'Not found'}); }
        return route.fulfill({path:file});
      });
      return context;
    }
    const context = await localContext('reduce');
    const page = await context.newPage();
    await page.addInitScript(() => {
      localStorage.setItem('vibevision.web.prefs', JSON.stringify({scene:4, palette:1, feel:2}));
    });
    const text = id => page.locator('#'+id).textContent();
    const focused = () => page.evaluate(() => document.activeElement.id);
    const key = k => page.keyboard.press(k);
    const waitFor = msg => page.waitForFunction(m => document.querySelector('#toast').textContent.includes(m), msg);
    // All routes and assets must also work under the GitHub project prefix.
    for (const name of ['index','scenes','guide','compare','privacy']) {
      await page.goto(base+name+'.html');
      if (name === 'compare' || name === 'guide') {
        // Request lazy screenshots before decoding, even when they start below the fold.
        await page.locator('img').evaluateAll(images => Promise.all(images.map(async image => {
          image.loading = 'eager';
          await image.decode();
          if (!image.naturalWidth) throw Error('Empty screenshot ' + image.src);
        })));
      }
      const links = await page.locator('a[href],img[src],video[poster]').evaluateAll(nodes =>
        nodes.map(n => n.href || n.src || n.poster));
      for (const link of links) {
        if (!link.startsWith(base)) { assert(!link.startsWith('https://vibeviz.invalid/'),link); continue; }
        const relative = link.slice(base.length).split(/[?#]/)[0];
        assert(fs.existsSync(path.join(root,relative)), 'Missing ' + relative);
      }
      for (const width of [320,390,768,1024,1440]) {
        await page.setViewportSize({width,height:800});
        assert(await page.evaluate(() => document.documentElement.scrollWidth<=innerWidth), name+' overflow at '+width);
      }
    }
    await page.goto(base+'index.html');
    const demo = 'play.html?scene=pulsar&palette=aurora&feel=calm&groove=synthwave';
    const demoLink = page.getByRole('link',{name:'Try Pulsar Ridge'});
    assert.equal(await demoLink.getAttribute('href'),demo);
    const beatDemo = 'play.html?scene=pulsar&palette=aurora&feel=calm&groove=house&beat=1.0.9111101044449249';
    assert.equal(await page.locator('a[href*="&beat="]').getAttribute('href'),beatDemo);
    await page.goto(base+'compare.html');
    assert.equal(await demoLink.getAttribute('href'),demo);
    for (const id of ['browser','linux','quest','webxr','native-builds']) {
      assert.equal(await page.locator('.tour-links a[href="#'+id+'"]').count(),1);
      assert(await page.locator('#'+id+' img').count() > 0, 'Missing platform preview for '+id);
    }
    const original = beatDemo.replace('beat=1.0.', 'beat=1.2.');
    const remix = original.replace('91111010', '91119010');
    assert.deepEqual(await page.locator('#linux a[href*="&beat="]').evaluateAll(links => links.map(a=>a.getAttribute('href'))), [original,remix]);
    assert.equal(await page.locator('#linux img').getAttribute('src'), 'ui/images/linux-beat-remix.png');
    await page.goto(base+'index.html');
    const releaseBase = 'https://github.com/mrhegemon/VibeViz/releases/';
    const questTag = 'quest-build-7', linuxTag = 'linux-beat-links';
    const downloads = [
      ['quest','Download Quest 3 APK','VibeVision-Quest3-Controls-v7-DebugSigned.apk',questTag],
      ['linux','Download Linux preview','VibeVision-BeatLinks-Linux-x86_64.tar.gz',linuxTag]
    ];
    for (const [id,name,file,tag] of downloads) {
      const assetBase = releaseBase+'download/'+tag+'/';
      const card = page.locator('#'+id);
      const link = card.getByRole('link', {name});
      assert.equal(await link.getAttribute('href'), assetBase+file);
      assert.equal(await link.getAttribute('aria-describedby'), id+'-details');
      assert.equal(await card.getByRole('link', {name:/release notes/i}).getAttribute('href'), releaseBase+'tag/'+tag);
      assert.equal(await card.getByRole('link', {name:/SHA-256/}).getAttribute('href'), assetBase+'SHA256SUMS');
    }
    assert.match(await text('quest'), /Build 7.*ARM64.*thumbnail.*Debug-signed.*offline/is);
    assert.match(await text('linux'), /Shareable beats.*x86-64.*39\.6 MB.*\.\/Play.*Ctrl\+V.*16-step/s);
    for (const width of [320,580,768,1440]) {
      await page.setViewportSize({width,height:800});
      await page.getByRole('link', {name:'Download for Quest 3 & Linux'}).click();
      assert.equal(page.url(),base+'index.html#downloads');
      assert(await page.locator('#downloads .download-links a').evaluateAll(links =>
        links.every(link => link.getBoundingClientRect().height >= 44)), 'Small download help target at '+width);
      for (const [,name] of downloads) {
        const box = await page.getByRole('link', {name}).boundingBox();
        assert(box && box.x>=0 && box.x+box.width<=width && box.y>=0 && box.y+box.height<=800 && box.height>=44,
          name+' must be visible and tappable at '+width);
      }
    }
    await page.getByRole('link', {name:'Linux beat editor guide'}).click();
    assert.equal(page.url(),base+'guide.html#beat-editor');
    assert.match(await text('beat-editor'), /Copy link.*Ctrl\+V.*Paste link.*paused.*step 16.*Copy remix.*Ctrl\+C/s);
    assert.match(await text('local-beat'), /Press E.*step 16.*Copy link.*resize.*selected range or edited step/s);
    assert.equal(await page.getByRole('link',{name:'Linux x86-64 download'}).getAttribute('href'),
      releaseBase+'download/'+linuxTag+'/'+downloads[1][2]);
    assert.equal(await page.getByRole('link',{name:'the original House beat'}).getAttribute('href'),original);
    assert.equal(await page.getByRole('link',{name:'Play the Linux remix'}).getAttribute('href'),remix);
    assert.match(await text('controller-feedback'), /controller that played.*stronger pulses.*Calm.*vibration off.*offline/s);
    assert.match(await text('native'), /exact tempo for Arcane Synth/);
    for (const [name,tag] of [['Linux release notes',linuxTag],['sideload instructions',questTag]]) {
      assert.equal(await page.getByRole('link', {name}).getAttribute('href'), releaseBase+'tag/'+tag);
    }
    assert.equal(await page.locator('#beats a[href*="&beat="]').getAttribute('href'),beatDemo);
    for (const shot of ['media/web-beat.jpg','media/web-beat-phone.jpg','ui/images/linux-grid.png','ui/images/linux-beat-remix.png','ui/images/linux-pads.png','media/web-pulsar.jpg','media/web-explain.jpg','media/web-sets.jpg']) {
      assert.equal(await page.locator('img[src="'+shot+'"]').count(),1,shot);
    }
    console.log('OK Quest 3 and Linux downloads, separate release checksums, responsive shortcut and native beat exchange');
    await page.goto(base+'index.html');
    await page.waitForSelector('.art.ready');
    const {EXPLANATIONS:previewData} = await import('../../docs/web/explanations.js');
    await page.click('#explain-preview');
    assert(await page.isVisible('#preview-info'));
    assert.match(await text('preview-source'),/Simulated/);
    const label = () => page.locator('#motion').getAttribute('aria-label');
    assert.equal(await label(),'Play animation');
    await page.click('#motion');
    assert.equal(await label(),'Pause animation');
    await page.click('#audio');
    assert.equal(await page.locator('#audio').getAttribute('aria-label'),'Mute synth');
    assert.match(await text('preview-source'),/Arcane Synth/);
    await page.click('#audio');
    await page.click('#motion');
    await page.setViewportSize({width:320,height:660});
    for (const id of ['mobius','pulsar','laser','totem','meadow','chandelier','crown','vinyl','radar','ducks','mandel','marble']) {
      assert.match(await page.locator('#launch').getAttribute('href'),new RegExp('scene=' + id + '&'));
      assert.equal(await page.getAttribute('.head-actions .btn','href'),await page.getAttribute('#launch','href'));
      assert.equal(await text('preview-scene'),await text('preview-title'));
      assert.equal(await text('preview-shape'),previewData[id].shape);
      assert.equal(await text('preview-sound'),previewData[id].sound);
      assert(await page.locator('.transport').evaluate(el => el.getBoundingClientRect().left >= 0 && el.getBoundingClientRect().right <= innerWidth));
      await page.click('#next');
    }
    await page.click('#previous');
    assert.equal(await text('preview-title'),'Ink Marble');
    await key('Escape');
    assert(await page.isHidden('#preview-info'));
    assert.equal(await focused(),'explain-preview');
    await page.setViewportSize({width:1440,height:800});
    await page.locator('.featured .scene-info-button').first().click();
    assert.equal(await text('info-title'),'Pulsar Ridge');
    await page.click('#close-info');
    for (const clip of ['hand-controls', 'vr-synth-pads', 'vision-portrait']) {
      await page.click('a[href="media/' + clip + '.mp4"]');
      await page.waitForSelector('#cinema[open]');
      const portrait = clip === 'vision-portrait';
      assert.equal(await text('movie-source'), portrait ? 'Browser at phone size' : 'Scripted Unity preview');
      assert.equal(await page.locator('#cinema.vertical').count(), portrait ? 1 : 0);
      assert.equal(await page.getAttribute('#cinema video','src'),base+'media/'+clip+'.mp4');
      assert.equal(await page.getAttribute('#cinema video','poster'),base+'media/'+clip+'.webp');
      await key('Escape');
      await page.waitForSelector('#cinema[open]',{state:'hidden'});
    }
    await page.click('.intro [data-film]');
    assert.equal(await text('movie-source'),'Browser and scripted Unity capture');
    await page.waitForSelector('#cinema[open]');
    assert.match(await page.locator('#cinema video').getAttribute('src'),/vision-reel.mp4$/);
    await key('Escape');
    await page.waitForSelector('#cinema[open]',{state:'hidden'});
    await page.setViewportSize({width:390,height:844});
    await page.click('.menu');
    await page.click('nav a[href="scenes.html"]');
    await page.waitForSelector('#web .scene');
    assert.equal(await page.locator('#web .scene').count(),12);
    assert.equal(await page.locator('#web .scene-info-button').count(),12);
    await page.click('.groups button:text-is("Waves")');
    assert.equal(await page.locator('#web .scene:visible').count(),3);
    await page.fill('.search input','zzz');
    await page.click('#clear');
    await page.click('[aria-controls="native"]');
    assert.equal(await page.locator('#native li:visible').count(),80);
    const catalog = fs.readFileSync(path.resolve(root,'../Assets/XrMusicViz/Core/VisualCategories.cs'),'utf8');
    const groups = Array.from(catalog.matchAll(/\{ "([^"]+)", (\w+) \}/g),m=>m[2]+'/'+m[1]).sort();
    const names = await page.locator('#native li').evaluateAll(items =>
      items.map(item => item.closest('section').dataset.group+'/'+item.textContent).sort());
    assert.deepEqual(names,groups);
    const {NATIVE_EXPLANATIONS: nativeData} = await import('../../docs/web/native-explanations.js');
    const source = fs.readFileSync(path.resolve(root,'../Assets/XrMusicViz/Core/VisualExplanations.cs'),'utf8');
    const pairs = Array.from(source.matchAll(/\{ "([^"]+)", "([^"]+)" \}/g),m=>[m[1],m[2]]);
    assert.equal(pairs.length,names.length);
    assert.equal(Object.keys(nativeData).length,pairs.length);
    for (const [name,description] of pairs) {
      const expected = name.normalize('NFD').replace(/\p{M}/gu,'').toLowerCase().replace(/[^a-z0-9]+/g,'-')+'.jpg';
      assert.deepEqual(nativeData[name],{description,thumbnail:expected},'Regenerate explanation for '+name);
      assert(fs.readFileSync(path.join(root,'media/native',expected)).equals(
        fs.readFileSync(path.join(root,'../Assets/XrMusicViz/Resources/Thumbs',expected))), 'Stale thumbnail for '+name);
    }
    assert.equal(await page.locator('#native .scene-info-button').count(),names.length);
    await page.fill('.search input','pulsar');
    assert.equal(await page.locator('#native li:visible').count(),1);
    await page.click('#native .scene-info-button:visible');
    assert.equal(await text('info-title'),'Pulsar Ridge');
    assert.equal(await text('info-text'),nativeData['Pulsar Ridge'].description);
    assert.equal(await page.getAttribute('#info-art','src'),'media/native/pulsar-ridge.jpg');
    assert(await page.isHidden('#info-open'));
    assert.equal(await page.getAttribute('#info-web','href'),'play.html?scene=pulsar&palette=aurora');
    assert.equal(await page.getAttribute('#info-setup','href'),'guide.html#native');
    await key('Escape');
    for (const [name,id] of [['Crown Bars','crown'],['Mandelbulb','mandel']]) {
      await page.fill('.search input',name);
      await page.click('#native .scene-info-button:visible');
      assert.match(await page.getAttribute('#info-web','href'),new RegExp('scene='+id+'&'));
      assert(await page.isVisible('#info-setup'));
      await key('Escape');
    }
    await page.fill('.search input','Room Surfaces');
    await page.click('#native .scene-info-button:visible');
    assert(await page.isHidden('#info-web'));
    assert(await page.isVisible('#info-setup'));
    assert(await page.isVisible('#info-native'));
    await key('Escape');
    await page.fill('.search input','pulsar');
    await page.waitForSelector('#scene-info[open]',{state:'hidden'});
    await page.click('[aria-controls="web"]');
    await page.click('#web .scene-info-button:visible');
    assert.equal(await page.textContent('#info-text p:last-child'),previewData.pulsar.sound);
    assert.equal(await page.getAttribute('#info-open','href'),'play.html?scene=pulsar&palette=aurora');
    await page.click('#close-info');
    console.log('OK preview explanations, mobile library dialogs and native explanation catalog');
    await page.click('#web .scene:visible');
    // The static Start button can appear before the player applies the URL.
    await page.waitForURL(base+'play.html?scene=pulsar&palette=aurora', {waitUntil:'load'});
    assert.equal(await text('sceneName'),'Pulsar Ridge');
    await key('o');
    assert(await page.isVisible('#srcFile'));
    await key('Escape');
    assert.equal(await focused(),'startSources');
    await key('s');
    assert(await page.isVisible('#drawerScenes'));
    await key('Escape');
    assert.equal(await focused(),'startBrowse');
    await page.click('#btnMore');
    assert(await page.isVisible('#btnTheme'));
    await key('Escape');
    assert.equal(await page.getAttribute('#btnMore','aria-expanded'),'false');
    assert.equal(await page.isVisible('#btnTheme'),false);
    assert.equal(await page.isVisible('body.started'),false);
    await page.click('#btnStart');
    assert.equal(await page.getAttribute('#btnPadsToggle','aria-expanded'),'false');
    await page.click('#btnPadsToggle');
    assert(await page.locator('.hex-pad').first().isVisible());
    await page.click('#btnBrowse');
    await page.click('.scene-tile:has-text("Laser Hall")');
    assert.equal(await text('sceneName'),'Laser Hall');
    console.log('OK subdirectory links, responsive layouts, motion, synth, films, filters, native catalog and mobile launch');
    await page.setViewportSize({width:1280,height:800});
    await page.goto(base+'play.html?scene=invalid&palette=invalid&feel=invalid');
    assert.equal(await text('sceneName'),'Crown Bars');
    assert.match(await text('btnPalette'),/Ocean/);
    assert.match(await text('btnFeel'),/Live/);
    await page.goto(base+'play.html?scene=laser&palette=ember&feel=calm');
    assert.equal(await text('sceneName'),'Laser Hall');
    assert.match(await text('btnPalette'),/Ember/);
    assert.match(await text('btnFeel'),/Calm/);
    console.log('OK persisted settings, unknown values and launch overrides');
    assert.equal(await text('startScene'),'Laser Hall');
    for (let i = 0; i < 11 && await focused() !== 'btnStart'; i++) await key('Tab');
    assert.equal(await focused(),'btnStart');
    await key('Enter');
    await page.waitForSelector('body.started');
    await key('s');
    await page.waitForSelector('#drawerScenes.open');
    await key('Tab');
    assert.equal(await page.evaluate(() => document.activeElement.className.includes('scene-tile')),true);
    await key('Enter');
    assert.equal(await text('sceneName'),'Phosphor Chandelier');
    assert.equal(await focused(),'btnBrowse');
    await page.focus('#sceneLabel');
    await key('Space');
    await page.waitForSelector('#drawerScenes.open');
    await key('Escape');
    assert.equal(await focused(),'sceneLabel');
    await key('h');
    assert.equal(await focused(),'btnShowUi');
    await key('Escape');
    assert.equal(await focused(),'btnHide');
    assert.equal(await text('btnPlayPause'),'Pause');
    assert(await page.isHidden('#padDeck'));
    await page.click('#btnPadsToggle');
    await page.click('#btnSources');
    assert.equal(await page.getAttribute('#btnPadsToggle','aria-expanded'),'false');
    await page.click('#btnPadsToggle');
    assert.equal(await page.getAttribute('#btnPadsToggle','aria-expanded'),'true');
    assert(await page.isVisible('#padDeck'));
    assert(await page.isHidden('#drawerSources'));
    await page.focus('.hex-pad');
    await key('Space');
    assert.equal(await text('btnPlayPause'),'Pause');
    await page.click('#btnBeat');
    assert.equal(await text('btnPlayPause'),'Play');
    await page.click('#btnPlayPause');
    assert.equal(await text('btnPlayPause'),'Pause');
    assert.equal(await page.getAttribute('#btnPlayPause use','href'), 'assets/icons.svg#pause');
    await page.focus('#volSlider');
    await key('ArrowLeft');
    const beforeMute = await page.inputValue('#volSlider');
    await page.click('#btnMute');
    assert.equal(await page.inputValue('#volSlider'), '0');
    assert.equal(await page.getAttribute('#btnMute','aria-label'), 'Unmute');
    assert.equal(await page.getAttribute('#btnMute use','href'), 'assets/icons.svg#mute');
    await page.click('#btnMute');
    assert.equal(await page.inputValue('#volSlider'), beforeMute);
    assert.equal(await page.getAttribute('#btnMute','aria-label'), 'Mute');
    await page.click('#btnBrowse');
    assert.equal(await page.getAttribute('#sceneLabel','aria-expanded'), 'true');
    assert.equal(await page.locator('.scene-tile[aria-pressed=true] .check:visible').count(), 1);
    await key('Escape');
    assert.equal(await page.getAttribute('#btnBrowse','aria-expanded'), 'false');
    console.log('OK keyboard, scene picker, active markers, pause state and mute restoration');
    await page.click('#btnAudio');
    await page.focus('#eqLow');
    await key('ArrowRight');
    assert.equal(await text('eqLowVal'),'+1 dB');
    await page.click('#btnBitExact');
    assert.equal(await text('eqLowVal'),'+1 dB');
    await key('Escape');
    console.log('OK EQ slider and bypass');
    await page.click('#btnSources');
    await page.click('#srcMic');
    await page.locator('#sourceStatus').filter({hasText:'Microphone permission denied'}).waitFor();
    assert.equal(await text('btnPlayPause'),'Pause');
    assert.match(await text('npTitle'),/Synth/);
    await page.setInputFiles('#fileInput',{name:'invalid.wav',mimeType:'audio/wav',buffer:Buffer.from('bad file')});
    await page.locator('#sourceStatus').filter({hasText:'Could not decode'}).waitFor();
    assert.equal(await text('btnPlayPause'),'Pause');
    // Simulate an interrupted first play. The file stays selected for a
    // retry, while the previous source remains in the transport.
    await page.evaluate(() => {
      const media = HTMLMediaElement.prototype;
      const play = media.play;
      media.play = async function () {
        media.play = play;
        await play.call(this);
        this.pause();
      };
    });
    await page.setInputFiles('#fileInput',{name:'blank.wav',mimeType:'audio/wav',buffer:silence()});
    await page.waitForSelector('#retrySource');
    assert.equal(await text('npTitle'),'Arcane Synth');
    await page.click('#retrySource');
    await waitFor('Playing: blank.wav');
    assert.equal(await text('npTitle'),'blank');
    await page.click('#btnPlayPause');
    assert.equal(await text('btnPlayPause'),'Play');
    await page.click('#btnPlayPause');
    await page.waitForFunction(() => document.querySelector('#btnPlayPause').textContent==='Pause');
    await page.click('#btnSources');
    await page.click('#srcSynth');
    assert.match(await text('npTitle'),/Synth/);
    assert.equal(await text('btnPlayPause'),'Pause');
    console.log('OK denied mic, failed and valid silent local file, play/pause/restoration');
    await key('Escape');
    await page.evaluate(() => document.fonts.ready);
    for (const [width, height] of [[320,630],[390,844],[568,320],[844,390],[721,740],[960,768],[1440,900]]) {
      await page.setViewportSize({width, height});
      const clipped = await page.evaluate(() =>
        [...document.querySelectorAll('.hud-top button, .hud-bottom button')].filter(button => {
          const box = button.getBoundingClientRect();
          if (!box.width) return false;
          return box.left < -0.5 || box.right > innerWidth + 0.5 || box.top < -0.5 || box.bottom > innerHeight + 0.5
            || Math.round(box.width) < 44 || Math.round(box.height) < 44 || button.scrollWidth > button.clientWidth + 2;
        }).map(button => button.id || button.className));
      assert.deepEqual(clipped, [], 'Clipped or undersized player controls at '+width+'×'+height);
    }
    console.log('OK player buttons fit and have 44px targets in portrait, landscape and desktop layouts');

    await page.setViewportSize({width:667, height:375});
    assert(await page.isVisible('#npTitle'));
    assert(await page.isVisible('#npSub'));
    for (const button of ['btnSources', 'btnBrowse', 'btnAudio']) {
      await page.click('#'+button);
      const drawer = page.locator('.drawer.open');
      for (const keyName of ['Tab', 'Shift+Tab']) {
        for (let i = 0; i < 17; i++) {
          await key(keyName);
          assert(await drawer.evaluate(el => el.contains(document.activeElement)), button+' leaked keyboard focus');
        }
      }
      await key('Escape');
      assert.equal(await focused(),button);
    }
    const headset = await context.newPage();
    await headset.addInitScript(observeAudio);
    await headset.addInitScript(() => {
      Object.defineProperty(navigator, 'xr', {value:{
        isSessionSupported: async () => true,
        requestSession: async () => { throw new Error('Simulated rejection'); },
      }});
    });
    await headset.goto(base+'play.html?scene=crown');
    for (const [width,height] of [[667,375],[320,630],[390,844]]) {
      await headset.setViewportSize({width,height});
      assert.doesNotMatch(await headset.textContent('#interactionHint'),/Scroll|Drop/);
      assert(await headset.evaluate(() => {
        const synth = document.querySelector('#btnStart').getBoundingClientRect();
        const file = document.querySelector('#startFile').getBoundingClientRect();
        const sources = document.querySelector('#startSources').getBoundingClientRect();
        return Math.abs(synth.top - file.top) < 1 && Math.abs(synth.top - sources.top) < 1
          && Math.abs((synth.left + sources.right) / 2 - innerWidth / 2) < 1 && sources.height >= 44 && sources.right <= innerWidth
          && synth.height >= 44 && file.height >= 44 && file.right <= innerWidth;
      }), 'Startup actions should share a centered row at '+width+'×'+height);
    }
    await headset.click('#btnVr.vr-ready');
    assert.match(await headset.textContent('#vrTitle'),/Particle Chandelier/);
    await headset.click('#enterVr');
    await headset.waitForFunction(() => document.querySelector('#vrStatus').textContent.includes('Simulated rejection'));
    assert(!await headset.evaluate(() => window.audioStarted || document.body.classList.contains('started')));
    await headset.keyboard.press('Escape');
    await headset.keyboard.down('Shift');
    await headset.mouse.click(80,240);
    await headset.keyboard.up('Shift');
    assert(!await headset.evaluate(() => window.audioStarted));
    const picker = headset.waitForEvent('filechooser');
    await headset.click('#startFile');
    await (await picker).setFiles({name:'track.wav',mimeType:'audio/wav',buffer:silence()});
    await headset.waitForFunction(() => document.querySelector('#npSub').textContent.includes('Listening'));
    assert.equal(await headset.textContent('#npTitle'),'track');
    await headset.click('#btnPlayPause');
    await headset.click('#btnVr');
    await headset.click('#enterVr');
    await headset.waitForFunction(() => document.querySelector('#vrStatus').textContent.includes('Simulated rejection'));
    assert.equal(await headset.textContent('#btnPlayPause'),'Play');
    assert.equal(await headset.textContent('#npTitle'),'track');
    assert.equal(await headset.textContent('#sceneName'),'Crown Bars');
    await headset.close();
    console.log('OK short-screen focus, mobile file start, silent preview and failed VR entry');

    // Leave the existing launch checks independent of the saved library and clipboard stubs.
    await page.addInitScript(observeAudio);
    await page.addInitScript(() => {
      Object.defineProperty(navigator, 'clipboard', {value:{writeText: async link => {
        if (!window.allowCopy) throw new DOMException('Simulated denial', 'NotAllowedError');
        window.copied = link;
      }}});
    });
    const library = (tab = page) => tab.evaluate(() => JSON.parse(localStorage.getItem('vibevision.web.sets.v1')));
    const checkSet = async (tab = page) => {
      assert.equal(await tab.textContent('#sceneName'),'Vinyl Grooves');
      assert.equal(await tab.textContent('#paletteName'),'Aurora');
      assert.equal(await tab.textContent('#feelName'),'Calm');
      assert.equal(await tab.textContent('#btnGroove'),'Breakbeat');
    };
    await page.setViewportSize({width:320,height:630});
    await page.goto(base+'play.html?scene=laser&palette=ember&feel=normal&groove=house&token=private#secret');
    await page.focus('#btnSets');
    await key('Enter');
    await page.waitForSelector('#setsDialog[open]');
    for (const [field,value] of Object.entries({Scene:'vinyl',Palette:'aurora',Feel:'calm',Groove:'breakbeat'})) {
      await page.selectOption('#set'+field,value);
    }
    await page.fill('#setName','Night <Mix>');
    await page.click('#saveSet');
    const row = page.locator('#savedSets .saved-set');
    assert.match(await row.textContent(),/Night <Mix>/);
    await page.click('#copySetLink');
    await page.waitForSelector('#setLink:visible');
    assert(await page.locator('#setLink').evaluate(el => el.readOnly));
    const link = await page.inputValue('#setLink');
    const url = new URL(link);
    url.searchParams.sort();
    assert.equal(url.href,base+'play.html?feel=calm&groove=breakbeat&palette=aurora&scene=vinyl');
    await key('Escape');
    await page.waitForSelector('#setsDialog[open]',{state:'hidden'});
    assert.equal(await focused(),'btnSets');
    assert(!await page.evaluate(() => window.audioStarted));

    await page.reload();
    await page.click('#btnStart');
    await page.setInputFiles('#fileInput',{name:'private.wav',mimeType:'audio/wav',buffer:silence()});
    await waitFor('Playing: private.wav');
    await page.click('#btnPlayPause');
    await page.click('#btnAuto');
    assert.equal(await page.getAttribute('#btnAuto','aria-pressed'),'true');
    await page.click('#btnSets');
    await page.evaluate(() => { window.allowCopy = true; });
    await row.locator('.copy-set').click();
    const copied = await page.evaluate(() => window.copied);
    assert.equal(copied,link);
    assert.equal(await text('sceneName'),'Laser Hall');
    await row.locator('.load-set').click();
    await page.waitForSelector('#setsDialog[open]',{state:'hidden'});
    await checkSet();
    assert.equal(await text('npTitle'),'private');
    assert.equal(await text('btnPlayPause'),'Play');
    assert.equal(await page.getAttribute('#btnAuto','aria-pressed'),'true');
    const savedPrefs = () => page.evaluate(() => localStorage.getItem('vibevision.web.prefs'));
    const loaded = await savedPrefs();
    for (const close of ['Escape', '#cancelSet', '#closeSets']) {
      await page.click('#btnSets');
      await page.selectOption('#setPalette','ember');
      assert.equal(await text('paletteName'),'Ember');
      assert.equal(await savedPrefs(),loaded);
      if (close === 'Escape') await key(close);
      else await page.click(close);
      await checkSet();
      assert.equal(await savedPrefs(),loaded);
      assert.equal(await page.getAttribute('#btnAuto','aria-pressed'),'true');
    }
    await page.click('#btnSets');
    await page.selectOption('#setPalette','ember');
    await page.click('#applySet');
    assert.equal(await text('paletteName'),'Ember');
    assert.notEqual(await savedPrefs(),loaded);
    assert.equal(await page.getAttribute('#btnAuto','aria-pressed'),'true');
    await page.click('#btnSets');
    await row.locator('.load-set').click();
    await checkSet();

    // A second listener receives only the copied URL. Calm differs from this profile's default.
    // Keep the sender still while the independent profile is being exercised.
    if (await page.getAttribute('#btnAuto','aria-pressed') === 'true') await page.click('#btnAuto');
    const senderSets = await library();
    const listener = await localContext('no-preference');
    await listener.addInitScript(observeAudio);
    const checkSilentSet = async tab => {
      await checkSet(tab);
      assert.equal(await tab.textContent('#npTitle'),'Arcane Synth');
      assert(await tab.isVisible('#btnStart'));
      assert(!await tab.evaluate(() => window.audioStarted || window.micRequested));
    };
    const visitor = await listener.newPage();
    await visitor.goto(copied);
    await checkSilentSet(visitor);
    assert.equal(await library(visitor),null);
    await visitor.click('#btnSets');
    assert(await visitor.isVisible('#emptySets'));
    assert.equal(await visitor.inputValue('#setName'),'');
    await visitor.fill('#setName','My copy');
    await visitor.click('#saveSet');
    assert.deepEqual(await library(visitor),[{name:'My copy',scene:'vinyl',palette:'aurora',feel:'calm',groove:'breakbeat'}]);
    // Change all four preferences so none can mask a broken load from the saved library.
    for (const [field,value] of Object.entries({Scene:'laser',Palette:'ember',Feel:'live',Groove:'house'})) {
      await visitor.selectOption('#set'+field,value);
    }
    // An unconfirmed preview deliberately leaves the saved startup preferences alone.
    await visitor.click('#applySet');
    assert(!await visitor.evaluate(() => window.audioStarted || window.micRequested));
    await visitor.close();

    const returning = await listener.newPage();
    await returning.goto(base+'play.html');
    assert.equal(await returning.textContent('#sceneName'),'Laser Hall');
    assert.equal(await returning.textContent('#paletteName'),'Ember');
    assert.equal(await returning.textContent('#feelName'),'Live');
    assert.equal(await returning.textContent('#btnGroove'),'House');
    await returning.click('#btnSets');
    await returning.getByRole('button',{name:/^Load My copy/}).click();
    await checkSilentSet(returning);
    await returning.click('#btnStart');
    assert(await returning.evaluate(() => window.audioStarted && !window.micRequested));
    assert.match(await returning.getAttribute('#npTitle','title'),/Breakbeat/);
    await listener.close();
    assert.deepEqual(await library(),senderSets);
    await checkSet();
    assert.equal(await text('npTitle'),'private');
    assert.equal(await text('btnPlayPause'),'Play');
    console.log('OK copied set replays silently, saves and reopens in an independent listener profile');

    // An unseeded tab inherits the loaded set. The fixture tab re-seeds conflicting preferences.
    const fresh = await context.newPage();
    await fresh.goto(base+'play.html');
    assert.equal(await fresh.textContent('#btnGroove'),'Breakbeat');
    await fresh.close();
    await page.goto(link);
    await checkSet();
    assert.equal(await text('startScene'),'Vinyl Grooves');
    assert.equal(await text('startSettings'),'Aurora · Calm · Breakbeat');
    assert(!await page.evaluate(() => window.audioStarted || document.body.classList.contains('started')));
    await page.click('#btnStart');
    assert(await page.evaluate(() => window.audioStarted));
    assert.match(await page.getAttribute('#npTitle','title'),/Breakbeat/);
    console.log('OK mobile sets, keyboard, clipboard fallback, private file preservation and silent link replay');

    await key('b');
    await page.waitForSelector('#setsDialog[open]');
    for (const [width,height] of [[320,630],[390,844],[568,320],[721,740],[1440,900]]) {
      await page.setViewportSize({width, height});
      const fit = await page.evaluate(() => {
        const dialog = document.querySelector('#setsDialog');
        const status = document.querySelector('#setStatus').getBoundingClientRect();
        const controls = [...dialog.querySelectorAll('input:enabled:not([hidden]), button, select')];
        const measure = document.createElement('canvas').getContext('2d');
        return dialog.scrollWidth <= dialog.clientWidth && status.top > 0 && status.bottom <= innerHeight &&
          controls.every(el => el.offsetWidth >= 44 && el.offsetHeight >= 44) &&
          [...dialog.querySelectorAll('select')].every(select => {
            const style = getComputedStyle(select);
            measure.font = style.font;
            const available = select.clientWidth - parseFloat(style.paddingLeft) - 17;
            return [...select.options].every(option => measure.measureText(option.text).width <= available);
          });
      });
      assert(fit, 'Clipped set controls or status at '+width+'×'+height);
    }
    await page.selectOption('#setGroove','ambient');
    await page.fill('#setName','  night <mix>  ');
    await key('Enter');
    await page.waitForSelector('#setConfirm[open]');
    await key('Escape');
    await page.waitForSelector('#setConfirm[open]',{state:'hidden'});
    assert.equal((await library())[0].groove,'breakbeat');
    await page.click('#saveSet');
    await page.click('#confirmAction');
    await page.waitForFunction(() => document.querySelector('#setStatus').textContent.includes('Saved'));
    assert.deepEqual(await library(),[{ name:'night <mix>', scene:'vinyl', palette:'aurora', feel:'calm', groove:'ambient' }]);
    await row.locator('.delete-set').click();
    await page.click('#confirmAction');
    await page.waitForSelector('#emptySets:visible');
    assert.deepEqual(await library(),[]);
    await page.click('#saveSet');
    await page.click('#saveSet');
    assert.deepEqual((await library()).map(set => set.name),['Vinyl Grooves 2','Vinyl Grooves']);
    await page.evaluate(() => {
      Storage.prototype.setItem = () => { throw new DOMException('Simulated quota', 'QuotaExceededError'); };
    });
    await page.click('#saveSet');
    assert.match(await text('setStatus'),/Couldn’t save/);
    assert.equal(await row.count(),2);
    assert.equal((await library()).length,2);
    await page.click('#copySetLink');
    await page.waitForSelector('#setLink:visible');
    assert.equal(new URL(await page.inputValue('#setLink')).searchParams.get('groove'),'ambient');
    console.log('OK responsive set controls, replace, cancel, delete, automatic names and sharing after quota failure');
    await page.goto(base+'play.html?scene=chandelier');
    await page.click('#btnExplain');
    const {SCENES} = await import('../../docs/web/scenes.js');
    assert.deepEqual(Object.keys(previewData).sort(),SCENES.map(scene=>scene.id).sort());
    for (const scene of SCENES) {
      assert.equal(await text('explainName'),scene.name);
      assert.equal(await text('explainShape'),previewData[scene.id].shape);
      assert.equal(await text('explainSound'),previewData[scene.id].sound);
      assert.equal(await text('explainWatch'),previewData[scene.id].watch);
      await page.click('#explainNext');
    }
    assert.equal(await text('explainName'),'Phosphor Chandelier');
    assert.match(await text('explainSignal'),/Simulated/);
    assert(!await page.evaluate(() => window.audioStarted));
    await page.setViewportSize({width:480,height:320});
    assert(await page.locator('#explainText').evaluate(el => el.clientHeight >= 60));
    await page.setViewportSize({width:1440,height:900});
    await key('Escape');
    assert.equal(await focused(),'btnExplain');
    await key('Shift+/');
    await page.waitForSelector('#explainPanel:visible');
    await key('ArrowRight');
    assert.equal(await text('explainName'),'Pulsar Ridge');
    await page.click('#explainXr summary');
    assert.match(await text('explainXr'),/48 lights/);
    await page.click('#explainPlay');
    assert.match(await text('explainSignal'),/Live spectrum/);
    await page.click('#btnPrev');
    assert.equal(await text('explainName'),'Phosphor Chandelier');
    assert.equal(await page.getAttribute('#explainXr','open'),null);
    await page.click('#btnSets');
    await page.locator('.load-set').first().click();
    assert.equal(await text('explainName'),'Vinyl Grooves');
    await page.click('#btnPlayPause');
    assert.match(await text('explainSignal'),/paused/);
    for (const [width,height] of [[320,630],[390,844],[568,320],[768,1024],[980,700],[1140,680],[1440,900]]) {
      await page.setViewportSize({width,height});
      const fits = await page.evaluate(() => {
        const box = document.querySelector('#explainPanel').getBoundingClientRect();
        const body = document.querySelector('#explainText');
        return box.top>=0 && box.bottom<=innerHeight && body.clientHeight>60 && body.scrollWidth<=body.clientWidth &&
          [...document.querySelectorAll('.hud-top button,#explainPanel button,.hud-bottom button')].every(button=>{
            const rect = button.getBoundingClientRect();
            return !rect.width || (rect.left>=-0.5 && rect.right<=innerWidth+0.5 && rect.width>=44 && rect.height>=44);
          });
      });
      assert(fits,'Explain panel or controls clipped at '+width+'×'+height);
    }
    await page.click('#closeExplain');
    assert.equal(await page.getAttribute('#btnExplain','aria-expanded'),'false');
    assert.equal(await text('btnPlayPause'),'Play');
    console.log('OK 12 explanations, silent navigation, controls, keyboard, set loading, paused state and responsive panel');
    assert.deepEqual(errors,[]);
    assert.deepEqual([...missing], []);
    console.log('OK no missing assets');
  } finally { await browser.close(); }
})().catch(e => { console.error(e); process.exitCode = 1; });
