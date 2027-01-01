// Vibe Vision Web — Main Controller, UI Bindings, Keyboard Shortcuts & WebXR Session
import { VibeAudioEngine, GROOVES, SCALES, PAD_META, RADIO_PRESETS } from './synth.js';
import { VibeSceneRenderer, SCENES, PALETTES } from './scenes.js';
import { createProgram, createXrControls, openSession } from './xr-controls.js';
import { bindXrGestures } from './xr-gestures.js';
import { FEELS, settingsAt, indicesFor, readLink } from './sets.js';
import { setupBeatEditor } from './beat-editor.js';
import { setupSets } from './sets-ui.js';
import { setupExplain, showExplanation, describeScene, drawBands } from './explain.js';

const $ = (id) => document.getElementById(id);

function setButton(id, text, icon) {
  const button = $(id);
  button.querySelector('span').textContent = text;
  if (icon) button.querySelector('use').setAttribute('href', 'assets/icons.svg#' + icon);
}

const canvas = $('stage');
const audio = new VibeAudioEngine();
const renderer = new VibeSceneRenderer(canvas);

const reduceMotion = matchMedia('(prefers-reduced-motion: reduce)');
const compact = matchMedia('(max-width:720px), (max-height:660px)');
// At this height the play.css drawer replaces both the header and the dock.
const shortScreen = matchMedia('(max-height:520px)');
const touchHints = matchMedia('(max-width:720px), (max-height:520px), (pointer:coarse)');
let feelIndex = reduceMotion.matches ? 0 : 1;
let autoAdvance = false;
let autoTimer = 0;
let harpMode = false;
let activeDrawer = null;
let drawerTrigger = null;
let toastTimer = null;
const drawerButtons = { drawerScenes: 'btnBrowse', drawerSources: 'btnSources', drawerAudio: 'btnAudio' };

function syncHudMetrics() {
  const top = document.querySelector('.hud-top');
  const hud = document.querySelector('.hud-bottom');
  const started = document.body.classList.contains('started');
  const hidden = document.body.classList.contains('ui-hidden');
  // Opacity and pointer-events alone leave hidden controls in the Tab order.
  const covered = !!activeDrawer && shortScreen.matches;
  top.inert = hidden || covered;
  hud.inert = hidden || !started || covered;
  $('explainPanel').inert = covered;
  $('btnShowUi').inert = !hidden;
  $('startOverlay').inert = started || !!activeDrawer;
  const topH = Math.ceil(top.getBoundingClientRect().height);
  document.documentElement.style.setProperty('--hud-top-h', `${topH}px`);
  document.documentElement.style.setProperty('--hud-h', `${hud.offsetHeight}px`);
  // Measure actual safe areas and dock height on layout changes, never per frame.
  const base = started ? hud : $('startOverlay');
  renderer.topInset = topH ? top.getBoundingClientRect().bottom + 6 : 0;
  renderer.bottomInset = base.offsetHeight ? innerHeight - base.getBoundingClientRect().top : 0;
  const note = $('explainPanel');
  renderer.sceneInset = 0;
  if (activeDrawer) {
    const start = $(activeDrawer).getBoundingClientRect().top;
    if (start > renderer.topInset + 150) renderer.bottomInset = innerHeight - start;
  }
  if (!note.hidden) {
    const rect = note.getBoundingClientRect();
    if (rect.left + rect.width / 2 > innerWidth / 2 + 1) {
      renderer.sceneInset = innerWidth - rect.left;
    } else {
      renderer.bottomInset = innerHeight - rect.top;
    }
  }
  renderer.editingBeat = $('beatDialog').open;
  if (renderer.editingBeat) {
    // Frame the scene in the space above the bar, clear of the editor.
    renderer.topInset = 0;
    renderer.bottomInset = innerHeight - $('beatDialog').getBoundingClientRect().top;
  }
  loop.still = false;
}

function applySettings({ scene, palette, feel, groove }) {
  if (Number.isInteger(scene) && SCENES[scene]) renderer.sceneIndex = scene;
  if (Number.isInteger(palette) && PALETTES[palette]) renderer.paletteIndex = palette;
  if (Number.isInteger(feel) && FEELS[feel]) feelIndex = feel;
  if (Number.isInteger(groove) && GROOVES[groove]) audio.setGroove(groove);
  renderer.calmMode = FEELS[feelIndex].calm;
  loop.still = false;
}

function loadPrefs() {
  $('padDeck').classList.add('collapsed');
  try {
    const saved = JSON.parse(localStorage.getItem('vibevision.web.prefs') || '{}');
    applySettings(saved);
    if (typeof saved.light === 'boolean') setTheme(saved.light, false);
    if (!compact.matches && typeof saved.padsOpen === 'boolean') {
      $('padDeck').classList.toggle('collapsed', !saved.padsOpen);
    }
  } catch {}

  // A shared bar overrides the current synth only. Opening it never starts audio or saves preferences.
  const link = readLink(location.search);
  applySettings(link);
  $('startSettings').hidden = Object.values(link).includes(-1);
  if (link.beat) {
    beats.load(link.beat, true);
    beats.open();
  } else if (new URLSearchParams(location.search).has('beat')) {
    showToast('This beat link is invalid or needs a newer player. Using the preset.');
  }
}

function savePrefs() {
  try {
    localStorage.setItem('vibevision.web.prefs', JSON.stringify({
      scene: renderer.sceneIndex,
      palette: renderer.paletteIndex,
      feel: feelIndex,
      groove: audio.grooveIndex,
      light: renderer.lightTheme,
      padsOpen: !$('padDeck').classList.contains('collapsed'),
    }));
  } catch {}
}

function showToast(msg) {
  const t = $('toast');
  t.textContent = msg;
  t.classList.add('show');
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => t.classList.remove('show'), 2200);
}

function setTheme(light, persist = true) {
  loop.still = false;
  renderer.lightTheme = !!light;
  document.body.classList.toggle('theme-light', renderer.lightTheme);
  setButton('btnTheme', light ? 'Dark' : 'Light', light ? 'moon' : 'sun');
  $('btnTheme').setAttribute('aria-label', light ? 'Switch to dark mode' : 'Switch to light mode');
  if (persist) savePrefs();
}

