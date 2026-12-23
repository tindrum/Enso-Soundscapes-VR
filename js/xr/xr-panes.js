/**
 * Enso Soundscapes — WebXR pane definitions
 *
 * Each pane mirrors one card of the 2D studio. To add a pane, copy one of the
 * definitions below: give it a placement around the listener, lay out widgets
 * in canvas pixels (1000 px = 1 meter), and point each widget at the id of the
 * DOM control it should mirror. Below the title bar (72 px) is free space.
 *
 * placement.angle: degrees around you, 0 = straight ahead, + = to the right.
 */
(function () {
  'use strict';
  const X = window.EnsoXR;
  const $ = (id) => document.getElementById(id);
  const pressed = (id) => { const el = $(id); return !!el && el.getAttribute('aria-pressed') === 'true'; };
  const click = (el) => { if (el) el.click(); };

  X.createPanes = function createPanes(actions) {
    const transport = new X.Pane({
      id: 'transport',
      title: 'Transport',
      width: 0.5,
      height: 0.34,
      placement: { angle: -42, distance: 1.15, height: 1.2 },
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
      title: 'Loop orbits & spectrum field',
      width: 1.2,
      height: 0.8,
      live: true, // the visualizer animates, so re-upload every frame
      placement: { angle: 0, distance: 1.5, height: 1.5 },
      widgets: [
        new X.CanvasView({ x: 16, y: 86, w: 1168, h: 698 }, { sourceId: 'soundscape-canvas' })
      ]
    });

    const filterTypes = [
      ['lowpass', 'Lowpass'],
      ['bandpass', 'Bandpass'],
      ['highpass', 'Highpass'],
      ['notch', 'Notch']
    ];
    const typeButton = (type) => document.querySelector(`.m3-pill-tab[data-filter-type="${type}"]`);

    const masterFilter = new X.Pane({
      id: 'master-filter',
      title: 'Master filter',
      width: 0.8,
      height: 0.56,
      placement: { angle: 40, distance: 1.2, height: 1.3 },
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

    return [orbits, masterFilter, transport];
  };
})();
