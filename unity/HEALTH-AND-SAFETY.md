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
| The volcanoes on the sun | The flames move slowly |
| The cores of the sound orbs | Glow up and down gently |
| Turning again and again with the thumbstick held | At most twice a second |
| Enso's hidden sequence | Much slower and much dimmer |

**It doesn't calm these:**

- **The notes on the sound orbs** light up when you play them and when the music does. A fast sweep can light up to about 22 notes a second, and a stack
  lights several orbs at once. Play slowly, or not at all, if that could affect you.
- **The lights on the hatches, and the rings on the edges of the sound orbs,** pulse the same with or without it. The hatches pulse at most twice a second.
- **The real room,** seen through the headset's cameras. Enso can't change what is there.
- **Movement.** Gliding with **Smooth**, and turning, can make some people feel sick. Teleport is the gentler choice.

**If you uncheck it,** everything flashes at full strength.

## What was tested, and what wasn't

- The aim is the usual limit for television and the web: no large area flashes more than three times a second.
  ([W3C's explanation of that limit](https://www.w3.org/WAI/WCAG22/Understanding/three-flashes-or-below-threshold.html))
- **Only the hidden sequence was measured,** on films of it drawn outside the headset. With the setting checked, no part of the picture flashed more than three
  times a second. Unchecked, up to 57% of the picture did.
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
