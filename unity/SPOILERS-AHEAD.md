# Spoilers ahead

**Stop here if you want to find Enso's surprise by yourself.** This file gives all of it away: how it starts, what happens, and how it is made.

Scroll down to read on.

<br><br><br><br><br><br><br><br><br><br><br><br><br><br><br><br><br><br><br><br><br><br><br><br>

> **Keep this file in step with the app,** like [CONTROLS.md](CONTROLS.md). Whatever is about the surprise goes here, and not in `README.md`, `CONTROLS.md`,
> `CREDITS.md`, `HEALTH-AND-SAFETY.md` or the players' guide in `docs/`.

## How it starts, and how to avoid it

Stand where the monolith comes out, beyond Hatch 6, and call it up. It is built around you and holds you inside. After 30 seconds, a light show of three
and a half minutes begins, and then a bedroom. It happens once in every run of the app.

**The light show has the strongest flashing in Enso.** With **Photosensitive safe** unchecked, up to 57% of the picture flashed faster than three times a second in our
films of it. With it checked, no part did. The show keeps the setting that it started with. See [HEALTH-AND-SAFETY.md](HEALTH-AND-SAFETY.md).

- **To avoid it completely:** don't stand on that spot when you call up the monolith.
- **If you are inside:** point at the red light on Hatch 6 and press the trigger or the bumper within the 30 seconds.
- **Once the show has begun:** take the headset off. That is the quickest and surest way. The same red light should also end the show. Leaving
  by that light has worked on a headset, but we don't know whether anyone has tried it during the show.

## Inside the monolith

If you stand on its spot when you call it
up, it is built around you. The thumbsticks then only move you inside it, and a teleport can't take you out. The sound orbs, the EagleCat, the panels and the
other hatches' domes are out of sight until you are free, and the rays reach only the dome on Hatch 6. It is now a dim red, like an exit sign, and pulses slowly, then faster and faster until the journey starts.
Point through the wall at it and press the trigger or the bumper to send the monolith away. Once the light show has begun, the panels are inside their hatches, and stay there when you are back on the moon.

In the bedroom that the journey leads to, the thumbsticks keep you off the walls and the furniture. The rays reach only what is in the room. You leave
through the doorway without a door, on foot or with the thumbsticks. You can teleport through it to any place on the moon that you can see and that is within your usual reach. The two closet doors don't open, but their handles turn, and you can peek through the gap between them and through the keyholes under the handles.
You see the tempo orbs on the moon through the doorway, but none that pass through the room, and they are out of reach. Enso's music plays on unheard. Both come back when you are through the doorway. If you had stopped the music, it starts again here. The first time you come within 2.4 m of the doorway, *Felt & Mist* starts from its beginning, unheard, with **Auto-cycle** on. So music is under way when you step out, and your own key is gone if you had picked one.
The paintings turn on their nails but don't come off the wall. One that swings back may come to rest a little off level.

The sound orbs play on while they are hidden. The red light pulses once in 4 seconds at first and twice a second at the end.

To start the journey at once in the Unity Editor, press Play, bring the monolith out, right-click the title of the Monolith component in the Inspector and choose
*Start The Journey Now*.

**For now, the Mandelbrot set is no part of the surprise:** it is on the monolith each time that arrives, no trip needed, and its controls are in [CONTROLS.md](CONTROLS.md) too. `SetFirst` near the top of `Monolith.cs` does that.
What follows here and further down is how it is with `SetFirst` set to `false`, apart from the zoom itself, which is the same.

After the bedroom the monolith has no text, and the way in is closed. The Mandelbrot set is on its front instead: see *The Mandelbrot set on the monolith* below. To
see it at once in the Unity Editor, press Play and choose **Enso → Go To Blank Monolith**.

## Controls

