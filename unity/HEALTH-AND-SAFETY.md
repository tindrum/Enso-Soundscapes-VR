# Health and safety: flashing lights

> **Warning: Enso contains strong, fast flashing, which can cause seizures, even in people who never had one before.**
> If you have epilepsy, or flashing lights ever affected you, ask a doctor before you play. The setting below lowers the risk, but nobody can promise that it
> removes it.

The players' version of this page is [docs/health-and-safety.md](../docs/health-and-safety.md). Change both together.

## If something feels wrong

**Take the headset off at once** if you or the person playing notices any of these: dizziness, changed vision, twitching eyes or face, jerking or shaking
arms or legs, confusion, or a moment of lost awareness. Don't just close your eyes, because that can flicker too. Don't go back in, and talk to a doctor.

## The "Photosensitive safe" setting

It is a checkbox at the bottom of the control panel. It is **checked every time Enso starts**, even if you unchecked it last time.

| What | While it is checked |
|---|---|
| The energy beams, and the lightning in the belts | Change twice a second instead of up to 18 times |
| Hiding and bringing back a panel | Its threads of light change twice a second instead of 9 times |
| Tempo orbs that explode | Hardly flash |
| The monolith coming and going | Its blue lines and squares fade instead of blinking |
| The Mandelbrot set on the monolith | Zooms more slowly, and is less than half as bright |
| The volcanoes on the sun | The flames move slowly |
| The cores of the sound orbs | Glow up and down gently |
| The notes on the sound orbs, yours and the music's | Light up in 0.15 to 0.3 seconds, without the white flash, and take about 2 seconds to fade. A note that comes again before that stays lit |
| The wave over the notes after a click of the bumper | A tenth as white |
| Turning again and again with the thumbstick held | At most twice a second |
| Enso's hidden sequence | Much slower and much dimmer |

**It doesn't calm these:**

- **Light that moves over the sound orbs.** No single note flashes fast, but a quick sweep still lights up to about 22 different notes a second, one after
  another, and a stack lights several orbs at once. Play slowly, or not at all, if that could affect you.
- **The lights on the hatches, and the rings on the edges of the sound orbs,** pulse the same with or without it. The hatches pulse at most twice a second.
- **The real room,** seen through the headset's cameras. Enso can't change what is there.
- **Movement.** Gliding with **Smooth**, and turning, can make some people feel sick. Teleport is the gentler choice.

**If you uncheck it,** everything flashes at full strength.

## What was tested, and what wasn't

- The aim is the usual limit for television and the web: no large area flashes more than three times a second.
  ([W3C's explanation of that limit](https://www.w3.org/WAI/WCAG22/Understanding/three-flashes-or-below-threshold.html))
- **The hidden sequence was measured,** on films of it drawn outside the headset. With the setting checked, no part of the picture flashed more than three
  times a second. Unchecked, up to 57% of the picture did.
- **The notes on the sound orbs were measured,** on pictures of the real surface code at 60 frames a second, with made-up playing: sweeps at 22 notes a second, one
  to six notes repeated up to 8 times a second, stacks of three, fast music, and clicking the bumper 4 times a second. With the setting checked, the brightness of no
  spot on an orb flashed more than 2.5 times a second. Unchecked, some spots reached 8.5, over up to 21% of the orb. One thing went past the limit even with it
  checked: clicking the bumper 4 times a second flashed a pure red on about 1% of the orb. Two hands on several orbs at once, and the letters on the notes, were not measured.
- **None of the other effects were measured.** They were made calmer by design only.
- **Enso has had no official test** for photosensitive epilepsy, and nobody measured it in a headset, where the picture fills much more of your view than a television does.

## The hidden sequence

Enso has a surprise, and it contains the strongest flashing in the app. It keeps the setting that it started with. If you need to know how it starts so that you can
avoid it, [SPOILERS-AHEAD.md](SPOILERS-AHEAD.md) tells you near the top, and gives the surprise away.

## For anyone who changes Enso

- Anything new that flashes must ask `Photosensitive.Safe` in a script, or `_FlashesAllowed` in a shader, where 0 means calm. `Photosensitive.cs` holds the setting.
- Keep it checked at every start. That is on purpose.
- If you add, change or measure an effect, update this file and the players' page.

## Sources

[Epilepsy Society: photosensitive epilepsy](https://epilepsysociety.org.uk/node/3176) ·
[Xbox Accessibility Guideline 118: photosensitivity](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/118) (the list of symptoms). This page is not
medical advice.
