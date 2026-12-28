# Controls

> **Keep this in step with the app.** Any change to the controls must update this file in
> the same pull request. Most of them are in `Interaction.cs`, `Locomotion.cs`,
> `EnsoRig.cs`, `VoiceOrb.cs`, `OrbControls.cs`, `OrbStack.cs`, `CoreGesture.cs` and `StickGesture.cs` (in `Scripts/Core`), `TempoOrb.cs`, `OrbitMenu.cs`, `PopOutPanel.cs`, `ControlPanel.cs`, `SystemPanel.cs`, `PanelHatch.cs`, `HatchDome.cs` and `Monolith.cs`, under
> `Assets/Enso/Scripts/Runtime`. The monolith also explains the controls in the app itself: its words are in
> `Assets/Enso/Resources/EnsoGuide/monolith-guide.txt`. The players' guide in `docs/`, at the top of the repository, explains them too, so update it as well.
> It is meant to be a public website, so it leaves out the surprise in the monolith.

Both controllers work the same way. Point with the ray, then use one of three
controls. Each has one job:

- **Trigger:** press buttons, slide sliders, turn dials, flip switches, play notes and show or hide a tempo orb's belt. It never moves anything.
- **Grip:** move things. It does nothing else.
- **Bumper** (above the trigger): work the octave, volume and notes of a sound orb, open the menu on a tempo orb, show or hide a panel, and pause the text on the monolith. It never moves anything.

## Trigger, grip and bumper

| Point at | Trigger | Grip and hold | Bumper |
|---|---|---|---|
| Control panel, About or System | Its buttons and sliders | Move it | Hide it in its hatch |
| Green dome on Hatch 12, 3 or 9 | Show or hide that hatch's panel | – | Show or hide that hatch's panel |
| Green dome on Hatch 6 | Show or hide the monolith | – | Show or hide the monolith |
| Monolith | Hold and drag to scroll its text by hand | – | Pause the text, or carry on |
| The planes of light in the Stargate show | Hold to drop things on them, four a second (two with **Photosensitive safe** checked). See *The Stargate show* below | – | – |
| Sound orb: halo, the ring of notes | Play that note; hold and drag to play every other note you cross | Move the orb, and any stacked with it | Drag sideways for the octave, up or down for the volume; click to switch notes |
| Sound orb: core, or the rim and wall round the outside | – | The same | The same |
| Sound orb: dial, slider or switch on its sides | Work it | The same | The same |
| Tempo orb | Show or hide its belt | Hold it and drag it along its ring | Open its menu |
| Sun | Set off a volcano | – | – |
| Planet X | – | Turn it in place | – |
| Door handle in the bedroom | – | Turn it down as far as your hand goes; it springs back | – |
| Painting in the bedroom | – | Push it aside; let go and it swings back. Set it nearly level and it snaps to level | – |
| Circle on the moon | – | Bring back what is buried there, then move it | – |

**Three panels pop out of hatches** on the ground at the edge of the moon base, placed like the hours on a clock:

| Hatch | Where | Panel | Bar at the top |
|---|---|---|---|
| **12** | Straight ahead of where you start | **Control panel:** play, volume, tracks, key and mode, moon or real room, Reset layout, and what plays next | Blue |
| **3** | To your right | **About:** who made the original Enso Soundscapes, Bill Tribble, where to find it, and the other credits | Green |
| **9** | To your left | **System:** frame rate and CPU load, the settings below, and what the controllers report | Yellow, orange or red, with the load |

Each hatch's green dome is always there. It pulses while its panel is inside, and glows faintly while the panel is out. A panel always comes back to its
usual place at the edge of the moon base, straight out from its hatch, facing you, even if you had moved it far away. The music plays on meanwhile, and the domes also show in the real room. The app always starts with the control panel out and the other two inside.

**Where things start:** the panels and the six sound orbs start on one circle, 2.35 m from the middle, just outside the base's buildings.
The Felt Piano is halfway between Hatches 12 and 3, and the DX7 Glass Bell halfway between Hatches 9 and 12. The other four are spread evenly behind you: from Hatch 3
round to Hatch 9, the Sub-Bass Pedal, Revox Tape Loop, CS-80 Ribbon Pad and Spectral Choir. **Reset layout** puts everything back there.