| Point at | Trigger | Grip and hold | Bumper |
|---|---|---|---|
| The planes of light in the Stargate show | Hold to drop things on them, four a second (at most two with **Photosensitive safe** checked, however fast you click and with both hands together). See *In the Stargate show* below | – | – |
| Door handle in the bedroom | – | Turn it down as far as your hand goes; it springs back | – |
| Painting in the bedroom | – | Push it aside; let go and it swings back. Set it nearly level and it snaps to level | – |
| Front of the monolith after the bedroom: the Mandelbrot set | Hold to steer. It zooms toward where you point, a little faster than by itself | – | Stop it, or let it go on. While it is stopped, it still moves as long as you steer |

On its other sides, shooting the monolith still raises the shield. On the front it doesn't while the Mandelbrot set is there.

### In the Stargate show

While planes of light rush past, hold a trigger to drop things on them. Each lands on one of the three planes on that side. The thumbsticks don't
move or turn you meanwhile. "Same hand" is the one whose trigger drops, and what you set stays set when you let go of the stick.

| What rushes past | What you drop | Thumbstick, same hand | Thumbstick, other hand |
|---|---|---|---|
| Bars and music staves | Whole and half notes in neon colors | – | – |
| Blocks of color | Cyan, magenta and dark orange circles, like colored glass | – | – |
| Outlines of shapes | Neon outlines | Up: squares. Right: triangles. Down: hexagons. Left: plus signs | The way you push is the color on a color wheel, with red at the top. The ray shows it |
| Clouds | Circles that ripple and change the colors | – | – |
| Flags above and below you | Solid black triangles | Up: larger. Down: smaller | They point the way you push. Up is away from you |

In the desktop preview, Space, E, X and Q stand in for up, right, down and left on the same hand, and I, L, K and J on the other hand.

### What you feel

| When | Rumble |
|---|---|
| Dropping something on the planes of light in the Stargate show | A light tick for each one |
| Starting to steer the Mandelbrot set | A light tick |
| Turning a door handle | Faint, with a knock where it stops |
| Pushing a painting aside | Faint, more when it moves faster; a knock when it is level |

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

### With "Photosensitive safe" checked

The show runs at a tenth of its speed and much dimmer, pure red turns to coral, both eyes see the same colors, and the trigger
drops at most two things a second, however fast you click and with both hands together. The numbers start with `Calm` at the top of `StargateShow.cs`.

## The Mandelbrot set on the monolith

When you are back on the moon, the whole set stands on the front of the monolith, with its long thread pointing up. After a moment it begins to grow. Every ride ends at one of 36 tiny copies of the whole set, like the endings of a choose-your-own-adventure story.

- **Steering:** hold the trigger, and it zooms toward your ray. If you point at plain color, the nearest edge of the set slides over to your ray.
- **The endings:** six copies in each of six areas: the spike at the top, the left and right side branches, the left and right clefts between the head and the body, and the dimple at the bottom. They are at different depths, all have a lot of color around them,
  and none is a mirror image of another, so the left is not the right over again. The copy nearest to your ray is ahead of you, and that changes as you steer. At first you steer freely, only the last copy in view never slips out of it.
  About 40% of the way in, the pull toward the one ahead begins to grow, until you can't miss it. You go into its black, and when all is black, it is over: the monolith is plain.
- **Caught in the black:** steer at the black, the inside of the set, for most of a second while more than 60% of the front is black, or while the last copy slips out of view, and there is no way back to the copies. It zooms on into the black, even if you let go or press the bumper. You can still steer
  within the black. When everything is black, it is over: the monolith is plain from then on, and shooting its front raises the shield again. Only steering gets you caught early.
- **The beam:** while you point at the front, trigger or not, the beam slowly takes on the color it points at, and the colors wander down it to your hand. Over black it keeps the last color. When it is over, it turns white.
- **By itself:** it picks one of the copies at random, heads for it, and slowly turns so that it stands upright when you get there.
- **How long:** about 45 to 60 seconds if you steer all the way, and 55 to 85 by itself. About 1.6 times that with "Photosensitive safe" checked.
- **It ends** when you put the monolith away. When you call it up again, the guide is back.
- It stands still while you look away, and then uses no processor time.
- **With "Photosensitive safe" checked** it is slower and less than half as bright.