function unlockAndStart() {
  if (document.body.classList.contains('started')) return;
  audio.useSynth();
  showPlayer();
}

function showPlayer() {
  if (document.body.classList.contains('started')) return updateHudLabels();
  const fromPanel = document.activeElement === $('explainPlay');
  document.body.classList.add('started');
  $('startOverlay').classList.add('hidden');
  if (!renderer.calmMode) {
    renderer.emitBurst(renderer.width * 0.5, renderer.height * 0.5, 28, '#ffc46a');
    renderer.emitShockwave(renderer.width * 0.5, renderer.height * 0.5, '#7ee7e0');
  }
  updateHudLabels();
  if (fromPanel && !$('explainPlay').offsetWidth) $('closeExplain').focus();
}

function setScene(index, burst = true) {
  loop.still = false;
  renderer.sceneIndex = ((index % SCENES.length) + SCENES.length) % SCENES.length;
  autoTimer = 0;
  if (burst && !renderer.calmMode) {
    renderer.emitBurst(renderer.sceneWidth * 0.5, renderer.centerY, 18, PALETTES[renderer.paletteIndex].colors[0]);
  }
  updateHudLabels();
  refreshSceneSelection();
  savePrefs();
  showToast(`${SCENES[renderer.sceneIndex].name} · ${SCENES[renderer.sceneIndex].group}`);
}

function refreshSceneSelection() {
  for (const [i, tile] of [...$('sceneGrid').children].entries()) {
    tile.classList.toggle('active', i === renderer.sceneIndex);
    tile.setAttribute('aria-pressed', i === renderer.sceneIndex);
  }
}

function setPalette(index) {
  renderer.paletteIndex = ((index % PALETTES.length) + PALETTES.length) % PALETTES.length;
  updateHudLabels();
  savePrefs();
  showToast(`Palette: ${PALETTES[renderer.paletteIndex].name}`);
}

function setFeel(index) {
  loop.still = false;
  feelIndex = ((index % FEELS.length) + FEELS.length) % FEELS.length;
  renderer.calmMode = FEELS[feelIndex].calm;
  updateHudLabels();
  savePrefs();
  showToast(`Feel: ${FEELS[feelIndex].name}`);
}

function updatePadButton() {
  const expanded = !activeDrawer && !$('padDeck').classList.contains('collapsed');
  $('btnPadsToggle').classList.toggle('active', expanded);
  $('btnPadsToggle').setAttribute('aria-expanded', expanded);
}

function toggleDrawer(name, trigger = document.activeElement) {
  const previous = activeDrawer;
  const next = activeDrawer === name ? null : name;
  if (!previous && !next) return;
  if (previous === 'drawerSources') cancelSourceRequest();
  if (next) {
    document.body.classList.remove('ui-hidden');
    if (!$('explainPanel').hidden) showExplanation(false);
  }
  document.body.classList.toggle('drawer-open', !!next);
  activeDrawer = next;
  updatePadButton();
  for (const [id, button] of Object.entries(drawerButtons)) {
    $(id).classList.toggle('open', id === next);
    $(button).classList.toggle('active', id === next);
    $(button).setAttribute('aria-expanded', id === next);
  }
  for (const id of ['sceneLabel', 'playingSource', 'startSources', 'startBrowse']) {
    $(id).setAttribute('aria-expanded', $(id).getAttribute('aria-controls') === next);
  }
  syncHudMetrics();
  if (next) {
    const silent = !document.body.classList.contains('started');
    drawerTrigger = trigger?.getAttribute?.('aria-controls') === next ? trigger :
      silent ? $(next === 'drawerScenes' ? 'startBrowse' : 'startSources') : $(drawerButtons[next]);
    $(next).scrollTop = 0;
    $(next).querySelector('[data-close]').focus({ preventScroll:true });
  } else {
    (drawerTrigger.offsetWidth ? drawerTrigger : $(drawerButtons[previous])).focus({ preventScroll:true });
    drawerTrigger = null;
  }
}

function setUiHidden(hidden) {
  if (hidden) toggleDrawer(null);
  if (hidden && !$('explainPanel').hidden) toggleExplanation(false);
  document.body.classList.toggle('ui-hidden', hidden);
  syncHudMetrics();
  $(hidden ? 'btnShowUi' : $('btnHide').offsetWidth ? 'btnHide' : 'btnMore').focus();
}