**Hatch 6** is opposite Hatch 12, on the ground behind where you start. Its dome works the same way: it pulses while the
monolith is inside. The monolith arrives in a barrier of blue light, 4 m behind where you start and
turned a little to one side, filling in from the bottom up, and leaves in another, from the top down. That takes about 5 seconds each way, and the dome doesn't
respond meanwhile. A short guide to the app scrolls up it, stopping at the end. Drag up to move ahead and down to go back; the text carries on
when you let go, unless it is paused. Each time it comes up, it starts from the top.

The energy beams sweep past the monolith when the app has run for more than 7 hours. Before they get there it leaves by itself: blue squares cover it
and stay, turn yellow, orange and red, and blink out with a crash after about 5 minutes. The blue lines between them stay blue until the end. Use the dome meanwhile to make them go at once.
Then the dome stays dark and does nothing until the beams are past.

While the monolith is there, the thumbsticks take you no closer to it than 30 cm. If you stand on its spot when you call it
up, it is built around you. Then they only move you inside it, and a teleport can't take you out. The sound orbs, the EagleCat, the panels and the
other hatches' domes are out of sight until you are free, and the rays reach only the dome on Hatch 6. It is now a dim red, like an exit sign, and pulses slowly, then faster and faster until the journey starts.
Point through the wall at it and press the trigger or the bumper to send the monolith away. Once the light show has begun, the panels are inside their hatches, and stay there when you are back on the moon. Steps in your real room are never limited.

In the bedroom that the journey leads to, the thumbsticks keep you off the walls and the furniture. The rays reach only what is in the room. You leave
through the doorway without a door, on foot or with the thumbsticks. The two closet doors don't open, but their handles turn, and you can peek through the gap between them.
You see the tempo orbs on the moon through the doorway, but none that pass through the room, and they are out of reach. Enso's music plays on unheard. Both come back when you are through the doorway. If you had stopped the music, it starts again here.
The paintings turn on their nails but don't come off the wall. One that swings back may come to rest a little off level.

**The settings of a sound orb** are on the bumper, anywhere on the orb. The octave and the volume also have a dial and a slider on its sides, for the trigger; see below. Point at the orb and its name and
notes appear above it, and a letter on every note. They fade when you look for something else. Hold the bumper anywhere on the orb, then:

- **Drag right or left** to change the octave you play in. Right is higher and left is deeper, like the keys of a piano. See *Notes on the halo* below.
- **Drag up or down** to make it louder or quieter. It starts a bit under the middle.
- **Drag it all the way down** to mute the instrument. The orb goes gray. Drag up to bring it back.
- **Click** to switch between all 12 notes and only the notes in the key.

**The core shows both settings**, like the artificial horizon in an airplane. The yellow airplane stays still and the world moves behind it:

| You see | It means |
|---|---|
| More brown ground | Louder. At full volume the nose points almost straight down, and it is all ground |
| More blue sky | Quieter. When muted the nose points almost straight up: all sky, and gray |
| The horizon turns counterclockwise, so the black line leans left | A deeper octave |
| The horizon turns clockwise, so the black line leans right | A higher octave |
| The black line across the horizon | It is upright at the middle of the octaves, and always in sight, even when the horizon isn't. The white marks on the edge are one octave apart |

You don't turn the gauge itself. It only follows the bumper's drags.

How it tells them apart, with distances for an orb up to 2 m away:

| Bumper | What it means |
|---|---|
| Let go within 0.3 seconds, less than 10 cm from where you pressed | A click, even if your hand shook |
| Let go within 0.3 seconds, but farther away | A **missed click**: nothing changes, and the core turns see-through for a moment |
| Held longer, within 30° of level or of upright | A drag, from where you pressed. The first 3 cm don't count |
| Held longer, at more of a slant | Neither yet: the core is see-through and the setting is back where it was. Line it up better to carry on, or let go to cancel |
| Held longer, without moving | Nothing, shown like a missed click |

You can drag past the edge of the orb.

**Orb control** on the System panel sets how strict this is. *Simple*, the setting it starts with, is the table above. With *Advanced*, a slanted drag
changes the octave and the volume together. Only within 5° of level or upright does a drag change just one of them, and no drag is too slanted.
Clicks and missed clicks stay the same. It also sets how strict the gripping hand's thumbstick is; see *Rolling a sound orb*. Enso remembers your choice.

