/**
 * Enso Soundscapes — spatial audio for the six voices in WebXR
 *
 * The engine already gives every voice its own bus:
 *   voiceFilters[v] -> voiceBuses[v] -> voiceBalanceBuses[v] -> (voiceSum | piano stem input) -> master FX
 *
 * While spatial mode is on, each voiceBalanceBus is re-routed through:
 *   upmix (stereo) -> splitter -> [left panner,  right panner] -> trim -> original destination
 *
 * The two HRTF panners sit either side of the voice's orb in the room, so a
 * stereo voice keeps its width but is placed out where the orb is. A mono
 * voice simply comes from the orb. The master filter, shimmer reverb and tape
 * delay still apply afterwards, exactly as before. Turning spatial mode off
 * restores the original direct connection.
 */
(function () {
  'use strict';

  function makePanner(ctx) {
    const p = ctx.createPanner();
    p.panningModel = 'HRTF';
    p.distanceModel = 'inverse';
    p.refDistance = 2.0;    // the default ring radius plays at the normal mix level
    p.maxDistance = 100;
    p.rolloffFactor = 1;
    p.coneInnerAngle = 360;
    p.coneOuterAngle = 360;
    return p;
  }

  function setPos(p, x, y, z) {
    if (p.positionX) {
      p.positionX.value = x;
      p.positionY.value = y;
      p.positionZ.value = z;
    } else {
      p.setPosition(x, y, z);
    }
  }

  class SpatialAudio {
    constructor() {
      this.enabled = false;
      this.routes = {};
      this.wanted = false;
    }

    get engine() { return window.audioEngine; }

    ready() {
      const e = this.engine;
      return !!(e && e.ctx && e.nodes && e.nodes.voiceBalanceBuses && e.nodes.voiceSum);
    }

    destinationFor(voiceId) {
      const e = this.engine;
      if (voiceId === 'piano' && e.pianoStem && e.pianoStem.stemInput) return e.pianoStem.stemInput;
      return e.nodes.voiceSum;
    }

    /** Ask for spatial mode; it switches on as soon as the audio engine exists (after Play). */
    start() {
      this.wanted = true;
      this.tryEnable();
    }

    stop() {
      this.wanted = false;
      this.disable();
    }

    tryEnable() {
      if (this.enabled || !this.wanted || !this.ready()) return this.enabled;
      const e = this.engine, ctx = e.ctx;
      try {
        Object.entries(e.nodes.voiceBalanceBuses).forEach(([vId, bus]) => {
          const dest = this.destinationFor(vId);
          if (!dest) return;
          const up = ctx.createGain();
          up.channelCount = 2;
          up.channelCountMode = 'explicit';
          up.channelInterpretation = 'speakers'; // mono in -> same signal on L and R
          const split = ctx.createChannelSplitter(2);
          const left = makePanner(ctx), right = makePanner(ctx);
          const trim = ctx.createGain();
          trim.gain.value = 0.85; // L+R both reach both ears; keep the level close to the dry mix
          up.connect(split);
          split.connect(left, 0);
          split.connect(right, 1);
          left.connect(trim);
          right.connect(trim);
          trim.connect(dest);
          try { bus.disconnect(dest); } catch (err) { bus.disconnect(); }
          bus.connect(up);
          this.routes[vId] = { bus, dest, up, split, left, right, trim };
        });
        this.enabled = true;
      } catch (err) {
        console.error('[EnsoXR] spatial audio setup failed; keeping the normal mix', err);
        this.disable();
      }
      return this.enabled;
    }

    disable() {
      Object.values(this.routes).forEach((r) => {
        try { r.bus.disconnect(r.up); } catch (err) { /* already gone */ }
        try { r.bus.connect(r.dest); } catch (err) { /* ignore */ }
        try { r.up.disconnect(); r.split.disconnect(); r.left.disconnect(); r.right.disconnect(); r.trim.disconnect(); } catch (err) { /* ignore */ }
      });
      this.routes = {};
      this.enabled = false;
    }

    /**
     * Per-frame update.
     * @param head {pos:[x,y,z], fwd:[x,y,z], up:[x,y,z]} listener pose in room coordinates
     * @param voices {voiceId: {pos:[x,y,z], right:[x,y,z], spread:number}}
     */
    update(head, voices) {
      if (this.wanted && !this.enabled) this.tryEnable();
      if (!this.enabled) return;
      const L = this.engine.ctx.listener;
      if (L.positionX) {
        L.positionX.value = head.pos[0]; L.positionY.value = head.pos[1]; L.positionZ.value = head.pos[2];
        L.forwardX.value = head.fwd[0]; L.forwardY.value = head.fwd[1]; L.forwardZ.value = head.fwd[2];
        L.upX.value = head.up[0]; L.upY.value = head.up[1]; L.upZ.value = head.up[2];
      } else {
        L.setPosition(head.pos[0], head.pos[1], head.pos[2]);
        L.setOrientation(head.fwd[0], head.fwd[1], head.fwd[2], head.up[0], head.up[1], head.up[2]);
      }
      Object.entries(voices).forEach(([vId, v]) => {
        const r = this.routes[vId];
        if (!r) return;
        const s = v.spread;
        setPos(r.left, v.pos[0] - v.right[0] * s, v.pos[1], v.pos[2] - v.right[2] * s);
        setPos(r.right, v.pos[0] + v.right[0] * s, v.pos[1], v.pos[2] + v.right[2] * s);
      });
    }
  }

  window.EnsoXR = window.EnsoXR || {};
  window.EnsoXR.spatial = new SpatialAudio();
})();
