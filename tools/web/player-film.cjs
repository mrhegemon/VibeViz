// Reproducible 30 fps player tour. Render the project's Arcane Synth recording
// offline so audio analysis stays in sync even if a screenshot takes >33 ms.
const { chromium } = require('playwright');
const { execFileSync } = require('node:child_process');
const { mkdirSync, readFileSync, copyFileSync } = require('node:fs');
const path = require('node:path');
const output = path.resolve(__dirname,'../../Builds/Preview');
const media = path.resolve(__dirname,'../../docs/media');
const base = process.argv[2] || 'http://127.0.0.1:4317/';
const fps = 30;
const beat = b => Math.round(b * fps * 60 / 112);
const frames = beat(20);
const track = path.join(output,'Arcane Synth.wav');
const ffmpeg = (...args) => execFileSync('ffmpeg',['-loglevel','error','-y',...args]);

async function record(browser, portrait) {
  const name = portrait ? 'phone' : 'desktop';
  const dir = path.join(output,name);
  mkdirSync(dir,{recursive:true});
  const page = await browser.newPage({
    viewport: portrait ? {width:360,height:640} : {width:1280,height:720},
    deviceScaleFactor: portrait ? 2 : 1, hasTouch:portrait
  });
  const now = new Date('2026-01-01T12:00:00Z');
  await page.clock.install({time:now});
  await page.clock.pauseAt(new Date(+now + 1000));
  await page.goto(new URL('play.html?scene=mobius&palette=synthwave',base).href);
  await page.evaluate(async ({wav, frames, fps}) => {
    await document.fonts.ready;
    const ctx = new OfflineAudioContext(2, (frames + 1) * 48000 / fps, 48000);
    const node = ctx.createBufferSource();
    node.buffer = await ctx.decodeAudioData(Uint8Array.from(atob(wav), ch => ch.charCodeAt(0)).buffer);
    const spectrum = ctx.createAnalyser();
    spectrum.fftSize = 2048;
    node.connect(spectrum).connect(ctx.destination);
    node.start();
    const samples = [];
    for (let i = 0; i < frames; i++) {
      ctx.suspend((i + 1) / fps).then(() => {
        const bins = new Uint8Array(1024), wave = new Float32Array(2048);
        spectrum.getByteFrequencyData(bins);
        spectrum.getFloatTimeDomainData(wave);
        samples.push({bins,wave});
        ctx.resume();
      });
    }
    await ctx.startRendering();
    if (samples.length !== frames) throw Error('Incomplete audio analysis');
    // The live player still performs the file import, smoothing and drawing.
    AnalyserNode.prototype.getByteFrequencyData = a => a.set(samples[window.frame].bins);
    AnalyserNode.prototype.getFloatTimeDomainData = a => a.set(samples[window.frame].wave);
  },{wav:readFileSync(track).toString('base64'), frames, fps});
  const click = selector => page.locator(selector).dispatchEvent('click');
  for(let frame=0; frame<frames; frame++) {
    await page.evaluate(i => {window.frame = i}, frame);
    if (frame === beat(3)) await click('#startSources');
    if (frame === beat(6)) {
      await page.locator('#fileInput').setInputFiles(track);
      await page.waitForSelector('body.started',{state:'attached'});
    }
    if (frame === beat(11)) {
      await click('#btnBrowse');
      await page.evaluate(() => Promise.all([...document.querySelectorAll('#sceneGrid img')].map(img => {
        img.loading = 'eager';
        return img.decode();
      })));
    }
    if (frame === beat(14)) await click('.scene-tile:has-text("Phosphor Chandelier")');
    if (frame === beat(18)) await click('#btnHide');
    await page.clock.fastForward(Math.round(1000*(frame+1)/fps) - Math.round(1000*frame/fps));
    await page.screenshot({type:'jpeg',quality:95,path:path.join(dir,String(frame).padStart(3,'0')+'.jpg')});
    if (frame % 60 === 0) console.log(name,frame);
  }
  await page.close();
  copyFileSync(path.join(dir,portrait ? '022.jpg' : '175.jpg'),path.join(media,'web-'+name+'.jpg'));
  if (!portrait) copyFileSync(path.join(dir,'065.jpg'),path.join(media,'web-sources.jpg'));
  ffmpeg('-framerate',String(fps),'-i',path.join(dir,'%03d.jpg'),'-frames:v',String(frames),
    '-c:v','libx264','-threads','4','-crf','16','-pix_fmt','yuv420p',path.join(output,name+'.mp4'));
}
(async()=>{
  mkdirSync(output,{recursive:true});
  ffmpeg('-ss','0.13','-i',path.join(media,'quest-sim-reel.mp4'),'-t','11','-ar','48000',track);
  const browser=await chromium.launch({args:['--mute-audio','--autoplay-policy=no-user-gesture-required']});
  try {
    for (const phone of [false,true]) await record(browser,phone);
  } finally { await browser.close(); }
})().catch(e=>{ console.error(e); process.exitCode=1; });