The core and the letters always stay upright, however the orb is rolled. An orb that lies flat, within 10° of level, has no upright, so there
"up" means away from you, both for how the core is drawn and for the bumper. Dragging up is then dragging away from you.

**The controls on the sides of a sound orb** are worked with the trigger. They stay in reach in a stack, so you can set each orb by itself. The sides
face left and right, so turn the orb or the stack with the other hand's thumbstick to see them straight on.

| Control | What to do with the trigger | What it does |
|---|---|---|
| **OCTAVE** dial, on the left | Hold it and push that hand's thumbstick right or left, or drag right or left | Right is higher, left is deeper. Straight up is the middle. The six marks are the octaves C1 to C6 |
| **VOLUME** slider, on the right | Hold it and push that hand's thumbstick up or down, or drag up or down. You can also pull the trigger anywhere on its slot | Up is louder. All the way down is muted |
| Blue cover, under the dial | Pull | Opens or closes it |
| Switch under the cover | Pull, with the cover open | Flips it between **FOLLOW** and **LOCAL** |

- **With the thumbstick,** a small push is slow, for fine changes. A full push takes about 4 seconds across the whole dial and 1.5 seconds across the slider. Once
  you use it, moving your hand no longer counts until you pull the trigger again. The stick does nothing else meanwhile, even if a hand is gripping the orb. Slanted pushes
  follow **Orb control**, as for rolling.
- **FOLLOW** (switch down): in a stack, the orb sounds like the first orb, the one in front, and its artificial horizon matches that one. The dial and slider stay where they are and
  keep the orb's own settings. You can still move them, but you won't hear that until the orb is on its own settings again. The bumper changes what you hear, so on an orb that follows
  it changes the first orb and all that follow it.
- **LOCAL** (switch up): the orb uses its own volume and octave, as set on its dial and slider, in any stack.
- **By itself, or in front,** an orb always uses its own settings, wherever the switch is. Take one out of a stack and it goes back to what its dial and slider show.
- **Blue light:** the tip of the switch glows, and the slider's panel glows softly, whenever the orb uses its own settings, even with the cover closed. Dark means that it follows.
- While the light is on, the dial, the slider and the artificial horizon agree, and changing one moves the others.
- **Closing the cover** pushes the switch down to FOLLOW. You can leave the cover open in either position.

All orbs start on FOLLOW with the cover closed. Enso remembers the switch, the cover and the octave, but not the volume.

**You can play a sound orb from the back too.** Point at the notes through its open back and pull the trigger: each colored gel plays the same note from either side. The metal cap
in the middle plays nothing. The note names only show on the front.

**The trigger goes through sound orbs,** from the front or the back. It plays every sound orb along the ray, so a stack plays together, in one octave or in several; see *LOCAL* above.
It reaches nothing else behind a sound orb: no tempo orbs, buttons or panels.

**Stacking sound orbs:** grip one and bring it close in front of or behind another. It snaps into place, with a knock. Let go there and they are a stack,
evenly spaced, with a small gap between them. Before you let go, you can still pull it out again.

- **Right on top of another,** it snaps in front or behind, whichever side it came from.
- **It turns to match.** Within about 30 cm of its place, the orb you hold starts turning to lie parallel to the other, and by 10 cm it is. Move away and it turns back.
- **With an orb in each hand,** the right one turns to match and snaps to the left one, never the other way round.
- **Orbs are solid.** You can't push one inside another. It stops there or slides along, and is back in your hand once there is room. A yank out of a stack still goes straight through.

- **The snap indication rings show what will happen.** They are thin rings on the front and back edges of every orb, and you only see them now:

  | The two edges that will meet | It means |
  |---|---|
  | Pulse together, each in its own orb's color, and go dark in between | Close, within about 30 cm of its place, but not close enough yet |
  | Glow in warm gold | They have snapped. Let go and they join |
  | Flash brightly and fade out | They have joined |

  They stay dark near an orb of the other kind, since those don't fit together.