function updateHudLabels() {
  const sc = SCENES[renderer.sceneIndex];
  $('startScene').textContent = sc.name;
  $('startCalm').textContent = renderer.calmMode ? 'Calm mode on' : 'Use Calm mode';
  $('startCalm').setAttribute('aria-pressed', renderer.calmMode);
  $('sceneName').textContent = sc.name;
  $('sceneGroup').textContent = `${sc.group} · ${renderer.sceneIndex + 1} of ${SCENES.length}`;
  const palette = PALETTES[renderer.paletteIndex];
  $('startSettings').textContent = `${palette.name} · ${FEELS[feelIndex].name} · ${GROOVES[audio.grooveIndex].name}`;
  $('paletteName').textContent = palette.name;
  $('btnPalette').setAttribute('aria-label', 'Change palette, current palette ' + palette.name);
  $('swatch').style.background = `conic-gradient(${palette.colors.join(', ')}, ${palette.colors[0]})`;
  $('feelName').textContent = FEELS[feelIndex].name;
  $('btnFeel').setAttribute('aria-label', 'Change feel, current feel ' + FEELS[feelIndex].name);
  const toggles = {
    btnAuto: autoAdvance,
    btnBeat: audio.beatEnabled && audio.sourceMode === 'synth',
    btnHarp: harpMode,
    btnBitExact: !audio.eqBypassed && !audio.radioCorsFallback,
    srcSynth: audio.started && audio.sourceMode === 'synth',
    srcMic: audio.sourceMode === 'mic' && audio.playing,
    srcFile: audio.sourceMode === 'file',
  };
  for (const [id, on] of Object.entries(toggles)) {
    $(id).classList.toggle('active', on);
    $(id).setAttribute('aria-pressed', on);
  }
  setButton('btnPlayPause', audio.playing ? 'Pause' : 'Play', audio.playing ? 'pause' : 'play');
  $('btnPlayPause').setAttribute('aria-label', audio.playing ? 'Pause' : 'Play');
  describeScene(sc, renderer.sceneIndex + 1, SCENES.length, audio);
  const started = document.body.classList.contains('started');
  const playing = started && audio.playing;
  setButton('explainPlay', !started ? 'Play synth' : playing ? 'Pause' : 'Play', playing ? 'pause' : 'play');
  setButton('btnBeat', audio.sourceMode !== 'synth' ? 'Start synth' : toggles.btnBeat ? 'Beat on' : 'Beat off');
  setButton('btnGroove', GROOVES[audio.grooveIndex].name);
  setButton('btnScale', SCALES[audio.scaleIndex].name);
  $('btnGroove').setAttribute('aria-label', 'Change groove, current groove ' + GROOVES[audio.grooveIndex].name);
  $('btnScale').setAttribute('aria-label', 'Change scale, current scale ' + SCALES[audio.scaleIndex].name);
  setButton('btnBitExact', audio.radioCorsFallback ? 'EQ unavailable' : audio.eqBypassed ? 'EQ off' : 'EQ on');
  for (const [i, item] of [...$('radioList').children].entries()) {
    const selected = audio.sourceMode === 'radio' && audio.nowPlaying === 'Radio · ' + RADIO_PRESETS[i].name;
    item.classList.toggle('active', selected);
    item.setAttribute('aria-pressed', selected);
  }
  updatePadButton();
  for (const id of ['eqLow', 'eqMid', 'eqHigh', 'btnBitExact']) {
    $(id).disabled = audio.radioCorsFallback;
  }
  // The groove already has a dedicated control. Keep the input name readable on phones.
  $('npTitle').textContent = audio.sourceMode === 'synth' ? 'Arcane Synth' : audio.nowPlaying;
  $('npTitle').title = audio.nowPlaying;
  $('playingSource').setAttribute('aria-label', 'Change audio source, current source ' + audio.nowPlaying);
  canvas.classList.toggle('harp-mode', harpMode);
  syncHudMetrics();
}

// Build 16-step LED bar + 8 hexagonal sound pads
function buildPadDeck() {
  const stepBar = $('stepBar');
  stepBar.innerHTML = '';
  for (let i = 0; i < 16; i++) {
    const led = document.createElement('span');
    led.className = 'step-led' + (i % 4 === 0 ? ' quarter' : '');
    led.dataset.step = String(i);
    stepBar.appendChild(led);
  }

  const grid = $('padGrid');
  grid.innerHTML = '';
  for (const pad of PAD_META) {
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'hex-pad ' + pad.kind;
    btn.dataset.pad = String(pad.id);
    btn.innerHTML = `<span>${pad.label}</span><span class="k">${pad.key}</span>`;
    const fire = (ev) => {
      ev.preventDefault();
      if (!$('startOverlay').classList.contains('hidden')) unlockAndStart();
      triggerPadUi(pad.id);
    };
    btn.addEventListener('pointerdown', fire);
    // Keyboard and assistive technology clicks have no pointerdown.
    btn.addEventListener('click', ev => { if (ev.detail === 0) fire(ev); });
    grid.appendChild(btn);
  }

  audio.onStep = (step) => {
    beats.showStep(step);
    const leds = stepBar.children;
    for (let i = 0; i < leds.length; i++) {
      leds[i].classList.toggle('on', i === step);
    }
  };
}

function triggerPadUi(padId) {
  audio.triggerPad(padId, 0.94);
  const btn = document.querySelector(`.hex-pad[data-pad="${padId}"]`);
  if (btn && btn.offsetWidth) {
    btn.classList.add('hit');
    const rect = btn.getBoundingClientRect();
    const col = padId < 4 ? '#ffaa44' : '#7ee7e0';
    if (!renderer.calmMode) {
      renderer.emitBurst(rect.left + rect.width * 0.5, rect.top + rect.height * 0.35, 14, col);
      renderer.emitShockwave(rect.left + rect.width * 0.5, rect.top + rect.height * 0.35, col);
    }
    setTimeout(() => btn.classList.remove('hit'), 130);
  }
}

function renderSceneGrid() {
  const grid = $('sceneGrid');
  grid.innerHTML = '';
  SCENES.forEach((sc, idx) => {
    const tile = document.createElement('button');
    tile.type = 'button';
    tile.className = 'scene-tile' + (idx === renderer.sceneIndex ? ' active' : '');
    tile.setAttribute('aria-pressed', idx === renderer.sceneIndex);
    tile.innerHTML = `<img loading="lazy" src="media/scenes/${sc.id}.webp" alt=""><strong>${sc.name}</strong><small>${sc.group}</small><svg class="check" aria-hidden="true"><use href="assets/icons.svg#check"/></svg>`;
    tile.addEventListener('click', () => {
      setScene(idx);
      toggleDrawer(null);
    });
    grid.appendChild(tile);
  });
}

function renderRadioPresets() {
  const list = $('radioList');
  list.innerHTML = '';
  for (const st of RADIO_PRESETS) {
    const item = document.createElement('button');
    item.type = 'button';
    item.className = 'radio-item';
    item.innerHTML = `<strong>${st.name}</strong><small>${st.note}</small>
      <svg class="station-action" aria-hidden="true"><use href="assets/icons.svg#play"/></svg>
      <svg class="check" aria-hidden="true"><use href="assets/icons.svg#check"/></svg>`;
    item.addEventListener('click', () => playStation(st.url, st.name));
    list.appendChild(item);
  }
}

// --- Pointer / Orbit / Zoom / Arcane Harp ---
let dragging = false;
let lastX = 0, lastY = 0;

canvas.addEventListener('pointerdown', (ev) => {
  if (activeDrawer) { toggleDrawer(null); return; }
  canvas.setPointerCapture(ev.pointerId);
  dragging = true;
  lastX = ev.clientX;
  lastY = ev.clientY;
  renderer.pointer.active = true;
  renderer.pointer.down = true;
  renderer.pointer.x = ev.clientX / renderer.width;
  renderer.pointer.y = ev.clientY / renderer.height;

  const useHarp = document.body.classList.contains('started') && (harpMode || ev.shiftKey);
  renderer.pointer.harp = useHarp;
  if (useHarp) {
    audio.setAirHarp(true, 1 - renderer.pointer.y, renderer.pointer.x);
    if (!renderer.calmMode) renderer.emitBurst(ev.clientX, ev.clientY, 10, '#ffc46a');
  }
});

