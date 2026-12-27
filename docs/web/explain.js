import { EXPLANATIONS, XR_EXPLANATION } from './explanations.js';

const $ = id => document.getElementById(id);
const panel = $('explainPanel');
const trigger = $('btnExplain');
const spectrum = $('explainBands').getContext('2d');
const xr = $('explainXr');
const colors = ['#c4abff', '#ff8abb', '#7bf0e3'];
let sceneId;

export function setupExplain({ toggle, changeScene, play }) {
  trigger.onclick = () => toggle(panel.hidden);
  $('closeExplain').onclick = () => toggle(false);
  $('explainPrev').onclick = () => changeScene(-1);
  $('explainNext').onclick = () => changeScene(1);
  $('explainPlay').onclick = play;
  $('explainCalm').onclick = () => $('startCalm').click();
  xr.querySelector('p').textContent = [XR_EXPLANATION.shape, XR_EXPLANATION.sound, XR_EXPLANATION.watch].join(' ');
}

export function showExplanation(open) {
  panel.hidden = !open;
  document.body.classList.toggle('explaining', open);
  trigger.setAttribute('aria-expanded', open);
  if (open) {
    sceneId = null;
    $('closeExplain').focus({ preventScroll: true });
  } else {
    trigger.focus({ preventScroll: true });
  }
}

export function describeScene(scene, number, total, audio) {
  if (panel.hidden) return;
  if (sceneId !== scene.id) {
    sceneId = scene.id;
    const { shape, sound, watch } = EXPLANATIONS[scene.id];
    $('explainGroup').textContent = `${scene.group} · ${number} of ${total}`;
    $('explainName').textContent = scene.name;
    $('explainShape').textContent = shape;
    $('explainSound').textContent = sound;
    $('explainWatch').textContent = watch;
    xr.open = false;
    $('explainText').scrollTop = 0;
  }
  $('explainSignal').textContent = !audio.started ? 'Simulated sound · Start audio to follow the music'
    : !audio.playing ? 'Playback paused'
    : audio.radioCorsFallback ? 'Demo motion · This station blocks audio analysis'
    : 'Live spectrum · 48 frequency bands from low to high';
  $('explainCalm').textContent = $('startCalm').textContent;
  $('explainCalm').setAttribute('aria-pressed', $('startCalm').getAttribute('aria-pressed'));
}

// Use the same smoothed, delay-adjusted bands as the scene. No second audio path.
export function drawBands(bands) {
  if (panel.hidden) return;
  spectrum.clearRect(0, 0, 576, 84);
  for (let i = 0; i < bands.length; i++) {
    const height = 3 + Math.round(81 * bands[i]);
    spectrum.fillStyle = colors[i < 12 ? 0 : i < 30 ? 1 : 2];
    spectrum.fillRect(i * 12 + 2, 84 - height, 8, height);
  }
}
