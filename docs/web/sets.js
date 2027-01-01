import { SCENES, PALETTES } from './scenes.js';
import { decodeBeat } from './beats.js';
import { GROOVES } from './synth.js';

export const SETS_KEY = 'vibevision.web.sets.v1';
export const FEELS = [
  { name: 'Calm',   gain: 0.55, calm: true },
  { name: 'Normal', gain: 1.00, calm: false },
  { name: 'Live',   gain: 1.45, calm: false },
];

// Persist stable identifiers so reordering the player controls keeps old sets usable.
const slug = ({ name }) => name.toLowerCase();
const scenes = SCENES.map(scene => scene.id);
const palettes = PALETTES.map(slug);
const feels = FEELS.map(slug);
const grooves = GROOVES.map(slug);

export function settingsAt(scene, palette, feel, groove) {
  return {
    scene: scenes[scene], palette: palettes[palette],
    feel: feels[feel], groove: grooves[groove],
  };
}

function lookup(options, value) {
  return typeof value === 'string' ? options.indexOf(value.toLowerCase()) : -1;
}

// Launch links can override just one setting. A missing or unknown value leaves it alone.
export function indicesFor(settings) {
  return {
    scene: lookup(scenes, settings?.scene),
    palette: lookup(palettes, settings?.palette),
    feel: lookup(feels, settings?.feel),
    groove: lookup(grooves, settings?.groove),
  };
}

export function readLink(search) {
  const params = new URLSearchParams(search);
  const indices = indicesFor({
    scene: params.get('scene'),
    palette: params.get('palette'),
    feel: params.get('feel') ?? params.get('intensity'),
    groove: params.get('groove'),
  });
  // A pattern needs an unambiguous tempo. Ignore malformed or future versions
  // without breaking the other settings in a link.
  const beat = params.get('beat');
  if (indices.groove >= 0 && params.getAll('groove').length === 1 &&
      params.getAll('beat').length === 1 && decodeBeat(beat)) indices.beat = beat;
  return indices;
}

function completeSettings(settings) {
  const { scene, palette, feel, groove } = indicesFor(settings);
  if ([scene, palette, feel, groove].includes(-1)) return null;
  const values = settingsAt(scene, palette, feel, groove);
  if (settings.beat !== undefined) {
    if (!decodeBeat(settings.beat)) return null;
    values.beat = settings.beat;
  }
  return values;
}

export function shareLink(href, settings) {
  const values = completeSettings(settings);
  if (!values) throw new TypeError('A share link requires a complete set');
  const url = new URL(href);
  url.username = '';
  url.password = '';
  url.hash = '';
  url.search = new URLSearchParams(values).toString();
  return url.href;
}

export function readSets(json) {
  let rows;
  try { rows = JSON.parse(json); } catch { return []; }
  if (!Array.isArray(rows)) return [];

  const names = new Set();
  const sets = [];
  for (const row of rows) {
    if (typeof row?.name !== 'string') continue;
    const name = row.name.trim();
    if (!name || name.length > 48 || names.has(name.toLowerCase())) continue;
    const settings = completeSettings(row);
    if (!settings) continue;
    names.add(name.toLowerCase());
    sets.push({ name, ...settings });
  }
  return sets;
}
