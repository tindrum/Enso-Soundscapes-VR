# Controls

> **Keep this in step with the app.** Any change to the controls must update this file in
> the same pull request. Most of them are in `Interaction.cs`, `Locomotion.cs`,
> `EnsoRig.cs`, `VoiceOrb.cs`, `TempoOrb.cs`, `OrbitMenu.cs`, `ControlPanel.cs`, `PanelHatch.cs`, `HatchDome.cs` and `Monolith.cs`, under
> `Assets/Enso/Scripts/Runtime`. The monolith also explains the controls in the app itself: its words are in
> `Assets/Enso/Resources/EnsoGuide/monolith-guide.txt`.

Both controllers work the same way. Point with the ray, then use one of three
controls. Each has one job:

- **Trigger:** press buttons, slide sliders, play notes, work the core of a sound orb and show or hide a tempo orb's belt. It never moves anything.
- **Grip:** move things. It does nothing else.
- **Bumper** (above the trigger): open the menu on a tempo orb, show or hide the control panel, and pause the text on the monolith. It never moves anything.

## Trigger, grip and bumper

| Point at | Trigger | Grip and hold | Bumper |
|---|---|---|---|
| Control panel | Its buttons and sliders | Move it | Hide it in Hatch 12 |
| Green dome on Hatch 12 | Show or hide the control panel | – | Show or hide the control panel |
| Green dome on Hatch 6 | Show or hide the monolith | – | Show or hide the monolith |
| Monolith | Hold and drag to scroll its text by hand | – | Pause the text, or carry on |
| Sound orb: core | Drag sideways for the octave, up or down for the volume; pull and let go to switch notes | Move the orb | – |
| Sound orb: halo, the ring of notes | Play that note; hold and drag to play every note you cross | – | – |
| Tempo orb | Show or hide its belt | Hold it and drag it along its ring | Open its menu |
| Circle on the moon | – | Bring back what is buried there, then move it | – |

**Hatch 12** is straight ahead of where you start, on the ground at the edge of the moon base. Its
green dome is always there. It pulses while the control panel is hidden, and glows faintly while the panel is out. The panel always comes back to its
usual place above the hatch, facing you, even if you had moved it far away. The music plays on meanwhile, and the dome also shows in the real room. The app always starts with the panel out.

**Hatch 6** is opposite Hatch 12, on the ground behind where you start. Its dome works the same way: it pulses while the
monolith is inside. The monolith arrives in a barrier of blue light, 4 m behind where you start and
turned a little to one side, and leaves the same way. That takes about 5 seconds each way, and the dome doesn't
respond meanwhile. A short guide to the app scrolls up it, stopping at the end. Drag up to move ahead and down to go back; the text carries on
when you let go, unless it is paused. Each time it comes up, it starts from the top.

**The core of a sound orb** is its only control. There is no panel beside it. Point at the orb and its name and
notes appear above it, and a letter on every note. They fade when you look for something else. Hold the trigger on the core, then:

- **Drag right or left** to roll the notes you play up or down. See *Notes on the halo* below.
- **Drag up or down** to fill the core with light, or drain it. That is the volume. The ball starts a bit under half full.
- **Drain it all the way** to mute the instrument. The orb goes gray. Drag up to bring it back.
- **Let go without dragging** to switch between all 12 notes and only the notes in the key.

Whichever way you drag first counts until you let go, so rolling the octave can't change the volume. You can drag past the
edge of the core.

**Tilting a sound orb:** grip it with one hand and push the other hand's **thumbstick**. The orb's face turns the way you
push, faster the farther you push, and stays at that angle when you let go, even if you walk around it. **Press that thumbstick in**, still gripping the orb, to
turn it back to face you. From then on it follows you again. **Reset layout** does that for all of them.

The bumper also works on a tempo orb or the control panel while you grip it. A belt that is switched off still shows
by itself while its tempo orb passes one on another of the outer three rings.

**The menu on a tempo orb** opens around the orb when you press the bumper on it. It stays where it opened, facing you,
while the orb moves on. All belts fold away until it closes.

| Slice | What it does |
|---|---|
| Add an orb (top) | A new orb forms where you opened the menu, twice as fast as one that returns after the start line. Orbs in the way are bumped ahead or back. A ring holds up to 8. |
| Space evenly (right) | Glides this ring's orbs back to even spacing |
| Delete an orb (bottom) | The next orb behind that place (counterclockwise, seen from above) shrinks and fades away. It lights up while you point at this slice. The last orb on a ring can't be deleted. |
| Reset orb count (left) | Brings back the usual number of orbs on this ring: added ones fade away, and missing ones form where there is most room |

- **In one move:** keep the bumper down and drag outward through a slice. It stretches after you, and does its job once it
  is a bit more than twice as long as the menu's radius. Until then, drag back to change your mind.
- **Or in two:** let go of the bumper and the menu stays. Then press the bumper on a slice. While the menu is open, the trigger works on it too.
- **To cancel:** point back at the middle for about half a second, with or without the bumper, and the small black hole there sucks the whole menu in. Once it starts, there is no undo.
  Pointing there right after opening doesn't count: you have to have pointed outside it first. Pressing the bumper or trigger in the middle, or anywhere away from the menu, also cancels. The menu also closes by itself after 15 seconds without being pointed at.
- A gray slice can't be used now, for example Space evenly while the spacing is even.

