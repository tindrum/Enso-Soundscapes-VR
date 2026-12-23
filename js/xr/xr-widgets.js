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

  /** Live view of an existing page canvas (e.g. the loop-orbit visualizer). */
  class CanvasView extends Widget {
    constructor(rect, opts) {
      super(rect);
      this.sourceId = opts.sourceId;
    }
    draw(ctx) {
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
      const s = Math.min(this.w / src.width, this.h / src.height);
      const dw = src.width * s, dh = src.height * s;
      ctx.save();
      roundRect(ctx, this.x, this.y, this.w, this.h, 18);
      ctx.clip();
      ctx.drawImage(src, this.x + (this.w - dw) / 2, this.y + (this.h - dh) / 2, dw, dh);
      ctx.restore();
    }
  }

  class Pane {
    /**
     * @param {object} o
     *   id, title, width/height (meters), widgets [], titleWidgets [],
     *   live (redraw every frame), placement {angle (deg, + = right), distance (m), height (m)}
     */
    constructor(o) {
      this.id = o.id;
      this.title = o.title;
      this.width = o.width;
      this.height = o.height;
      this.widgets = o.widgets || [];
      this.live = !!o.live;
      this.placement = o.placement;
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

    /** Hit test in canvas pixels. Returns a widget, 'title', or null. */
    hit(px, py) {
      if (px < 0 || py < 0 || px > this.canvas.width || py > this.canvas.height) return null;
      for (const w of this.widgets) {
        if (w.interactive && w.contains(px, py)) return w;
      }
      if (py <= TITLE_H) return 'title';
      return null;
    }

    update() {
      const sig = [
        this.grabbed, this.hovered.has('title'),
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

      // grip dots
      ctx.fillStyle = this.hovered.has('title') || this.grabbed ? C.primary : C.muted;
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

      for (const w of this.widgets) {
        w.draw(ctx, { hover: this.hovered.has(w), active: this.active.has(w) });
      }
    }
  }

  window.EnsoXR = window.EnsoXR || {};
  Object.assign(window.EnsoXR, {
    PPM, TITLE_H, Pane, Widget, Label, Slider, Button, XYPad, CanvasView, dispatch
  });
})();