| To change | Look at |
|---|---|
| Speed, turning, how fast it follows your hand, size of the pictures | The top of `MandelbrotRide.cs` |
| How much black catches you | `CaughtFrom` in `MandelbrotRide.cs` |
| How fast the beam changes color | The top of `BeamColors.cs` |
| The colors | `Wheel` and the lines after it in `MandelbrotPainter.cs` |
| When the pull toward a copy begins, and when you can't resist it any more | `PullFrom` and `PullFull` in `MandelbrotRide.cs` |
| The 36 copies | `MandelbrotEnds.cs`. `Tools/mandelbrot_ends` finds others. Deeper ones make for longer rides |
| Its brightness with "Photosensitive safe" checked | `CALM_BRIGHT` in `MonolithFractal.cginc` |
| How many threads work on it | `MostThreads` in `MonolithFractal.cs` |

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

| Where in the project | What's there |
|---|---|
| `Models/Bedroom` | The Blender files of its pieces |
| `Bedroom.cs`, `DoorHandle.cs`, `WallPainting.cs`, `PictureSwing.cs` | The room, its door handles and its paintings |
| `Resources/EnsoBedroom.shader` | Everything in the bedroom (in `Bedroom.cginc`). `EnsoBedroomMask.shader` keeps the moon out of it. |

## Builder's notes

The companion of [DESIGN.md](DESIGN.md), which leaves the surprise out. *Daniel's rules* were asked for. *Claude's choices* filled gaps and can be changed freely.

### How the parts connect

`Monolith.cs` starts everything, and each part hands over to the next:

| Call | Does |
|---|---|
| `StargateShow.Begin(look, done)`, `Cancel()` | Runs the show, facing the way you look, and calls `done` when everything is white |
| `Bedroom.Begin(monolith)` | Opens the room in the monolith's place. It calls the monolith's `MakeRoom()` at once, and `StandAgain()` when you are through the doorway |
| `Locomotion.Limit`, `GroundAt`, `MoveTo` | Where you may go, and putting you somewhere |
| `Pointer.Only`, `Pointer.Sees` | Which one collider, or which layers, the rays reach |
| `OrbitArray.Seen` | Which tempo orbs are drawn, by where they are |
| `EnsoAudio.Ambience` | How loud Enso's own music is meanwhile |

If you change one of those shared classes, try the journey again.

### Inside the monolith

- **Daniel's rules:** built around you, it holds you, and stops you short of its walls. Almost black inside, but bright things show. The hatch light must stay visible and usable: it is the way out. Panels, domes,
  the EagleCat and the sound orbs are hidden. The light is a dim exit-sign red and pulses faster as the time comes. Thirty seconds, once in each run. Afterward the monolith is blank until it is put away and called up again.
- **Claude's choices:** ending the show with the red light doesn't use up the one journey. Stepping out in your real room frees you. The energy beams don't take the monolith away during a journey. The pulse stops at twice a second, always,
  because fast red flashing is the riskiest.
- **Tune:** `JourneyAfter` and the numbers around it in `Monolith.cs`; `ExitPace` and `ExitFastest` in `HatchDome.cs`.
- **Trap:** draw order. The dark box is at queue 3900, the show at 3910 to 4000, and the hatch light at 4010, so that it shows through both.

### The light show

- **Daniel's rules:** after the end of *2001*, without the eyes. Every picture, material and sound can be swapped. Each part gets its own thing to drop, steered by the thumbsticks, and nothing that leaves rings around shapes. The rippling circles are only for the clouds.
  The colorful pictures are far off, the plainer ones near, see-through and at the edge of those behind, so that you are led to look around.
- **Claude's choices:** the music, an original piece made from free samples. Slightly different flag colors for each eye. The nearest three eighths of the pictures are the plainest. The show measures how plain each picture is, so new ones need no setup.
- **Tune:** everything is at the top of `StargateShow.cs`. `StartAt` skips ahead. The numbers for the calm version start with `Calm`.
- **Traps:** the times are in `Tools/stargate_music.py` too. Keep `CalmBright` at 0.35 or less, or its swings count as flashes. `Stargate.cginc` has room for 16 drops on each plane. The show also uses layer 30, like the panels' camera.

### The bedroom