- Grip any orb of a stack to move, turn or tilt all of it. Bring it to another stack to join them.
- **To take one out,** grip it and yank your hand away. You can hold it as long as you like first; only a sudden, quick move counts. Or hold the stack with one hand and yank an orb out with the other. The rest go back to where they were and close the gap.
- **Only the same kind snaps together:** orbs that show all 12 notes with each other, and orbs that show the key with each other. Clicking the bumper on one orb of a stack switches all of it.
- **Their notes line up.** An orb you have rolled snaps to the nearest slice: 1/12 of a turn with all 12 notes, 1/7 in the key. Exactly halfway, it goes counterclockwise as you look at it.
  While it is snapped and you still hold it, the thumbstick rolls it one slice at a time.
- **Their side controls line up** once you let go. They slide round the rim, each the shorter way, or counterclockwise if both ways are as far:

  | You join | Where the dials and sliders go |
  |---|---|
  | Two single orbs | Level with the ground: dials on the left and sliders on the right, as you look at the front. If the orbs lie flat, within 10°, it is your left and right |
  | A single orb and a stack | The single one does as the stack does, whichever you hold |
  | Two stacks, one in your hand | The one you hold does as the other |
  | Two stacks, one in each hand | The front one does as the back one |

  From then on they turn with the stack, and an orb you take out keeps them where they are. **Reset layout** slides them back to where they started.
- **Orbs that face opposite ways don't snap** and aren't flipped round. Turn one round and you can rest it against another, back to back or face to face. It turns parallel and stays so when you let go.
- The notes are see-through, like colored gel in light, so you can see the orbs behind.
- Stacks are kept when you restart the app. **Reset layout** takes them apart.

**Rolling a sound orb:** push the thumbstick of the hand that grips it **right** to roll it clockwise as you see it, or **left** for counterclockwise. The direction is
set when you grip it and stays until you let go, even if the orb turns its other side to you. It turns
like a wheel, on its own axis, whichever way it faces: the line through the middle of the knurled metal ring, which never touches the ring. That is the orb's local
**Z axis**, the blue arrow in Unity. In the Blender model it is the Y axis, the green line. A rolled orb still faces you as you walk around. Forward and back still move it farther and closer.
A stack rolls as one.

This stick has the same limits as a bumper drag. With **Orb control** on *Simple*, a push counts only within 30° of straight sideways or straight forward and back. At
more of a slant, nothing happens. On *Advanced*, a slanted push rolls the orb and moves it at the same time, and only within 5° of straight does it do just one.

**Turning a sound orb:** grip it with one hand and push the other hand's **thumbstick**. It turns faster the farther you push, as far round as you like,
and stays at that angle when you let go, even if you walk around it.

- **Up or down** turns it on an axis that runs the way your arms do when you hold them straight out to your sides: up tips its top away from you, down tips it toward you. Looking up or down makes no difference.
- **Left or right** turns it on an upright axis. Right turns its face to your right, which is counterclockwise seen from above.
- **Press that thumbstick in**, still gripping the orb, to turn it back to face you, upright. From then on it follows you again. **Reset layout** does that for all of them.

The bumper also works on a tempo orb or a panel while you grip it. A belt that is switched off still shows
by itself while its tempo orb passes one on another of the outer three rings, and on every ring while it runs into the energy beams at the start line.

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
**Reset layout**, on the control panel, brings back the usual number, and so does restarting the app.

**Volume** on the control panel sets how loud everything is together; each sound orb still has its own volume. It starts partway along, with
room to go louder, and Enso remembers it. Tick **Muted**, to its right, to silence everything while the music carries on. Untick it to
return to the same volume. Enso never starts muted.

**Photosensitive safe** at the bottom of the control panel calms everything that flashes fast. It is checked every time you start the app,
even if you unchecked it before. Unchecked, the Stargate show, the energy beams and the explosions flash at full strength, which can cause
seizures. A Stargate show that is already running doesn't change.

**Orbit height** on the System panel raises or lowers all the tempo orbs, from 0.1 to 5 m.
They start at 2.5 m every time you start the app: a height you set isn't saved. **Reset layout** goes back to 2.5 m too.

**Head bubble** on the System panel keeps the sun and its crackling energy away from your head. The number is how many times larger
than your head the bubble is. The arrows change it by 1, from 0 (no bubble) to 11, and it starts at 6, which is 60 cm in every direction. Inside the
bubble, there is no energy to see. Enso remembers the number.

