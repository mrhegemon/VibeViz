import { EXPLANATIONS } from './explanations.js';

// The featured tiles and both library collections use one dialog per page.
const dialog = document.createElement('dialog');
dialog.id = 'scene-info';
dialog.setAttribute('aria-labelledby', 'info-title');
dialog.setAttribute('aria-describedby', 'info-text');
dialog.innerHTML = `
  <div class="dialog-head">
    <div><span class="eyebrow" id="info-group"></span><h2 id="info-title"></h2></div>
    <button id="close-info" type="button" class="round" aria-label="Close explanation" autofocus>
      <svg class="icon" aria-hidden="true"><use href="assets/icons.svg#close"/></svg>
    </button>
  </div>
  <img id="info-art" alt="" width="640" height="400" hidden>
  <div id="info-text"></div>
  <div class="info-actions">
    <a id="info-open" class="btn primary" hidden><svg class="icon" aria-hidden="true"><use href="assets/icons.svg#play"/></svg> Play live</a>
    <a id="info-web" class="btn primary" hidden><svg class="icon" aria-hidden="true"><use href="assets/icons.svg#play"/></svg> Play web version</a>
    <a id="info-native" class="btn" href="index.html#downloads" hidden><svg class="icon" aria-hidden="true"><use href="assets/icons.svg#download"/></svg> Native downloads</a>
    <a id="info-setup" class="text-link" href="guide.html#native" hidden>Setup guide</a>
  </div>`;
document.body.append(dialog);
const find = selector => dialog.querySelector(selector);
find('#close-info').onclick = () => dialog.close();
dialog.onclick = event => { if (event.target === dialog) dialog.close(); };

function explain({id, name, group, url, webUrl, description, thumbnail}) {
  find('#info-title').textContent = name;
  find('#info-group').textContent = (id ? 'Web' : 'Native') + ' · ' + group;
  const art = find('#info-art');
  const link = find('#info-open');
  link.hidden = !id;
  find('#info-native').hidden = find('#info-setup').hidden = !!id;
  find('#info-web').hidden = !webUrl;
  if (webUrl) find('#info-web').href = webUrl;
  art.hidden = false;
  art.src = id ? `media/scenes/${id}.webp` : `media/native/${thumbnail}`;
  const text = find('#info-text');
  if (id) {
    link.href = url;
    const {shape, sound} = EXPLANATIONS[id];
    text.replaceChildren();
    for (const value of [shape, sound]) {
      const p = document.createElement('p');
      p.textContent = value;
      text.append(p);
    }
  } else {
    text.textContent = description;
  }
  dialog.showModal();
}

export function addSceneButton(target, scene) {
  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'scene-info-button';
  button.setAttribute('aria-haspopup', 'dialog');
  button.setAttribute('aria-label', button.title = 'Explain ' + scene.name);
  button.innerHTML = '<svg class="icon" aria-hidden="true"><use href="assets/icons.svg#question"/></svg>';
  button.onclick = () => explain(scene);
  if (scene.id) {
    // Keep the play link and the explanation independently focusable.
    const tile = document.createElement('div');
    tile.className = 'scene-card';
    tile.dataset.group = scene.group;
    target.replaceWith(tile);
    tile.append(target, button);
  } else {
    const thumb = document.createElement('img');
    thumb.alt = '';
    thumb.width = 52;
    thumb.height = 44;
    thumb.loading = 'lazy';
    thumb.src = 'media/native/' + scene.thumbnail;
    button.prepend(thumb, scene.name);
    target.replaceChildren(button);
  }
}
