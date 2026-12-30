# Design notes

For whoever builds on Enso next, including Daniel in a year and Claude with an empty memory. These notes say **why** each part is the way it is, whose decision that was,
and what goes wrong when you change it.

What isn't repeated here:

- How the app is played: the players' guide, above all [Easy to forget](../docs/easy-to-forget.md) and the [glossary](../docs/glossary.md).
- Every control: [CONTROLS.md](CONTROLS.md). Setting up, building, painting and editing models: [README.md](README.md).
- Flashing: [HEALTH-AND-SAFETY.md](HEALTH-AND-SAFETY.md).
- One part of the app has its notes in [SPOILERS-AHEAD.md](SPOILERS-AHEAD.md) instead. **Read its builder's notes before you change code in `Scripts/Runtime`,** because
  several shared classes have hooks for it.

Written 2026-12-28, at pull request #85 and brought up to #90, from the project's working notes and checked against the code. Where the two disagree later, the code is right.

**How to read them.** *Daniel's rules* were asked for, so check with Daniel before you change them. *Claude's choices* filled a gap and nobody
asked for them, so change them freely. *Tune* names the numbers to turn. File names are in `Assets/Enso/Scripts/Runtime` unless a folder is given;
shaders (`.shader`, `.cginc`) are in `Assets/Enso/Resources`.

## Contents

