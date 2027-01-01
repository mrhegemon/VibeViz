// Same lane order as Unity's BeatPattern. Bit 0 is the first step of the bar.
export const LANES = Object.freeze(['kick', 'snare', 'hat', 'bass']);

export function snapshotPattern(pattern) {
  const masks = {};
  for (const lane of LANES) {
    const mask = pattern?.[lane];
    if (!Number.isInteger(mask) || mask < 0 || mask > 0xffff) {
      throw new RangeError('Expected a 16-step mask for ' + lane);
    }
    masks[lane] = mask;
  }
  return Object.freeze(masks);
}

// v1 uses the four existing scale indices. The set's groove supplies the tempo.
export function encodeBeat(pattern, scale = 0) {
  if (!Number.isInteger(scale) || scale < 0 || scale > 3) throw new RangeError('Unknown scale');
  const masks = snapshotPattern(pattern);
  return `1.${scale}.` + LANES.map(lane => masks[lane].toString(16).padStart(4, '0')).join('');
}

export function decodeBeat(token) {
  if (typeof token !== 'string' || !/^1\.[0-3]\.[0-9a-f]{16}$/.test(token)) return null;
  const pattern = { scale: Number(token[2]) };
  for (const [i, lane] of LANES.entries()) {
    pattern[lane] = parseInt(token.slice(4 + i * 4, 8 + i * 4), 16);
  }
  return pattern;
}
