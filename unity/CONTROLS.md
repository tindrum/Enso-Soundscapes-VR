# Controls

> **Keep this in step with the app.** Any change to the controls must update this file in
> the same pull request. Most of them are in `Interaction.cs`, `Locomotion.cs`,
> `EnsoRig.cs`, `VoiceOrb.cs`, `TempoOrb.cs` and `ControlPanel.cs`, under
> `Assets/Enso/Scripts/Runtime`.

Both controllers work the same way. Point with the ray, then use the trigger to
work controls and play notes, and the grip to hold and move things.

## Trigger and grip

| Point at | Trigger | Grip and hold | Second grip action |
|---|---|---|---|
| Buttons and sliders | Press or slide | Move the panel they are on | On a sound orb's panel, hide it |
| Control panel | – | Move it | – |
| Sound orb: core | Flash, no sound | Move the orb | Show or hide its panel |
| Sound orb: halo | Play that note | – | – |
| Sound orb: panel | Its buttons and slider | Move the orb | Hide the panel |
| Circle on the moon | – | Bring back what is buried there, then move it | – |
| Tempo orb | Hold and drag | Hold and drag | Show or hide its belt |

**The second grip action** works in two ways. Keep your hand still for both:

- **Quick squeeze:** squeeze the grip and release it within about a third of a second.
- **Hard squeeze:** hold lightly for about half a second, then squeeze hard. This needs
  a controller that senses how hard you squeeze. The bottom of the control panel shows
  what yours reports, from 0 to 1: light starts at 0.25 and hard at 0.9.

You can also reach into a tempo orb and hold it directly, without the ray. It slips
free if your hand strays too far above or below its ring.

## What you feel

| When | Rumble |
|---|---|
| Holding a tempo orb | Steady; stronger while its belt shows, strongest just before it slips free |
| Showing or hiding a belt | One short knock |
| Touching a belt with an empty hand | Faint, uneven crackle |
| Touching a tempo orb with an empty hand | Strong throb |

Touching means the controller itself, not its ray.

## Notes on the halo

The halo around a sound orb is a clock face laid out as the circle of fifths:

| 12 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| C | G | D | A | E | B | F♯ | D♭ | A♭ | E♭ | B♭ | F |

**Notes** on the orb's panel limits it to the current key. Those notes keep the same
order in equal slices, with the key's tonic at 12.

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

The face buttons, shoulder buttons and thumbstick clicks aren't used.

## Mouse and keyboard, in the Unity Editor

These work when you press Play without a headset.

| Mouse or key | Stands in for |
|---|---|
| Move the mouse | Pointing the ray |
| Left button | Trigger |
| **G** or the middle button | Light grip |
| **F** | Hard grip; tap it for a quick squeeze |
| Mouse wheel while gripping | Push away or pull closer |
| **Space**, **X**, **Q**, **E** | Thumbstick forward, back, left, right |
| Right button and drag | Look around |
| **W** **A** **S** **D** | Walk |