- [What has been tried on the headset](#what-has-been-tried-on-the-headset)
- [Rules for the whole app](#rules-for-the-whole-app)
- [Traps for the whole app](#traps-for-the-whole-app)
- [Music and track changes](#music-and-track-changes)
- [Sound and volume](#sound-and-volume)
- [Sound orbs: playing](#sound-orbs-playing)
- [Sound orbs: octave and volume](#sound-orbs-octave-and-volume)
- [Sound orbs: turning and facing](#sound-orbs-turning-and-facing)
- [Sound orbs: stacks](#sound-orbs-stacks)
- [Tempo orbs](#tempo-orbs)
- [The menu on a tempo orb](#the-menu-on-a-tempo-orb)
- [Belts and auroras](#belts-and-auroras)
- [Sun, Planet X and the energy beams](#sun-planet-x-and-the-energy-beams)
- [Volcanoes and the omega](#volcanoes-and-the-omega)
- [Panels and hatches](#panels-and-hatches)
- [The monolith](#the-monolith)
- [The moon](#the-moon)
- [Moonbase Alpha](#moonbase-alpha)
- [Moving around](#moving-around)
- [Controllers, real room, starting and quitting](#controllers-real-room-starting-and-quitting)
- [Photosensitive safe](#photosensitive-safe)
- [What is saved](#what-is-saved)
- [Working without Unity](#working-without-unity)

## What has been tried on the headset

Most changes were compiled and drawn outside Unity, merged, and then tried by Daniel in a later build. This is what Daniel has reported from the Steam Frame:

| Build | Reported |
|---|---|
| #12 and nearby | The real room works. Teleporting feels about right |
| #30 | Trigger, grip and bumper each do their own job on both hands. The monolith is well liked |
| #35 | Notes sound at once when you play them, with no crackles |
| #61 | "Looked good". This is v1.0a, commit `2b0ae95` |
| #71 | Snapping, and sweeps that skip neighboring notes, are well liked. Asked for the changes in #77 to #79 |

**Nothing after #71 has been reported on the headset yet.** That is: Reset layout on the control panel (#74), three craters (#75), the horizon turning the other way (#77),
panels and sound orbs starting at the city's edge (#78), beams that a planet pushes apart (#79), and calmer notes on the sound orbs (#88). A few older things have also never been commented on. They are named under *Not tried* below.
"Not tried" means that no report is known, not that it is broken.

## Rules for the whole app

**Daniel's rules**

- What matters most is the music: the pacing and spacing of notes, the phrases and chord progressions, and the keys and modes. The pictures follow the music and never delay it.
- Keep controls simple. The original's audio-sculpting controls were left out on purpose.
- **Each button has one job.** The trigger works buttons and plays notes. The grip only moves things. The bumper works settings: a sound orb's octave and volume, a tempo orb's menu, hiding a panel.
  One button for both playing and settings was tried on the sound orbs and was "not a good experience".
- The one exception is the dial, slider and switch on the sides of the sound orbs, which use the trigger. While something is held, thumbsticks belong to it.
- A pointer that first meets a sound orb reaches only sound orbs, however many are behind it.
- Players should learn to improvise by watching: show what the music plays, more quietly than what the player plays.
- Anything a player might want to redecorate should be an ordinary file or Unity object: pictures, Blender models, text, panels.
- Every build shows its pull request number on the app's Steam poster.
- When a control changes, `CONTROLS.md` and `docs/` change in the same pull request.

**Claude's choices:** no lighting by Unity, except to match placed models. Nearly everything is made from code when the app starts, so the scene holds little.
`Scripts/Core` and `Scripts/Audio` know nothing about Unity, so the music can be tested alone.

**Where to start reading:** `EnsoApp.cs` starts everything. `Interaction.cs` holds the pointer and the small interfaces that things implement to be pointed at:

| Interface | Means |
|---|---|
| `IPointerTarget` | The trigger |
| `IGrippable` | The grip |
| `ISwitchable`, `ISwitchHold` | The bumper: a click, or a hold with a drag |
| `IPlayThrough` | The trigger goes on through it to what is behind |
| `IStickTarget` | It takes the thumbstick, so you don't move |

## Traps for the whole app

- **Never commit a `.meta` file for a texture that holds only a guid.** Unity filled them in as cube maps, and every picture was blank. Let Unity make them.
- **Builds leave out Unity component types that no script names.** `CreatePrimitive` then makes a sphere without a collider, though it works in the Editor. Name the type in code, such as `SphereCollider`.
- **Shaders are found through `Resources`,** or they are left out of builds.
- **Unity makes `Color` properties linear.** Call `ToScreen(_Color.rgb)` on them before anything that ends in `FromScreen`. Forgetting it made the sun too red and too dark.
- **Blender faces must point outward,** or Unity shows the model inside out. FBX files arrive facing backward, so `MoonBase.cs` and `InstrumentBody.cs` turn them by 180 degrees.
- **The app finds parts of models by name.** Most go by *material* name, and moving parts and hatches by *object* name. Renaming one in Blender makes it disappear without an error.
- **Buttons call methods of a component, never lambdas:** `Ui3D.Button(...).Calls(Method)`. Otherwise the Inspector can't show what they do.
- **Layer 30 is taken.** The camera that photographs a panel before it breaks up draws only that layer.
- **Two files that must agree:** `PlanetShatter.cs` and the cells in `OrbSurface.cginc`; `Monolith.cs` and the times in `Monolith.cginc`; `MostBank` in `VoiceOrb.cs` and `Instrument.cginc`;
  `BeamThreads.cs` with `EnsoBeamThreads.shader` and `MostNets` in `Energy.cginc`.
- **Leave "Valve Utils feature group" unticked** in XR Plug-in Management. `Editor/EnsoOpenXRFeatures.cs` switches on the features Enso needs, one by one.
- **Merge with ordinary merge commits.** `Editor/AppIconStamp.cs` reads the poster's number from them.
- **Credits go in two places:** `AboutPanel.cs` and `CREDITS.md`.
- **Files that belong to Daniel once edited.** Never regenerate them: `Models/*.blend`, `moon-color-base.png`, `moon-color-land.png`, `moon-craters-normal.png`, `moonbase-color.png` and `monolith-guide.txt`.
- `Core/EnsoData.cs` is the opposite: it is generated from the web version, so don't edit it by hand. See the README.

## Music and track changes

**What it does.** Six instruments each run on their own loop. Each time one comes round, it rolls dice to play or rest. Every eight minutes the track blends into another. This is ported from the web version.

**Daniel's rules.** Start on a random track, and move to a random one, not the next in line. The control panel says which is next. More tempo orbs mean more turns to play, at the same speed.

**Claude's choices.** Never the same track twice in a row, though it may go straight back to the one before. The next track is picked once and kept, so that "Next" on the panel is true.

**Files.** `Core/Conductor.cs` (tracks, play and stop, your own key), `Core/ProbabilityEngine.cs` (dice), `Core/VoiceOrbit.cs` (when each turn comes), `Core/PhraseEngine.cs` (piano phrases, chords), `Core/AutoCycler.cs`, `Core/Theory.cs`.

**Tune.** `TransitionMinutes` in `AutoCycler.cs`. The tracks themselves are in the generated `EnsoData.cs`.

**Traps.** `VoiceOrbit` times both the music and the planets. A change made there for the looks changes the music too. Synth notes fade early during a blend on purpose: see "one quirk" in the README.

**Not tried.** Any two tracks share at least five notes, so every random pair should blend, but nobody has listened to them all.

## Sound and volume

**What it does.** The synth makes 14 channels: a left and right for each instrument, which play from its sound orb, and a left and right for the room's echo, which are the same everywhere. A master volume comes last.

**Daniel's rules.** Every instrument starts at a third of full volume, because the app was too loud at launch. A master volume slider, with a "Muted" checkbox beside it.

**Claude's choices.** The slider starts at 71%, which leaves the sound as it was, and its top is 6 dB louder. The level is kept between runs, but the app never starts muted. Moving the slider doesn't unmute.

**Files.** `Audio/EnsoSynth.cs`, `Audio/SynthNotes.cs`, `Audio/RoomFx.cs`, `EnsoAudio.cs` (`MasterBus`, `SynthChannel`).

**Tune.** `StartVolume` in `EnsoSynth.cs`, `LoudestGain` in `EnsoAudio.cs`, `Rolloff` there for how sound fades with distance.

**Traps.** Unity fills streaming audio clips about half a second ahead, which made notes late. `SynthChannel` gets round it with a clip of ones that `OnAudioFilterRead` multiplies. Don't go back to a streaming clip.

**Known problem.** Daniel doesn't hear the sound coming from the orbs' directions. That was put off until after 1.0. The README's section on Steam Audio is where to start.

## Sound orbs: playing

**What it does.** The trigger plays the notes around the ring, from the front and the back, through every sound orb in line. The ring shows all 12 notes or only those in the key.

**Daniel's rules**

- With 12 notes, C is at 12 o'clock, E♭ at 9, F♯ at 6 and A at 3. In key, the notes go round the circle of fifths. A choice between the two must stay.
- Each note keeps its color, from red for C to violet for B, at every octave: darker when low, whiter when high.
- What you play is bright. What the music plays is subtler.
- The notes look like light gel, mostly see-through. The body looks like a metal instrument, not a planet.
- Drag to play many. One pull never plays two neighbors on the same orb, so sweeps sound sweeter. Different orbs don't affect each other.
- A drag that begins on nothing may sweep onto an orb and play. One that begins on a button may not.
- No note names on the back.

**Claude's choices.** At most about 22 notes a second. The rule about neighbors is forgotten 0.3 seconds after you leave the notes. The octave you choose moves only the notes you play, not the music's.
A pull that cancels a teleport or closes a menu doesn't play.

**Files.** `VoiceOrb.cs` (most of it), `Core/Strum.cs` (neighbors), `InstrumentBody.cs` (loads the model), `Instrument.cginc` (look), `Models/sound-orb.blend`.

**Tune.** `NoteGap` in `VoiceOrb.cs`, `Forget` in `Strum.cs`, `Darkest` and `Lightest` in `VoiceOrb.cs`.

**Traps.** The class is `VoiceOrb`, not "sound orb". The model's parts go by material name: Core, Metal, Plates, Wall, Back, Snap ring. `sound-orb.fbx` is looked up by that name in three places:
`InstrumentBody.cs`, `Editor/SoundOrbImport.cs` and the export script inside the Blender file.

## Sound orbs: octave and volume

**What it does.** There are two ways. The bumper works anywhere on the orb: sideways for octave, up and down for volume, a click for all 12 notes or the key. The dial and slider on the sides use the trigger. The core shows both, like the artificial horizon in an airplane.

**Daniel's rules**

- Left is lower and right is higher, as on a piano, in both note views.
- The horizon: more ground is louder, more sky is quieter. A deeper octave turns it counterclockwise, so that its black line leans left. This was reversed once (#77), so don't turn it back.
- "Missed click": if a bumper press was neither a clear click nor a clear drag, the core goes see-through and nothing changes.
- "Orb control" on the System panel can allow slanted drags that change both.
- Side controls: octave dial on the left, volume slider on the right, both reachable in a stack. A switch under a blue flip-up cover picks FOLLOW or LOCAL.
- An orb that follows uses the front orb's volume and octave, and its own dial and slider stand still. Undocked, every orb is local. Blue light means that it uses its own settings.
- Docking never moves the switch.

**Claude's choices.** A click is under 0.3 seconds and 10 cm. A drag must be within 30 degrees of level or upright, or 5 degrees when slanted drags are on. The horizon banks 60 degrees at the ends. The words FOLLOW and LOCAL, which Daniel approved.
Working a follower's dial is silent and sets what it goes back to.

**Files.** `Core/CoreGesture.cs` (bumper), `OrbControls.cs` (sides), `Core/OrbSettings.cs` (whose settings count), `Control.cginc`.

**Tune.** All of `CoreGesture.cs`; `FullTurn`, `FullVolume` and `DialSpeed` in `VoiceOrb.cs`; `SliderSeconds` in `OrbControls.cs`.

**Traps.** The side controls go by *object* name in Blender: Octave knob, Volume slider, Volume slot, Switch lever, Switch cover, Octave panel, Volume panel.

**Not tried.** The horizon's new direction (#77).

## Sound orbs: turning and facing

**What it does.** A sound orb either keeps facing you ("sunflower mode", Daniel's name) or keeps the angle you gave it ("posed mode"). Tilting it with the other hand's stick poses it. Pressing that stick makes it face you again.

**Daniel's rules.** No limit on turning. The gripping hand's stick moves the orb nearer or farther, and rolls it on its own axis through the middle of the ring. The direction of a roll is fixed when you grip and holds until you let go, because it used to reverse halfway.
The grip works anywhere on the orb, notes included.

**Claude's choices.** Pressing the stick to face you. No steeper than 75 degrees when facing you. Within 10 degrees of lying flat, "up" means away from you.

**Files.** `VoiceOrb.cs` (`Tilted`, `FaceYou`, `FaceLike`), `Core/StickAim.cs`.

**Tune.** `TiltSpeed`, `ReturnSpeed`, `SteepestFacing` and `FlatWithin` in `VoiceOrb.cs`.

**Trap.** The app never says which mode an orb is in, so players forget. Daniel wants gold metal for sunflower and platinum for posed in version 1.1.

## Sound orbs: stacks

**What it does.** Sound orbs snap together front to back and then move and turn as one. A quick yank takes one out.

**Daniel's rules**

- Only the same kind snaps: 12 notes with 12 notes, key with key. They line up by the nearest whole note, and ties go counterclockwise.
- Faces that point different ways don't snap. Nothing gets flung round.
- One orb can't be inside another. A held orb turns to lie parallel with one that it nears. With one in each hand, the right one follows the left one.
- Snap rings: when two orbs are near, the edges that will meet pulse, each in its own orb's color. Gold means that they will snap. A flash means joined. They show only around snapping.
- On joining, the side controls slide round the rim to line up, by the shortest way. A single orb adapts to a stack, and a held group to the other group. If both are held, the front one adapts.
- In a stack, the stack's rules win over an orb's own for as long as it is there.

**Claude's choices.** Snapping starts 9 cm from the place and holds up to 13 cm; the pulse starts at 30 cm. Turning parallel is complete at 10 cm. The yank is 13 cm in 0.11 seconds from where the hand last rested. A bumper click switches the whole stack.
Opposite faces turn parallel but don't snap. An orb taken out keeps its controls where they are. The glow is a soft tube, not a screen effect, because that is cheap on the headset.

**Files.** `OrbStack.cs`, `OrbSolid.cs`, `SnapRing.cs`, `Core/SnapLight.cs`, `Core/PullGesture.cs`, `Core/ControlTurn.cs`.

**Tune.** `SnapNear`, `SnapKeep`, `Close`, `Parallel` and `Spacing` at the top of `OrbStack.cs`; all of `PullGesture.cs`; `PulseSeconds` in `SnapLight.cs`.

**Trap.** The yank is measured from the hand's last resting point, not from where the grip began. An earlier version did the latter and only worked right after grabbing.

## Tempo orbs

**What it does.** Planets go round six rings, one ring for each instrument, the fastest in the middle. When one reaches the energy beams it explodes, and that instrument rolls its dice. If it rests, the planet crumbles to gray. You can hold a planet back or push it on, and the notes really do come later or sooner.

**Daniel's rules**

- Small planets inside and giants outside, as in the solar system, with a wide gap for an asteroid belt that doesn't exist yet.
- Planets swell and brighten near the line, break along the seams of their surface, and return about 30 degrees farther round.
- A planet slows down at the beams but doesn't stop, and its pieces don't speed up again.
- The rings start 2.5 m up in every run. The height is never saved.
- Ring 3 stays at 3.24 m, or its planets cut through the monolith.
- The planets behind a held one wait at a distance.

**Claude's choices.** The line starts 45 degrees to the right, because the control panel hid it straight ahead. A planet pushed over the line rolls the dice. Dragging back herds the ones behind. You can't pass the one in front.
A planet slows to 40% of its speed. Giants grow less at the line, to stay clear of heads.

**Files.** `OrbitArray.cs` (layout and movement; the numbers are at the top of `OrbitModel`), `TempoOrb.cs` (the grip), `PlanetShatter.cs`, `Core/VoiceOrbit.cs`, `EnsoOrb.shader`, `OrbSurface.cginc`, `Shards.cginc`.

**Tune.** `RingRadii`, `PlanetWidths`, `PlanetsPerRing`, `SlowTo`, `PressAtLine`, `StartHeight` and `BeltGap` in `OrbitArray.cs`.

**Traps**

- Slowing down is only a picture. `PlaceOf` bends where a planet is drawn, and `VoiceOrbit` keeps the time. An error there once shot a held planet all the way round, while the music was right.
- Neighboring outer rings need different numbers of planets, or they all pass each other at the same moment and every belt lights up.
- `OrbitModel.Fill` must call `OrbShadows.Add` once for each visible planet in each frame.

## The menu on a tempo orb

**What it does.** The bumper opens a round menu: Add an orb, Space evenly, Delete an orb, Reset orb count.

**Daniel's rules**

- It stays in place, faces you, and folds the belts away. It looks like a simple round space station.
- Drag through a slice to stretch it; it acts at the limit. Pointing away cancels.
- No Cancel slice. Point at the middle, a faint black hole like the one in the film, and it swallows the menu.
- "There is NO undo!"
- A new orb appears where the menu was opened, and bumps its neighbors aside. Delete takes the orb behind that place, with the opposite of the forming animation, not an explosion.

**Claude's choices.** A slice acts at 2.3 times its size. The middle cancels after 0.45 seconds. The menu closes by itself after 15 seconds. One to eight orbs on a ring. The orb that would go lights up while you point at Delete. The trigger works on the slices too.

**Files.** `OrbitMenu.cs` (takes any list of items, so it can be used elsewhere), `OrbitMenu.cginc`, `Funnel.cginc`. Adding, removing and bumping are in `Core/VoiceOrbit.cs`.

**Tune.** `Limit`, `Seconds`, `ForgottenSeconds` in `OrbitMenu.cs`; `MaxPlanets` through `VoiceOrbit.Most`.

**Trap.** `OrbitMenu.cginc` has room for 8 slices.

## Belts and auroras

**What it does.** Belts like the Van Allen belts surround the planets. They show while you hold a planet, and where giants pass each other. Overlapping belts make auroras. The trigger on a planet switches them on and off.

**Daniel's rules.** Lines, not a skin. They fade in gradually and are not almost always on. They grow back in lightning, but drift apart quietly. The beams crush them "like a metal bowl", and they are gone when they are most bent.
The rumble is "a good quick punch when you go in and back out, but barely anything inside".

**Claude's choices.** Only the outer three rings have belts large enough to touch. About two pairs show at once.

**Files.** `OrbitBelt.cs`, `BeltAurora.cs`, `Belt.cginc`, `Aurora.cginc`.

**Tune.** `BeltSizes` and `BeltFade` in `OrbitArray.cs`. The first says how often they show.

**Trap.** This took four rounds. Making `BeltSizes` even a little larger brings back belts that are always on, which costs frames as well.

## Sun, Planet X and the energy beams

**What it does.** Beams run from a faint sun in the middle to Planet X beyond the last ring, and mark the line where planets take their turn.

**Daniel's rules**

- This replaced a white line that was "boring". Everything is level with the rings and moves with the Orbit height slider.
- Planet X is modeled on Saturn's moon Dione, with fissures that follow its real chasms. It turns slowly, in a cloudy, mostly see-through shroud.
- Sun, beams, Planet X and rings all turn at half the speed of an hour hand, so once in 24 hours.
- **The beams must never move toward a planet by themselves.** The planet runs into them, and they give way like loose threads under a peeled egg. A few stiff ones cut in, and it explodes. The slowdown must look caused by the beams.
- The beams split and dance at both ends, like a plasma globe.
- Near your head all of it is hidden. "Head bubble" sets the size in head widths, from 0 to 11, usually 6.
- No grip on the sun. The grip on Planet X turns it and its axis.

**Claude's choices.** The sun is 99 cm wide and Planet X 45 cm, at 9.1 m. Planet X turns once in 6 minutes, and twice as far as your hand when you grip it. The shroud hides in the bubble too. The turn is clockwise from above and starts at 45 degrees in every run.

**Files.** `SunAndPlanetX.cs`, `EnergyBeams.cs`, `BeamThreads.cs`, `PlanetXGrip.cs`, `HeadBubble.cs`, `Energy.cginc` (`NetPush` is how a thread gives way), `Tools/planet_x.py`.

**Tune.** The top of `SunAndPlanetX.cs`; `BeamSpeed` in `OrbitArray.cs`, in degrees a second; `Usual` in `HeadBubble.cs`.

**Trap.** Seen from below, the beams look too high on the planets. They are exactly level, and it is only perspective.

**Not tried.** Threads that part (#79). Dragging a planet through the beams by hand, above all.

## Volcanoes and the omega

**What it does.** The trigger on the sun sets off a volcano with a fireball. In the last seconds of a track, extra beams gather and write an omega on the shroud of Planet X.

**Daniel's rules.** The volcano is a growing Gaussian minus a narrower one. It rises at the longitude you clicked and the *opposite* latitude, so that you don't shoot yourself. The fireball burns down to a small ember and leaves smoke that widens and thins out, with no wind and no falling.
The shape functions stay a clean toolbox that Daniel can call.

**Claude's choices.** At least 30 degrees from the sun's equator, and four at once. The fireball lasts 5.5 seconds and ends at a quarter of its size. The omega never comes when auto-cycle is off.

**Files.** `SunVolcano.cs`, `OmegaShow.cs`, `SphereShapes.cs` (the toolbox), `ShapeOnSphere.cs` (a component to try shapes in the Editor). `Assets/Functions/volcano.cs` is Daniel's own demo, and the app doesn't use it.

**Tune.** The top of `SunVolcano.cs` and `OmegaShow.cs`. Set `RehearseEvery` above 0 to repeat the omega while you work on it. `OmegaShow.Play(shape)` shows any shape.

## Panels and hatches

**What it does.** Three panels pop out of hatches in the base: the control panel (Hatch 12), About (3) and System (9). A green dome on each hatch hides or brings back its panel.

**Daniel's rules**

- One class for all, with title, id, color and size as settings. Real Unity objects, whose buttons show the method they call, so that Daniel can add and decorate panels.
- A few centimeters thick, with a colored bar on the front and back. All the same size if their heights are within 65% of each other.
- A hidden panel breaks into energy that pours into the hatch. It comes back at its usual place, not where it was moved to, with a shimmer and no crackling.
- A dome that pulses has something inside. A faint, steady one has it out.
- The System bar: yellow, orange or red by load.
- Panels start straight out from their hatches, outside the base. Reset layout is on the control panel.
- Panels put below the ground leave labelled circles, which Daniel likes. Keep that.

**Claude's choices.** 1.15 × 0.84 m and 3 cm deep, leaning back 8 degrees. The circle for the panels is 2.35 m out, because the farthest building ends at 2.15 m. About and System start inside. Orange from 25% load and red from 50%, or when a tenth of the frames are missed: Enso peaks near 35% on the Frame,
so higher limits never showed anything but yellow. Without a headset, nothing may set the pace, and drawing as fast as it can keeps the main thread busy however light the work is. So there the load is what the same frames would take at 90 a second.

**Files.** `PopOutPanel.cs`, `PanelHatch.cs`, `HatchDome.cs`, `ControlPanel.cs`, `AboutPanel.cs`, `SystemPanel.cs`, `SystemLoad.cs`, `Ui3D.cs`, `BuriedMarker.cs`, `PanelEnergy.cginc`, `Editor/PanelPreview.cs`.

**Tune.** `UsualHeight`, `UsualWidth`, `Tilt` in `PopOutPanel.cs`; `CityEdge` in `MoonBase.cs`; `OrangeFrom`, `RedFrom` in `SystemLoad.cs`.

**Traps.** The control panel is full: a new control needs another to move. If a panel breaks up into plain dark blocks, the camera that photographs it has failed. Whatever is inside *Built from code* is never saved.

**Not tried.** The new places (#78). The panels are more than twice as far away as before, so small text may be hard to read. Larger panels are the likely fix.

## The monolith

**What it does.** Hatch 6 calls up a black monolith with a guide that scrolls up its face.

**Daniel's rules**

- The film's size and proportions (1 : 4 : 9), standing beyond Hatch 6 and turned a little away from you.
- Blue neon squares build it from the bottom up and take it away from the top down. Its shadow fades in at full size.
- The text is a file that Daniel copy-edits, and it ends with Bill Tribble and a mention of Brian Eno. The bumper pauses it, and a trigger drag scrolls it.
- Nobody walks or teleports closer than about a foot.
- When the energy beams come near, it leaves slowly: two minutes in blue, a minute to yellow, a minute through orange to red, half a minute in red, and gone with a sound. **It doesn't come back by itself.**
- The squares have an oily sheen, each with its own pattern.
- Shooting it raises the same shield, but only in the squares around the hit (version 1.1).
- For now (2026-12-30): the Mandelbrot set is on the front from the start instead of the guide, and only the back answers a shot. `SetFirst` in `Monolith.cs` switches that. How the set works is in [SPOILERS-AHEAD.md](SPOILERS-AHEAD.md).

**Claude's choices.** 3.28 m tall, 3.95 m from the middle, turned 24 degrees. The text runs once at 3.5 cm a second. One meter between the beams and its nearest corner, which keeps it away for about 3.4 hours. The dome cuts the slow exit short. No sound if it leaves before the squares are red. A shot lights the square it hits and, more faintly, those within about two squares, round the corners too, for about two seconds. The text stays readable over it. A pull that moves more than 5 cm along the face is a drag, and its squares fade early. Shooting the same spot fast keeps it lit instead of flashing.

**Files.** `Monolith.cs`, `Monolith.cginc`, `GuideLetters.cs`, `Core/BeamZone.cs` (beams near), `Core/SlabLimits.cs` (how near you can walk), `Resources/EnsoGuide/monolith-guide.txt`, `Tools/monolith_sound.py`.

**Tune.** The top of `Monolith.cs`. To see the slow exit without waiting, use *Leave As If The Beams Were Coming* in the component's menu.

**Traps.** The beams first reach it after about 7 hours of running, so nobody meets this by chance. Hatches 3, 6 and 9 aren't in the Blender file: `MoonBase.cs` copies the parts named "Hatch 12 …".
A part named "Hatch 6 Door" in the model would replace the copy. When a control changes, the guide's list may need a small edit too.

## The moon

**What it does.** NASA's model of the Apollo 15 landing site, lit by the real clock: the yellow sun stands where the minute hand points, if 12 is straight ahead.

**Daniel's rules**

- A stark, slightly yellow main light, low in the sky. Faint magenta 120 degrees counterclockwise and faint cyan 120 degrees clockwise. The three suns are visible, with hard edges.
- Heights cut by at least half, so that nobody fears falling.
- Planets cast round shadows close below them, not long ones from the low sun.
- Placed models cast shadows from the low sun, unless one could reach where you walk. Then they should use the high light. The EagleCat, about 55 m out, is far enough.
- Pictures to paint for the ground's color and the small craters.
- Three craters in a line where the monolith will stand, all inside its footprint, so that players wonder about the spot.

**Claude's choices.** Heights cut by 60%, 120 m across, standing beside the rille. The shading uses the full heights, so it still looks rugged. The suns' heights are 10, 60 and 45 degrees. The craters are 27 and 14 cm wide, 55 cm apart.

**Files.** `MoonGround.cs`, `MoonSuns.cs`, `OrbShadows.cs`, `DecorationShadows.cs`, `Assets/Enso/Shaders` (`MoonGround.shader`, `MoonLight.cginc`), `Tools/moon_heights.py`.

**Tune.** The top of `MoonGround.cs`, with a comment on every number.

**Traps.** Two kinds of shadow come from two lights: planets from a hidden high one, everything else from the yellow sun. If a model moves more than about 14 m nearer than the EagleCat is now, check where its shadow can reach. If the monolith changes size, change the craters.
The EagleCat has about 646,000 triangles and nobody has measured what it costs. If the app stutters, simplify it first.

**Not tried.** The three craters (#75). Whether the Frame gives the app local time.

## Moonbase Alpha

**What it does.** A low model of the base from *Space: 1999* lies around your feet. North, 12 o'clock and straight ahead are the same direction.

**Daniel's rules.** Everything lines up with Hatch 12 at the north end. The model is edited in Blender and painted as a picture, without unwrapping anything by hand.

**Claude's choices.** Only parts with the material "Moon base" show the picture, and others show their own color. The base casts its own computed shadows.

**Files.** `MoonBase.cs`, `Models/moonbase-alpha.blend`, `Resources/EnsoMoon`. The README explains editing and painting.

**Traps.** Don't change the UVs of existing parts, or the painting no longer fits. If the base ever appears backward, look at `FromBlender` in `MoonBase.cs`.

**Before a store release.** *Space: 1999* belongs to ITV, and the monolith comes from *2001*. A credit isn't permission, so settle that first.

## Moving around

**What it does.** Teleport or Smooth, with snap turns.

**Daniel's rules.** You start in the center. Teleport is the usual way: forward aims, letting go moves you, left and right turn 45 degrees, and back turns you round. In Smooth, one stick glides you and the other walks if you begin within 15 degrees of forward, or else turns you.
The snap angle goes from 0 to 90 in steps of 5. "Allow repeat" is off and "About face 180" is on. One push is one turn. With repeats on, they come once a second at the lightest push and ten times a second at the fullest.

**Claude's choices.** The left stick glides. The angle and both checkboxes also count in Teleport. The first repeat waits 0.3 seconds. In Teleport, each direction is 45 degrees wide to either side.

**Files.** `Locomotion.cs`, `Core/StickGesture.cs`, `EnsoRig.cs`.

**Tune.** `WalkSpeed` and `MaxFromCenter` (9 m) in `Locomotion.cs`; the two rules at the top of `StickGesture.cs`.

**Traps.** In Smooth, the turning stick counts as centered only within 5%, which is Daniel's figure. A worn stick that rests farther out would stop turning you: raise `Middle` in `StickGesture.OffHand`.
The app centers your position at launch, but not the way you face. Going farther than 9 m would need code that follows the ground, which is nearly level only near the middle.

## Controllers, real room, starting and quitting

**What it does.** The headset supplies the controllers' models. "Real room" shows its cameras in place of the sky and the moon.

**Claude's choices.** A controller with a labeled trigger, grip and A or X stands in if no model arrives within 3 seconds; the log then says why. On a PC it is a model of the real one for three kinds of headset (VIVE XR Elite, Quest 3, VIVE Pro), and plain gray for all others. On those models a red label, *Noob Ejector* (Daniel's words), marks the system button, which Daniel rated a 5 for players new to VR. On the XR Elite and Quest 3 that is the lower button on both hands: Enso uses neither. That label stands on two lines below the trigger's, close to the controller and a little toward you, because it covered the trigger's (Daniel saw it). The grip's label is on the A or X side, where its button is (Daniel's choice); on the VIVE wands, which have a grip button on both sides, it is on the other. Where tilting your hand would bring labels together, the trigger's moves up and the grip's down (`MakeRoom`). Its labels only show while you look at your hand, so they don't cover the music. Real room is off at launch. Quitting ends the Android process, because Steam otherwise says Resume and not Play.

**Files.** `ControllerModel.cs`, `StandInController.cs` (sizes, places and colors at the top and in `Build`), `ReadyModel.cs` and `Core/KnownHeadsets.cs` (Enso's own models, and which headset gets which), `Resources/EnsoControllers`, `PassThrough.cs`, `AndroidLaunch.cs`, `SteamMenu.cs` (closes SteamVR's menu at launch, in a Windows build), `Editor/EnsoOpenXRFeatures.cs`, `Editor/EnsoAndroidManifest.cs`, `SteamFrame/enso-start-fix.py`, `Packages/com.valvesoftware.openxr.utils`.

**Traps**

- Reading the blend mode while Play mode ends can crash the Editor, a Unity bug. So `PassThrough.cs` reads it once, half a second after switching on.
- Without the Steam Frame controller profile, the controllers pose as Oculus Touch ones, which have no bumpers.
- Controllers without a bumper use A (right) and X (left) for its job, which Daniel chose. `EnsoRig.cs` reads them, and `Core/ButtonWords.cs` changes *bumper* to *A/X*, or to *menu button* on the VIVE wands,
  in the app's own words. So always write "bumper" in the app and in `monolith-guide.txt`, never "A/X", and pass new text through `ButtonWords.Fit`.
- Every shader needs the line `#pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON` as well as the `UNITY_..._STEREO` macros. The moon's four shaders lacked it,
  and on the first PC run, with Android as the active build target, the moon base showed in the left eye only. Adding it didn't settle the matter: the one-eyed picture came back on 2026-12-28 after the line was in. So `PcStereo.cs` forces Multi-pass on a PC at every start. To try single pass there again, take that file out.
- Five seconds after the headset is tracked, the Console gets a line that starts with `[Enso] VR:`. It gives the OpenXR runtime, render mode, build target, eye height and controllers.
- On the XR Elite, SteamVR's controller models load, but Valve's package can't locate them (`xrLocateSpace`: HandleInvalid), so Enso's own model shows. Not known yet: whether the bad handle is the model's or Unity's.
- SteamVR calls most controllers Oculus Touch, so `ReadyModel.cs` reads the headset's name from `steamvr.vrsettings`. What it says for the XR Elite isn't known yet; if it doesn't match, the Console line `SteamVR's headset` has the words to add to `KnownHeadsets.cs`.
- Enso's own models have their middle at the grip pose. A new one from the WebXR Input Profiles fits without measuring; any other must be moved to that point first.
- SteamVR picks one of the controller profiles that Enso offers. Unity's HTC Vive Controller Profile is on for the wands; if the XR Elite ever reports *HTC Vive Controller* and not *Oculus Touch* on the System panel, that profile is why.
- In the PC version A and X work even if a bumper is reported, in case SteamVR presents another headset's controllers as the Frame's.
- Steam's menu can open over Enso at launch, and nothing inside the app can close it. The helper in `SteamFrame` does. It must be installed once on each headset.
- If Steam's poster shows an old number, restart the headset after installing.
- Unity's Built-in Render Pipeline, which Enso uses, is marked for removal but supported through 6.7.

**Not tried, or not reported.** The helper after a headset restart. `SteamMenu.cs` on any headset. Play and not Resume after every way of quitting. Whether Enso closes when the headset sleeps. Whether the real controller models appear in the APK. Enso's own controller models on any headset. The VIVE wands. `Core/Touchpad.cs` makes a thumbstick of their touchpad, and only a press counts, which is Claude's choice. A Windows build of the PC version; on an HTC Vive XR Elite it has only run from the Editor.

## Photosensitive safe

**What it does.** A checkbox on the control panel calms what flashes.

**Daniel's rules.** On at every start and never saved. It says why, naming the *Pokémon* episode that made children ill in 1997, and is terse with those who uncheck it.

**Claude's choices.** The wording. The aim that nothing large flashes more than three times a second. What is calmed and by how much.

**Files.** `Photosensitive.cs`; the words are `SafeText` and `UnsafeText` in `ControlPanel.cs`.

**Tune.** `CalmRise`, `CalmMusicRise` and `CalmFade` in `VoiceOrb.cs`: with the box checked, a note lights slowly and takes 2 seconds to fade, so one that is repeated stays lit and doesn't flash (#88).

**For anything new that flashes:** ask `Photosensitive.Safe` in a script, multiply a crackle's clock by `Photosensitive.Pace`, or read `_FlashesAllowed` in a shader, where 0 means safe.

**Traps.** It doesn't calm a quick sweep, which still lights many different notes one after another, the snap rings, the hatch domes, the real room or your own movement. Only the notes and one other effect have been measured, on pictures drawn outside the headset, and nobody has tested the app officially. So promise nothing. Keep `HEALTH-AND-SAFETY.md` and `docs/health-and-safety.md` in step.

## What is saved

Players' version: [Easy to forget](../docs/easy-to-forget.md). For builders:

- Everything is in `PlayerPrefs`, under names that begin with `enso.`.
- Places, angles, side controls and stacks are together under `enso.layout.v2` (`LayoutKey` in `EnsoApp.cs`). **Raise that number when the starting places change,** or everyone who has played before keeps the old ones.
- Never saved, by Daniel's wish: Orbit height and Photosensitive safe.
- Never saved, by Claude's choice or for no particular reason: each orb's volume, Muted, the number and spacing of planets, the track, your own key, and Moon or Real room.
- Where the sound orbs start: `StartAngles` in `EnsoApp.cs`. Daniel's rule is the piano between Hatches 12 and 3, the sharpest other sound (the bell) between 12 and 9, and the four lowest and longest around the back from 3 to 9.

## Working without Unity

How Claude checks changes in a cloud container that has no Unity. It catches typing mistakes and wrong pictures, but not how things feel or run.

- **Compile:** `dotnet-sdk-8.0` with the NuGet package `UnityEngine.Modules`, and small stand-ins for the OpenXR classes. Those libraries only compile. To *run* code, write stand-ins for Unity's math types too.
- **Draw the real shaders:** `glslangValidator -D` for HLSL, then `spirv-cross` to GLSL ES 300, then WebGL in Chromium. Matrices must be passed transposed.
- **Read and write models:** `pip install bpy`. A preview that swaps Y and Z must also reverse the corners of each triangle, as Unity does.
- **In the Editor:** *Enso > Configure Project*, *Open Enso Scene* and *Preview App Icon*. `EnsoRig.cs` lists the keys that stand in for the controllers.
