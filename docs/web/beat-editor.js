import { GROOVES, SCALES } from './synth.js';
import { LANES, decodeBeat, encodeBeat } from './beats.js';
import { shareLink } from './sets.js';

const $ = id => document.getElementById(id);
const labels = { kick:'Kick', snare:'Snare', hat:'Hi-hat', bass:'Bass' };
const empty = { kick:0, snare:0, hat:0, bass:0 };

export function setupBeatEditor({ audio, beforeOpen, play, changed, current }) {
  const dialog = $('beatDialog');
  const grid = $('beatGrid');
  const link = $('beatLink');
  const history = GROOVES.map(() => []);
  const included = new Set();
  const lanes = new Map();
  let original;
  let lane = 'kick', step = 0;
  let request = 0;
  let lastStep = -1;

  for (const groove of GROOVES) {
    $('beatGroove').add(new Option(groove.name + ' · ' + groove.bpm + ' BPM', groove.name.toLowerCase()));
  }
  SCALES.forEach(({name}, i) => $('beatScale').add(new Option(name, i)));

  // Keep the same cells and selection through rotation. Only one cell is a
  // Tab stop, so keyboard users can leave the grid in either direction.
  function select(nextLane, nextStep) {
    lanes.get(lane).cells[step].tabIndex = -1;
    lane = nextLane;
    step = nextStep;
    lanes.get(lane).cells[step].tabIndex = 0;
    for (const [key, {tab, row}] of lanes) {
      tab.setAttribute('aria-pressed', key === lane);
      row.classList.toggle('selected', key === lane);
    }
  }

  for (const key of LANES) {
    const tab = document.createElement('button');
    const row = document.createElement('div');
    tab.type = 'button';
    tab.dataset.lane = row.dataset.lane = key;
    tab.textContent = labels[key];
    tab.onclick = () => select(key, step);
    $('beatLanes').append(tab);
    row.className = 'beat-lane';
    const label = document.createElement('strong');
    label.textContent = labels[key];
    row.append(label);
    const strip = document.createElement('span');
    strip.className = 'beat-strip';
    strip.setAttribute('aria-hidden', 'true');
    tab.append(strip);
    const cells = [];
    for (let i = 0; i < 16; i++) {
      strip.append(document.createElement('i'));
      const cell = document.createElement('button');
      cell.type = 'button';
      cell.className = 'beat-step';
      cell.textContent = i + 1;
      cell.tabIndex = -1;
      cell.dataset.lane = key;
      cell.dataset.step = i;
      cell.setAttribute('aria-label', labels[key] + ', step ' + (i + 1));
      cell.onfocus = () => select(key, i);
      cell.onclick = () => {
        select(key, i);
        edit({ ...audio.pattern, [key]: audio.pattern[key] ^ (1 << i) });
      };
      row.append(cell);
      cells.push(cell);
    }
    grid.append(row);
    lanes.set(key, { tab, row, cells, strip });
  }
  select(lane, step);

  grid.onkeydown = event => {
    const cols = Number(getComputedStyle(grid).getPropertyValue('--columns'));
    const direction = event.key === 'ArrowUp' ? -1 : event.key === 'ArrowDown' ? 1 : 0;
    if (direction && cols === 16) {
      select(LANES[(LANES.indexOf(lane) + direction + 4) % 4], step);
    } else {
      const next = { ArrowUp:step-cols, ArrowDown:step+cols, ArrowLeft:step-1,
        ArrowRight:step+1, Home:0, End:15 }[event.key];
      if (!Number.isInteger(next)) return;
      select(lane, (next + 16) % 16);
    }
    event.preventDefault();
    lanes.get(lane).cells[step].focus();
  };

  function status(message) {
    request++;
    link.hidden = true;
    link.value = '';
    $('beatStatus').textContent = message;
  }

  function showStep(index) {
    if (!dialog.open || index === lastStep) return;
    for (const {cells} of lanes.values()) {
      cells[lastStep]?.classList.remove('playing');
      cells[index]?.classList.add('playing');
    }
    lastStep = index;
  }

  const token = () => encodeBeat(audio.pattern, audio.scaleIndex);
  const isPreset = () => LANES.every(key => audio.pattern[key] === GROOVES[audio.grooveIndex][key]);
  const hasBeat = () => included.has(audio.grooveIndex) || !isPreset() || audio.scaleIndex !== 0;

  function render() {
    const playing = audio.sourceMode === 'synth' && audio.playing;
    const different = original && (original.groove !== audio.grooveIndex || original.beat !== token());
    $('beatTitle').textContent = !original ? 'Beat editor' : different ? 'Your remix' : 'Shared beat';
    $('beatPlay').querySelector('span').textContent = playing ? 'Pause' : 'Play beat';
    $('beatPlay').querySelector('use').setAttribute('href', 'assets/icons.svg#' + (playing ? 'pause' : 'play'));
    $('beatGroove').selectedIndex = audio.grooveIndex;
    $('beatScale').selectedIndex = audio.scaleIndex;
    $('beatUndo').disabled = !history[audio.grooveIndex].length;
    $('beatReset').disabled = isPreset();
    $('beatClear').disabled = !LANES.some(key => audio.pattern[key]);
    $('beatOriginal').hidden = !original;
    $('beatOriginal').disabled = !different;
    for (const [key, {cells, strip}] of lanes) {
      cells.forEach((cell, i) => {
        const on = !!(audio.pattern[key] & (1 << i));
        cell.setAttribute('aria-pressed', on);
        strip.children[i].classList.toggle('on', on);
      });
    }
    showStep(audio.features.step);
    if (audio.sourceMode !== 'synth') status('Play beat switches your audio source to Arcane Synth.');
    else if ($('beatClear').disabled) status('The bar is empty. Tap a step to add a hit.');
    else if (different) status('Copy a new link to send your remix back. The original stays intact.');
    else if (!document.body.classList.contains('started')) status('Some scenes flash. Tap a step to ' +
      (original ? 'remix this beat.' : 'add or remove a hit.'));
    else if (original) status('Tap a step to remix this beat. Share a new link to send it back.');
    else status('Tap a step to add or remove a hit. The link shares your beat and look.');
  }

  function edit(pattern, scale = audio.scaleIndex) {
    const stack = history[audio.grooveIndex];
    stack.push({pattern:audio.pattern, scale:audio.scaleIndex});
    if (stack.length > 64) stack.shift();
    apply(pattern, scale);
  }

  function apply(pattern, scale) {
    audio.setPattern(pattern);
    audio.setScale(scale);
    render();
  }

  $('beatUndo').onclick = () => {
    const last = history[audio.grooveIndex].pop();
    if (last) apply(last.pattern, last.scale);
  };
  $('beatClear').onclick = () => edit(empty);
  $('beatReset').onclick = () => edit(null);
  $('beatGroove').onchange = () => {
    audio.setGroove($('beatGroove').selectedIndex);
    render();
  };
  $('beatScale').onchange = () => edit(audio.pattern, $('beatScale').selectedIndex);
  $('beatOriginal').onclick = () => {
    audio.setGroove(original.groove);
    const beat = decodeBeat(original.beat);
    edit(beat, beat.scale);
  };
  $('beatPlay').onclick = () => {
    play();
    render();
  };
  $('saveBeat').onclick = () => {
    included.add(audio.grooveIndex);
    dialog.close();
    $('btnSets').click();
    $('setName').focus();
  };
  $('closeBeat').onclick = () => dialog.close();
  dialog.onclose = () => {
    request++;
    changed();
  };
  dialog.onkeydown = event => {
    if (event.target === link) return;
    if ((event.ctrlKey || event.metaKey) && !event.shiftKey && event.key.toLowerCase() === 'z') {
      event.preventDefault();
      $('beatUndo').click();
    }
    if (event.key.toLowerCase() === 'e' && !event.repeat && !event.ctrlKey && !event.metaKey &&
        !event.target.matches('select')) {
      event.preventDefault();
      dialog.close();
    }
  };

  async function send(share) {
    const url = shareLink(location.href, { ...current(), beat:token() });
    const id = ++request;
    try {
      if (share) await navigator.share({ title:'Vibe Vision beat', url });
      else await navigator.clipboard.writeText(url);
      if (id === request) status(share ? 'Beat link shared.' : 'Link copied. Send it to a friend to remix.');
    } catch (error) {
      if (id !== request) return;
      if (share && error.name === 'AbortError') return status('Sharing canceled.');
      status('Select and copy this beat link.');
      link.hidden = false;
      link.value = url;
      link.focus();
      link.select();
    }
  }
  $('copyBeatLink').onclick = () => send(false);
  $('shareBeat').hidden = typeof navigator.share !== 'function';
  $('shareBeat').onclick = () => send(true);
  link.onclick = () => link.select();

  function open() {
    beforeOpen();
    render();
    dialog.showModal();
    changed();
    dialog.scrollTop = 0;
    showStep(audio.features.step);
  }
  $('btnBeats').onclick = $('editBeat').onclick = open;

  return {
    showStep,
    open,
    setFields: () => hasBeat() ? { beat:token() } : {},
    load(value, fromLink = false) {
      const beat = decodeBeat(value);
      const groove = audio.grooveIndex;
      if (fromLink && beat) original = {groove, beat:value};
      if (beat) included.add(groove);
      else included.delete(groove);
      history[groove].length = 0;
      audio.setPattern(beat);
      audio.setScale(beat?.scale ?? 0);
    },
  };
}
