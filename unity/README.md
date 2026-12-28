# Enso Soundscapes — Unity port (Unity 6, Steam Frame)

A C# port of the generative engine from the web version: the same voice
cycles, gate probabilities, phrases, chord progressions, keys and modes, and
an auto-cycler that blends from track to track, with the six instruments as orbs you can
place around you in VR. Most of the web version's audio-sculpting controls
are gone; each track keeps its own sound settings.

## What you get in VR

**[CONTROLS.md](CONTROLS.md)** has a chart of all the controls, for the controllers and for
the mouse and keyboard. The [players' guide](../docs/index.md) explains the rules that are easy to forget, and has a glossary.

- **Control panel** in front of you: Play/Stop, a master **Volume** slider with a **Muted** checkbox, **Auto-cycle** (moves to a
  random other track every 8 minutes, blending keys; the app also starts on a random one), the six **tracks**, and **Key** /
  **Mode** pickers to play any track in your own key. Grip it to move it.
- **Photosensitive safe**, at the bottom of the control panel, calms everything that flashes fast. It is checked at every start. See
  *Flashing lights* below.
- **About** and **System** panels, at Hatch 3 to your right and Hatch 9 to your left. System shows the frame rate and CPU load,
  and holds the settings you rarely change. See *The pop-out panels* below.
- **Hiding a panel**: point at the green dome on its hatch, on the ground, and press the
  trigger or the bumper. The panel breaks into energy that pours into the hatch, and the dome starts to pulse. Do the
  same again to bring the panel back to its usual place at the edge of the moon base, straight out from the hatch, even if you had moved it far away. The
  bumper on the panel itself hides it too. Only the control panel starts out in the open.
- **Six instrument orbs** in a ring around you, 2.35 m from the middle, at the edge of the moon base. Each one's sound comes from
  where it is. Stereo instruments play from a left and a right source either
  side of the orb, so they keep their width. The reverb and echoes play around
  you as the room.
  - They are round metal instruments: a flat gauge, the core, in a ring of see-through colored notes, the halo.
  - Pull the trigger on the halo to play one note in that
    instrument's sound. The halo is a clock face of one octave: all 12 notes in order of pitch, rising counterclockwise (C at 12, A at 3, F# at 6, Eb at 9),
    or only the notes in the current key, in the order of the circle of fifths from the key's tonic at 12.
    Every note has its own color, from red for C to light violet for B, darker in low octaves and whiter in high ones.
    A white line marks where the octave starts.
  - Hold the trigger and drag round the halo to play every other note you cross. You can also start outside the orb, on nothing, and sweep in. It plays the sound orbs behind that one too. It works from the back of an orb as well.
  - Your notes flash brightly on the halo. The music's own notes glow softly there while they sound.
  - On the notes, the trigger only plays. Hold the bumper on the orb and drag right for higher notes or left for deeper ones, between C1 and B6. Drag up or down
    for the volume, all the way down to mute. The core shows both like an airplane's artificial horizon: more ground is louder, more sky
    is quieter, and its black line leans left for deeper and right for higher. **Orb control: Advanced** on the System panel lets one slanted drag change both. Click the bumper to switch between all 12 notes and the key.
    Volumes start low, with plenty of room to turn up.
  - Each orb also has an octave dial on its left side and a volume slider on its right, for the trigger. In a stack, orbs use the first one's octave and
    volume, unless you open the blue cover under the dial and flip the switch to LOCAL. The dial and slider keep the orb's own settings meanwhile,
    and a blue light on the switch shows when it uses them.
  - Point at an orb to see its name and notes.
  - Grip an orb anywhere, its notes too, to move it. It faces you, until you turn it with the other hand's thumbstick. Press that
    stick in to turn it back to you.
  - Bring one close in front of or behind another that shows the same kind of notes and they snap together into a stack, like checkers. The two edges
    that will meet pulse, each in its orb's color, when they are close, glow gold when they snap, and flash when you let go and they join. A stack moves
    and plays as one. Yank an orb to take it out, however long you have held it.
  - If one ends up under the moon's surface, a circle in its color marks the spot. Grip the circle to
    bring the orb back up. The panels have one too.
- **Orbits around you**, just overhead: each instrument has a ring in its color,
  fastest loop in the middle, slowest on the outside. Planets share a ring so that
  one reaches the start line (to the right of the control panel) once per
  loop. It grows and brightens on the way there. At the line it runs into the beams, which hang still until it touches them.
  It pushes them aside like an egg dropped on loose threads: they part round its front, stretch, and slow it down to 40% of its speed. A few stiff ones cut into it.
  Then it shatters along the seams of its surface, and the beams spring back. The pieces fly on as fast as it still went. That changes only the picture: the notes keep their time.
  If the instrument plays, there is a white flash and a blast wave, and the pieces fly out, twirl and burn away inside a wide colored ripple. If it
  rests until the next planet arrives, they crumble to gray in a small one. The three inner rings have
  small planets and the three outer ones giants, with a gap between for an asteroid belt later. Rings swap places when a track has different loop times.
  - The rings start 2.5 m above the ground on every run. **Orbit height** on the System panel moves them all, from
    0.1 to 5 m. A height you set there isn't saved, and **Reset layout** goes back to 2.5 m.
  - The sun, the beams, Planet X and the rings turn together, clockwise seen from above, at half the speed of a clock's hour hand: once in 24 hours.
    The line starts 45 degrees to the right on every run. To see it turn, raise `BeamSpeed` in `OrbitArray.cs`.
  - The start line is 6 beams of orange energy that crackle from a faint **sun** in the middle of the rings to **Planet X**, just beyond the
    last one. Both move up and down with the rings. Planet X is Saturn's moon Dione, from the public-domain map by NASA / JPL / Space Science
    Institute and the USGS. It turns once in 6 minutes, in a mottled shroud of the energy that arrives. Its glowing fissures follow Dione's real chasms; `Tools/planet_x.py` draws them.
  - The beams spread at both ends and dance over the surface, like the sparks in a plasma globe. A belt that runs into them
    crumples like a metal bowl, and burns with an aurora in red, orange, yellow and magenta.
  - **The end of a track:** in the last minute before the music changes over by itself, up to 24 beams grow from the sun and get more and more
    restless. For the last 20 seconds their ends swirl inside the shape of a capital omega. Then the extra ones fade out from the sun. If the tracks
    don't change by themselves, there is no show, and if you stop that halfway, the extra beams fade out too.
    To play with it, start at the top of `OmegaShow.cs`. `SphereShapes.cs` has the functions it calls, for your own scripts: outlines (`Shapes`),
    circles that swirl inside one (`Swarm`), and pressing a flat shape onto a sphere (`SpherePress`). To try those, add the **Shape On Sphere** component to a sphere in the Editor.
  - **Volcanoes:** pull the trigger on the sun, and one erupts at the same longitude but on the other half, north or south, so that it
    doesn't shoot at you. Its shape is one Gaussian minus another, and a fireball flies out of the crater. It burns down to a quarter of its size and leaves a trail of smoke, which only widens and thins out. The function and its numbers are at the top of `SunVolcano.cs`.
  - **Turning Planet X:** grip it and turn your hand, or push that hand's thumbstick. It keeps spinning round its own axis, wherever
    you leave that pointing. Lay the axis flat, and it rolls along like Uranus.
  - The sun and the energy never show close to your head, inside a bubble around it. **Head bubble** on the
    System panel sets the bubble's radius, in head sizes of 10 cm. Sizes and places are at the top of `SunAndPlanetX.cs`.
- **Holding the tempo**: squeeze the grip on a planet to stop it, from any distance or by
  reaching into it. The controller rumbles. Move along the ring to drag it forward or back, or steer it
  with the **thumbstick**: push the way the ring runs, as you see it, and curve the push as the planet goes round.
  Let go and it carries on from there.
  - The music follows: an instrument plays only when a planet reaches the start line, so
    holding one back delays its notes. The ones ahead keep going, and the ones behind wait at a belt that
    fades in around the one you hold.
  - If your hand strays too far above or below the ring, the planet slips free.
  - Pull the trigger on a planet to show or hide its belt. One you show stays after you let go.
    It dents where another planet presses on it, drifts apart when its planet shatters, and
    grows back from the middle, in lightning, once the planet returns.
  - Belts also fade in by themselves while planets on the outer three rings pass close to
    each other, gradually, and are fully visible at the closest point. Where two belts overlap, an aurora and charged particles fill the space between the
    planets. None show at the start: planets that begin side by side have to part and meet again first.
  - Press the bumper on a planet for a round menu: add a planet there, delete the next one behind it, space them evenly, or reset their number. Drag
    outward through a slice, or let go and click one. To cancel, point back at the black hole in the middle, or click anywhere else. The menu stays where it opened, and the belts fold away meanwhile.
    The ring keeps its speed, so more planets give that instrument more turns to play, and fewer give it fewer. A ring holds 1 to 8.
  - The new spacing stays until you choose **Space evenly** in that menu or **Reset layout**, or
    quit. Space evenly leaves the next planet to reach the start line alone, and glides the others back to even
    spacing behind it.
- **Moving things**: point at a panel or an orb's core, squeeze the grip
  and move. The bottom of the System panel shows what your controllers report: the grip, the bumper and their name. While holding, push the **thumbstick** forward to send it farther away,
  pull back to bring it closer. Layout is saved; **Reset layout** on the control panel restores it and
  puts you back in the middle of the room, facing the way you started. It also brings back the usual number of planets, evenly spaced, and fits the height of the rings to you.
- **Moving yourself**: with nothing held, push either **thumbstick** forward
  and a circle appears on the floor where that controller points. Let go to teleport
  there, or pull the trigger to cancel. Push the stick left or right for a snap turn of 45°,
  or pull it back to turn around; let it return to the middle before the next turn. To glide around instead, choose
  **Smooth** on the System panel: the left stick glides you, and the right one turns you, or walks you if you push it forward.
  [CONTROLS.md](CONTROLS.md) lists the settings for the turns and the sticks. Your choices are saved. You can go up to 9 m from the middle. The app always starts
  with you in the middle, wherever you stand in your play space.

- **Your real room**: choose **Real room** next to *Around you* on the control panel to see
  through the headset's cameras. The room takes the place of the black sky and the moon; the
  planets, orbs and panels stay. **Moon** switches back, and the app always starts there. It works
  in the APK, and streamed from a PC with SteamOS 0.5 and SteamVR 2.19 or later. The Frame's own
  cameras are black and white.
- **The ground** is NASA's model of the Apollo 15 landing site, 120 m across, with heights
  cut by 60%. Where you can go, it is within about 13 cm of level. The light on it follows
  the real time: it comes from where the minute hand points on a clock lying on the floor, with 12
  straight ahead of where you start. A weaker magenta and a weaker cyan light keep their places
  a third of a turn to either side. Each shows in the sky as a small sun: the main one as wide as
  the real one, the colored ones half as wide and much fainter. Sizes, light angles and strengths are at the top of
  `MoonGround.cs`. The smallest craters are invented, because the model has no detail that fine; they are a normal map you can replace.
  Around the base the craters are filled level and show only as slightly darker patches. Where the monolith comes out,
  three craters lie in a straight line, a large one between two smaller ones, all inside its footprint.
- **Moonbase Alpha** stands in low relief where you start, traced from `images/Moonbase_alpha.jpg`.
  Its buildings are as wide as the instrument ring, 4 m, and at most 15 cm tall. The main
  light casts their shadows. The tempo orbs' shadows come from a hidden light on the same side, 20 degrees
  from straight overhead, so that they stay round and near their orbs. North on the plan is straight ahead of where
  you start, marked by Hatch 12. The base is a Blender model; see *Editing Moonbase Alpha* below.

- **The monolith** arrives beyond Hatch 6, behind where you start, with a guide to the app scrolling up it. It is
  3.28 m tall like the film's, and 1 : 4 : 9 like the novel's. It comes and goes in a blue barrier, one square to a unit.
  When the energy beams come within about 5 minutes of it, it leaves by itself: the squares cover it for 2 minutes, then
  turn yellow, orange and red over 2 more, and blink out. It can't come back until the beams are past, which takes about
  3 and a half hours. The beams start at the same place on every run, so this first happens after more than 7 hours. To watch it without waiting, press Play, bring the monolith out, right-click the title of the
  Monolith component in the Inspector and choose *Leave As If The Beams Were Coming*.
  You can't walk or teleport closer than 30 cm to it. If it is built around you, you are held inside in the dark. The sound orbs (which play on), the EagleCat,
  the panels and the other hatches' domes are hidden, and the dome on Hatch 6 turns a dim, pulsing red: the way out. It pulses once in 4 seconds at first and twice a second at the end. After 30 seconds in there a journey begins, once in every run. To start it at once in the Editor, choose
  *Start The Journey Now* on the same component while the monolith is out.
  Size, place, angle and text sizes are at the top of `Monolith.cs`; the barrier's look is in `Resources/Monolith.cginc`. The sound of its red cover giving way
  is `Resources/EnsoMonolithBreak.ogg`, which `Tools/monolith_sound.py` makes; your own file with the same name works too. See *Editing the guide on the monolith* below.

## The Stargate light show

Stay inside the monolith for 30 seconds, and the world fades away into a light show of three and a half minutes, after the end
of *2001: A Space Odyssey*. The code is `StargateShow.cs`, with all the times and speeds at the top. The rest are files that you
can swap or change without any code, in `Assets/Enso/Resources/EnsoStargate`:

| File | What it is |
| --- | --- |
| `Nebulae/`, `Wonders/` | NASA pictures. Every picture in these folders is in the show: add, replace or delete as you like. Those in `Nebulae` are shown larger. Square ones on black work best |
| `palette.png` | The colors. Five rows of eight: bars, blocks, outlines, wisps, flags. Paint over them |
| `wisps.png`, `white-threads.png` | The shapes in the wisps and in the white light. Both repeat, so the edges must match |
| `Walls`, `Flags`, `Stars`, `Nebula`, `White`, `Dark` | Materials with distances, sizes, glow and brightness. Changes you make while the app plays in the Editor show at once, and are kept |
| `stargate-music.ogg` | The music. `Tools/stargate_music.py` made it. Your own file with the same name works too |
| `SOURCES.txt` | Where every picture and sound comes from, and who to credit |

While there are walls or flags, hold the trigger to drop things on them, four a second, that ride along: neon notes on the bars, colored
circles on the blocks, outlines of shapes, rippling circles on the clouds, and black triangles on the flags. [CONTROLS.md](CONTROLS.md) says what the
thumbsticks do. The lines from `DropEvery` to `DropRumble` in `StargateShow.cs` set sizes, colors and speeds, and `Dropped` in `Stargate.cginc` draws all but the rippling ones. **Gap** on the Walls material is the distance between the three walls.

The show looks at each picture and gives it a place by itself. The plainest three eighths of them are near ones, 7 to 11 m away, see-through, and at the
outer edge of a far one. The rest are 26 to 40 m away, the most colorful ones farthest. New ones come 32 degrees to one side of where you look: farther along
if you turned that way, otherwise on the other side. Round ones turn slowly. The lines from `TurnForNew` to `Spin` in `StargateShow.cs` set all this, and
`RoundFrom` in `StargatePicture.cs` sets what counts as round.

To see a later part without waiting, set `StartAt` at the top of `StargateShow.cs` to a number of seconds. In the flags, each eye gets
slightly different colors, which the brain mixes into a shimmer that no flat screen can show. **Shimmer** on the Flags material sets how much.

## Flashing lights

**Photosensitive safe** on the control panel is checked at every start, and is never saved. `Photosensitive.cs` holds it. While it is checked:

- The Stargate show runs at a tenth of its speed and much dimmer, pure red turns to coral, both eyes see the same colors, and the trigger
  drops two things a second. The numbers start with `Calm` at the top of `StargateShow.cs`.
- The energy beams, the belts' lightning and the threads from a hiding panel jump twice a second instead of 9 to 18 times.
- The monolith's blue lines and squares fade instead of blinking, explosions hardly flash, flames move slowly, the sound orbs' cores
  glow up and down gently, and repeated snap turns come at most twice a second.

The aim is the usual limit for television and the web: no large area flashes more than three times a second. The Stargate show was measured
on films of it, and the other effects were not. Nobody has tested the app officially. Not calmed: the small note plates that light up when you
play them, and the real room. If you add something that flashes, ask `Photosensitive.Safe` in a script or `_FlashesAllowed` in a shader.

## The bedroom beyond the monolith

The journey from inside the monolith ends in a bedroom. To see it at once, press Play and choose **Enso → Go To Bedroom**.
`Bedroom.cs` runs it. Its **Layout** table says where each piece stands, in meters, and **Furniture** what you can't walk through.

Every piece is a file of its own, so you can change or replace one without touching the rest:

| What | Blender file, in `Models/Bedroom` | Model for Unity, in `Resources/EnsoBedroom/Models` |
|---|---|---|
| Walls, floor, coffered ceiling, doorway | `room.blend` | `room.fbx` |
| Trim around the way out | `door-casing.blend` | `door-casing.fbx` |
| Closet doors with their handles, and the trim around the pair | `closet-door-left.blend`, `closet-door-right.blend`, `closet-casing.blend` | the same names |
| The closet behind them, a cube of 2 m | `closet.blend` | `closet.fbx` |
| What hangs in it: a Sputnik, half size | `sputnik.blend` | `sputnik.fbx` |
| Bed, with bedding and pillows | `bed.blend` | `bed.fbx` |
| Ottoman, sofa, desk | `ottoman.blend`, `sofa.blend`, `desk.blend` | the same names |
| Ink jar, quill and paper | `ink-and-quill.blend` | `ink-and-quill.fbx` |
| Paintings with their frames | `painting-pastoral.blend`, `painting-portrait.blend`, `painting-gallery.blend`, `painting-hidden.blend` | the same names |

- **Colors, gloss and relief:** the materials are in `Resources/EnsoBedroom/Materials`. Click one, such as *Turquoise fabric*, and change it in the
  Inspector. Everything of that material changes.
- **Pictures:** in `Resources/EnsoBedroom/Textures`. Save a new one over the old one, under the same name. Those ending in `-shadow` are the shadows on the floor, white where there is none. Those ending in `-normal` are
  normal maps. `-shadow` is the soft shadow under a piece.
- **Shapes:** open the `.blend`, change it, and export with **File → Export → FBX** over the `.fbx`, with **Apply Scalings: FBX Units Scale**, forward **-Z**, up
  **Y**, and under Geometry **Vertex Colors: Linear**. A piece faces -Y in Blender, stands on height 0 and has its back at Y = 0.
- **Materials go by name.** A material in Blender called *Wood* gets `Wood.mat`. If you use a new name, make a material with that name in the Materials
  folder, with the shader **Enso → Bedroom**. In the closet doors, the part that turns must be called *Handle*, with its origin on the spindle.
- **Something else in the closet:** export it as a new model, and put its name in the **Layout** table where `sputnik` is.
- **The hidden painting:** `painting-hidden.blend`, in an alcove in the wall behind the pastoral, over the bed. To give it a better picture, save that over
  `painting-hidden.png`, cropped to the canvas (it is 0.50 x 0.64 m, so about 4 wide to 5 high). The alcove itself is part of `room.blend`, with *Bone white* on its sides.
- **In the other alcoves:** behind the picture gallery, 1.10 x 0.86 m and 45 cm deep, stands `icosahedron.blend`; behind the portrait, 0.53 x 0.63 m and 40 cm deep,
  `dodecahedron.blend`. Their colors are the materials *Dark blue* and *Yellow*. To put something else there, export it as a new model and change the name in the
  **Layout** table. The alcoves themselves are part of `room.blend`.
- **How the paintings swing:** the numbers are at the top of `PictureSwing.cs`. More *Scrape* stops them sooner and lets them rest at a steeper slant.
- **The leather on the desk** is one picture, `desk-leather.png`, gold border included.
- **Light:** there are no lamps. Where less light reaches, under the bed or in a corner, is stored in each model's vertex colors, called *Light*. A new
  model without them is lit evenly, which looks fine. To make them in Blender, use Cycles, **Bake Type: Ambient Occlusion**, target **Active Color Attribute**.

| File | Where it comes from |
|---|---|
| Models and all other textures | Made for this app. The floor, star and tin ceiling are redrawn after `images/gardenpath.jpg`, `star_floor.png` and `tin_ceiling.png`; the photos themselves are not in the app. The desk is modeled after a photo from Daniel, which is not in the app either |
| `blue-danube.ogg` | *The Blue Danube* by Johann Strauss II, an old mono recording of 2:58, performers not named. [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Strauss,_An_der_sch%C3%B6nen_blauen_Donau.ogg), from Musopen and the European Archive, CC0 |
| `painting-portrait.png` | *Girl with a Pearl Earring* by Johannes Vermeer, about 1665. [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:1665_Girl_with_a_Pearl_Earring.jpg), public domain |
| `painting-pastoral.png` | *The Hay Wain* by John Constable, 1821. [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:John_Constable_-_The_Hay_Wain_(1821).jpg), public domain |
| `painting-gallery.png` | *A picture gallery with two men examining a seal and a red chalk drawing, and a monkey present* by David Teniers the Younger, 17th century. [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:David_Teniers_II_-_A_picture_gallery_with_two_men_examining_a_seal_and_a_red_chalk_drawing,_and_a_monkey_present.jpg), public domain |
| `painting-hidden.png` | *Sunset* by Elton Crotser, straightened from a photo by Daniel |
| `painting-scrape.ogg` | Made for this app |
| `door-handle-down.ogg`, `door-handle-up.ogg` | Cut from `sounds/vladlen230-doorhandle_01-339239.mp3` by vladlen230, Pixabay (Pixabay Content License) |

## Editing the guide on the monolith

All its words are in `Assets/Enso/Resources/EnsoGuide/monolith-guide.txt`. Open it in any text editor, change what
you like, save, and build again. The notes at the top of the file explain the few marks for headings, bullets
and bold. They are not shown in the app. The scrolling speed and letter size are at the top of `Monolith.cs`.

## Editing the sound orbs

All six are one model, `Models/sound-orb.blend`, made with **Blender 5.3**. In front view (numpad 1) its notes face you.
The line through the middle of the ring, which the gripping hand's thumbstick rolls the orb around, is the **Y axis** in Blender (green) and the orb's
local **Z axis** in Unity (blue, pointing out of its back).

1. Open the file from inside the project and change the shape.
2. In the **Scripting** workspace, pick the text **Export to Enso** and press **Run Script** (the triangle). That replaces `Resources/EnsoInstrument/sound-orb.fbx`.
3. Go back to Unity, which imports it by itself, and press Play.

The text **Read me** in the same list says which material names to keep and which four sizes are also in the code.
**The controls on the sides** are in the collections *Octave dial*, *Follow switch* and *Volume slider*. The app finds five of their objects by name, so keep those names:
**Octave knob**, **Volume slider**, **Volume slot**, **Switch lever** and **Switch cover**. Each moving one turns or slides from its origin (the orange dot), so you can
reshape it freely around that. The slider runs from one end of the slot to the other. Keep the names **Octave panel** and **Volume panel** too: they are what the ray finds between the controls.
The two thin cylinders on the front and back edges are the snap indication rings. They are gold in Blender, and dark in the app until two orbs come close.
The colors, the metal and the lines between the notes are drawn by the app and not in Blender; they are in
`Resources/Instrument.cginc`. What an orb does is in `VoiceOrb.cs`.

## Editing Moonbase Alpha

The model to edit is `Models/moonbase-alpha.blend` in this `unity` folder. It was made with **Blender 5.3**;
use that or a later version.

1. Open the file in Blender. Each building is its own object, named and numbered as on the plan, such as
   `11 Accommodation Unit`. The boxes on a roof move with their building. The plan itself lies
   underneath for reference, and is not exported.
2. Change what you like, then save (**Ctrl+S**, or **Cmd+S** on a Mac).
3. Open the **Scripting** tab at the top of the window. *Export to Enso* should be showing; if not, pick it
   from the list at the top of the text area. Press the **▶** button. It writes
   `Assets/Enso/Resources/EnsoMoon/moonbase-alpha.fbx`, and says so.
4. Switch back to Unity, which imports the new file by itself. Press **Play**, or build. The look, the
   shadows and the heights the teleport circle rests on all come from that file.
5. Commit the files you changed: `moonbase-alpha.blend`, `moonbase-alpha.fbx`, and the picture
   `moonbase-color.png` if you painted.

- **By hand instead of step 3:** **File → Export → FBX (.fbx)**, leaving every setting as it comes
  (Scale 1.00, Apply Scalings *All Local*, Forward *-Z Forward*, Up *Y Up*), and save over the `.fbx` above.
- **If the `.blend` is not inside the project**, for example on the Mac, step 3 saves the `.fbx` beside it.
  Copy both files into the project.
- **Hatch 12:** the control panel hides in the object named `Hatch 12 Door`, wherever you put it. Keep that name.
- **Hatches 3, 6 and 9** are not in the Blender file. The app makes them as copies of Hatch 12. To make your own,
  add a part named `Hatch 3 Door`, `Hatch 6 Door` or `Hatch 9 Door`, and the app uses that instead.
- **Directions and size:** +Y (the green axis) is north, straight ahead. +X is your right. +Z is up, and the
  ground is at 0. 1 m in Blender is 1 m in the headset, and you start at the origin.
- **Limits:** parts more than 3.3 m from the middle, to the side or ahead, cast no shadow. Whatever is under a
  roof or an overhang counts as solid for the shadows.
- **Colors:** parts with the material *Moon base* are colored by one picture; see *Painting Moonbase Alpha* below. Parts
  with any other material, such as the Hatch 12 lettering, show that material's *Base Color*. White is the usual moon gray.
- **Hiding:** the script leaves out objects hidden with the eye icon; Shift-click the eye to include the boxes on
  a roof. The export menu ignores hiding.

## Painting Moonbase Alpha

One picture colors the whole base: `Assets/Enso/Resources/EnsoMoon/moonbase-color.png`, 4096 × 4096 pixels. It
is a map of the base from above, north at the top, 6.2 m across, so one pixel is 1.5 mm. It starts out plain gray.

- **Roofs, tubes and pads** are where they stand on the base. The sides of the tubes and pads are folded outward beside them.
- **Walls** of the buildings are strips on the empty ground nearby, labeled with the building's number. The wall
  numbers match the numbers along that building's roof edge. The rows of small strips below are the sides of
  the round boxes on its roof.
- **Two layers to help you**, in `images/moon-guides`, the same size as the picture. `moonbase-template.png` shows
  every part with its name. `moonbase-plan-lines.png` is the line drawing from the plan, turned to fit. Put them on
  layers above your paint, and hide the template before you save. Keep the plan lines if you like them.
- **Neutral** is middle gray, RGB 128, 128, 128, as for the ground. Darker darkens, lighter lightens, a tint tints. Paint
  only color: the app adds the light and the shadows.
- **Save over the same file**, as an 8-bit RGB PNG in sRGB, square, with no transparency. Unity picks it
  up when you switch back to it. You don't need Blender or an export for that.

**To see it on the model in Blender**, open `Models/moonbase-alpha.blend` from inside the project. The
3D view shows the picture. (If it doesn't, open the small arrow at the top right of the 3D view and choose Color: **Texture**.)

- *Painting in another program:* save there, then in Blender open the **UV Editing** tab, put the mouse over the
  picture on the left, and press **Alt+R** (**Option+R** on a Mac) to load it again.
- *Painting in Blender:* click a building, open the **Texture Paint** tab, and paint on the model or on the picture.
  Then choose **Image → Save** above the picture. *Export to Enso* saves it too. Saving the `.blend` alone doesn't.
- *If the model turns pink,* Blender can't find the picture: choose **File → External Data → Find Missing Files** and
  pick the `EnsoMoon` folder.

**To give a new part a place in the picture:**

1. Put the part where it belongs on the base, and select it in the 3D view.
2. In the **Scripting** tab, pick *Map to picture* from the list at the top of the text area, and press **▶**. The part now
   shows the paint at its own spot on the map, with its walls folded outward around it. A part without a material gets *Moon base*.
3. Pick *Export to Enso* again and press **▶**.

A copy made with Shift+D shows the same paint as the original until you do this. Parts you move keep their paint. Don't use
*Map to picture* on the original buildings, because their walls have their own strips. If two walls would share a
spot, select the part, press **Tab**, and drag its faces to empty gray in the **UV Editing** tab.

## Painting the moon

Two more PNG pictures color the ground. They are in `Assets/Enso/Resources/EnsoMoon`, 2048 × 2048 each:

| Picture | Covers | One pixel |
|---|---|---|
| `moon-color-base.png` | 12 × 12 m, with the base in the middle. The outermost 30 cm fades out. | 6 mm |
| `moon-color-land.png` | All 120 × 120 m of land. You start a little right of and above the middle. | 6 cm |

- **Which way is up:** both are seen from above. The top is straight ahead of where you start, and the right is your right.
- **Neutral** is middle gray, RGB 128, 128, 128 (`#808080`): the ground keeps its own color. Darker
  darkens it, lighter lightens it, and a tint tints it. Where the pictures overlap, both count.
- **Leave out light and shadow.** The app adds those, and they move with the clock.
- **Save over the same file**, as an 8-bit RGB PNG in the sRGB color space, square, with no
  transparency. Unity picks it up when you switch back to it, and the next build includes it. Up to
  4096 × 4096 works.
- **To line things up**, put a picture from `images/moon-guides` on a layer above, and hide that layer
  before you save. `base-guide.png` shows the base and a 1 m grid; `land-guide.png` shows the hills.

### The small craters

`moon-craters-normal.png`, in the same folder, holds the shapes of the small craters as an ordinary **normal map**,
1024 × 1024 pixels. It changes how light falls on the ground, not the ground's real height. Replace it with any seamless
normal map in the usual OpenGL (Y+) style, or edit it with a tool that understands normal maps, and save over the same file.

- **It repeats.** The app lays it over the land twice, 3.1 m and 7.3 m wide and turned, so one crater shows up in many places.
  For a mark in one spot, paint `moon-color-base.png` instead.
- **Around the base it fades out**, because the craters there are filled level.
- **Stronger or weaker:** `DustSteepness` at the top of `MoonGround.cs`. 0 is smooth.
- In Unity it must stay set to **Texture Type: Normal map**, as it is now.

## Decorating the moon

Open the scene `Assets/Enso/Scenes/Enso.unity` (**Enso → Open Enso Scene**). The ground, the base, the suns and the light
show in the Scene view without pressing Play.

1. Drag a model from the Project window onto the ground in the Scene view. It can stay where it lands in the
   **Hierarchy**, or go inside **Moon → Decorations** to keep things tidy. Either way it hides along with the moon when
   you switch to your real room.
2. Move, turn and scale it with the usual tools (**W**, **E**, **R**). To slide it along the ground, hold **Ctrl+Shift** and
   drag the square in the middle of the Move tool.
3. Save the scene (**Ctrl+S**) and commit `Enso.unity` along with the models you added.

- **Light:** materials with Unity's **Standard** shader are lit by the same three lights as the ground.
- **Shadows:** decorations cast shadows on the ground and the base from the low yellow sun, so a shadow is nearly six times
  as long as the model is tall, and goes all the way round it in an hour. To leave a model out, set **Cast Shadows** to **Off** in its Mesh Renderer.
  They share one picture, so shadows get coarser the farther apart the models stand. Moving or animated models aren't followed closely.
- **Only to look at:** beams, teleporting and your hands go through them.
- **The land isn't in the Hierarchy**, because it is built from its files each time and never saved in the scene. The Moon
  object always stays at 0, 0, 0. The ground where you can go is within 13 cm of height 0.
- **Not shown until you press Play:** the orbs, planets, monolith, and the lettering on Hatches 3, 6 and 9.
- **The light in the Editor** shows the time when something last changed in the scene, not a running clock.

## The pop-out panels

The control panel, About and System are objects in the Enso scene, inside **Panels** in the Hierarchy. All three are the same
class, `PopOutPanel`.

- **See what a button does:** open **Panels → Control Panel → Built from code → ControlPanel** and select a button, such as
  **Play button**. In the Inspector, **On Click** shows the method it calls, such as `ControlPanel.TogglePlaying`. A slider's
  **Handle** has **On Slide**. Double-click the panel's **Control Panel (Script)** entry to open that code; the methods are at the top of the file.
- **Change a panel:** select it, such as **About Panel**. **Title**, **Title Color**, **Height**, **Width**, **Depth** (meters),
  **Hatch Hour** and **Starts Out** are in the Inspector, and the panel changes as you edit. Then save the scene.
- **Decorate a panel:** drag a model onto the panel in the Hierarchy, beside **Built from code**. It moves, hides and breaks up with the panel.
- **What isn't saved:** anything inside **Built from code**. The buttons and their places are made by `ControlPanel.cs`, `AboutPanel.cs` and `SystemPanel.cs`
  each time, so change them there.
- **Make a new panel:** duplicate one in the Hierarchy, give it its own **Id** and **Hatch Hour**, and swap its content script for your own. Or from code, while the app runs:

```csharp
PopOutPanel.Create<MyContent>("Weather", "weather", Color.cyan, height: 0.6f, width: 0.84f, depth: 0.03f, hatchHour: 2);
```

`MyContent` is a class of yours that extends `PanelContent` and puts things on the panel. Leave out `<MyContent>` for an empty one.
Hatches 12, 3, 6 and 9 exist. At any other hour the dome sits on the bare ground, 1.43 m out. Two panels can't share a hatch.

## Setting up the project

You need **Unity 6.7 LTS** (6000.7) from Unity Hub. For the standalone
Steam Frame build, also add the **Android Build Support** module (with OpenJDK
and Android SDK & NDK Tools) to that Unity version in the Hub.

1. **Open the project.** In Unity Hub: **Add → Add project from disk**, pick this
   `unity` folder, and choose your Unity 6.7 version if asked. Unity creates the
   rest of the project files and downloads the OpenXR and Input System packages
   on first open. If it asks to enable the new input backends, choose **Yes**;
   the Editor restarts.
2. **Check the Console** for errors. The app scripts have been compiled outside
   Unity but not yet run in 6.7, so if anything is red, copy the errors and send
   them to Claude. A notice that the Built-In Render Pipeline is deprecated is
   fine: Unity supports it through 6.7 LTS.
3. **Run the setup menu:** **Enso → Configure Project**. It creates the Enso
   scene, the materials, and the Android settings (IL2CPP, ARM64, Android 10+),
   and selects Steam Audio if it's installed.
4. **Try it without a headset:** press **Play**. Left-click to use things, hold **G**
   to grip, press **F** for the bumper,
   right-drag to look around, WASD to walk, and use the mouse wheel while
   dragging to push or pull. **Space** stands in for pushing the thumbstick: hold
   it to aim a teleport with the mouse, let go to go there. **Q** and **E** turn left and right, and **X** turns
   around. Press Play on the panel to start the music.

### Turn on VR (OpenXR)

OpenXR is already in the project's package list, so there is nothing to install.

5. Open **Edit → Project Settings → XR Plug-in Management**. On the **PC** tab
   (monitor icon), tick **OpenXR**. For the APK, tick it on the **Android** tab too.
6. Under **XR Plug-in Management → OpenXR**, on each tab, check that
   **Interaction Profiles** lists the **Steam Frame Controller Profile** and the
   **Oculus Touch Controller Profile**, and add any that is missing. The Frame's own
   profile is the one with bumpers. Oculus Touch is for headsets that don't offer it.
7. Android tab only: under **OpenXR Feature Groups**, leave every **Meta Quest** and
   **Meta XR** feature off, as [Valve's Unity guide](https://partner.steamgames.com/doc/steamhardware/steamframe/engines/unity)
   says.

#### Your controllers in VR

There are no controller models in the project: the headset supplies them, so they match
the controllers you hold. Two packages do the work, and both arrive with the project:

- **Valve OpenXR Utilities** 1.1.0 asks the headset for the models. It is a copy inside
  `Packages/com.valvesoftware.openxr.utils`, because installing it from GitHub needs Git
  on your PATH. To update it, replace that folder with the one from
  [Valve's repository](https://github.com/ValveSoftware/Unity).
- **Unity glTFast** turns them into Unity objects. Unity downloads it by itself.

`EnsoOpenXRFeatures` switches on **Valve Utils: Display Time** and **Valve Utils: Render
Models** for PC and Android whenever the project opens, along with the **Steam Frame
Controller Profile**, which Enso needs for the bumpers. Leave Valve's other features off.

If the headset offers no model within 3 seconds, a plain grey handle appears instead, and
the log says why (search it for `No controller model`).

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

#### If Steam's menu is in front of Enso at launch

Look at the last line at the bottom of the System panel. On the Frame it should say
**Flat window: hidden**.

- **SHOWN:** the APK was installed as a flat app. Set **Android display** to **VR app** in Frame
  Control and install it again.
- **hidden:** Enso is installed correctly, and the menu most likely comes from Steam itself. Choose **Resume**.

Steam opens that menu itself, just as Enso starts to draw, and an app can't close it. A small helper
on the headset can: `SteamFrame/enso-start-fix.py`. In Frame Control, choose **SSH** and paste:

```
curl -fsSL https://raw.githubusercontent.com/tindrum/Enso-Soundscapes-VR/unity-port/unity/SteamFrame/enso-start-fix.py -o ~/enso-start-fix.py && python3 ~/enso-start-fix.py install
```

It starts with the headset and stays when you install a new Enso. Use `status` in place of `install`
to see what it did lately, or `remove` to take it away. `status` also says whether Enso is installed as
a flat or a VR app, in case the System panel shows no **Flat window** text.

When you quit, `AndroidLaunch.cs` ends Enso's Android process, so Steam goes back to **Play**.

#### Which version is this?

Every Android build stamps its icon with the newest merged pull request it contains,
such as **#12**, and Frame Control puts that icon on the Steam poster. **#12+3** means
3 commits were made after pull request 12; **#?** means Unity couldn't find Git.
**Enso → Preview App Icon** shows what a build made now would get.

The art is `Assets/Enso/Resources/Icons/icon-1024.png`. Replace that file to change it: a
square PNG, 1024 × 1024, with nothing important in the bottom third, where the number goes.
If it's missing, builds use the placeholder in `AppIcon`. Don't set the poster by hand in
Frame Control, because it then keeps that image for every later version.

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
| `Scripts/Core` | The music, as plain C# with no Unity dependency. `ProbabilityEngine` (dice rolls), `VoiceOrbit` (when they come, and holding planets back), `PhraseEngine` (piano phrases, chord progressions, key locking), `AutoCycler` (circle-of-fifths track changes), `Conductor` (tracks, play/stop, your key/mode), `CoreGesture` (clicks and drags of the bumper on a sound orb), `PullGesture` (yanking one out of a stack), `EnsoData` (generated data). |
| `Scripts/Audio` | The synth, as plain C#. `SynthNotes` (pad, felt piano, DX7 bell, choir, tape loop, drone), `PianoBank`, `RoomFx` (tape delay, reverb, shimmer), `EnsoSynth` (mixing, envelopes, output channels). |
| `Models` | `moonbase-alpha.blend`, the Blender source of Moonbase Alpha, `sound-orb.blend`, the sound orb, and `Bedroom`, the pieces of the bedroom. |
| `Scripts/Runtime` | Unity: `EnsoApp` (starts everything), `EnsoRig` (headset/controllers/mouse), `VoiceOrb`, `OrbitArray`, `TempoOrb`, `SunAndPlanetX`, `EnergyBeams`, `BeamThreads`, `SunVolcano`, `PlanetXGrip`, `OmegaShow`, `SphereShapes`, `ShapeOnSphere`, `OrbitMenu`, `MoonGround`, `MoonBase`, `OrbShadows`, `DecorationShadows`, `MoonSuns`, `PassThrough`, `PopOutPanel`, `ControlPanel`, `AboutPanel`, `SystemPanel`, `SystemLoad`, `PanelHatch`, `HatchDome`, `Monolith`, `Bedroom`, `DoorHandle`, `GuideLetters`, `ControllerModel`, `Interaction`, `BuriedMarker`, `InstrumentBody`, `OrbStack`, `Ui3D`, `EnsoAudio`. |
| `Resources/EnsoBedroom.shader` | Everything in the bedroom (in `Bedroom.cginc`). `EnsoBedroomMask.shader` keeps the moon out of it. |
| `Resources/EnsoOrb.shader` | The planets' surface: shifting cells in shades of each planet's color. How many cells, and how far the hues stray, are at the top of `OrbSurface.cginc` beside it. |
| `Resources/EnsoInstrument.shader` | The sound orbs: their metal, glass and glowing plates (in `Instrument.cginc`). `InstrumentBody.cs` loads the shape from `Resources/EnsoInstrument/sound-orb.fbx`. |
| `Resources/EnsoControl.shader` | The dial, slider and switch on their sides (in `Control.cginc`), worked by `OrbControls.cs`. `OrbSettings.cs` says whose volume and octave an orb uses. `ControlTurn.cs` slides them round the rim. |
| `Resources/EnsoSnapRing.shader` | The light of their snap indication rings (in `SnapRing.cginc`), switched by `SnapRing.cs`. |
| `Resources/EnsoBelt.shader` | The belts: how they dent and crackle (in `Belt.cginc`). `OrbitBelt.cs` shapes them. |
| `Resources/EnsoOrbitMenu.shader` | The round menu on a planet, drawn like a simple space station (in `OrbitMenu.cginc`). Its sizes and timing are at the top of `OrbitMenu.cs`. |
| `Resources/EnsoFunnel.shader` | The black hole in the middle of that menu, and the spheres that fall in (in `Funnel.cginc`). |
| `Resources/EnsoBeamThreads.shader` | The thin threads that come loose from the beams when a planet pushes into them, and the glowing cuts. How a thread gives way is `NetPush` in `Energy.cginc`. How deep a planet gets before it explodes is `PressAtLine` in `OrbitArray.cs`, and how much it slows down is `SlowTo`. |
| `Resources/EnsoVolcano.shader`, `EnsoFireball.shader`, `EnsoSmoke.shader` | A volcano on the sun, what flies out of it, and its smoke. `SunVolcano.cs` times them. |
| `Resources/EnsoShards.shader` | A shattered planet: how its pieces fly, twirl and burn (in `Shards.cginc`). `PlanetShatter.cs` cuts them. Ring distances, planet widths and how long the pieces last are at the top of `OrbitModel` in `OrbitArray.cs`. |
| `Scripts/Editor` | `Enso → Configure Project`, the OpenXR features for the controllers, and the import settings for the samples, the moon base and the sound orb. |
| `Resources/EnsoPiano` | Salamander Grand Piano samples (Ogg), the ones the web version uses. |
| `Resources/EnsoMoon`, `Shaders` | The ground's height map, and the shaders that light the ground and the base. |
| `Tools` | Scripts that regenerate `EnsoData.cs` from the web version's JavaScript, and `moon_heights.py`, which makes the height map from `images/Apollo_15-Landing_Site.stl`. |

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

Original [Enso Soundscapes](https://enso.btribble.com/) by Bill Tribble
([source code](https://github.com/BillTribble/Enso-Soundscapes), MIT license). Piano samples: Salamander Grand
Piano V3 by Alexander Holm (CC BY 3.0). Controller models: Valve OpenXR Utilities
(BSD 3-Clause) and Unity glTFast.

[CREDITS.md](CREDITS.md) lists everything made by others, with its source and license. The app shows the
short version on the **About** panel. If you add something made by someone else, add it to both; the panel's words are in `AboutPanel.cs`.