canvas.addEventListener('pointermove', (ev) => {
  renderer.pointer.active = true;
  renderer.pointer.x = ev.clientX / renderer.width;
  renderer.pointer.y = ev.clientY / renderer.height;

  if (!dragging) return;
  const dx = ev.clientX - lastX;
  const dy = ev.clientY - lastY;
  lastX = ev.clientX;
  lastY = ev.clientY;

  if (renderer.pointer.harp) {
    audio.setAirHarp(true, 1 - renderer.pointer.y, renderer.pointer.x);
    if (!renderer.calmMode && Math.hypot(dx, dy) > 4) renderer.emitBurst(ev.clientX, ev.clientY, 3, '#ffc46a');
  } else {
    renderer.targetYaw -= dx * 0.0065;
    renderer.targetPitch = Math.max(-0.9, Math.min(1.1, renderer.targetPitch + dy * 0.0055));
  }
});

function endPointer() {
  dragging = false;
  renderer.pointer.down = false;
  if (renderer.pointer.harp) {
    renderer.pointer.harp = false;
    audio.setAirHarp(false, 0.5, 0.5);
  }
}
canvas.addEventListener('pointerup', endPointer);
canvas.addEventListener('pointercancel', endPointer);
window.addEventListener('blur', endPointer);
window.addEventListener('pagehide', () => {
  cancelSourceRequest();
  if (audio.micStream) {
    audio.stopMic();
    updateHudLabels();
  }
});

canvas.addEventListener('wheel', (ev) => {
  ev.preventDefault();
  loop.still = false;
  renderer.targetZoom = Math.max(0.55, Math.min(2.1, renderer.targetZoom - ev.deltaY * 0.0008));
}, { passive: false });

// Drag & Drop local audio files directly onto the page
window.addEventListener('dragover', (ev) => { ev.preventDefault(); });
window.addEventListener('drop', ev => {
  ev.preventDefault();
  if ($('beatDialog').open || $('setsDialog').open || $('vrDialog').open || xrRendering) return;
  const file = ev.dataTransfer?.files?.[0];
  if (file) playFile(file);
});

// --- UI Button Bindings ---
function toggleExplanation(open) {
  if (open) {
    toggleDrawer(null);
    if (document.body.classList.contains('ui-hidden')) setUiHidden(false);
  }
  showExplanation(open);
  loop.still = false;
  updateHudLabels();
}
setupExplain({
  toggle: toggleExplanation,
  changeScene: step => setScene(renderer.sceneIndex + step),
  play: () => document.body.classList.contains('started') ? $('btnPlayPause').click() : unlockAndStart(),
});
function currentSet() {
  return {
    ...settingsAt(renderer.sceneIndex, renderer.paletteIndex, feelIndex, audio.grooveIndex),
    ...beats.setFields(),
  };
}
const beats = setupBeatEditor({
  audio,
  current: currentSet,
  changed: updateHudLabels,
  beforeOpen() {
    cancelSourceRequest();
    endPointer();
    toggleDrawer(null);
    if (!$('explainPanel').hidden) toggleExplanation(false);
    if (document.body.classList.contains('ui-hidden')) setUiHidden(false);
    if (document.activeElement !== $('editBeat')) $('btnBeats').focus();
  },
  play() {
    if (audio.sourceMode === 'synth' && audio.playing) audio.setBeatEnabled(false);
    else audio.useSynth();
    showPlayer();
  },
});
setupSets({
  beforeOpen() {
    toggleDrawer(null);
    $('btnSets').focus();
    loop.still = false;
  },
  current: currentSet,
  apply(settings, commit = false) {
    applySettings(indicesFor(settings));
    // Preview changes only select a groove. Loading a named set explicitly
    // restores its beat (or the factory pattern for older sets).
    if (commit && settings.name) beats.load(settings.beat);
    refreshSceneSelection();
    updateHudLabels();
    if (!commit) return;
    autoTimer = 0;
    $('startSettings').hidden = false;
    savePrefs();
    if (settings.name) showToast(`Loaded ${settings.name}`);
  },
});
$('btnStart').addEventListener('click', unlockAndStart);
$('startCalm').addEventListener('click', () => setFeel(renderer.calmMode ? 1 : 0));
$('btnFullscreen').hidden = !document.fullscreenEnabled;
document.addEventListener('fullscreenchange', () => {
  const full = !!document.fullscreenElement;
  setButton('btnFullscreen', full ? 'Exit fullscreen' : 'Fullscreen', full ? 'shrink' : 'expand');
  $('btnFullscreen').setAttribute('aria-label', full ? 'Exit fullscreen' : 'Enter fullscreen');
});
$('btnPrev').addEventListener('click', () => setScene(renderer.sceneIndex - 1));
$('btnNext').addEventListener('click', () => setScene(renderer.sceneIndex + 1));
for (const id of ['sceneLabel','startBrowse','playingSource','startSources']) {
  $(id).addEventListener('click', () => toggleDrawer($(id).getAttribute('aria-controls'), $(id)));
}
$('btnBrowse').addEventListener('click', () => toggleDrawer('drawerScenes'));
$('btnSources').addEventListener('click', () => toggleDrawer('drawerSources'));
$('btnAudio').addEventListener('click', () => toggleDrawer('drawerAudio'));
$('btnPalette').addEventListener('click', () => setPalette(renderer.paletteIndex + 1));
$('btnFeel').addEventListener('click', () => setFeel(feelIndex + 1));
$('btnAuto').addEventListener('click', () => {
  autoAdvance = !autoAdvance;
  autoTimer = 0;
  updateHudLabels();
  showToast(autoAdvance ? 'Auto-advance: On (28–34 s)' : 'Auto-advance: Off');
});
$('btnTheme').addEventListener('click', () => setTheme(!renderer.lightTheme));
const more = $('btnMore');
function displayMenu(open) {
  more.setAttribute('aria-expanded', open);
  if (!open && $('displayTools').contains(document.activeElement) && more.offsetWidth) more.focus();
}
more.addEventListener('click', () => displayMenu(more.getAttribute('aria-expanded') !== 'true'));
document.addEventListener('click', e => {
  if (more.getAttribute('aria-expanded') === 'true' && !more.contains(e.target)) displayMenu(false);
});
document.addEventListener('focusin', e => {
  if (e.target !== more && !$('displayTools').contains(e.target)) displayMenu(false);
});
$('btnHide').addEventListener('click', () => setUiHidden(true));
$('btnShowUi').addEventListener('click', () => setUiHidden(false));
$('btnFullscreen').addEventListener('click', async () => {
  if (!document.fullscreenEnabled) return showToast('Fullscreen is unavailable in this browser');
  try {
    if (!document.fullscreenElement) await document.documentElement.requestFullscreen();
    else await document.exitFullscreen();
  } catch {
    showToast('Could not switch fullscreen mode');
  }
});

