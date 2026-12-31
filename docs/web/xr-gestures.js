// One WebXR select sequence owns either a palette change or an air harp note.
const HOLD_MS = 280;
const unit = value => Math.max(0, Math.min(1, value));

export function bindXrGestures(session, space, audio, stepPalette, pointerHarp = () => false, controls = null) {
  const presses = new Map();
  let harp = null;

  function cancel(source) {
    presses.delete(source);
    if (source !== harp) return;
    harp = null;
    // The page's pointer may have taken over the same synth voice.
    if (!pointerHarp()) audio.setAirHarp(false, 0.5, 0.5);
  }

  function cancelAll() {
    for (const source of presses.keys()) cancel(source);
  }

  session.addEventListener('selectstart', ({ inputSource: source, timeStamp, frame }) => {
    if (session.visibilityState !== 'visible' || presses.has(source)) return;
    const control = controls?.hit(frame, source);
    const joint = source.hand?.get('index-finger-tip');
    const canHold = !control && audio.playing && source.handedness === 'right' && audio.sourceMode === 'synth'
      && !!(joint || source.gripSpace) && !pointerHarp();
    presses.set(source, { timeStamp, joint, canHold, control, mode: audio.sourceMode, requireTracking: !!source.hand });
  });

  // A canceled primary action gets selectend without select. Only commit a quick
  // action on select, and consume it before the following selectend.
  session.addEventListener('select', ({ inputSource: source, timeStamp, frame }) => {
    const press = presses.get(source);
    if (!press) return;
    const quick = source !== harp && (!press.canHold || timeStamp - press.timeStamp < HOLD_MS);
    cancel(source);
    if (session.visibilityState !== 'visible' || press.mode !== audio.sourceMode) return;
    const target = controls?.hit(frame, source);
    if (press.control || target) {
      if (press.control && target === press.control) controls.activate(target);
      return;
    }
    if (quick) stepPalette(source.handedness === 'left' ? -1 : 1);
  });
  session.addEventListener('selectend', event => cancel(event.inputSource));
  session.addEventListener('inputsourceschange', event => {
    for (const source of event.removed) cancel(source);
  });
  session.addEventListener('visibilitychange', () => {
    if (session.visibilityState !== 'visible') cancelAll();
  });
  session.addEventListener('end', cancelAll);

  return (time, frame, viewer) => {
    if (!viewer || session.visibilityState !== 'visible') return cancelAll();
    for (const [source, press] of presses) {
      if (press.mode !== audio.sourceMode || (press.canHold && !audio.playing)) {
        cancel(source);
        continue;
      }
      if (!press.canHold) continue;
      const pose = press.joint ? frame.getJointPose(press.joint, space) : frame.getPose(source.gripSpace, space);
      if (!pose || (pose.emulatedPosition && press.requireTracking) || pointerHarp() || (harp && harp !== source)) {
        cancel(source);
        continue;
      }
      // Some controllers always supply estimated positions. Once a press has
      // a tracked position, falling back to an estimate means it lost tracking.
      if (!pose.emulatedPosition) press.requireTracking = true;
      if (time - press.timeStamp < HOLD_MS) continue;
      harp = source;
      // The first column is the viewer's right axis. Use head-relative height
      // so seated and standing players get the same playable range.
      const { position: eye, matrix } = viewer.transform;
      const { x, y, z } = pose.transform.position;
      const lateral = (x - eye.x) * matrix[0] + (y - eye.y) * matrix[1] + (z - eye.z) * matrix[2];
      audio.setAirHarp(true, unit((y - eye.y + 0.35) / 0.75), unit(0.5 + lateral * 1.1));
    }
  };
}