**The sun:** pull the trigger on it, and a volcano erupts on the far half, north or south, at the longitude you pointed at. Point at the
lower half and it erupts on the upper half, and the other way round. It throws out a fireball that trails smoke. Up to 4 can go at once. The grip does nothing on the sun.

**Planet X:** grip it, and turn your hand to turn it the same way, twice as far. That hand's thumbstick turns it too: left and right roll it
like a wheel, and forward and back tip it over. Let go, and it keeps spinning round its own axis, wherever that points now. It stays that way until you restart the app.

**The bar at the top of the System panel** shows how hard Enso works the headset or PC, by the higher of the two percentages below it.
Yellow is light, under 25%. Orange is medium, from 25%. Red means turn on the air conditioning: 50% or more, or more than a tenth of the headset's
frames missing. It takes about 2 seconds to go up and 4 to come back down.

**If your headset doesn't report bumpers,** the **A** or **X** button does the same
job. That happens when it presents its controllers as Oculus Touch, which has no bumpers.
The bottom of the System panel shows what each controller reports: how hard the grip is
squeezed, from 0 to 1 (it takes hold at 0.25), whether the bumper is pressed, and the
controller's name.

You can also reach into a tempo orb and grip it directly, without the ray. It slips
free if your hand strays too far above or below its ring.

## The Stargate show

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

## What you feel

| When | Rumble |
|---|---|
| Holding a tempo orb | Steady; stronger while its belt shows, strongest just before it slips free |
| Showing or hiding a belt | One short knock |
| Hiding a panel | A knock, a crackle as it breaks up, a pull that grows as the energy drains, and a last knock as the hatch shuts |
| Bringing a panel back | A knock, then a fine shimmer that fades |
| The monolith arriving or leaving | A knock, then a crackle while the blue light is at work. Arriving, another knock as it turns solid |
| Pausing the monolith's text | One short knock |
| Dropping something on the planes of light in the Stargate show | A light tick for each one |
| Turning a door handle | Faint, with a knock where it stops |
| Pushing a painting aside | Faint, more when it moves faster; a knock when it is level |
| A sound orb snapping to another | One short knock |
| Pulling one out of a stack | One strong knock |
| Rolling an orb to the next slice while it is snapped | A light tick |
| Rolling a sound orb's octave | A light tick at each note |
| Reaching full volume, or muting it | One short knock |
| Reaching into a belt with an empty hand, or back out | One quick, strong punch each way; almost nothing while inside |
| Touching a tempo orb with an empty hand | Strong throb |
| Opening a tempo orb's menu, or moving onto another slice | A light tick |
| Dragging a slice outward | Grows as it stretches, then a strong knock when it does its job |
| Canceling the menu at its middle | A knock, and a stronger one when the menu is gone |

The panels' rumbles are in both hands, twice as strong in the one you used.
Touching means the controller itself, not its ray.

## Notes on the halo

The halo around a sound orb is a clock face of one octave. A click of the bumper on the orb switches between two views:

- **All 12:** the chromatic scale in order of pitch, rising counterclockwise, with C at 12:

  | 12 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 |
  |---|---|---|---|---|---|---|---|---|---|---|---|
  | C | B | B♭ | A | A♭ | G | F♯ | F | E | E♭ | D | D♭ |

- **Only the key:** the notes of the current key in equal slices, in the order of the circle of fifths,
  clockwise from the key's tonic at 12. Neighbors sound good together, but the pitch jumps up and down.

**Colors** belong to the notes, in both views and in every key and octave: C is always red, then counterclockwise with all 12 notes come burnt orange, ochre, olive,
greens, teal and blues, up to light violet for B. A note gets darker the lower its octave is and whiter the higher it is, so rolling the octave changes only how dark they are.

The **white line**, in a magenta glow, is where the octave starts. With all 12 notes it stands between the lowest and the
highest. In the key it stands just before the lowest, going clockwise.

**Dragging sideways with the bumper** moves the notes you play. Right is higher and left is deeper, whichever notes it shows. The white line turns, and the
new lowest note plays quietly at each step:

- With all 12 notes, each slice is a semitone, so a full turn of the line is one octave. The notes rise counterclockwise, so the line turns that way when you drag right.
- In the key, each slice is about a fifth, so a full turn is four octaves. The notes rise clockwise, so the line turns clockwise when you drag right.

