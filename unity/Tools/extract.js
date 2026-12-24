// Load the web app's data modules in a stub browser context and dump their tables as JSON.
const fs = require('fs'), vm = require('vm'), path = require('path');
const root = process.argv[2];
const noop = () => {};
const el = null;
const ctx = {
  console, Math, Date, JSON, Number, String, Array, Object, Set, Map, Promise, setTimeout, clearTimeout,
  document: { getElementById: () => el, querySelectorAll: () => [], querySelector: () => el, addEventListener: noop, hidden: false },
  localStorage: { getItem: () => null, setItem: noop },
  location: { hash: '', protocol: 'http:' },
  performance: { now: () => 0 }
};
ctx.window = ctx;
vm.createContext(ctx);
for (const f of ['presets.js', 'track-styles.js', 'phrase-engine.js']) {
  vm.runInContext(fs.readFileSync(path.join(root, 'js', f), 'utf8') + `\n;window.__PE = (typeof PhraseEngine !== 'undefined') ? PhraseEngine : window.__PE;`, ctx, { filename: f });
}
const pe = new ctx.__PE(null, null);
const out = {
  NOTE_NAMES: ['C', 'Db', 'D', 'Eb', 'E', 'F', 'F#', 'G', 'Ab', 'A', 'Bb', 'B'],
  CIRCLE_OF_FIFTHS_ORDER: ctx.ENO_DATA.CIRCLE_OF_FIFTHS_ORDER,
  SCALES: ctx.ENO_DATA.SCALES,
  VOICES: ctx.ENO_DATA.VOICES,
  CIRCADIAN_MODES: ctx.ENO_DATA.CIRCADIAN_MODES,
  PRESETS: ctx.ENO_DATA.PRESETS,
  TRACK_PATTERNS: pe.TRACK_PATTERNS,
  TRACK_STYLES: ctx.EnsoTrackStyles.TRACK_STYLE_PROFILES
};
fs.writeFileSync(process.argv[3], JSON.stringify(out, null, 1));
console.log('scales', Object.keys(out.SCALES).length, 'presets', Object.keys(out.PRESETS).length,
  'patterns', Object.keys(out.TRACK_PATTERNS).length, 'styles', Object.keys(out.TRACK_STYLES).length);
