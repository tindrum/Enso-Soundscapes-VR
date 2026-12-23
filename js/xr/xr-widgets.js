/**
 * Enso Soundscapes — WebXR panes & widgets
 *
 * A Pane is a floating rectangle in 3D space whose face is a 2D canvas.
 * Widgets draw into that canvas and are hit-tested in canvas pixels.
 *
 * Widgets never talk to the audio engine directly. They mirror an existing
 * DOM control: reading its current value every frame, and writing changes by
 * setting the <input> value and dispatching 'input' (exactly what
 * app.js#setSliderAndDispatch does), or by .click()-ing the DOM button.
 * So the 2D page and the VR panes always stay in sync, and presets,
 * auto-cycler changes, etc. show up in VR automatically.
 */
(function () {
  'use strict';

  const PPM = 1000;          // canvas pixels per meter of pane
  const TITLE_H = 72;        // title bar height in px
  const RADIUS = 28;

  const C = {
    paneBg: 'rgba(24, 26, 30, 0.94)',
    titleBg: '#23262c',
    titleHover: '#2d3442',
    titleGrab: '#0842A1',
    outline: '#3a3e45',
    text: '#E3E3E3',
    muted: '#A8ABAF',
    primary: '#A7C7FA',
    primaryDim: '#4f6a94',
    primaryContainer: '#0842A1',
    track: '#3a3e45',
    hover: '#ffffff'
  };
  const FONT = "Inter, 'Segoe UI', system-ui, sans-serif";

  const $ = (id) => document.getElementById(id);
  const clamp01 = (n) => Math.min(1, Math.max(0, n));

  function dispatch(el, type) {
    el.dispatchEvent(new Event(type, { bubbles: true }));
  }

  function roundRect(ctx, x, y, w, h, r) {
    ctx.beginPath();
    ctx.moveTo(x + r, y);
    ctx.arcTo(x + w, y, x + w, y + h, r);
    ctx.arcTo(x + w, y + h, x, y + h, r);
    ctx.arcTo(x, y + h, x, y, r);
    ctx.arcTo(x, y, x + w, y, r);
    ctx.closePath();
  }

  /** Normalized 0..1 position of a range input, optionally on a log scale. */
  function getNorm(el, log) {
    const v = parseFloat(el.value), min = parseFloat(el.min), max = parseFloat(el.max);
    if (log) return clamp01(Math.log(v / min) / Math.log(max / min));
    return clamp01((v - min) / (max - min));
  }

  /** Set a range input from a 0..1 position and fire 'input' like the page does. */
  function setNorm(el, n, log) {
    n = clamp01(n);
    const min = parseFloat(el.min), max = parseFloat(el.max);
    let v = log ? min * Math.pow(max / min, n) : min + n * (max - min);
    const step = parseFloat(el.step);
    if (step > 0) {
      v = Math.round((v - min) / step) * step + min;
      const decimals = (String(el.step).split('.')[1] || '').length;
      v = Number(v.toFixed(decimals));
    }
    v = Math.min(max, Math.max(min, v));
    if (String(v) === el.value) return;
    el.value = v;
    dispatch(el, 'input');
  }

  class Widget {
    constructor(rect) {
      Object.assign(this, rect); // x, y, w, h (canvas px)
    }
    contains(px, py) {
      return px >= this.x && px <= this.x + this.w && py >= this.y && py <= this.y + this.h;
    }
    signature() { return ''; }
    press() {}
    drag() {}
    release() {}
    draw() {}
  }

  class Label extends Widget {
    constructor(rect, opts) {
      super(rect);
      this.text = opts.text;
      this.size = opts.size || 24;
      this.color = opts.color || C.muted;
    }
    signature() { return typeof this.text === 'function' ? this.text() : this.text; }
    draw(ctx) {
      ctx.fillStyle = this.color;
      ctx.font = `500 ${this.size}px ${FONT}`;
      ctx.textBaseline = 'middle';
      ctx.textAlign = 'left';
      ctx.fillText(this.signature(), this.x, this.y + this.h / 2);
    }
  }

  /** Big horizontal slider mirroring an <input type="range">. */
  class Slider extends Widget {
    constructor(rect, opts) {
      super(rect);
      this.inputId = opts.inputId;
      this.label = opts.label;
      this.log = !!opts.log;
      this.interactive = true;
    }
    get el() { return $(this.inputId); }
    get trackX() { return this.x + 22; }
    get trackW() { return this.w - 44; }
    valueText() {
      const span = $('val-' + this.inputId);
      if (span && span.textContent.trim()) return span.textContent.trim();
      return this.el ? this.el.value : '';
    }
    signature() {
      const el = this.el;
      return el ? el.value + '|' + this.valueText() : 'missing';
    }
    press(px) { this.drag(px); }
    drag(px) {
      const el = this.el;
      if (el) setNorm(el, (px - this.trackX) / this.trackW, this.log);
    }
    release() {
      const el = this.el;
      if (el) dispatch(el, 'change');
    }
    draw(ctx, state) {
      const el = this.el;
      const n = el ? getNorm(el, this.log) : 0;
      const ty = this.y + this.h - 32;
      ctx.textBaseline = 'alphabetic';
      ctx.font = `500 26px ${FONT}`;
      ctx.fillStyle = C.text;
      ctx.textAlign = 'left';
      ctx.fillText(this.label, this.x + 8, this.y + 32);
      ctx.fillStyle = state.active || state.hover ? C.primary : C.muted;
      ctx.textAlign = 'right';
      ctx.fillText(el ? this.valueText() : '(control not found)', this.x + this.w - 8, this.y + 32);

      roundRect(ctx, this.trackX, ty - 8, this.trackW, 16, 8);
      ctx.fillStyle = C.track;
      ctx.fill();
      roundRect(ctx, this.trackX, ty - 8, Math.max(16, this.trackW * n), 16, 8);
      ctx.fillStyle = state.active ? C.primary : C.primaryDim;
      ctx.fill();
      ctx.beginPath();
      ctx.arc(this.trackX + this.trackW * n, ty, state.active || state.hover ? 22 : 18, 0, Math.PI * 2);
      ctx.fillStyle = state.active || state.hover ? C.hover : C.primary;
      ctx.fill();
    }
  }

  /** Push button. opts.onPress runs on trigger press; opts.isActive() lights it up. */
  class Button extends Widget {
    constructor(rect, opts) {
      super(rect);
      this.label = opts.label;
      this.onPress = opts.onPress;
      this.isActive = opts.isActive || (() => false);
      this.size = opts.size || 26;
      this.interactive = true;
    }
    text() { return typeof this.label === 'function' ? this.label() : this.label; }
    signature() { return this.text() + '|' + this.isActive(); }
    press() { if (this.onPress) this.onPress(); }
    draw(ctx, state) {
      const on = this.isActive();
      roundRect(ctx, this.x, this.y, this.w, this.h, Math.min(this.h / 2, 24));
      ctx.fillStyle = on ? C.primaryContainer : (state.hover ? '#30343b' : '#26292f');
      ctx.fill();
      ctx.lineWidth = state.hover || state.active ? 4 : 2;
      ctx.strokeStyle = state.hover || state.active ? C.primary : (on ? C.primary : C.outline);
      ctx.stroke();
      ctx.fillStyle = on ? '#ffffff' : C.text;
      ctx.font = `600 ${this.size}px ${FONT}`;
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      ctx.fillText(this.text(), this.x + this.w / 2, this.y + this.h / 2 + 1);
    }
  }

  /** 2D pad driving two range inputs at once (X and Y). */
  class XYPad extends Widget {
    constructor(rect, opts) {
      super(rect);
      this.xId = opts.xId;
      this.yId = opts.yId;
      this.xLog = !!opts.xLog;
      this.yLog = !!opts.yLog;
      this.xLabel = opts.xLabel;
      this.yLabel = opts.yLabel;
      this.interactive = true;
    }
    signature() {
      const x = $(this.xId), y = $(this.yId);
      return (x ? x.value : '') + '|' + (y ? y.value : '');
    }
    press(px, py) { this.drag(px, py); }
    drag(px, py) {
      const x = $(this.xId), y = $(this.yId);
      if (x) setNorm(x, (px - this.x) / this.w, this.xLog);
      if (y) setNorm(y, 1 - (py - this.y) / this.h, this.yLog);
    }
    release() {
      [$(this.xId), $(this.yId)].forEach((el) => el && dispatch(el, 'change'));
    }
    draw(ctx, state) {
      const x = $(this.xId), y = $(this.yId);
      roundRect(ctx, this.x, this.y, this.w, this.h, 20);
      ctx.fillStyle = '#15171b';
      ctx.fill();
      ctx.lineWidth = state.hover || state.active ? 4 : 2;
      ctx.strokeStyle = state.hover || state.active ? C.primary : C.outline;
      ctx.stroke();
      ctx.save();
      roundRect(ctx, this.x, this.y, this.w, this.h, 20);
      ctx.clip();
      ctx.strokeStyle = 'rgba(167,199,250,0.10)';
      ctx.lineWidth = 2;
      for (let i = 1; i < 6; i++) {
        const gx = this.x + (this.w * i) / 6, gy = this.y + (this.h * i) / 6;
        ctx.beginPath(); ctx.moveTo(gx, this.y); ctx.lineTo(gx, this.y + this.h); ctx.stroke();
        ctx.beginPath(); ctx.moveTo(this.x, gy); ctx.lineTo(this.x + this.w, gy); ctx.stroke();
      }
      const nx = x ? getNorm(x, this.xLog) : 0.5, ny = y ? getNorm(y, this.yLog) : 0.5;
      const cx = this.x + nx * this.w, cy = this.y + (1 - ny) * this.h;
      ctx.strokeStyle = 'rgba(167,199,250,0.45)';
      ctx.beginPath(); ctx.moveTo(cx, this.y); ctx.lineTo(cx, this.y + this.h); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(this.x, cy); ctx.lineTo(this.x + this.w, cy); ctx.stroke();
      const glow = ctx.createRadialGradient(cx, cy, 0, cx, cy, 70);
      glow.addColorStop(0, 'rgba(167,199,250,0.45)');
      glow.addColorStop(1, 'rgba(167,199,250,0)');
      ctx.fillStyle = glow;
      ctx.fillRect(cx - 70, cy - 70, 140, 140);
      ctx.beginPath();
      ctx.arc(cx, cy, state.active ? 24 : 20, 0, Math.PI * 2);
      ctx.fillStyle = state.active || state.hover ? C.hover : C.primary;
      ctx.fill();
      ctx.restore();
      ctx.fillStyle = C.muted;
      ctx.font = `500 20px ${FONT}`;
      ctx.textBaseline = 'alphabetic';
      ctx.textAlign = 'left';
      ctx.fillText(this.xLabel + ' →', this.x + 14, this.y + this.h - 14);
      ctx.save();
      ctx.translate(this.x + 26, this.y + this.h - 50);
      ctx.rotate(-Math.PI / 2);
      ctx.fillText(this.yLabel + ' →', 0, 0);
      ctx.restore();
    }
  }

  /**
   * Live view of an existing page canvas (e.g. the loop-orbit visualizer).
   * With opts.forwardPointer, trigger presses are re-dispatched to the page
   * canvas as pointer events at the matching spot, so its own click/drag
   * handlers (e.g. "click canvas to plant harmonic bloom") work from VR.
   */
  class CanvasView extends Widget {
    constructor(rect, opts) {
      super(rect);
      this.sourceId = opts.sourceId;
      this.interactive = !!opts.forwardPointer;
      this.fit = null;
    }
    computeFit(src) {
      const s = Math.min(this.w / src.width, this.h / src.height);
      const dw = src.width * s, dh = src.height * s;
      this.fit = { x: this.x + (this.w - dw) / 2, y: this.y + (this.h - dh) / 2, w: dw, h: dh };
      return this.fit;
    }
    forward(type, px, py) {
      const src = $(this.sourceId);
      if (!src || !src.width) return;
      const f = this.fit || this.computeFit(src);
      const nx = clamp01((px - f.x) / f.w), ny = clamp01((py - f.y) / f.h);
      const r = src.getBoundingClientRect();
      if (!r.width || !r.height) return;
      src.dispatchEvent(new PointerEvent(type, {
        bubbles: true,
        cancelable: true,
        clientX: r.left + nx * r.width,
        clientY: r.top + ny * r.height,
        // Its own id: reusing a real pointer's id (the mouse is 1) would let the
        // page capture that real pointer away from the 3D view.
        pointerId: 7777,
        pointerType: 'mouse',
        isPrimary: true,
        button: 0,
        buttons: type === 'pointerup' ? 0 : 1
      }));
    }
    press(px, py) { this.forward('pointerdown', px, py); }
    drag(px, py) { this.forward('pointermove', px, py); }
    release(px, py) { this.forward('pointerup', px, py); }
    draw(ctx, state) {
      const src = $(this.sourceId);
      roundRect(ctx, this.x, this.y, this.w, this.h, 18);
      ctx.fillStyle = '#0d0e10';
      ctx.fill();
      if (!src || !src.width || !src.height) {
        ctx.fillStyle = C.muted;
        ctx.font = `500 28px ${FONT}`;
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        ctx.fillText('Visualizer not available', this.x + this.w / 2, this.y + this.h / 2);
        return;
      }
      const f = this.computeFit(src);
      ctx.save();
      roundRect(ctx, this.x, this.y, this.w, this.h, 18);
      ctx.clip();
      ctx.drawImage(src, f.x, f.y, f.w, f.h);
      ctx.restore();
      if (this.interactive && (state.hover || state.active)) {
        roundRect(ctx, this.x + 1, this.y + 1, this.w - 2, this.h - 2, 18);
        ctx.lineWidth = 3;
        ctx.strokeStyle = 'rgba(167,199,250,0.55)';
        ctx.stroke();
      }
    }
  }

  class Pane {
    /**
     * @param {object} o
     *   id, title, width/height (meters), widgets [], titleWidgets [],
     *   live (redraw every frame), placement {angle (deg, + = right), distance (m), height (m)},
     *   collapsible (default true), collapsed (initial state), billboard (always face you),
     *   grabAnywhere (the whole pane is a handle, not just the title bar)
     */
    constructor(o) {
      this.id = o.id;
      this.title = o.title;
      this.width = o.width;
      this.height = o.height;
      this.widgets = o.widgets || [];
      this.live = !!o.live;
      this.placement = o.placement;
      this.collapsible = o.collapsible !== false;
      this.collapsed = this.collapsible && !!o.collapsed;
      this.defaultCollapsed = this.collapsed;
      this.billboard = !!o.billboard;
      this.grabAnywhere = !!o.grabAnywhere;
      this.canvas = document.createElement('canvas');
      this.canvas.width = Math.round(o.width * PPM);
      this.canvas.height = Math.round(o.height * PPM);
      this.ctx = this.canvas.getContext('2d');
      this.pose = { x: 0, y: 1.4, z: -1.2, yaw: 0 };
      this.hovered = new Set();   // widgets (or 'title') under a pointer this frame
      this.active = new Set();    // widgets held by a pointer
      this.grabbed = false;
      this.lastSig = null;
      this.dirty = true;
      this.texture = null;
    }

    /** Height in meters of the part that is showing (just the title bar when collapsed). */
    visibleHeight() {
      return this.collapsed ? TITLE_H / PPM : this.height;
    }

    /** Hit test in canvas pixels. Returns a widget, 'title' (a grab handle), or null. */
    hit(px, py) {
      if (px < 0 || py < 0 || px > this.canvas.width || py > this.canvas.height) return null;
      if (this.collapsed) return py <= TITLE_H ? 'title' : null;
      for (const w of this.widgets) {
        if (w.interactive && w.contains(px, py)) return w;
      }
      if (this.grabAnywhere || py <= TITLE_H) return 'title';
      return null;
    }

    /** A quick trigger press-and-release on the handle without moving the pane. */
    onTap() {
      if (this.collapsible) this.collapsed = !this.collapsed;
    }

    update() {
      const sig = [
        this.grabbed, this.hovered.has('title'), this.collapsed,
        ...this.widgets.map((w, i) => `${i}:${w.signature()}:${this.hovered.has(w)}:${this.active.has(w)}`)
      ].join('~');
      if (this.live || sig !== this.lastSig) {
        this.lastSig = sig;
        this.redraw();
        this.dirty = true;
      }
    }

    redraw() {
      const ctx = this.ctx, W = this.canvas.width, H = this.canvas.height;
      ctx.clearRect(0, 0, W, H);
      const titleHot = this.hovered.has('title') || this.grabbed;

      if (this.collapsed) {
        roundRect(ctx, 2, 2, W - 4, TITLE_H - 4, Math.min(RADIUS, (TITLE_H - 4) / 2));
        ctx.fillStyle = this.grabbed ? C.titleGrab : (this.hovered.has('title') ? C.titleHover : C.titleBg);
        ctx.fill();
        ctx.lineWidth = 3;
        ctx.strokeStyle = titleHot ? C.primary : C.outline;
        ctx.stroke();
      } else {
        roundRect(ctx, 2, 2, W - 4, H - 4, RADIUS);
        ctx.fillStyle = C.paneBg;
        ctx.fill();
        ctx.save();
        roundRect(ctx, 2, 2, W - 4, H - 4, RADIUS);
        ctx.clip();
        ctx.fillStyle = this.grabbed ? C.titleGrab : (this.hovered.has('title') ? C.titleHover : C.titleBg);
        ctx.fillRect(0, 0, W, TITLE_H);
        ctx.restore();
        roundRect(ctx, 2, 2, W - 4, H - 4, RADIUS);
        ctx.lineWidth = 3;
        ctx.strokeStyle = this.grabbed ? C.primary : C.outline;
        ctx.stroke();
      }

      // grip dots
      ctx.fillStyle = titleHot ? C.primary : C.muted;
      for (let r = 0; r < 2; r++) {
        for (let c = 0; c < 3; c++) {
          ctx.beginPath();
          ctx.arc(30 + c * 12, TITLE_H / 2 - 7 + r * 14, 3.5, 0, Math.PI * 2);
          ctx.fill();
        }
      }
      ctx.fillStyle = C.text;
      ctx.font = `600 30px ${FONT}`;
      ctx.textAlign = 'left';
      ctx.textBaseline = 'middle';
      ctx.fillText(this.title, 82, TITLE_H / 2 + 1);

      if (this.collapsible) {
        // chevron: points right when collapsed, down when expanded
        const cx = W - 40, cy = TITLE_H / 2;
        ctx.strokeStyle = titleHot ? C.primary : C.muted;
        ctx.lineWidth = 4;
        ctx.lineCap = 'round';
        ctx.lineJoin = 'round';
        ctx.beginPath();
        if (this.collapsed) {
          ctx.moveTo(cx - 5, cy - 10); ctx.lineTo(cx + 5, cy); ctx.lineTo(cx - 5, cy + 10);
        } else {
          ctx.moveTo(cx - 10, cy - 5); ctx.lineTo(cx, cy + 5); ctx.lineTo(cx + 10, cy - 5);
        }
        ctx.stroke();
      }

      if (this.collapsed) return;
      for (const w of this.widgets) {
        w.draw(ctx, { hover: this.hovered.has(w), active: this.active.has(w) });
      }
    }
  }

  /* ---------- instrument orbs ---------- */

  const HUES = {
    blue: '#8AB4F8', teal: '#4FD1C5', purple: '#C58AF9',
    green: '#81C995', orange: '#F6AE6B', yellow: '#FDD663'
  };

  /**
   * A voice/instrument shown as a glowing orb you can move around the room.
   * Its spatial audio position follows it (see xr-spatial.js).
   * Tap = play a note on that voice. Drag = move. Mute button underneath.
   */
  class VoiceToken extends Pane {
    constructor(voice, placement) {
      const muteSel = `.voice-mute-btn[data-voice-id="${voice.id}"]`;
      super({
        id: 'voice-' + voice.id,
        title: voice.name,
        width: 0.36,
        height: 0.44,
        live: true,
        collapsible: false,
        billboard: true,
        grabAnywhere: true,
        placement,
        widgets: [
          new Button({ x: 105, y: 380, w: 150, h: 50 }, {
            label: () => (VoiceToken.isMuted(voice.id) ? 'Muted' : 'Mute'),
            size: 22,
            isActive: () => VoiceToken.isMuted(voice.id),
            onPress: () => { const b = document.querySelector(muteSel); if (b) b.click(); }
          })
        ]
      });
      this.voice = voice;
      this.color = HUES[voice.hue] || HUES.blue;
      this.level = 0;
      this.buf = null;
      this.isVoice = true;
    }

    static isMuted(id) {
      const b = document.querySelector(`.voice-mute-btn[data-voice-id="${id}"]`);
      return !!b && b.classList.contains('active');
    }

    measure() {
      const an = window.audioEngine && window.audioEngine.nodes && window.audioEngine.nodes.voiceAnalysers &&
        window.audioEngine.nodes.voiceAnalysers[this.voice.id];
      let rms = 0;
      if (an) {
        if (!this.buf || this.buf.length !== an.fftSize) this.buf = new Float32Array(an.fftSize);
        an.getFloatTimeDomainData(this.buf);
        let sum = 0;
        for (let i = 0; i < this.buf.length; i += 4) sum += this.buf[i] * this.buf[i];
        rms = Math.sqrt(sum / (this.buf.length / 4));
      }
      const target = Math.min(1, rms * 6);
      this.level = target > this.level ? target : this.level * 0.92 + target * 0.08;
    }

    onTap() {
      const b = document.querySelector(`.voice-pluck-btn[data-voice-id="${this.voice.id}"]`);
      if (b) b.click();
    }

    redraw() {
      this.measure();
      const ctx = this.ctx, W = this.canvas.width;
      ctx.clearRect(0, 0, W, this.canvas.height);
      const muted = VoiceToken.isMuted(this.voice.id);
      const hot = this.hovered.has('title') || this.grabbed;
      const color = muted ? '#6b6f76' : this.color;
      const cx = W / 2, cy = 160, r = 62 + this.level * 46;

      const glow = ctx.createRadialGradient(cx, cy, r * 0.2, cx, cy, r * 2.1);
      glow.addColorStop(0, color);
      glow.addColorStop(0.45, color + '66');
      glow.addColorStop(1, color + '00');
      ctx.fillStyle = glow;
      ctx.beginPath();
      ctx.arc(cx, cy, r * 2.1, 0, Math.PI * 2);
      ctx.fill();

      const core = ctx.createRadialGradient(cx - r * 0.3, cy - r * 0.35, r * 0.1, cx, cy, r);
      core.addColorStop(0, '#ffffff');
      core.addColorStop(0.35, color);
      core.addColorStop(1, '#14161a');
      ctx.fillStyle = core;
      ctx.beginPath();
      ctx.arc(cx, cy, r, 0, Math.PI * 2);
      ctx.fill();
      ctx.lineWidth = hot ? 6 : 3;
      ctx.strokeStyle = hot ? '#ffffff' : color;
      ctx.stroke();

      roundRect(ctx, 14, 288, W - 28, 84, 20);
      ctx.fillStyle = 'rgba(20, 22, 26, 0.88)';
      ctx.fill();
      ctx.lineWidth = 2;
      ctx.strokeStyle = hot ? C.primary : C.outline;
      ctx.stroke();
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      ctx.fillStyle = C.text;
      ctx.font = `600 26px ${FONT}`;
      ctx.fillText(this.voice.name, cx, 316, W - 44);
      ctx.fillStyle = C.muted;
      ctx.font = `500 18px ${FONT}`;
      ctx.fillText(hot ? 'tap: play · drag: move' : (this.voice.role || ''), cx, 348, W - 44);

      for (const w of this.widgets) {
        w.draw(ctx, { hover: this.hovered.has(w), active: this.active.has(w) });
      }
    }
  }

  window.EnsoXR = window.EnsoXR || {};
  Object.assign(window.EnsoXR, {
    PPM, TITLE_H, Pane, VoiceToken, Widget, Label, Slider, Button, XYPad, CanvasView, dispatch, $
  });
})();