$('btnPlayPause').addEventListener('click', async () => {
  cancelSourceRequest();
  if (audio.sourceMode === 'mic' && !audio.playing) return playMic();
  try {
    await audio.togglePlayPause();
  } catch {
    showToast('Could not resume playback. Open Sources to reconnect.');
  }
  updateHudLabels();
});

let audibleVolume = audio.volume;
function setVolume(value) {
  if (value > 0) audibleVolume = value;
  audio.setVolume(value);
  $('volSlider').value = value;
  $('volSlider').setAttribute('aria-valuetext', Math.round(value * 100) + '%');
  $('btnMute').title = value ? 'Mute' : 'Unmute';
  $('btnMute').setAttribute('aria-label', $('btnMute').title);
  $('btnMute').querySelector('use').setAttribute('href', value ? 'assets/icons.svg#sound' : 'assets/icons.svg#mute');
}
$('volSlider').addEventListener('input', ev => setVolume(ev.target.valueAsNumber));
$('btnMute').addEventListener('click', () => setVolume(audio.volume ? 0 : audibleVolume));

$('btnPadsToggle').addEventListener('click', () => {
  // Drawers temporarily hide the deck. One tap should always reveal it.
  const wasOpen = $('btnPadsToggle').getAttribute('aria-expanded') === 'true';
  if (activeDrawer) toggleDrawer(null);
  $('padDeck').classList.toggle('collapsed', wasOpen);
  updateHudLabels();
  savePrefs();
});

$('btnBeat').addEventListener('click', () => {
  cancelSourceRequest();
  if (!$('startOverlay').classList.contains('hidden')) unlockAndStart();
  if (audio.sourceMode !== 'synth') audio.useSynth();
  else audio.setBeatEnabled(!audio.beatEnabled);
  updateHudLabels();
});

$('btnGroove').addEventListener('click', () => {
  cancelSourceRequest();
  if (!$('startOverlay').classList.contains('hidden')) unlockAndStart();
  if (audio.sourceMode !== 'synth') audio.useSynth();
  audio.setGroove(audio.grooveIndex + 1);
  updateHudLabels();
  savePrefs();
  showToast(`Groove: ${GROOVES[audio.grooveIndex].name} (${GROOVES[audio.grooveIndex].bpm} BPM)`);
});

$('btnScale').addEventListener('click', () => {
  audio.setScale(audio.scaleIndex + 1);
  updateHudLabels();
  showToast(`Scale: ${SCALES[audio.scaleIndex].name}`);
});

$('btnHarp').addEventListener('click', () => {
  harpMode = !harpMode;
  updateHudLabels();
  showToast(harpMode ? 'Arcane Harp active — drag anywhere on canvas to weave notes' : 'Orbit camera mode restored');
});

// Drawer close buttons
document.querySelectorAll('[data-close]').forEach((el) => {
  el.addEventListener('click', () => toggleDrawer(null));
});

// Audio Source Controls
audio.onPlaybackChange = updateHudLabels;

function sourceStatus(message, retry = null) {
  $('sourceStatus').textContent = message;
  $('retrySource').hidden = !retry;
  $('retrySource').onclick = retry;
}

function cancelSourceRequest() {
  audio.cancelPendingInput();
  sourceStatus('');
}

function sourceError(message, retry) {
  if (activeDrawer !== 'drawerSources') toggleDrawer('drawerSources');
  sourceStatus(message, retry);
  // Keep the message in view after submitting the URL at the bottom of a phone.
  $('sourceStatus').scrollIntoView({ block: 'nearest' });
  if (retry) $('retrySource').focus();
}

async function switchInput(load, pending, success, failure, isMic = false) {
  if (activeDrawer === 'drawerSources') sourceStatus(pending);
  else showToast(pending);
  try {
    // Only enter the player once the requested input is ready. Starting the
    // default synth here masks failures and plays over a slow first choice.
    if (!await load()) return; // Replaced or cancelled while loading.
  } catch (error) {
    $('toast').classList.remove('show');
    if (!isMic && error.name === 'NotAllowedError') {
      // Some browsers require a fresh gesture after the file picker returns.
      sourceError('Your browser needs a tap to play this audio.', () => switchInput(load, pending, success, failure));
    } else if (error.name === 'TimeoutError') {
      sourceError('Audio took too long to load. Try another file or station.');
    } else {
      sourceError(failure);
    }
    return;
  }
  showPlayer();
  if (activeDrawer === 'drawerSources') toggleDrawer(null);
  showToast(audio.radioCorsFallback ? 'Stream playing with demo motion. Analysis and EQ unavailable.' : success);
}

function playFile(file) {
  return switchInput(() => audio.useLocalFile(file), `Opening ${file.name}…`, `Playing: ${file.name}`,
    'Could not decode audio file. Try an MP3 or WAV stored on this device.');
}

function playStation(url, name) {
  return switchInput(() => audio.useRadioUrl(url, name), `Connecting to ${name}…`, `Playing: ${name}`,
    'Could not play this stream. Try a direct HTTPS audio URL or another station.');
}

function playMic() {
  if (!navigator.mediaDevices?.getUserMedia) {
    cancelSourceRequest();
    sourceError(window.isSecureContext ? 'Microphone unavailable in this browser.' : 'Open the player over HTTPS to use your microphone.');
    return;
  }
  return switchInput(() => audio.useMic(), 'Allow microphone access in your browser.',
    'Microphone active · on-device analysis only', 'Microphone permission denied or unavailable. Check site permissions and try again.', true);
}

