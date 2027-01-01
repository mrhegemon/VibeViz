import { SCENES, PALETTES } from './scenes.js';
import { GROOVES } from './synth.js';
import { FEELS, SETS_KEY, indicesFor, readSets, shareLink } from './sets.js';

const $ = id => document.getElementById(id);

export function setupSets({ beforeOpen, current, apply }) {
  const dialog = $('setsDialog');
  const confirm = $('setConfirm');
  const name = $('setName');
  const link = $('setLink');
  const list = $('savedSets');
  const fields = [
    ['scene', $('setScene'), SCENES],
    ['palette', $('setPalette'), PALETTES],
    ['feel', $('setFeel'), FEELS],
    ['groove', $('setGroove'), GROOVES],
  ];
  let sets = [];
  let original;
  let copyRequest = 0;

  function commit(settings) {
    apply(settings, true);
    original = current();
  }

  function cancel() {
    apply(original);
    dialog.close();
  }

  function status(message = current().beat
    ? 'Includes your 16 steps and scale. Names and audio stay private.'
    : 'Links share the scene, palette, intensity and groove. Names and audio stay private.') {
    copyRequest++;
    $('setStatus').textContent = message;
    link.hidden = true;
    link.value = '';
  }

  async function copy(settings) {
    const url = shareLink(location.href, settings);
    const request = ++copyRequest;
    try {
      await navigator.clipboard.writeText(url);
      if (request === copyRequest) status('Link copied. Anyone with it can open this set.');
    } catch {
      if (request !== copyRequest) return;
      status('Select and copy this link manually.');
      link.value = url;
      link.hidden = false;
      link.focus();
      link.select();
    }
  }

  function ask(action, setName, commit) {
    $('setQuestion').textContent = `${action} “${setName}”?`;
    $('confirmAction').textContent = action;
    confirm.returnValue = '';
    confirm.onclose = () => {
      if (confirm.returnValue === 'confirm') commit();
    };
    confirm.showModal();
  }

  function persist(next, message) {
    try {
      localStorage.setItem(SETS_KEY, JSON.stringify(next));
    } catch {
      status('Couldn’t save changes in this browser. You can still copy a link.');
      return false;
    }
    sets = next;
    renderList();
    status(message);
    return true;
  }

  function renderList() {
    $('setCount').textContent = sets.length;
    $('emptySets').hidden = !!sets.length;
    list.replaceChildren();
    for (const set of sets) {
      const row = $('savedSetRow').content.firstElementChild.cloneNode(true);
      const { scene, palette, feel, groove } = indicesFor(set);
      row.querySelector('img').src = `media/scenes/${set.scene}.webp`;
      row.querySelector('strong').textContent = set.name;
      const details = [SCENES[scene], PALETTES[palette], FEELS[feel], GROOVES[groove]]
        .map(item => item.name).join('\u00a0· ') + (set.beat ? ' · Custom beat' : '');
      row.querySelector('small').textContent = details;
      const load = row.querySelector('.load-set');
      load.title = 'Load ' + set.name;
      load.setAttribute('aria-label', `${load.title}, ${details}`);
      load.onclick = () => {
        commit(set);
        dialog.close();
      };
      const copyButton = row.querySelector('.copy-set');
      copyButton.setAttribute('aria-label', copyButton.title = 'Copy link for ' + set.name);
      copyButton.onclick = () => copy(set);
      const remove = row.querySelector('.delete-set');
      remove.setAttribute('aria-label', remove.title = 'Delete ' + set.name);
      remove.onclick = () => ask('Delete', set.name, () => {
        if (persist(sets.filter(item => item !== set), `Deleted “${set.name}”.`)) {
          (list.querySelector('.load-set') || name).focus();
        }
      });
      list.append(row);
    }
  }

  function readLibrary() {
    try {
      sets = readSets(localStorage.getItem(SETS_KEY));
    } catch {
      sets = [];
      status('Local storage is unavailable. You can still copy a link.');
    }
    renderList();
  }

  function updatePreview() {
    const palette = PALETTES[$('setPalette').selectedIndex];
    $('setPreview').style.background = `linear-gradient(90deg, ${palette.colors.join(', ')})`;
    name.placeholder = SCENES[$('setScene').selectedIndex].name;
  }

  for (const [, select, items] of fields) {
    for (const item of items) {
      const label = item.bpm ? `${item.name} · ${item.bpm} BPM` : item.name;
      select.add(new Option(label, item.id || item.name.toLowerCase()));
    }
    select.onchange = () => {
      apply(Object.fromEntries(fields.map(([key, control]) => [key, control.value])));
      updatePreview();
      status('Previewing changes' + (current().beat ? ' with your beat' : '') + '. Apply to keep them, or Cancel to go back.');
    };
  }

  $('currentSet').onsubmit = event => {
    event.preventDefault();
    const base = name.value.trim() || name.placeholder;
    const find = value => sets.find(set => set.name.toLowerCase() === value.toLowerCase());
    let title = base;
    if (!name.value.trim()) {
      for (let i = 2; find(title); i++) title = `${base} ${i}`;
    }
    const previous = find(title);
    const save = () => {
      const next = [{ name: title, ...current() }, ...sets.filter(set => set !== previous)];
      if (persist(next, `Saved “${title}” in this browser.`)) {
        commit(current());
        name.value = '';
        list.scrollTop = 0;
      }
    };
    if (previous) ask('Replace', previous.name, save);
    else save();
  };

  $('btnSets').onclick = () => {
    beforeOpen();
    original = current();
    for (const [key, control] of fields) control.value = original[key];
    name.value = '';
    status();
    updatePreview();
    readLibrary();
    dialog.showModal();
    dialog.scrollTop = list.scrollTop = 0;
  };
  $('applySet').onclick = () => {
    commit(current());
    dialog.close();
  };
  $('closeSets').onclick = $('cancelSet').onclick = cancel;
  dialog.oncancel = event => {
    event.preventDefault();
    cancel();
  };
  $('copySetLink').onclick = () => copy(current());
  link.onclick = () => link.select();
  dialog.onclose = () => { copyRequest++; };
  window.addEventListener('storage', event => {
    if (dialog.open && (event.key === SETS_KEY || event.key === null)) {
      if (confirm.open) confirm.close('cancel');
      readLibrary();
    }
  });
}
