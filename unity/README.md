# Enso Soundscapes — Unity port (Unity 6, Steam Frame)

A C# port of the generative engine from the web version: the same voice
cycles, gate probabilities, phrases, chord progressions, keys and modes, and
the circle-of-fifths auto-cycler, with the six instruments as orbs you can
place around you in VR. Most of the web version's audio-sculpting controls
are gone; each track keeps its own sound settings.

## What you get in VR

- **Control panel** in front of you: Play/Stop, **Auto-cycle** (moves to the
  next track every 8 minutes, blending keys), the six **tracks**, and **Key** /
  **Mode** pickers to play any track in your own key. Grab the header to move it.
- **Six instrument orbs** in a ring 2 m around you. Each one's sound comes from
  where it is. Stereo instruments play from a left and a right source either
  side of the orb, so they keep their width. The reverb and echoes play around
  you as the room.
  - Tap an orb to play a note on it. Grab it to move it.
  - Under each orb: volume slider and Mute.
- **Moving things**: point and hold the trigger on a panel header or orb, then
  move. While holding, push the **thumbstick** forward to send it farther away,
  pull back to bring it closer. Layout is saved; **Reset layout** restores it.

## Setting up the project

You need **Unity 6** (6000.0 LTS or newer) from Unity Hub. For the standalone
Steam Frame build, also add the **Android Build Support** module (with OpenJDK
and Android SDK & NDK) to that Unity version in the Hub.

1. **Open the project.** In Unity Hub: **Add → Add project from disk**, pick this
   `unity` folder, and choose your Unity 6 version when asked. Unity creates
   the rest of the project files on first open. (Or create a new "3D" project
   and copy `Assets/Enso` into its `Assets` folder.)
2. **Check the Console** for errors. This code was written without a compiler,
   so if anything is red, copy the errors and send them to Claude.
3. **Run the setup menu:** **Enso → Configure Project**. It creates the Enso
   scene, the materials, and the Android settings (IL2CPP, ARM64, Android 10+),
   and selects Steam Audio if it's installed.
4. **Try it without a headset:** press **Play**. Left-click to use things,
   right-drag to look around, WASD to walk, and use the mouse wheel while
   dragging to push or pull. Press Play on the panel to start the music.

### Turn on VR (OpenXR)

5. **Edit → Project Settings → XR Plug-in Management → Install XR Plugin Management.**
6. On the **PC** tab (monitor icon), tick **OpenXR**. On the **Android** tab,
   tick **OpenXR** too.
7. Under **XR Plug-in Management → OpenXR**, on each tab, add these
   **Interaction Profiles**: *Valve Index Controller Profile*,
   *Oculus Touch Controller Profile*, *Khronos Simple Controller Profile*.
   Enso reads the controllers through Unity's generic XR input, so whichever
   profile the runtime uses will work.
8. Android tab only: under **OpenXR Feature Groups**, enable
   **Meta Quest Support**. The Frame runs the same APKs as Quest, so this gives
   the APK the right manifest. This is the least-tested step; if the APK won't
   start on the Frame, try the PC route first and report what happens.

### Play on the Frame from a PC (SteamVR) — easiest to start with

- Install SteamVR on the PC, connect the Frame, and make SteamVR the OpenXR
  runtime (SteamVR → Settings → OpenXR).
- Press **Play** in Unity: the scene runs in the headset straight from the
  Editor, which is the fastest way to tweak things.
- To build: **File → Build Profiles → Windows** (or Linux) → **Build**.

### Standalone APK on the Frame

- **File → Build Profiles → Android → Switch Platform**, then **Build**
  (makes `Enso.apk`).
- Copy the APK to the Frame and, in Desktop Mode, right-click it to install
  (SteamOS 0.5.6+), or use `adb install Enso.apk`.

## Better 3D audio: Steam Audio (recommended)

Out of the box, Unity pans and fades each orb by position, which works but
isn't true binaural sound. For HRTF, install **Steam Audio** (Valve, free):

1. Download `steamaudio_unity_*.unitypackage` from
   <https://github.com/ValveSoftware/steam-audio/releases> and import it
   (**Assets → Import Package → Custom Package**).
2. Run **Enso → Configure Project** again (it picks the Steam Audio
   spatializer), or set **Project Settings → Audio → Spatializer Plugin** to
   *Steam Audio Spatializer* yourself.

Enso turns on spatialization for its sources automatically when a spatializer
is selected. Headphones give the strongest effect.

## How the code is organized

| Folder | What's there |
|---|---|
| `Scripts/Core` | The music, as plain C# with no Unity dependency. `ProbabilityEngine` (voice cycles and dice rolls), `PhraseEngine` (piano phrases, chord progressions, key locking), `AutoCycler` (circle-of-fifths track changes), `Conductor` (tracks, play/stop, your key/mode), `EnsoData` (generated data). |
| `Scripts/Audio` | The synth, as plain C#. `SynthNotes` (pad, felt piano, DX7 bell, choir, tape loop, drone), `PianoBank`, `RoomFx` (tape delay, reverb, shimmer), `EnsoSynth` (mixing, envelopes, output channels). |
| `Scripts/Runtime` | Unity: `EnsoApp` (starts everything), `EnsoRig` (headset/controllers/mouse), `VoiceOrb`, `ControlPanel`, `Interaction`, `Ui3D`, `EnsoAudio`. |
| `Scripts/Editor` | `Enso → Configure Project` and the sample import settings. |
| `Resources/EnsoPiano` | Salamander Grand Piano samples (Ogg), the ones the web version uses. |
| `Tools` | Scripts that regenerate `EnsoData.cs` from the web version's JavaScript. |

`EnsoData.cs` is generated so the presets, scales, phrases and synth recipes
stay identical to the web version. To regenerate after changing the JS:

```bash
node unity/Tools/extract.js . /tmp/data.json
python3 unity/Tools/codegen.py /tmp/data.json unity/Assets/Enso/Scripts/Core/EnsoData.cs
```

## Faithful to the original, including one quirk

During auto-cycler blends (45 s every 8 minutes), the web version re-times the
release of every sounding note on every frame. The effect is that synth notes
starting mid-blend fade out almost immediately, and mostly piano rings through
the transition. The port does the same by default. To let notes play normally
during blends, untick **Faithful Transition Releases** on the *Enso* object
while playing, or set it in `EnsoApp.cs`.

Other differences from the web version:
- The reverb is a feedback-delay network tuned to the same decay and loudness
  as the web version's convolution reverb, because convolving 10–30 s impulses
  is too heavy for a headset.
- The master filter isn't ported, because every track has it switched off.
- Each orb's dry sound gets louder as you approach it and quieter as it moves
  away. The room sound stays the same everywhere.

## Credits

Original Enso Soundscapes by Bill Tribble. Piano samples: Salamander Grand
Piano V3 by Alexander Holm (CC BY 3.0).