The ring keeps its speed, so with more orbs its instrument gets more turns to play, and with fewer it gets fewer.
**Reset layout** brings back the usual number, and so does restarting the app.

**Orbit height** on the control panel raises or lowers all the tempo orbs, from 0.1 to 5 m.
Until you move it, they start at a height that fits you, about 40 cm above your eyes.
**Reset layout** measures you again and puts them back there.

**If your headset doesn't report bumpers,** the **A** or **X** button does the same
job. That happens when it presents its controllers as Oculus Touch, which has no bumpers.
The bottom of the control panel shows what each controller reports: how hard the grip is
squeezed, from 0 to 1 (it takes hold at 0.25), whether the bumper is pressed, and the
controller's name.

You can also reach into a tempo orb and grip it directly, without the ray. It slips
free if your hand strays too far above or below its ring.

## What you feel

| When | Rumble |
|---|---|
| Holding a tempo orb | Steady; stronger while its belt shows, strongest just before it slips free |
| Showing or hiding a belt | One short knock |
| Hiding the control panel | A knock, a crackle as it breaks up, a pull that grows as the energy drains, and a last knock as the hatch shuts |
| Bringing the control panel back | A knock, then a fine shimmer that fades |
| The monolith arriving or leaving | A knock, then a crackle while the blue light is at work. Arriving, another knock as it turns solid |
| Pausing the monolith's text | One short knock |
| Rolling a sound orb's core | A light tick at each note |
| Filling its core to the top, or draining it | One short knock |
| Reaching into a belt with an empty hand, or back out | One quick, strong punch each way; almost nothing while inside |
| Touching a tempo orb with an empty hand | Strong throb |
| Opening a tempo orb's menu, or moving onto another slice | A light tick |
| Dragging a slice outward | Grows as it stretches, then a strong knock when it does its job |
| Canceling the menu at its middle | A knock, and a stronger one when the menu is gone |

The control panel's rumbles are in both hands, twice as strong in the one you used.
Touching means the controller itself, not its ray.

## Notes on the halo

The halo around a sound orb is a clock face of one octave. A short pull of the trigger on the core switches between two views:

- **All 12:** the chromatic scale in order of pitch, rising counterclockwise, with C at 12:

  | 12 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 |
  |---|---|---|---|---|---|---|---|---|---|---|---|
  | C | B | B♭ | A | A♭ | G | F♯ | F | E | E♭ | D | D♭ |

- **Only the key:** the notes of the current key in equal slices, in the order of the circle of fifths,
  clockwise from the key's tonic at 12. Neighbors sound good together, but the pitch jumps up and down.

**Colors** run from dark red through orange, yellow, green and blue to light purple. With all 12 notes, dark red is
the lowest note and light purple the highest, and the colors move round with the octave. In the key, every note
keeps its own color, whatever the octave or key: C is always dark red and B always light purple.

The **white line**, in a magenta glow, is where the octave starts. With all 12 notes it stands between the lowest and the
highest. In the key it stands just before the lowest, going clockwise.

**Rolling the core** moves the notes you play. Right is always higher. The white line turns with your hand, and the
new lowest note plays quietly at each step:

- With all 12 notes, each slice is a semitone, so a full turn of the line is one octave. The line turns counterclockwise as you go up.
- In the key, each slice is about a fifth, so a full turn is four octaves. The line turns clockwise as you go up.

A full turn takes about 45 cm of dragging at an orb 2 m away. The words above the orb name the lowest and
highest note, which can go from C1 (33 Hz) to B6 (1976 Hz). Each orb remembers its octave. This doesn't
change the notes the music plays.

**Dragging** with the trigger held plays each note you cross. A fast sweep is spread out to about
22 notes a second. If you get further ahead than that, some notes are skipped, but the one you end on always
plays. The core plays nothing when you cross it, and the notes start again when you are back on the halo.

What lights up:

- **A note you play** flashes in a much brighter color, shifted a little round the color wheel, then fades.
- **A note the music plays** glows softly for as long as it sounds, whatever octave it is in.

## Thumbstick

| When | Push | What it does |
|---|---|---|
| Holding the control panel or a sound orb | Forward or back | Push it away or pull it closer |
| Holding a tempo orb | Along its ring, as you see it | Steer it around the ring |
| The other hand holds a sound orb | Any way | Tilt that orb. Press the stick in to turn it back to face you |
| Holding nothing, **Warp** mode | Forward, then let go | Warp to the circle (pull the trigger to cancel) |
| | Left or right | Turn 45° |
| | Back | Turn around |
| Holding nothing, **Push to move** mode | Any way | Glide that way, relative to where you look |

Choose the mode on the control panel. After you let go of something, let the
thumbstick spring back to the middle before it moves you again.

The other buttons aren't used.

## Mouse and keyboard, in the Unity Editor

These work when you press Play without a headset.

| Mouse or key | Stands in for |
|---|---|
| Move the mouse | Pointing the ray |
| Left button | Trigger |
| **G** or the middle button | Grip |
| **F** | Bumper |
| Mouse wheel while gripping | Push away or pull closer |
| **Space**, **X**, **Q**, **E** | Thumbstick forward, back, left, right |
| **I**, **K**, **J**, **L** while gripping a sound orb | The other hand's thumbstick: tilt it up, down, left, right |
| **O** while gripping a sound orb | Pressing that thumbstick in: turn it back to face you |
| Right button and drag | Look around |
| **W** **A** **S** **D** | Walk |
