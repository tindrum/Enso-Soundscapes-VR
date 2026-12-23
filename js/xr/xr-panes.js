/**
 * Enso Soundscapes — WebXR pane definitions
 *
 * Each pane mirrors one card of the 2D studio. To add a pane, copy one of the
 * definitions below: give it a placement around the listener, lay out widgets
 * in canvas pixels (1000 px = 1 meter), and point each widget at the id of the
 * DOM control it should mirror. Below the title bar (72 px) is free space.
 *
 * placement.angle: degrees around you, 0 = straight ahead, + = to the right.
 * collapsed: true -> starts as just its title bar; tap the title to open it.
 */
(function () {
  'use strict';
  const X = window.EnsoXR;
  const $ = (id) => document.getElementById(id);
  const pressed = (id) => { const el = $(id); return !!el && el.getAttribute('aria-pressed') === 'true'; };
  const click = (el) => { if (el) el.click(); };

  /** Two columns of sliders starting at y; returns widgets. */
  function sliderGrid(defs, { x = 24, y = 92, colW = 0, gap = 24, rowH = 114, width }) {
    const w = colW || (width - x * 2 - gap) / 2;
    return defs.map((d, i) => new X.Slider(
      { x: x + (i % 2) * (w + gap), y: y + Math.floor(i / 2) * rowH, w, h: 104 },
      d
    ));
  }

  function shortPresetName(name) {
    const m = /\(([^)]+)\)\s*$/.exec(name || '');
    return m ? m[1] : (name || '');
  }

  X.createPanes = function createPanes(actions) {
    const transport = new X.Pane({
      id: 'transport',
      title: 'Transport',
      width: 0.5,
      height: 0.34,
      collapsible: false,
      placement: { angle: -48, distance: 1.1, height: 1.15 },
      widgets: [
        new X.Button({ x: 24, y: 96, w: 452, h: 110 }, {
          label: () => (pressed('btn-play-toggle') ? 'Stop' : 'Play'),
          size: 40,
          isActive: () => pressed('btn-play-toggle'),
          onPress: () => click($('btn-play-toggle'))
        }),
        new X.Button({ x: 24, y: 230, w: 218, h: 76 }, {
          label: 'Reset layout',
          onPress: actions.resetLayout
        }),
        new X.Button({ x: 258, y: 230, w: 218, h: 76 }, {
          label: () => actions.exitLabel(),
          onPress: actions.exit
        })
      ]
    });

    const orbits = new X.Pane({
      id: 'orbits',
      title: 'Loop orbits · click to plant a bloom',
      width: 1.2,
      height: 0.8,
      live: true, // the visualizer animates, so re-upload every frame
      collapsed: true,
      placement: { angle: 0, distance: 1.6, height: 1.55 },
      widgets: [
        new X.CanvasView({ x: 16, y: 86, w: 1168, h: 698 }, { sourceId: 'soundscape-canvas', forwardPointer: true })
      ]
    });

    const filterTypes = [['lowpass', 'Lowpass'], ['bandpass', 'Bandpass'], ['highpass', 'Highpass'], ['notch', 'Notch']];
    const typeButton = (type) => document.querySelector(`.m3-pill-tab[data-filter-type="${type}"]`);
    const masterFilter = new X.Pane({
      id: 'master-filter',
      title: 'Master filter',
      width: 0.8,
      height: 0.56,
      collapsed: true,
      placement: { angle: 40, distance: 1.3, height: 1.45 },
      widgets: [
        new X.Button({ x: 24, y: 92, w: 130, h: 64 }, {
          label: () => (pressed('btn-master-filter-power') ? 'On' : 'Off'),
          isActive: () => pressed('btn-master-filter-power'),
          onPress: () => click($('btn-master-filter-power'))
        }),
        ...filterTypes.map(([type, label], i) => new X.Button(
          { x: 172 + i * 152, y: 92, w: 140, h: 64 },
          {
            label,
            size: 24,
            isActive: () => { const b = typeButton(type); return !!b && b.classList.contains('active'); },
            onPress: () => click(typeButton(type))
          }
        )),
        new X.XYPad({ x: 24, y: 182, w: 340, h: 350 }, {
          xId: 'filter-cutoff', xLog: true, xLabel: 'Cutoff',
          yId: 'filter-resonance', yLabel: 'Resonance'
        }),
        new X.Slider({ x: 388, y: 182, w: 392, h: 110 }, { inputId: 'filter-cutoff', label: 'Cutoff', log: true }),
        new X.Slider({ x: 388, y: 302, w: 392, h: 110 }, { inputId: 'filter-resonance', label: 'Resonance (Q)' }),
        new X.Slider({ x: 388, y: 422, w: 392, h: 110 }, { inputId: 'filter-drift', label: 'LFO breathing' })
      ]
    });

    const space = new X.Pane({
      id: 'space',
      title: 'Reverb & tape delay',
      width: 0.9,
      height: 0.58,
      collapsed: true,
      placement: { angle: 84, distance: 1.4, height: 1.45 },
      widgets: sliderGrid([
        { inputId: 'reverb-mix', label: 'Reverb mix' },
        { inputId: 'delay-mix', label: 'Delay mix' },
        { inputId: 'reverb-shimmer', label: 'Shimmer (+12)' },
        { inputId: 'delay-time', label: 'Delay time' },
        { inputId: 'reverb-decay', label: 'Decay' },
        { inputId: 'delay-feedback', label: 'Feedback' },
        { inputId: 'reverb-damping', label: 'Damping' },
        { inputId: 'delay-wow', label: 'Wow & flutter' }
      ], { width: 900 })
    });

    const envelope = new X.Pane({
      id: 'envelope',
      title: 'Whole-mix envelope',
      width: 0.8,
      height: 0.56,
      collapsed: true,
      placement: { angle: 128, distance: 1.4, height: 1.45 },
      widgets: [
        new X.CanvasView({ x: 24, y: 86, w: 752, h: 200 }, { sourceId: 'envelope-canvas' }),
        ...sliderGrid([
          { inputId: 'global-attack', label: 'Attack' },
          { inputId: 'global-release', label: 'Release' },
          { inputId: 'global-sustain', label: 'Hold plateau' },
          { inputId: 'master-volume', label: 'Master level' }
        ], { width: 800, y: 304 })
      ]
    });

    // One row per voice: volume slider + mute.
    const voiceList = (window.ENO_DATA && window.ENO_DATA.VOICES) || [];
    const voices = new X.Pane({
      id: 'voices',
      title: 'Voices',
      width: 0.8,
      height: Math.max(0.2, (90 + voiceList.length * 100 + 10) / 1000),
      collapsed: true,
      placement: { angle: -92, distance: 1.35, height: 1.45 },
      widgets: voiceList.flatMap((v, i) => {
        const muteBtn = () => document.querySelector(`.voice-mute-btn[data-voice-id="${v.id}"]`);
        return [
          new X.Slider({ x: 24, y: 88 + i * 100, w: 600, h: 96 }, { inputId: `voice-gain-${v.id}`, label: v.name }),
          new X.Button({ x: 642, y: 112 + i * 100, w: 134, h: 60 }, {
            label: () => (muteBtn() && muteBtn().classList.contains('active') ? 'Muted' : 'Mute'),
            size: 22,
            isActive: () => !!muteBtn() && muteBtn().classList.contains('active'),
            onPress: () => click(muteBtn())
          })
        ];
      })
    });

    // Tracks (presets). Buttons are looked up by id each time because the page re-renders them.
    const presetIds = Array.from(document.querySelectorAll('#preset-buttons-container [data-preset-id]'))
      .map((b) => b.dataset.presetId);
    const presetBtn = (id) => document.querySelector(`#preset-buttons-container [data-preset-id="${CSS.escape(id)}"]`);
    const presetLabel = (id) => {
      const b = presetBtn(id);
      const span = b && b.querySelector('span');
      return shortPresetName(span ? span.textContent : id);
    };
    const tracks = new X.Pane({
      id: 'tracks',
      title: 'Tracks',
      width: 0.8,
      height: Math.max(0.2, (92 + Math.ceil(presetIds.length / 2) * 84 + 16) / 1000),
      collapsed: true,
      placement: { angle: -138, distance: 1.4, height: 1.45 },
      widgets: presetIds.map((id, i) => new X.Button(
        { x: 24 + (i % 2) * 382, y: 92 + Math.floor(i / 2) * 84, w: 370, h: 70 },
        {
          label: () => presetLabel(id),
          size: 24,
          isActive: () => { const b = presetBtn(id); return !!b && b.classList.contains('active'); },
          onPress: () => click(presetBtn(id))
        }
      ))
    });

    // The six instruments as orbs on a ring around you. Their sound comes from where they are.
    const ringAngles = [-150, -90, -30, 30, 90, 150];
    const tokens = voiceList.slice(0, 6).map((v, i) => {
      const t = new X.VoiceToken(
        { id: v.id, name: v.name, role: v.role, hue: v.badgeHue },
        { angle: ringAngles[i], distance: 2.0, height: 1.0 }
      );
      t.spread = 0.2 + (v.panSpread || 0.3) * 0.5; // half-width of the stereo pair, meters
      return t;
    });

    return [orbits, masterFilter, space, envelope, voices, tracks, transport, ...tokens];
  };
})();
