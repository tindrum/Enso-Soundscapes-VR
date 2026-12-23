/**
 * Enso Soundscapes — WebXR session controller
 *
 * - Adds "VR" (and "Passthrough", when supported) buttons to the top bar.
 * - Runs an immersive session that shows the panes from xr-panes.js.
 * - Controller / hand rays: point and pull the trigger (or pinch) to use a
 *   control; grab a pane by its title bar to move it (thumbstick forward/back
 *   while holding pushes it away / pulls it closer). Tap a title bar to
 *   collapse or expand the pane. Layout is saved.
 * - The six voices appear as orbs around you; their sound is spatialized from
 *   wherever the orbs are (xr-spatial.js).
 * - Desktop preview (no headset): open the page with ?xr=preview, or press
 *   the "3D" button that appears with ?xr in the URL. Left-drag uses controls
 *   and moves panes, mouse wheel while dragging = push/pull, right-drag looks
 *   around, Esc closes.
 */
(function () {
  'use strict';
  const X = window.EnsoXR;
  const { M, V } = X;
  const LAYOUT_KEY = 'enso-xr-layout-v2';
  const TAP_MS = 450, TAP_MOVE = 0.03, STICK_SPEED = 1.6, STICK_DEADZONE = 0.15;
  const CLEAR_VR = [0.035, 0.04, 0.05, 1];
  const CLEAR_AR = [0, 0, 0, 0];

  const state = {
    gl: null,
    canvas: null,
    renderer: null,
    panes: [],
    pointers: new Map(),
    session: null,
    mode: null,
    refSpace: null,
    floor: true,
    baseY: 0,
    headPos: [0, 1.6, 0],
    headFwd: [0, 0, -1],
    headUp: [0, 1, 0],
    lastFrameT: 0,
    preview: null,
    buttons: []
  };

  /* ---------- setup ---------- */

  function ensureGL() {
    if (state.gl) return state.gl;
    const canvas = document.createElement('canvas');
    const gl = canvas.getContext('webgl2', { xrCompatible: true, antialias: true, alpha: true });
    if (!gl) throw new Error('WebGL2 is not available in this browser.');
    state.canvas = canvas;
    state.gl = gl;
    state.renderer = new X.Renderer(gl);
    return gl;
  }

  function ensurePanes() {
    if (state.panes.length) return;
    state.panes = X.createPanes({
      resetLayout,
      exit: exitAll,
      exitLabel: () => (state.session ? 'Exit VR' : 'Close')
    });
  }

  /* ---------- layout ---------- */

  function defaultPose(p, center) {
    const a = (p.placement.angle * Math.PI) / 180 + center.angle;
    const d = p.placement.distance;
    const x = center.x + Math.sin(a) * d;
    const z = center.z - Math.cos(a) * d;
    return { x, y: p.placement.height + state.baseY, z, yaw: Math.atan2(center.x - x, center.z - z) };
  }

  function readSaved() {
    try {
      return JSON.parse(localStorage.getItem(LAYOUT_KEY) || '{}') || {};
    } catch (e) {
      return {};
    }
  }

  function applyLayout() {
    const saved = readSaved();
    const origin = { x: 0, z: 0, angle: 0 };
    state.panes.forEach((p) => {
      const s = saved[p.id];
      p.pose = s && Number.isFinite(s.x)
        ? { x: s.x, y: s.y + state.baseY, z: s.z, yaw: s.yaw }
        : defaultPose(p, origin);
      p.collapsed = p.collapsible && (s && typeof s.collapsed === 'boolean' ? s.collapsed : p.defaultCollapsed);
    });
  }

  function saveLayout() {
    const out = {};
    state.panes.forEach((p) => {
      out[p.id] = { x: p.pose.x, y: p.pose.y - state.baseY, z: p.pose.z, yaw: p.pose.yaw, collapsed: p.collapsed };
    });
    try {
      localStorage.setItem(LAYOUT_KEY, JSON.stringify(out));
    } catch (e) { /* storage unavailable: layout just won't persist */ }
  }

  /** Re-arrange every pane around wherever you are currently looking. */
  function resetLayout() {
    try { localStorage.removeItem(LAYOUT_KEY); } catch (e) { /* ignore */ }
    const f = state.headFwd;
    const center = { x: state.headPos[0], z: state.headPos[2], angle: Math.atan2(f[0], -f[2]) };
    state.panes.forEach((p) => {
      p.pose = defaultPose(p, center);
      p.collapsed = p.defaultCollapsed;
    });
    saveLayout();
  }

  /* ---------- pointing ---------- */

  function paneBasis(p) {
    const c = Math.cos(p.pose.yaw), s = Math.sin(p.pose.yaw);
    return { n: [s, 0, c], right: [c, 0, -s], center: [p.pose.x, p.pose.y, p.pose.z] };
  }

  function rayHitPane(p, o, d, unbounded) {
    const b = paneBasis(p);
    const denom = V.dot(d, b.n);
    if (Math.abs(denom) < 1e-6) return null;
    const t = V.dot(V.sub(b.center, o), b.n) / denom;
    if (t <= 0) return null;
    const point = V.add(o, V.scale(d, t));
    const rel = V.sub(point, b.center);
    const u = V.dot(rel, b.right) / p.width + 0.5;
    const dy = p.height / 2 - rel[1]; // meters below the pane's top edge (pose is the full pane's center)
    if (!unbounded && (u < 0 || u > 1 || dy < 0 || dy > p.visibleHeight())) return null;
    return { t, point, px: u * p.canvas.width, py: (dy / p.height) * p.canvas.height };
  }

  function getPointer(key) {
    let ptr = state.pointers.get(key);
    if (!ptr) {
      ptr = { origin: [0, 0, 0], dir: [0, 0, -1], hit: null, grab: null, widget: null, widgetPane: null };
      state.pointers.set(key, ptr);
    }
    return ptr;
  }

  function updatePointer(ptr, o, d) {
    ptr.origin = o;
    ptr.dir = d;

    if (ptr.grab) {
      const g = ptr.grab, p = g.pane;
      const target = V.add(o, V.scale(d, g.dist));
      const yaw = Math.atan2(state.headPos[0] - target[0], state.headPos[2] - target[2]);
      const c = Math.cos(yaw), s = Math.sin(yaw);
      p.pose = { x: target[0] - c * g.lx, y: target[1] - g.ly, z: target[2] + s * g.lx, yaw };
      g.maxMove = Math.max(g.maxMove, Math.hypot(target[0] - g.start[0], target[1] - g.start[1], target[2] - g.start[2]));
      ptr.hit = { pane: p, target: 'title', point: target, t: g.dist };
      return;
    }

    if (ptr.widget) {
      const h = rayHitPane(ptr.widgetPane, o, d, true);
      if (h) {
        ptr.widget.drag(h.px, h.py);
        ptr.hit = Object.assign(h, { pane: ptr.widgetPane, target: ptr.widget });
      }
      return;
    }

    let best = null;
    for (const p of state.panes) {
      const h = rayHitPane(p, o, d, false);
      if (h && (!best || h.t < best.t)) best = Object.assign(h, { pane: p });
    }
    if (best) best.target = best.pane.hit(best.px, best.py);
    ptr.hit = best;
  }

  function pointerDown(ptr) {
    const h = ptr.hit;
    if (!h) return;
    if (h.target === 'title') {
      const p = h.pane;
      ptr.grab = {
        pane: p,
        dist: h.t,
        lx: (h.px / p.canvas.width - 0.5) * p.width,
        ly: (0.5 - h.py / p.canvas.height) * p.height,
        start: h.point.slice(),
        pose0: Object.assign({}, p.pose),
        t0: performance.now(),
        maxMove: 0
      };
      p.grabbed = true;
    } else if (h.target && h.target.interactive) {
      ptr.widget = h.target;
      ptr.widgetPane = h.pane;
      h.pane.active.add(h.target);
      h.target.press(h.px, h.py);
    }
  }

  function pointerUp(ptr) {
    if (ptr.grab) {
      const g = ptr.grab, p = g.pane;
      p.grabbed = false;
      ptr.grab = null;
      if (g.maxMove < TAP_MOVE && performance.now() - g.t0 < TAP_MS) {
        p.pose = g.pose0; // a tap, not a move: put it back exactly and toggle/play
        p.onTap();
      }
      saveLayout();
    }
    if (ptr.widget) {
      ptr.widgetPane.active.delete(ptr.widget);
      ptr.widget.release(ptr.hit ? ptr.hit.px : 0, ptr.hit ? ptr.hit.py : 0);
      ptr.widget = null;
      ptr.widgetPane = null;
    }
  }

  /* ---------- drawing ---------- */

  /** Thumbstick / wheel: change how far a grabbed pane is from the controller. */
  function pushPull(ptr, amount) {
    if (!ptr.grab || !amount) return;
    const g = ptr.grab;
    g.dist = Math.min(8, Math.max(0.3, g.dist + amount));
    g.maxMove = Infinity; // moving it this way is never a tap
  }

  function faceHead(p) {
    p.pose.yaw = Math.atan2(state.headPos[0] - p.pose.x, state.headPos[2] - p.pose.z);
  }

  function updateWorld() {
    state.panes.forEach((p) => { if (p.billboard && !p.grabbed) faceHead(p); });
    const voices = {};
    state.panes.forEach((p) => {
      if (!p.isVoice) return;
      const c = Math.cos(p.pose.yaw), s = Math.sin(p.pose.yaw);
      voices[p.voice.id] = { pos: [p.pose.x, p.pose.y, p.pose.z], right: [c, 0, -s], spread: p.spread || 0.3 };
    });
    if (X.spatial) X.spatial.update({ pos: state.headPos, fwd: state.headFwd, up: state.headUp }, voices);
  }

  function updatePanes() {
    state.panes.forEach((p) => p.hovered.clear());
    state.pointers.forEach((ptr) => {
      if (ptr.hit && ptr.hit.target) ptr.hit.pane.hovered.add(ptr.hit.target);
    });
    state.panes.forEach((p) => {
      p.update();
      if (p.dirty) {
        p.texture = state.renderer.uploadCanvas(p.texture, p.canvas);
        p.dirty = false;
      }
    });
  }

  function drawScene(viewProj, { rays }) {
    const r = state.renderer;
    if (state.floor && state.mode !== 'immersive-ar') r.drawGrid(viewProj, [0.65, 0.78, 0.98, 0.10]);

    const hp = state.headPos;
    const sorted = state.panes.slice().sort((a, b) =>
      Math.hypot(b.pose.x - hp[0], b.pose.z - hp[2]) - Math.hypot(a.pose.x - hp[0], a.pose.z - hp[2]));
    for (const p of sorted) {
      if (!p.texture) continue;
      const visH = p.visibleHeight();
      const cy = p.pose.y + p.height / 2 - visH / 2; // keep the title bar where it is when collapsed
      r.drawTexQuad(viewProj, M.paneModel(p.pose.x, cy, p.pose.z, p.pose.yaw, p.width, visH), p.texture,
        1, 1 - visH / p.height, 1);
      if (p.isVoice && state.mode !== 'immersive-ar') {
        const rgb = hexToRgb(p.color);
        r.drawRay(viewProj, [p.pose.x, state.baseY, p.pose.z], [p.pose.x, p.pose.y - 0.1, p.pose.z], 0.006, [rgb[0], rgb[1], rgb[2], 0.35]);
      }
    }

    state.pointers.forEach((ptr) => {
      const h = ptr.hit;
      const end = h ? h.point : V.add(ptr.origin, V.scale(ptr.dir, 2.5));
      if (rays) {
        r.drawRay(viewProj, ptr.origin, end, 0.003, h && h.target ? [0.65, 0.78, 0.98, 0.9] : [1, 1, 1, 0.35]);
      }
      if (h) {
        const c = V.sub(h.point, V.scale(ptr.dir, 0.004));
        const size = h.target && h.target !== 'title' ? 0.016 : 0.011;
        r.drawColorQuad(viewProj, M.paneModel(c[0], c[1], c[2], h.pane.pose.yaw, size, size),
          h.target ? [1, 1, 1, 0.95] : [0.65, 0.78, 0.98, 0.7]);
      }
    });
  }

  function hexToRgb(hex) {
    const n = parseInt(String(hex || '#8AB4F8').slice(1), 16);
    return [((n >> 16) & 255) / 255, ((n >> 8) & 255) / 255, (n & 255) / 255];
  }

  /* ---------- page integration while immersive ---------- */

  function setPageImmersive(on) {
    const bridge = window.EnsoXRFrameBridge;
    if (on) {
      if (bridge) bridge.enterXR();
      // The visualizer skips drawing when document.hidden is true, which some
      // browsers report while an immersive session covers the page.
      Object.defineProperty(document, 'hidden', { configurable: true, get: () => false });
      Object.defineProperty(document, 'visibilityState', { configurable: true, get: () => 'visible' });
    } else {
      if (bridge) bridge.exitXR();
      delete document.hidden;
      delete document.visibilityState;
    }
  }

  /* ---------- immersive session ---------- */

  async function enterXR(mode) {
    if (state.session) return;
    try {
      ensurePanes();
      const gl = ensureGL();
      if (state.preview) closePreview();
      await gl.makeXRCompatible();
      const session = await navigator.xr.requestSession(mode, { optionalFeatures: ['local-floor', 'hand-tracking'] });
      state.session = session;
      state.mode = mode;
      session.updateRenderState({ baseLayer: new XRWebGLLayer(session, gl) });
      try {
        state.refSpace = await session.requestReferenceSpace('local-floor');
        state.floor = true;
        state.baseY = 0;
      } catch (e) {
        state.refSpace = await session.requestReferenceSpace('local');
        state.floor = false;
        state.baseY = -1.6; // 'local' puts the origin at eye height
      }
      state.headPos = [0, state.baseY + 1.6, 0];
      state.headFwd = [0, 0, -1];
      applyLayout();

      session.addEventListener('selectstart', (e) => pointerDown(getPointer(e.inputSource)));
      session.addEventListener('selectend', (e) => pointerUp(getPointer(e.inputSource)));
      session.addEventListener('inputsourceschange', (e) => {
        e.removed.forEach((src) => {
          const ptr = state.pointers.get(src);
          if (ptr) pointerUp(ptr);
          state.pointers.delete(src);
        });
      });
      session.addEventListener('end', onSessionEnd);

      setPageImmersive(true);
      if (X.spatial) X.spatial.start();
      state.lastFrameT = 0;
      session.requestAnimationFrame(onXRFrame);
      refreshButtons();
    } catch (err) {
      console.error('[EnsoXR] could not start session', err);
      if (state.session) { try { await state.session.end(); } catch (e) { /* ignore */ } }
      toast(`Couldn't start ${mode === 'immersive-ar' ? 'passthrough' : 'VR'}: ${err.message || err}`);
    }
  }

  function onXRFrame(t, frame) {
    const session = frame.session;
    session.requestAnimationFrame(onXRFrame);
    if (window.EnsoXRFrameBridge) window.EnsoXRFrameBridge.flush(t);

    const pose = frame.getViewerPose(state.refSpace);
    if (!pose) return;
    const hm = pose.transform.matrix;
    state.headPos = [hm[12], hm[13], hm[14]];
    state.headFwd = [-hm[8], -hm[9], -hm[10]];
    state.headUp = [hm[4], hm[5], hm[6]];
    const dt = state.lastFrameT ? Math.min(0.1, (t - state.lastFrameT) / 1000) : 0;
    state.lastFrameT = t;

    for (const src of session.inputSources) {
      if (!src.targetRaySpace) continue;
      const rp = frame.getPose(src.targetRaySpace, state.refSpace);
      if (!rp) continue;
      const ptr = getPointer(src);
      if (ptr.grab && src.gamepad && src.gamepad.axes) {
        // xr-standard: thumbstick is axes[2], axes[3]; forward is negative Y
        const axes = src.gamepad.axes;
        const y = axes.length >= 4 ? axes[3] : (axes[1] || 0);
        if (Math.abs(y) > STICK_DEADZONE) pushPull(ptr, -y * STICK_SPEED * dt);
      }
      const m = rp.transform.matrix;
      updatePointer(ptr, [m[12], m[13], m[14]], V.norm([-m[8], -m[9], -m[10]]));
    }

    updateWorld();
    updatePanes();

    const gl = state.gl;
    const layer = session.renderState.baseLayer;
    state.renderer.beginFrame(layer.framebuffer, layer.framebufferWidth, layer.framebufferHeight,
      state.mode === 'immersive-ar' ? CLEAR_AR : CLEAR_VR);
    for (const view of pose.views) {
      const vp = layer.getViewport(view);
      gl.viewport(vp.x, vp.y, vp.width, vp.height);
      drawScene(M.multiply(view.projectionMatrix, view.transform.inverse.matrix), { rays: true });
    }
  }

  function onSessionEnd() {
    state.pointers.forEach((ptr) => pointerUp(ptr));
    state.pointers.clear();
    state.session = null;
    state.mode = null;
    if (X.spatial) X.spatial.stop();
    setPageImmersive(false);
    refreshButtons();
  }

  function exitAll() {
    if (state.session) state.session.end();
    else if (state.preview) closePreview();
  }

  /* ---------- desktop preview ---------- */

  function cameraWorld(cam) {
    const cy = Math.cos(cam.yaw), sy = Math.sin(cam.yaw);
    const cp = Math.cos(cam.pitch), sp = Math.sin(cam.pitch);
    const ry = new Float32Array([cy, 0, -sy, 0, 0, 1, 0, 0, sy, 0, cy, 0, 0, 0, 0, 1]);
    const rx = new Float32Array([1, 0, 0, 0, 0, cp, sp, 0, 0, -sp, cp, 0, 0, 0, 0, 1]);
    const tr = M.identity();
    tr[12] = cam.pos[0]; tr[13] = cam.pos[1]; tr[14] = cam.pos[2];
    return M.multiply(tr, M.multiply(ry, rx));
  }

  function openPreview() {
    if (state.preview || state.session) return;
    try {
      ensurePanes();
      ensureGL();
    } catch (err) {
      toast(err.message);
      return;
    }
    state.mode = 'preview';
    state.floor = true;
    state.baseY = 0;
    state.headPos = [0, 1.6, 0];
    state.headFwd = [0, 0, -1];
    applyLayout();

    const overlay = document.createElement('div');
    overlay.className = 'xr-preview-overlay';
    overlay.innerHTML = '<div class="xr-preview-hint">3D preview · tap a title bar to open/close · drag it to move · wheel while dragging = nearer/farther · right-drag to look · Esc to close</div>' +
      '<button type="button" class="xr-preview-close" aria-label="Close 3D preview">Close</button>';
    overlay.prepend(state.canvas);
    document.body.appendChild(overlay);
    document.documentElement.classList.add('xr-preview-open');

    const cam = { pos: [0, 1.6, 0], yaw: 0, pitch: -0.06 };
    const pv = { overlay, cam, mouse: null, looking: null, raf: 0, viewProj: null };
    state.preview = pv;
    const ptr = getPointer('mouse');

    const canvas = state.canvas;
    const resize = () => {
      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      canvas.width = Math.round(window.innerWidth * dpr);
      canvas.height = Math.round(window.innerHeight * dpr);
    };
    resize();
    pv.onResize = resize;
    window.addEventListener('resize', resize);

    const mouseRay = () => {
      if (!pv.mouse || !pv.viewProj) return null;
      const inv = M.invert(pv.viewProj);
      const nx = (pv.mouse.x / window.innerWidth) * 2 - 1;
      const ny = 1 - (pv.mouse.y / window.innerHeight) * 2;
      const a = M.transformPoint(inv, nx, ny, -1);
      const b = M.transformPoint(inv, nx, ny, 1);
      return { o: a, d: V.norm(V.sub(b, a)) };
    };

    canvas.addEventListener('contextmenu', (e) => e.preventDefault());
    canvas.addEventListener('pointermove', (e) => {
      if (pv.looking) {
        cam.yaw -= (e.clientX - pv.looking.x) * 0.004;
        cam.pitch = Math.max(-1.2, Math.min(1.2, cam.pitch - (e.clientY - pv.looking.y) * 0.004));
        pv.looking = { x: e.clientX, y: e.clientY };
      }
      pv.mouse = { x: e.clientX, y: e.clientY };
    });
    canvas.addEventListener('pointerdown', (e) => {
      canvas.setPointerCapture(e.pointerId);
      pv.mouse = { x: e.clientX, y: e.clientY };
      if (e.button === 2) {
        pv.looking = { x: e.clientX, y: e.clientY };
        return;
      }
      if (e.button !== 0) return;
      const ray = mouseRay();
      if (ray) updatePointer(ptr, ray.o, ray.d);
      pointerDown(ptr);
    });
    canvas.addEventListener('pointerup', (e) => {
      if (e.button === 2) pv.looking = null;
      if (e.button === 0) pointerUp(ptr);
    });
    canvas.addEventListener('wheel', (e) => {
      if (!ptr.grab) return;
      e.preventDefault();
      pushPull(ptr, -e.deltaY * 0.0015); // wheel up / away = push the pane away
    }, { passive: false });
    pv.onKey = (e) => { if (e.key === 'Escape') closePreview(); };
    window.addEventListener('keydown', pv.onKey);
    overlay.querySelector('.xr-preview-close').addEventListener('click', closePreview);

    const loop = () => {
      if (state.preview !== pv) return;
      pv.raf = requestAnimationFrame(loop);
      const world = cameraWorld(cam);
      state.headPos = cam.pos.slice();
      state.headFwd = [-world[8], -world[9], -world[10]];
      state.headUp = [world[4], world[5], world[6]];
      const proj = M.perspective(1.0, canvas.width / canvas.height, 0.05, 50);
      pv.viewProj = M.multiply(proj, M.invert(world));
      const ray = mouseRay();
      if (ray) updatePointer(ptr, ray.o, ray.d);
      updateWorld();
      updatePanes();
      state.renderer.beginFrame(null, canvas.width, canvas.height, CLEAR_VR);
      drawScene(pv.viewProj, { rays: false });
    };
    if (X.spatial) X.spatial.start();
    loop();
    refreshButtons();
  }

  function closePreview() {
    const pv = state.preview;
    if (!pv) return;
    cancelAnimationFrame(pv.raf);
    window.removeEventListener('resize', pv.onResize);
    window.removeEventListener('keydown', pv.onKey);
    const ptr = state.pointers.get('mouse');
    if (ptr) pointerUp(ptr);
    state.pointers.delete('mouse');
    pv.overlay.remove();
    if (X.spatial) X.spatial.stop();
    document.documentElement.classList.remove('xr-preview-open');
    // Swap in a fresh canvas element next time (listeners were bound to this one).
    state.gl = null;
    state.canvas = null;
    state.renderer = null;
    state.panes.forEach((p) => { p.texture = null; p.dirty = true; p.lastSig = null; });
    state.preview = null;
    state.mode = null;
    refreshButtons();
  }

  /* ---------- top-bar buttons ---------- */

  function toast(msg) {
    const el = document.createElement('div');
    el.className = 'xr-toast';
    el.setAttribute('role', 'status');
    el.textContent = msg;
    document.body.appendChild(el);
    setTimeout(() => el.remove(), 6000);
  }

  function addButton(label, title, onClick) {
    const host = document.getElementById('studio-top-actions');
    if (!host) return;
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'xr-enter-btn';
    btn.textContent = label;
    btn.title = title;
    btn.setAttribute('aria-label', title);
    btn.addEventListener('click', onClick);
    host.insertBefore(btn, host.firstChild);
    state.buttons.push(btn);
  }

  function refreshButtons() {
    const busy = !!(state.session || state.preview);
    state.buttons.forEach((b) => { b.disabled = busy; });
  }

  async function init() {
    const params = new URLSearchParams(location.search);
    let vr = false, ar = false;
    if (navigator.xr && window.isSecureContext) {
      try { vr = await navigator.xr.isSessionSupported('immersive-vr'); } catch (e) { /* unsupported */ }
      try { ar = await navigator.xr.isSessionSupported('immersive-ar'); } catch (e) { /* unsupported */ }
    }
    if (params.has('xr')) addButton('3D', 'Open the 3D pane preview (no headset needed)', openPreview);
    if (ar) addButton('Passthrough', 'Enter mixed reality with passthrough', () => enterXR('immersive-ar'));
    if (vr) addButton('VR', 'Enter VR', () => enterXR('immersive-vr'));
    if (params.get('xr') === 'preview') openPreview();
  }

  X.app = { enterXR, openPreview, closePreview, exitAll, resetLayout, state };

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
  else init();
})();