- **Daniel's rules:** plain pale walls and no visible lamps. You face the bed at first, held so until the white begins to clear. Paintings never come off the wall, may rest up to 3 degrees off, and snap when nearly level. Tempo orbs show through the doorway and never in the room.
  The monolith always stands there when you have walked out, however you got into the room. `Bedroom.Begin` sees to that, so use it for any new way in.
  Enso's music plays on unheard, and is started if you had stopped it. *Felt & Mist*, for its forlorn sound, begins when you reach the place where the waltz softens (`SongOutside` in `Bedroom.cs`). The panels stay away until you call them. Each piece is its own Blender file.
- **Claude's choices:** *The Hay Wain* as the pastoral, the closet opposite the sofa, the half-size Sputnik, the fleurs-de-lis, and when the waltz fades.
- **Traps:** `EnsoBedroomMask.shader` draws the walls' depth before and after the moon, and Unity sorts by `sortingOrder` before the queue, so everything in the room is at 100 or above. The order of the desk, its shadow and the paper matters: the shadow once darkened the paper. The room has about
  179,000 triangles. If it stutters, simplify `bed.blend` and `sofa.blend` first.
- **Size, since version 1.1:** 8.1 by 13.2 m, 15% smaller each way than before, with the ceiling as high as it was. The circles on the walls are still 0.3 m apart: 27 to a short wall and 44 to a long one. Columns 0, 4 and 6 of `plaster-normal.png` hold the same circles, so that one goes on round every corner. The diamonds on the floor are 0.3 m each way, and the star is still 3 m.

### The Mandelbrot set

- **Daniel's rules:** on the front of the monolith when it is blank after the trip. The trigger steers it. The way into the bedroom stays closed. Past 60% black you can't steer out of it, and all black ends it, without a fade: the same black is the monolith's. The beam slowly turns to the colors you point at,
  holds the last over black, and is white at the end. Every ride ends at one of six tiny copies in each of six areas, at different depths, and the ones on the left are not mirror images of those on the right.
  You steer where you want, and are nudged into one of the areas and on to a copy.
- **Claude's choices:** everything else: you are only caught while you point at the black itself for 0.8 seconds, it stays plain after that, the beam's colors are stronger than the picture's, left alone it ends at a copy too, the bumper stops it, the colors, the speed, which 36 copies, and how the pull toward them grows.
- **How it works:** pictures are painted on up to three background threads, a new one about every second, each of a smaller part than the last. The newest five are stretched and laid over each other. A new picture goes to the
  graphics chip in strips, one in each frame. `DeepNumber.cs` is a number with 36 decimal places, for the middle of each picture; all other points are followed by their small distance from it. `MandelbrotEnds.cs` is the list of copies.
- **If it is slow:** it paints smaller pictures by itself when one takes more than 1.7 seconds, and zooms more slowly if even that is not enough.
- **Trap:** it is drawn on the same surface as the monolith and doesn't write depth, so that the shield and the blue squares still cover it.
- **Measured outside Unity:** on a film of a ride of a minute at full strength, at most 1.1% of the picture flashed more than three times a second at any moment. With "Photosensitive safe" checked, at most 0.2% did
  (single spots reached 4), at the normal speed of the ride rather than its slower one. In 347 simulated rides, with hands that moved at random, all ended at a copy or in the black on the way. Not an official test. **Not run in Unity or on the headset yet.**

### What has been tried on the headset

In build #62, being held inside, the show, leaving by the light and going in again all worked. **No later change to the surprise has been reported on the headset.** That includes: the things you drop in each part, the sheen and the breaking sound (#71), hidden sound orbs and the faster pulse (#72),
the near and far pictures (#76), the bedroom's fixes (#80, #81), the hidden painting and the alcoves (#82, #83), tempo orbs through the doorway (#84), the limit on fast clicking in the show (#89), the waltz that plays on softly in the doorway and ends just outside (#90), the song that you step out to (#91), the monolith that always stands there when you leave (#93), teleporting far out through the doorway (#108), and the smaller room and the keyholes of version 1.1. Daniel did open the bedroom from the Editor's menu at #76.