$('srcSynth').addEventListener('click', () => {
  audio.useSynth();
  showPlayer();
  toggleDrawer(null);
  showToast('Source: Arcane Synth');
});

$('srcMic').addEventListener('click', playMic);

function chooseFile() {
  cancelSourceRequest();
  // Opening the audio device can outlast the browser's transient user activation.
  // Request the picker first, then warm up Web Audio in this same gesture.
  $('fileInput').click();
  audio.prepareContext();
}
$('startFile').addEventListener('click', chooseFile);
$('srcFile').addEventListener('click', chooseFile);
$('fileInput').addEventListener('change', ev => {
  const file = ev.target.files?.[0];
  ev.target.value = ''; // Allow selecting the same file again.
  if (file) playFile(file);
});

$('btnPlayRadioUrl').addEventListener('click', () => {
  cancelSourceRequest();
  const url = $('radioUrlInput').value.trim();
  if (!$('radioUrlInput').validity.valid || !/^https?:\/\//i.test(url)) {
    return sourceError('Enter a direct audio URL starting with https:// or http://.');
  }
  playStation(url, 'Custom Stream');
});
$('radioUrlInput').addEventListener('keydown', ev => {
  if (ev.key === 'Enter') $('btnPlayRadioUrl').click();
});

// EQ & Sync Controls
$('btnBitExact').addEventListener('click', () => {
  audio.setEqBypassed(!audio.eqBypassed);
  updateHudLabels();
});

for (const [id, band, lbl] of [['eqLow', 'low', 'eqLowVal'], ['eqMid', 'mid', 'eqMidVal'], ['eqHigh', 'high', 'eqHighVal']]) {
  $(id).addEventListener('input', (ev) => {
    const db = parseFloat(ev.target.value);
    audio.setEq(band, db);
    $(lbl).textContent = `${db > 0 ? '+' : ''}${db.toFixed(0)} dB`;
    updateHudLabels();
  });
}

$('syncDelay').addEventListener('input', (ev) => {
  audio.syncDelayMs = parseInt(ev.target.value, 10) || 0;
  $('syncVal').textContent = `${audio.syncDelayMs} ms`;
});

// Preserve browser shortcuts, native button activation and form navigation.
window.addEventListener('keydown', ev => {
  if ($('beatDialog').open || $('setsDialog').open || $('vrDialog').open || xrRendering) return;
  if (ev.defaultPrevented || ev.ctrlKey || ev.metaKey || ev.altKey || ev.isComposing) return;
  if (ev.key === 'Escape') {
    if (more.getAttribute('aria-expanded') === 'true') displayMenu(false);
    else if (activeDrawer) toggleDrawer(null);
    else if (!$('explainPanel').hidden) toggleExplanation(false);
    else if (document.body.classList.contains('ui-hidden')) setUiHidden(false);
    return;
  }
  if (activeDrawer && shortScreen.matches) {
    // The short layout covers the entire dock and header. Cycle within the
    // visible drawer, including when the last URL field has focus.
    if (ev.key === 'Tab') {
      const drawer = $(activeDrawer);
      const controls = [...drawer.querySelectorAll('button:enabled,input:enabled,select:enabled,a[href]')]
        .filter(control => control.offsetWidth && control.tabIndex >= 0);
      const first = controls[0], last = controls.at(-1);
      if (!drawer.contains(document.activeElement) || document.activeElement === (ev.shiftKey ? first : last)) {
        ev.preventDefault();
        (ev.shiftKey ? last : first)?.focus();
      }
    }
    return;
  }
  if (!(ev.target instanceof Element) || ev.target.matches('input, textarea, select, [contenteditable]')) return;
  if (ev.key === '?' || ev.key === '/') {
    ev.preventDefault();
    if (!ev.repeat) toggleExplanation($('explainPanel').hidden);
    return;
  }
  if (!$('explainPanel').hidden && !activeDrawer && (ev.key === 'ArrowLeft' || ev.key === 'ArrowRight')) {
    ev.preventDefault();
    setScene(renderer.sceneIndex + (ev.key === 'ArrowLeft' ? -1 : 1));
    return;
  }
  if (ev.key.toLowerCase() === 'e' && !ev.repeat) {
    beats.open();
    return;
  }
  if (ev.key.toLowerCase() === 'b' && !ev.repeat) {
    if (document.body.classList.contains('ui-hidden')) setUiHidden(false);
    $('btnSets').click();
    return;
  }
  if (ev.key.toLowerCase() === 'o' || ev.key.toLowerCase() === 's') {
    if (!ev.repeat) toggleDrawer(ev.key.toLowerCase() === 'o' ? 'drawerSources' : 'drawerScenes');
    return;
  }
  if (ev.key === ' ' && (activeDrawer || ev.target.closest('button, a, #explainText'))) return;
  if (ev.key === ' ') {
    ev.preventDefault();
    if (ev.repeat) return;
    if (!document.body.classList.contains('started')) unlockAndStart();
    else $('btnPlayPause').click();
    return;
  }
  if (ev.key.toLowerCase() === 'h') {
    if (!ev.repeat) setUiHidden(!document.body.classList.contains('ui-hidden'));
    return;
  }
  if (!document.body.classList.contains('started')) return;
  if (ev.key === 'ArrowRight' || ev.key === 'v' || ev.key === 'V') setScene(renderer.sceneIndex + 1);
  else if (ev.key === 'ArrowLeft' || ev.key === ',') setScene(renderer.sceneIndex - 1);
  else if (ev.key === 'p' || ev.key === 'P') $('btnPalette').click();
  else if (ev.key === '[') setFeel(feelIndex - 1);
  else if (ev.key === ']') setFeel(feelIndex + 1);
  else if (ev.key === 'a' || ev.key === 'A') $('btnAuto').click();
  else if (ev.key === 'k' || ev.key === 'K') $('btnPadsToggle').click();
  else if (ev.key === 'j') $('btnBeat').click();
  else if (ev.key === 'J') $('btnGroove').click();
  else if (ev.key === 'f' || ev.key === 'F') $('btnFullscreen').click();
  else if (ev.key >= '1' && ev.key <= '8') triggerPadUi(parseInt(ev.key, 10) - 1);
});

