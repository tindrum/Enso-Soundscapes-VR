/**
 * Enso Soundscapes — requestAnimationFrame bridge for WebXR
 *
 * Load this BEFORE every other app script. It wraps window.requestAnimationFrame
 * so that, while an immersive WebXR session is running, page animation loops
 * (visualizer, aurora, meters...) are driven from the XR session's frame loop.
 * Some browsers pause window rAF during immersive sessions, which would freeze
 * the canvases we show inside VR panes.
 *
 * Outside of XR it is a transparent pass-through to the native rAF.
 */
(function () {
  'use strict';
  if (typeof window.requestAnimationFrame !== 'function') return;

  const nativeRAF = window.requestAnimationFrame.bind(window);
  const nativeCancel = window.cancelAnimationFrame.bind(window);
  const pending = new Map(); // id -> { cb, nativeId }
  let nextId = 1;
  let xrMode = false;

  function fire(id, ts) {
    const entry = pending.get(id);
    if (!entry) return;
    pending.delete(id);
    try {
      entry.cb(ts);
    } catch (err) {
      setTimeout(() => { throw err; });
    }
  }

  window.requestAnimationFrame = function (cb) {
    const id = nextId++;
    const entry = { cb, nativeId: null };
    pending.set(id, entry);
    if (!xrMode) entry.nativeId = nativeRAF((ts) => fire(id, ts));
    return id;
  };

  window.cancelAnimationFrame = function (id) {
    const entry = pending.get(id);
    if (!entry) return;
    if (entry.nativeId != null) nativeCancel(entry.nativeId);
    pending.delete(id);
  };

  window.EnsoXRFrameBridge = {
    /** Route page rAF callbacks through flush() from now on. */
    enterXR() { xrMode = true; },

    /** Run every page callback queued so far. Call once per XR frame. */
    flush(ts) {
      const ids = Array.from(pending.keys());
      for (const id of ids) {
        const entry = pending.get(id);
        if (!entry) continue;
        if (entry.nativeId != null) {
          nativeCancel(entry.nativeId);
          entry.nativeId = null;
        }
        fire(id, ts);
      }
    },

    /** Hand everything back to the native rAF. */
    exitXR() {
      xrMode = false;
      pending.forEach((entry, id) => {
        if (entry.nativeId == null) entry.nativeId = nativeRAF((ts) => fire(id, ts));
      });
    }
  };
})();