A full turn takes about 45 cm of dragging at an orb 2 m away. The words above the orb name the lowest and
highest note, which can go from C1 (33 Hz) to B6 (1976 Hz). Each orb remembers its octave. This doesn't
change the notes the music plays.

**Dragging** with the trigger held plays the notes you cross, but skips any note right next to the one it just played on the same orb, so you hear every other one, and only those light up.
In the key there are seven notes, so a second time round plays the ones that the first left out. Each orb counts by itself, so notes on different orbs never silence each other. A new pull always plays, and so does coming
back after about 0.3 seconds off the notes. You can start outside the orbs: pull the trigger while you point at nothing, or at
something the trigger does nothing with, such as the ground, and sweep in. A pull that starts on a button, a slider, a dial, a switch, a tempo orb, a hatch dome or the monolith belongs
to that, and plays no notes until you let go and pull again. So does one that cancels a teleport or closes a menu. A fast sweep is spread out to about
22 notes a second. If you get further ahead than that, some more notes are skipped, but the latest one always
plays. The core plays nothing when you cross it, and the notes start again when you are back on the halo.

What lights up:

- **A note you play** flashes in a much brighter color, shifted a little round the color wheel, then fades.
- **A note the music plays** glows softly for as long as it sounds, whatever octave it is in.

## Thumbstick

| When | Push | What it does |
|---|---|---|
| Holding a panel or a sound orb | Forward or back | Push it away or pull it closer |
| Holding a sound orb | Left or right | Roll it counterclockwise or clockwise |
| Holding a tempo orb | Along its ring, as you see it | Steer it around the ring |
| Trigger held on a sound orb's dial or slider | Left or right, or up or down | Turn the dial, or move the slider |
| The other hand holds a sound orb | Any way | Turn that orb, and its stack. Press the stick in to turn it back to face you |
| Holding nothing, **Teleport** mode | Forward, then let go | Go to the circle (pull the trigger to cancel) |
| | Left or right | Snap turn |
| | Back | Turn around |
| Holding nothing, **Smooth** mode, the moving stick | Any way | Glide that way, relative to where you look |
| Holding nothing, **Smooth** mode, the other stick | Forward first, then any way | Walk that way, relative to where you look, until you let go. You can curve, swerve and back up |
| | Left or right | Snap turn |
| | Back | Turn around |

These settings are in `Locomotion.cs`, and Enso remembers them:

| Setting | At first | What it does |
|---|---|---|
| Teleport or Smooth | Teleport | How you get around |
| Left or Right, for Smooth | Left | The stick that glides you. The other one walks and turns |
| Snap-turn angle | 45° | How far one snap turn goes, from 0° to 90° in steps of 5°. At 0°, left and right do nothing |
| Allow repeat | Off | Holding the stick on a turn keeps turning you |
| About face 180 | On | Pulling the stick back turns you around |

**Which way counts:** in Teleport, forward, left, right and back each reach 45° either side. On the other stick in Smooth they reach
15°, and a push between them does nothing. The first clear direction decides what the whole push does.

**One push is one turn.** To turn again, let the stick go back to the middle: within 5% of it on the other stick in Smooth, 25% in Teleport.

**With Allow repeat on,** a held turn repeats, faster the farther you push: once a second at the lightest push, twice a second at half,
10 times a second at a full push. While **Photosensitive safe** is checked, it is never more than twice a second. (In Teleport, a turn takes a push of 60%, and the speed grows from there.) The first repeat waits 0.3 seconds, so a quick flick is still one turn. In Smooth even a very light push turns you, once it has
been steady for 0.15 seconds. Slanting out of the 15° pauses the turning.

Choose between Teleport and Smooth on the System panel. After you let go of something, let the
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
| **I**, **K**, **J**, **L** while gripping a sound orb | The other hand's thumbstick: tip its top away or toward you, turn it left or right |
| **I**, **K**, **J**, **L** in Smooth, holding nothing | The other stick: walk, turn around, turn left or right |
| **O** while gripping a sound orb | Pressing that thumbstick in: turn it back to face you |
| Right button and drag | Look around |
| **W** **A** **S** **D** | Walk |
