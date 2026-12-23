# Enso Soundscapes

> Generative ambient soundscapes and probabilistic tape-loop studio.

[![Live App](https://img.shields.io/badge/Live%20App-GitHub%20Pages-4caf50?style=for-the-badge)](https://billtribble.github.io/Enso-Soundscapes/)

**[Open Enso Soundscapes](https://billtribble.github.io/Enso-Soundscapes/)**

---

## Overview

**Enso Soundscapes** is a pure browser-based generative music environment inspired by Brian Eno's pioneering ambient tape-loop works, generative systems (*Music for Airports*, *Thursday Afternoon*), and aleatoric composition techniques.

Built with Web Audio API, Web Workers, Canvas, and progressive web app capabilities, it runs entirely client-side with zero external dependencies.

## Key Features

- **6 Generative Voices**: Independent synth and sampled voices with individual loop cycle times, drift, filters, and octave movement.
- **Felt Piano Sampler**: Chromatically mapped multi-sampled acoustic piano (Salamander Grand Piano) played with generative phrasing algorithms and harmonic key-lock.
- **Probabilistic Phrasing Engine**: Non-repeating melodic motifs, chord progressions, completion gates, and octave-shift chance parameters.
- **Whole-Mix Master Chain**: Long-tail shimmer reverb, analog-style tape delay with wow and flutter, resonance filter sweeping, and circadian mood modes.
- **Rotary Dials & Mixer View**: Tactile studio controls for fine-grained voice balance, individual track EQ/resonance, and envelopes.
- **Visualizer & Aurora**: Real-time multi-band spectrum analyser and orbital phase canvas reflecting active loop cycles.
- **Patch Management**: Built-in factory presets, custom user patch creation, export/import, and offline storage.
- **Offline PWA**: Full Service Worker caching and Web App Manifest for mobile and desktop standalone playback.

## Getting Started

Visit the live app at **[billtribble.github.io/Enso-Soundscapes](https://billtribble.github.io/Enso-Soundscapes/)**.

### Local Development

Enso Soundscapes includes a lightweight Python development server with persistence endpoints:

```bash
python3 server.py
# Open http://localhost:8094/ in your browser
```

## WebXR floating panes (Steam Frame)

The studio's cards can float around you as WebXR panes. On a headset with
WebXR (Steam Frame: SteamOS 0.5+, Chromium 157+), a **VR** button appears in
the top bar, plus **Passthrough** where mixed reality is supported. WebXR needs
a secure origin, and `http://localhost` counts, so run it with `launch.sh` /
`server.py`.

In VR:
- Point a controller (or your hand) and pull the trigger (or pinch) to use a control.
- Grab a pane by its **title bar** to move it. Your layout is saved between sessions.
- **Transport** pane: Play/Stop, **Reset layout** (re-centers everything where you're looking), **Exit VR**.

Current panes: Loop orbits & spectrum field (live visualizer), Master filter
(power, filter type, XY pad, cutoff/resonance/LFO), Transport.

**Desktop preview (no headset):** open `http://localhost:8094/?xr=preview`.
Left-drag uses controls and moves panes, right-drag looks around, Esc closes.

### How it works

Everything is plain WebGL2 with no libraries, in `js/xr/`:

| File | Role |
|---|---|
| `xr-raf-bridge.js` | Loaded first. Keeps page animation loops running from the XR frame loop. |
| `xr-core.js` | Matrix math and a tiny renderer (textured panes, rays, floor grid). |
| `xr-widgets.js` | `Pane`, `Slider`, `Button`, `XYPad`, `CanvasView`, `Label`. |
| `xr-panes.js` | **Pane definitions — edit this to add panes.** |
| `xr-app.js` | Session start/stop, pointing and grabbing, layout storage, desktop preview. |

The VR widgets don't touch the audio engine. Each one mirrors an existing DOM
control by id: it reads the control's value every frame and writes changes by
setting the `<input>` value and dispatching `input` (as
`app.js#setSliderAndDispatch` does), or by clicking the DOM button. The 2D page
and the VR panes always stay in sync, presets and the auto-cycler show up in VR,
and adding a pane means laying out widgets in `xr-panes.js` and pointing them at
control ids (1000 canvas px = 1 meter).

## License

MIT