// --- WebXR Immersive VR Mode (for Meta Quest Browser / Vision Pro / WebXR headsets) ---
let xrSupported = false;
let xrRendering = false;
let xrEntering = false;
function updateInteractionHint() {
  if (xrSupported) return;
  $('interactionHint').textContent = touchHints.matches
    ? 'Drag to orbit · Start the synth or choose an audio file'
    : 'Drag to orbit · Scroll to zoom · Drop a track to play it';
}
touchHints.addEventListener('change', updateInteractionHint);
async function checkWebXr() {
  const btn = $('btnVr');
  updateInteractionHint();
  if (!navigator.xr) {
    btn.title = 'Open this page in Meta Quest Browser or another WebXR headset browser to step inside VR';
    return;
  }
  try {
    xrSupported = await navigator.xr.isSessionSupported('immersive-vr');
    if (xrSupported) {
      btn.classList.add('vr-ready');
      btn.setAttribute('aria-label', 'WebXR · Particle Chandelier');
      $('interactionHint').textContent = 'Choose WebXR for the immersive Particle Chandelier';
      btn.title = 'Preview the immersive Particle Chandelier';
      if ($('vrDialog').open) describeVr();
    }
  } catch {}
}

function describeVr() {
  $('enterVr').hidden = !xrSupported;
  if (xrSupported) {
    $('vrStatus').textContent = audio.playing ? 'Your audio will keep playing.'
      : document.body.classList.contains('started') ? 'Playback will stay paused.'
      : 'You’ll enter silently. Choose Play in VR to start the synth.';
  }
}

$('btnVr').addEventListener('click', () => {
  if (xrRendering || xrEntering) return;
  toggleDrawer(null);
  $('toast').classList.remove('show');
  describeVr();
  $('vrDialog').showModal();
});
$('closeVr').onclick = () => $('vrDialog').close();
$('vrDialog').oncancel = event => {
  if (xrEntering) event.preventDefault();
};
$('enterVr').addEventListener('click', async () => {
  if (xrEntering || xrRendering || !xrSupported) return;
  xrEntering = $('enterVr').disabled = $('closeVr').disabled = true;
  $('vrStatus').textContent = 'Waiting for the headset…';
  try {
    await openSession(navigator.xr, setupWebXrSession);
    $('vrDialog').close();
  } catch (e) {
    $('vrStatus').textContent = 'Could not enter VR. ' + (e.message || 'Check your headset and try again.');
  } finally {
    xrEntering = $('enterVr').disabled = $('closeVr').disabled = false;
  }
});

async function setupWebXrSession(session) {
  let ended = false;
  session.addEventListener('end', () => {
    ended = true;
    xrRendering = false;
    loop.still = false;
    updateHudLabels();
  });
  const xrCanvas = document.createElement('canvas');
  const gl = xrCanvas.getContext('webgl', { xrCompatible: true, antialias: true });
  if (!gl) throw new Error('WebGL unavailable');

  await gl.makeXRCompatible();
  session.updateRenderState({ baseLayer: new XRWebGLLayer(session, gl) });
  const floor = await session.requestReferenceSpace('local-floor').catch(() => null);
  const refSpace = floor || await session.requestReferenceSpace('local');

  const viewerSpace = await session.requestReferenceSpace('viewer');
  const controls = createXrControls(gl, session, viewerSpace, audio, async () => {
    await audio.togglePlayPause();
    showPlayer();
    updateHudLabels();
  });
  const updateGestures = bindXrGestures(session, refSpace, audio, direction => {
    setPalette(renderer.paletteIndex + direction);
    if (audio.playing && audio.sourceMode === 'synth') audio.triggerPad(4 + (renderer.paletteIndex % 4), 0.9);
  }, () => renderer.pointer.harp, controls);

  // Minimal high-FPS stereoscopic 3D particle-chandelier shader in WebXR
  const vs = `attribute vec3 aPos; attribute vec3 aCol; uniform mat4 uProj; uniform mat4 uView; uniform float uSize; varying vec3 vCol;
    void main() { vCol = aCol; gl_Position = uProj * uView * vec4(aPos, 1.0); gl_PointSize = uSize / max(0.6, - (uView * vec4(aPos,1.0)).z); }`;
  const fs = `precision mediump float; varying vec3 vCol;
    void main() { float d = length(gl_PointCoord - vec2(0.5)); if (d > 0.5) discard; float a = 1.0 - smoothstep(0.05, 0.5, d); gl_FragColor = vec4(vCol, a); }`;
  const prog = createProgram(gl, vs, fs);
  const N = 48 * 14;
  const posArr = new Float32Array(N * 3);
  const colArr = new Float32Array(N * 3);
  const posBuf = gl.createBuffer();
  const colBuf = gl.createBuffer();
  const locPos = gl.getAttribLocation(prog, 'aPos');
  const locCol = gl.getAttribLocation(prog, 'aCol');
  const uProj = gl.getUniformLocation(prog, 'uProj');
  const uView = gl.getUniformLocation(prog, 'uView');
  const uSize = gl.getUniformLocation(prog, 'uSize');

  gl.enable(gl.BLEND);
  gl.blendFunc(gl.SRC_ALPHA, gl.ONE);

  let lastPalette, rgb;
  let lastT = performance.now();
  const onFrame = (t, frame) => {
    session.requestAnimationFrame(onFrame);
    const pose = frame.getViewerPose(refSpace);
    updateGestures(t, frame, pose);
    const dt = Math.min(0.05, (t - lastT) * 0.001);
    lastT = t;
    const feel = FEELS[feelIndex];
    const feat = audio.tick(dt, feel.gain, feel.calm);
    const pal = PALETTES[renderer.paletteIndex].colors;
    if (pal !== lastPalette) {
      lastPalette = pal;
      rgb = pal.map((h) => [parseInt(h.slice(1, 3), 16) / 255, parseInt(h.slice(3, 5), 16) / 255, parseInt(h.slice(5, 7), 16) / 255]);
    }

    const sec = t * 0.001;
    let idx = 0;
    for (let ring = 0; ring < 14; ring++) {
      const ru = ring / 13;
      const yBase = (floor ? 0.8 : -0.9) + ru * 2.2;
      const rad = (1.6 + Math.sin(ru * Math.PI) * 1.4) * (1 + feat.bass * 0.35);
      const c = rgb[ring % 4];
      for (let b = 0; b < 48; b++) {
        const a = (b / 48) * Math.PI * 2 + sec * (0.28 + ru * 0.25) * (ring % 2 === 0 ? 1 : -1);
        const energy = feat.bands[b];
        const rr = rad + energy * 0.9;
        posArr[idx * 3]     = Math.cos(a) * rr;
        posArr[idx * 3 + 1] = yBase + energy * 0.65 * Math.sin(a * 3 + sec);
        posArr[idx * 3 + 2] = Math.sin(a) * rr - 1.2;
        colArr[idx * 3]     = c[0];
        colArr[idx * 3 + 1] = c[1];
        colArr[idx * 3 + 2] = c[2];
        idx++;
      }
    }

    if (!pose) return;
    const layer = session.renderState.baseLayer;
    gl.bindFramebuffer(gl.FRAMEBUFFER, layer.framebuffer);
    gl.clearColor(0.02, 0.015, 0.045, 1.0);
    gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);

    gl.useProgram(prog);
    gl.bindBuffer(gl.ARRAY_BUFFER, posBuf);
    gl.bufferData(gl.ARRAY_BUFFER, posArr, gl.DYNAMIC_DRAW);
    gl.enableVertexAttribArray(locPos);
    gl.vertexAttribPointer(locPos, 3, gl.FLOAT, false, 0, 0);

    gl.bindBuffer(gl.ARRAY_BUFFER, colBuf);
    gl.bufferData(gl.ARRAY_BUFFER, colArr, gl.DYNAMIC_DRAW);
    gl.enableVertexAttribArray(locCol);
    gl.vertexAttribPointer(locCol, 3, gl.FLOAT, false, 0, 0);

    gl.uniform1f(uSize, 26.0 + feat.loudness * 22.0);
    for (const view of pose.views) {
      const vp = layer.getViewport(view);
      gl.viewport(vp.x, vp.y, vp.width, vp.height);
      gl.uniformMatrix4fv(uProj, false, view.projectionMatrix);
      gl.uniformMatrix4fv(uView, false, view.transform.inverse.matrix);
      gl.drawArrays(gl.POINTS, 0, N);
    }
    controls.draw(frame, layer);
  };
  if (ended) throw new Error('The headset closed the session.');
  xrCanvas.addEventListener('webglcontextlost', () => session.end().catch(() => {}), { once: true });
  session.requestAnimationFrame(onFrame);
  xrRendering = true;
}

