# Controls

> **Keep this in step with the app.** Any change to the controls must update this file in
> the same pull request. Most of them are in `Interaction.cs`, `Locomotion.cs`,
> `EnsoRig.cs`, `VoiceOrb.cs`, `TempoOrb.cs`, `OrbitMenu.cs`, `ControlPanel.cs`, `PanelHatch.cs`, `HatchDome.cs` and `Monolith.cs`, under
> `Assets/Enso/Scripts/Runtime`. The monolith also explains the controls in the app itself: its words are in
> `Assets/Enso/Resources/EnsoGuide/monolith-guide.txt`.

Both controllers work the same way. Point with the ray, then use one of three
controls. Each has one job:

- **Trigger:** press buttons, slide sliders, play notes and open the menu on a tempo orb. It never moves anything.
- **Grip:** move things. It does nothing else.
- **Bumper** (above the trigger): show or hide the control panel, or an orb's panel or belt, and pause the text on the monolith. It never moves anything.

## Trigger, grip and bumper

| Point at | Trigger | Grip and hold | Bumper |
|---|---|---|---|
| Control panel | Its buttons and sliders | Move it | Hide it in Hatch 12 |
| Green dome on Hatch 12 | Show or hide the control panel | – | Show or hide the control panel |
| Green dome on Hatch 6 | Show or hide the monolith | – | Show or hide the monolith |
| Monolith | Hold and drag to scroll its text by hand | – | Pause the text, or carry on |
| Sound orb: core | Flash, no sound | Move the orb | Show or hide its panel |
| Sound orb: halo | Play that note; hold and drag to play every note you cross | – | Show or hide its panel |
| Sound orb: panel | Its buttons and slider | Move the orb | Hide the panel |
| Tempo orb | Open its menu | Hold it and drag it along its ring | Show or hide its belt |
| Circle on the moon | – | Bring back what is buried there, then move it | – |

**Hatch 12** is straight ahead of where you start, on the ground at the edge of the moon base. Its
green dome is always there. It pulses while the control panel is hidden, and glows faintly while the panel is out. The panel always comes back to its
usual place above the hatch, facing you, even if you had moved it far away. The music plays on meanwhile, and the dome also shows in the real room. The app always starts with the panel out.

**Hatch 6** is opposite Hatch 12, on the ground behind where you start. Its dome works the same way: it pulses while the
monolith is inside. The monolith arrives in a barrier of blue light, 4 m behind where you start and
turned a little to one side, and leaves the same way. That takes about 5 seconds each way, and the dome doesn't
respond meanwhile. A short guide to the app scrolls up it, stopping at the end. Drag up to move ahead and down to go back; the text carries on
when you let go, unless it is paused. Each time it comes up, it starts from the top.

The bumper also works on an orb or the control panel while you grip it. A belt that is switched off still shows
by itself while its tempo orb passes one on another of the outer three rings.

**The menu on a tempo orb** opens around the orb when you pull the trigger on it. It stays where it opened, facing you,
while the orb moves on. All belts fold away until it closes.

| Slice | What it does |
|---|---|
| Add an orb (top) | A new orb forms where you opened the menu, twice as fast as one that returns after the start line. Orbs in the way are bumped ahead or back. A ring holds up to 8. |
| Space evenly (right) | Glides this ring's orbs back to even spacing |
| Delete an orb (bottom) | The next orb behind that place (counterclockwise, seen from above) shrinks and fades away. It lights up while you point at this slice. The last orb on a ring can't be deleted. |
| Reset orb count (left) | Brings back the usual number of orbs on this ring: added ones fade away, and missing ones form where there is most room |

- **In one move:** keep the trigger pulled and drag outward through a slice. It stretches after you, and does its job once it
  is a bit more than twice as long as the menu's radius. Until then, drag back to change your mind.
- **Or in two:** let go of the trigger and the menu stays. Then pull the trigger on a slice.
- **To cancel:** point back at the middle for about half a second, with or without the trigger, and the small black hole there sucks the whole menu in. Once it starts, there is no undo.
  Pointing there right after opening doesn't count: you have to have pointed outside it first. Pulling the trigger in the middle, or anywhere away from the menu, also cancels. The menu also closes by itself after 15 seconds without being pointed at.
- A gray slice can't be used now, for example Space evenly while the spacing is even.

The ring keeps its speed, so with more orbs its instrument gets more turns to play, and with fewer it gets fewer.
**Reset layout** brings back the usual number, and so does restarting the app.

**Orbit height** on the control panel raises or lowers all the tempo orbs, from 0.1 to 5 m.
Until you move it, they start at a height that fits you, about 40 cm above your eyes.
**Reset layout** measures you again and puts them back there.

**Re-space** on a sound orb's panel is a circuit breaker for that instrument's ring. It is gray
and does nothing until you change the spacing of the ring's tempo orbs. Then its text turns white and
a black button pops out, showing red walls. Pull the trigger on it to push it back in and return
the tempo orbs to even spacing. It stays out while you still hold one of them.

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
| Showing or hiding a sound orb's panel or a belt | One short knock |
| Hiding the control panel | A knock, a crackle as it breaks up, a pull that grows as the energy drains, and a last knock as the hatch shuts |
| Bringing the control panel back | A knock, then a fine shimmer that fades |
| The monolith arriving or leaving | A knock, then a crackle while the blue light is at work. Arriving, another knock as it turns solid |
| Pausing the monolith's text | One short knock |
| Pushing the Re-space breaker back in | One short knock |
| Reaching into a belt with an empty hand, or back out | One quick, strong punch each way; almost nothing while inside |
| Touching a tempo orb with an empty hand | Strong throb |
| Opening a tempo orb's menu, or moving onto another slice | A light tick |
| Dragging a slice outward | Grows as it stretches, then a strong knock when it does its job |
| Canceling the menu at its middle | A knock, and a stronger one when the menu is gone |

The control panel's rumbles are in both hands, twice as strong in the one you used.
Touching means the controller itself, not its ray.

## Notes on the halo

The halo around a sound orb is a clock face of one octave. **Notes** on the orb's panel chooses between two views:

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

The **<** and **>** arrows on the orb's panel move the notes you play
down or up by half an octave, and the line swings round to its new place. The panel names the lowest and
highest note, which can go from C1 (33 Hz) to B6 (1976 Hz). Each orb remembers its octave. The arrows
don't change the notes the music plays.

**Dragging** with the trigger held plays each note you cross. A fast sweep is spread out to about
22 notes a second. If you get further ahead than that, some notes are skipped, but the one you end on always
plays. The core and the panel are silent, and the notes start again when you are back on the halo.

What lights up:

- **A note you play** flashes in a much brighter color, shifted a little round the color wheel, then fades.
- **A note the music plays** glows softly for as long as it sounds, whatever octave it is in.

## Thumbstick

| When | Push | What it does |
|---|---|---|
| Holding the control panel or a sound orb | Forward or back | Push it away or pull it closer |
| Holding a tempo orb | Along its ring, as you see it | Steer it around the ring |
| Holding nothing, **Warp** mode | Forward, then let go | Warp to the circle (pull the trigger to cancel) |
| | Left or right | Turn 45° |
| | Back | Turn around |
| Holding nothing, **Push to move** mode | Any way | Glide that way, relative to where you look |

Choose the mode on the control panel. After you let go of something, let the
thumbstick spring back to the middle before it moves you again.

The other buttons and the thumbstick clicks aren't used.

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
| Right button and drag | Look around |
| **W** **A** **S** **D** | Walk |
