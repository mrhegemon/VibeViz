// The same viewer-relative plane (metres) drives ray hits and stereo rendering.
// A 1080 × 360 texture maps to it at 1 px/mm, with positive Y pointing up in XR.
const WIDTH = 1080, HEIGHT = 360, TOP = -0.09, DISTANCE = 1.35;
const actions = ['help', 'playback', 'exit'];
const buttonTop = 238, buttonHeight = 112, buttonWidth = 340;

export function hitControl(matrix) {
  // The target ray points down the local -Z axis. Intersect the menu plane,
  // rejecting rays parallel to it, pointing away, or missing the buttons.
  if (!matrix || matrix[10] < 0.0001) return null;
  const t = (matrix[14] + DISTANCE) / matrix[10];
  if (t < 0) return null;
  const x = WIDTH / 2 + 1000 * (matrix[12] - matrix[8] * t);
  const y = 1000 * (TOP - matrix[13] + matrix[9] * t);
  if (x < 0 || x >= WIDTH || y < buttonTop || y > buttonTop + buttonHeight) return null;
  const column = Math.floor(x / 360);
  if (Math.abs(x - (column * 360 + 180)) > buttonWidth / 2) return null;
  return actions[column];
}

export function createProgram(gl, vertex, fragment) {
  const program = gl.createProgram();
  for (const [type, source] of [[gl.VERTEX_SHADER, vertex], [gl.FRAGMENT_SHADER, fragment]]) {
    const shader = gl.createShader(type);
    gl.shaderSource(shader, source);
    gl.compileShader(shader);
    gl.attachShader(program, shader);
    gl.deleteShader(shader);
  }
  gl.linkProgram(program);
  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) throw new Error('Could not prepare the VR graphics');
  return program;
}

export function createXrControls(gl, session, viewerSpace, audio, togglePlayback) {
  const canvas = document.createElement('canvas');
  canvas.width = WIDTH;
  canvas.height = HEIGHT;
  const ctx = canvas.getContext('2d');
  if (!ctx) throw new Error('Could not draw the VR controls');

  const program = createProgram(gl,
    `attribute vec2 uv;
     uniform mat4 projection, view;
     uniform vec4 plane;
     varying vec2 tex;
     void main() {
       tex = uv;
       vec3 pos = vec3((uv.x-0.5)*plane.x, plane.y-uv.y*plane.z, -plane.w);
       gl_Position = projection * view * vec4(pos, 1.0);
     }`,
    `precision mediump float;
     varying vec2 tex;
     uniform sampler2D panel;
     void main() { gl_FragColor = texture2D(panel, tex); }`);
  const uv = gl.getAttribLocation(program, 'uv');
  const projection = gl.getUniformLocation(program, 'projection');
  const view = gl.getUniformLocation(program, 'view');
  const vertices = gl.createBuffer();
  gl.bindBuffer(gl.ARRAY_BUFFER, vertices);
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([0, 0, 1, 0, 0, 1, 1, 1]), gl.STATIC_DRAW);
  gl.useProgram(program);
  gl.uniform4f(gl.getUniformLocation(program, 'plane'), WIDTH / 1000, TOP, HEIGHT / 1000, DISTANCE);
  const texture = gl.createTexture();
  gl.bindTexture(gl.TEXTURE_2D, texture);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);

  let help = false, busy = false, error = '', lastState = '';
  function hit(frame, source) {
    if (!source.targetRaySpace) return null;
    return hitControl(frame.getPose(source.targetRaySpace, viewerSpace)?.transform.matrix);
  }
  async function activate(action) {
    if (action === 'help') {
      help = !help;
      return;
    }
    if (action === 'exit') {
      try { await session.end(); } catch { error = 'Use your headset menu to exit VR'; }
      return;
    }
    if (busy) return;
    busy = true;
    error = '';
    try {
      await togglePlayback();
    } catch {
      error = 'Exit VR and resume audio in the player';
    } finally {
      busy = false;
    }
  }

  function refresh(frame) {
    let hover = 0;
    for (const source of session.inputSources) {
      const index = actions.indexOf(hit(frame, source));
      if (index >= 0) hover |= 1 << index;
    }
    const state = hover | (help << 3) | (audio.playing << 4) | (busy << 5);
    if (lastState === state + error) return;
    lastState = state + error;
    ctx.clearRect(0, 0, WIDTH, HEIGHT);
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    if (help || error) {
      ctx.fillStyle = '#100c24';
      ctx.fillRect(10, 8, WIDTH - 20, 212);
      ctx.fillStyle = '#8bf0e4';
      ctx.font = 'bold 38px sans-serif';
      ctx.fillText(error || 'Particle Chandelier', WIDTH / 2, 48);
      ctx.fillStyle = '#fff';
      ctx.font = '34px sans-serif';
      ctx.fillText('Bass widens the rings. Louder bands move outward.', WIDTH / 2, 101);
      ctx.fillText('Tap left or right away from the controls for color.', WIDTH / 2, 144);
      ctx.fillText('Synth playing? Hold right and lift to play the harp.', WIDTH / 2, 187);
    }
    const labels = [help ? 'Hide help' : 'Help', busy ? 'Wait…' : audio.playing ? 'Pause' : 'Play', 'Exit VR'];
    ctx.font = 'bold 44px sans-serif';
    labels.forEach((label, i) => {
      const x = i * 360 + 10;
      const focused = hover & (1 << i);
      ctx.fillStyle = focused ? '#fff' : i === 1 ? '#8bf0e4' : '#322650';
      ctx.fillRect(x, buttonTop, buttonWidth, buttonHeight);
      ctx.fillStyle = focused || i === 1 ? '#100c24' : '#fff';
      ctx.fillText(label, x + buttonWidth / 2, buttonTop + buttonHeight / 2);
    });
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, canvas);
  }

  function draw(frame, layer) {
    const pose = frame.getViewerPose(viewerSpace);
    if (!pose || session.visibilityState !== 'visible') return;
    gl.useProgram(program);
    gl.bindTexture(gl.TEXTURE_2D, texture);
    refresh(frame);
    gl.bindBuffer(gl.ARRAY_BUFFER, vertices);
    gl.enableVertexAttribArray(uv);
    gl.vertexAttribPointer(uv, 2, gl.FLOAT, false, 0, 0);
    gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA);
    for (const eye of pose.views) {
      const vp = layer.getViewport(eye);
      gl.viewport(vp.x, vp.y, vp.width, vp.height);
      gl.uniformMatrix4fv(projection, false, eye.projectionMatrix);
      gl.uniformMatrix4fv(view, false, eye.transform.inverse.matrix);
      gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
    }
    gl.blendFunc(gl.SRC_ALPHA, gl.ONE);
  }
  return { hit, activate, draw };
}

// A denied request or a failure during WebGL setup leaves page playback alone.
export async function openSession(xr, setup) {
  const session = await xr.requestSession('immersive-vr', { optionalFeatures: ['local-floor', 'hand-tracking'] });
  try {
    await setup(session);
  } catch (error) {
    try { await session.end(); } catch { /* Already ended. */ }
    throw error;
  }
}