// --- Main 60 fps Animation Loop ---
let prevTime = performance.now();
function loop(now) {
  requestAnimationFrame(loop);
  if (xrRendering) return;
  // The editor's playhead runs on the audio clock. Avoid drawing behind the
  // sheet on short screens, or animating a reduced-motion preview while editing.
  const editing = $('beatDialog').open;
  if (editing && loop.still && (reduceMotion.matches || innerHeight - renderer.bottomInset < 100)) return;
  if (reduceMotion.matches && !document.body.classList.contains('started') && !dragging && loop.still) return;
  loop.still = true;
  const dt = Math.min(0.05, Math.max(0.001, (now - prevTime) * 0.001));
  prevTime = now;

  const feel = FEELS[feelIndex];
  const feat = audio.tick(dt, feel.gain, feel.calm);
  renderer.render(feat, dt);
  drawBands(feat.bands);

  // Live level meters + BPM readout
  $('meterB').style.height = `${Math.max(10, Math.round(feat.bass * 100))}%`;
  $('meterM').style.height = `${Math.max(10, Math.round(feat.mid * 100))}%`;
  $('meterT').style.height = `${Math.max(10, Math.round(feat.treble * 100))}%`;
  const tempo = audio.sourceMode === 'synth' ? feat.bpm + ' BPM' : feat.bpm ? '~' + feat.bpm + ' BPM' : 'Listening…';
  const details = !audio.playing ? `Paused · ${feel.name}`
    : audio.radioCorsFallback ? 'Demo motion · No EQ'
    : `${tempo} · ${feel.name} · ${audio.eqBypassed ? 'Flat' : 'EQ'}`;
  if ($('npSub').textContent !== details) $('npSub').textContent = details;

  if ($('setsDialog').open) {
    // Suspend Auto while editing. Reuse the frame instead of rendering a second scene.
    const preview = $('setPreview');
    if (!preview.clientWidth) return;
    const width = Math.min(canvas.width, canvas.height * preview.width / preview.height);
    const height = width * preview.height / preview.width;
    const top = Math.max(0, Math.min(canvas.height - height, renderer.centerY * renderer.dpr - height / 2));
    preview.getContext('2d').drawImage(canvas, (canvas.width - width) / 2, top, width, height, 0, 0, preview.width, preview.height);
  } else if (autoAdvance && !$('vrDialog').open && !$('beatDialog').open) {
    autoTimer += dt;
    if ((autoTimer > 28 && feat.beat) || autoTimer > 34) {
      setScene(renderer.sceneIndex + 1);
    }
  }
}

compact.addEventListener('change', event => {
  if (event.matches) {
    $('padDeck').classList.add('collapsed');
    updateHudLabels();
  }
});
shortScreen.addEventListener('change', event => {
  syncHudMetrics();
  if (event.matches && activeDrawer && !$(activeDrawer).contains(document.activeElement)) {
    $(activeDrawer).querySelector('button:enabled').focus();
  }
});
window.addEventListener('resize', () => {
  loop.still = false;
  renderer.resize();
  syncHudMetrics();
});

// Initialize
loadPrefs();
buildPadDeck();
renderSceneGrid();
renderRadioPresets();
updateHudLabels();
checkWebXr();
// Changing the measured dock insets also resizes the open drawers. Defer
// those writes until after ResizeObserver finishes delivering this batch.
const metrics = new ResizeObserver(() => requestAnimationFrame(syncHudMetrics));
for (const panel of document.querySelectorAll('.hud-top,.hud-bottom,#startOverlay,#explainPanel,#beatDialog,.drawer')) {
  metrics.observe(panel);
}
requestAnimationFrame(loop);
