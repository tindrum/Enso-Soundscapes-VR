#!/usr/bin/env python3
"""Makes Assets/Enso/Resources/EnsoStargate/stargate-music.ogg, the music of the light show in StargateShow.cs.

It is a new piece, written by this script. Dozens of voices sing the same slow line, each at its own speed, so
that they melt into a cloud of sound (a way of writing that Gyorgy Ligeti made famous; none of his notes are
here). It starts with three singers humming and ends with choir and orchestra together.

The singers and instruments are recordings from two free collections, both under the MIT license:
MuseScore_General by S. Christian Collins and others, and FluidR3 GM by Frank Wen.

    sudo apt install fluidsynth ffmpeg musescore-general-soundfont fluid-soundfont-gm
    pip install numpy mido
    python3 Tools/stargate_music.py

The times below are seconds after the start of the show, the same as at the top of StargateShow.cs. If you change
one there, change it here too and run this again.
"""
import os
import subprocess
import sys
import tempfile

import mido
import numpy as np

START = 4.0                                     # the music's own beginning, seconds into the show
BARS, BOXES, SHAPES, WISPS, FLAGS, STARS, NEBULAE, WHITE, DONE = 7, 37, 57, 82, 106, 130, 146, 186, 208
END = DONE + 3.0                                # silent by then
RATE = 44100
MUSE = "/usr/share/sounds/sf3/MuseScore_General_Full.sf3"
FLUID = "/usr/share/sounds/sf2/FluidR3_GM.sf2"
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/Enso/Resources/EnsoStargate/stargate-music.ogg")

AAH, OOH, SYNTH_VOICE = 52, 53, 54
VIOLIN, CELLO, BASS, TREMOLO, STRINGS, TIMPANI = 40, 42, 43, 44, 49, 47
TRUMPET, TROMBONE, TUBA, HORN = 56, 57, 58, 60
CELESTA, BELLS, GLASS = 8, 14, 92

rng = np.random.default_rng(2001)
LINE = [0, 1, -1, 2, 1, -2, 0, 3, 2, -1, 1, -3, -2, 0, 4, 3, 1, 2, -1, 0]  # half steps around a voice's own middle


class Part:
    """One singer or player, with a channel to itself. Every part is rendered in its place from left to right."""

    def __init__(self, font, program, pan, detune=0.0):
        self.font, self.program, self.pan, self.detune = font, program, pan, detune
        self.events = []                        # (seconds, message)

    def bend(self, t, half_steps):
        value = int(np.clip((half_steps + self.detune) / 2 * 8191, -8192, 8191))
        self.events.append((t, mido.Message("pitchwheel", pitch=value)))

    def note(self, t, seconds, pitch, loud):
        """loud: a function of the time in the show, 0 to 1, that the note follows while it sounds."""
        pitch, slide = int(round(pitch)), rng.uniform(-0.6, 0.6)
        self.bend(t - 0.02, slide)
        for i in range(1, 7):
            self.bend(t + i * 0.09, slide * (1 - i / 6) + rng.uniform(-0.08, 0.08))
        self.events.append((t, mido.Message("note_on", note=pitch, velocity=int(rng.integers(70, 104)))))
        self.events.append((t + seconds, mido.Message("note_off", note=pitch)))
        steps = max(3, int(seconds / 0.15))
        for i in range(steps):                  # each note swells and sinks
            x = i / (steps - 1)
            level = loud(t + x * seconds) * (0.55 + 0.45 * np.sin(np.pi * x))
            self.events.append((t + x * seconds, mido.Message("control_change", control=11, value=int(np.clip(level, 0, 1) * 127))))


def curve(*points):
    ts, vs = zip(*points)
    return lambda t: float(np.interp(t, ts, vs))


def sing(part, start, end, middle, width, seconds, loud, first=0):
    """Goes through LINE around middle(t), stretched by width(t), with notes about this long."""
    t, i = start, first
    while t < end - 0.5:
        length = min(seconds * rng.uniform(0.7, 1.4), end - t)
        part.note(t, length, middle(t) + LINE[i % len(LINE)] * width(t), loud)
        t += length * 0.97 + (rng.uniform(0.2, 0.7) if rng.random() < 0.25 else 0)  # a breath now and then
        i += 1


def choir(count, fonts, programs, lowest, highest, start, end, width, seconds, loud, enter=0.0):
    """Many singers from lowest to highest, who come in one after another over `enter` seconds."""
    parts = []
    for k in range(count):
        x = k / max(count - 1, 1)
        p = Part(fonts[k % len(fonts)], programs[k % len(programs)], pan=(k * 0.618) % 1 * 2 - 1, detune=rng.uniform(-0.18, 0.18))
        lo, hi = lowest, highest
        sing(p, start + enter * x + rng.uniform(0, 1), end, lambda t, x=x: lo(t) + (hi(t) - lo(t)) * x, width, seconds * rng.uniform(0.75, 1.3), loud, first=k * 3)
        parts.append(p)
    return parts


def flat(v):
    return lambda t: v


def score():
    both = [MUSE, FLUID]
    groups = {}

    # A few voices that you can tell apart, humming. The first ones are alone in the dark.
    few = []
    for k, (enter, middle, pan) in enumerate([(START, 50, -0.35), (START + 5, 57, 0.4), (START + 11, 62, 0.0), (BARS + 16, 65, -0.7), (BARS + 22, 53, 0.7)]):
        p = Part(MUSE if k % 2 else FLUID, OOH, pan, rng.uniform(-0.1, 0.1))
        sing(p, enter, SHAPES + 6, flat(middle), flat(1), 4.2, curve((START, 0.35), (START + 6, 0.75), (BOXES, 0.8), (SHAPES + 6, 0.5)), first=k * 4)
        few.append(p)
    groups["few"] = (few, 0.55)

    # The cloud gathers: more and more singers, spreading apart.
    groups["cloud"] = (choir(12, both, [OOH, AAH, OOH], curve((BOXES, 55), (FLAGS, 48)), curve((BOXES, 62), (FLAGS, 77)), BARS + 20, FLAGS, flat(1), 3.4,
                             curve((BARS + 20, 0.2), (BOXES, 0.45), (SHAPES, 0.65), (WISPS, 0.7), (WISPS + 8, 0.5), (FLAGS - 5, 0.6), (FLAGS, 1.0)), enter=26), 0.62)
    # Under the wisps the high voices whisper, with a glass harmonica.
    groups["wisps"] = (choir(6, both, [OOH, SYNTH_VOICE, OOH], flat(74), flat(86), WISPS - 6, FLAGS, flat(1), 2.6,
                             curve((WISPS - 6, 0), (WISPS + 5, 0.6), (FLAGS - 4, 0.6), (FLAGS, 0.9))), 0.34)
    groups["glass"] = (choir(3, [MUSE], [GLASS], flat(67), flat(84), WISPS - 2, FLAGS, flat(2), 5, curve((WISPS - 2, 0), (WISPS + 6, 0.5), (FLAGS, 0.5))), 0.22)
    groups["shimmer"] = (choir(6, both, [TREMOLO, STRINGS], curve((SHAPES, 60), (FLAGS, 72)), curve((SHAPES, 67), (FLAGS, 90)), SHAPES, FLAGS, flat(1), 4,
                               curve((SHAPES, 0), (WISPS, 0.4), (FLAGS - 6, 0.35), (FLAGS, 0.9))), 0.26)

    # The flags: a sudden wall of low brass, basses and full choir.
    loud = curve((FLAGS, 1.0), (FLAGS + 6, 0.75), (STARS - 6, 0.8), (STARS, 1.0))
    groups["flag choir"] = (choir(12, both, [AAH], curve((FLAGS, 43), (STARS, 40)), curve((FLAGS, 79), (STARS, 84)), FLAGS, STARS, flat(1), 1.9, loud), 0.62)
    groups["flag brass"] = (choir(6, [MUSE], [TUBA, TROMBONE, HORN, TROMBONE, HORN, TRUMPET], flat(31), flat(62), FLAGS, STARS, flat(1), 3.0, loud), 0.42)
    groups["flag strings"] = (choir(6, both, [TREMOLO], curve((FLAGS, 48), (STARS, 72)), curve((FLAGS, 60), (STARS, 96)), FLAGS, STARS, flat(1), 1.5, loud), 0.34)

    # The stars: suddenly almost nothing. One high voice, a deep one, and bells like points of light.
    still = curve((STARS, 0.45), (STARS + 6, 0.65), (NEBULAE, 0.6), (NEBULAE + 8, 0.4))
    lone = []
    for middle, pan, program in ((81, 0.2, OOH), (74, -0.5, OOH), (38, 0, AAH), (45, 0.5, OOH)):
        p = Part(MUSE, program, pan)
        sing(p, STARS + (0.3 if middle > 80 else 2), NEBULAE + 8, flat(middle), flat(1), 4.5, still)
        lone.append(p)
    groups["lone"] = (lone, 0.5)
    points = []
    for k in range(4):
        p = Part(MUSE, CELESTA if k < 3 else BELLS, rng.uniform(-0.9, 0.9))
        t = STARS + rng.uniform(0, 1)
        while t < WHITE:
            busy = float(np.interp(t, [STARS, NEBULAE, WHITE], [1.6, 1.3, 0.5]))
            p.note(t, 2.5, (60 if k == 3 else 79) + rng.choice([0, 1, 5, 6, 7, 11, 12, 13, 18]), curve((STARS, 0.5), (WHITE, 0.8)))
            t += rng.exponential(busy) + 0.12
        points.append(p)
    groups["points"] = (points, 0.3)

    # The nebulae: it all grows, voices and instruments, until nothing can be told apart.
    grow = curve((NEBULAE, 0.35), (NEBULAE + 12, 0.5), (NEBULAE + 28, 0.7), (WHITE, 0.95), (WHITE + 9, 1.0), (DONE, 0.8))
    late = curve((NEBULAE + 12, 0.05), (WHITE - 10, 0.5), (WHITE + 6, 1.0), (DONE, 0.8))
    groups["great choir low"] = (choir(12, both, [AAH, OOH, AAH], curve((NEBULAE, 50), (WHITE, 38)), curve((NEBULAE, 57), (WHITE, 62)), NEBULAE, WHITE + 10, flat(1), 3.0, grow, enter=14), 0.6)
    groups["great choir high"] = (choir(12, both, [OOH, AAH, AAH], curve((NEBULAE, 62), (WHITE, 62)), curve((NEBULAE, 69), (WHITE, 88)), NEBULAE + 3, WHITE + 10, flat(1), 2.3, grow, enter=18), 0.62)
    groups["great strings"] = (choir(12, both, [STRINGS, TREMOLO, VIOLIN, CELLO], curve((NEBULAE, 48), (WHITE, 36)), curve((NEBULAE, 72), (WHITE, 98)), NEBULAE + 8, WHITE + 10, flat(1), 2.2, grow, enter=16), 0.4)
    groups["great brass"] = (choir(8, [MUSE], [TUBA, TROMBONE, HORN, HORN, TRUMPET], curve((NEBULAE, 34), (WHITE, 29)), curve((NEBULAE, 58), (WHITE, 76)), NEBULAE + 14, WHITE + 10, flat(1), 2.8, late, enter=14), 0.42)
    roll = Part(MUSE, TIMPANI, 0.1)
    t = WHITE - 14
    while t < WHITE + 9:
        roll.note(t, 0.3, 38 + (t > WHITE), curve((WHITE - 14, 0.1), (WHITE + 8, 1.0)))
        t += 0.085
    groups["roll"] = ([roll], 0.3)

    # The white light: every voice finds its place in one wide open chord of fifths.
    open_chord = [26, 33, 38, 45, 50, 57, 62, 64, 69, 74, 76, 81, 86, 88, 93]
    shine = curve((WHITE + 6, 0.0), (WHITE + 12, 1.0), (WHITE + 15, 1.0), (DONE, 0.8), (END, 0.3))
    chord = []
    for k, pitch in enumerate(open_chord * 2):
        program = [AAH, OOH][k % 2] if 36 <= pitch <= 88 else (BASS if pitch < 36 else VIOLIN)
        p = Part(both[(k // 15) % 2], program, (k * 0.618) % 1 * 2 - 1, rng.uniform(-0.06, 0.06))
        t = WHITE + 6 + rng.uniform(0, 2.5)
        while t < END - 1:                      # taking a breath at different moments, so the chord never stops
            length = min(rng.uniform(5, 9), END - t)
            p.note(t, length, pitch, shine)
            t += length + 0.05
        chord.append(p)
    groups["chord"] = (chord, 1.5)
    return groups


def render(parts, folder):
    """All the parts, 15 at a time (channel 10 is for drums), as stereo sound that starts at START."""
    total = int((END - START) * RATE) + RATE
    mix = np.zeros((total, 2), np.float32)
    for font in (MUSE, FLUID):
        mine = [p for p in parts if p.font == font]
        for first in range(0, len(mine), 15):
            song = mido.MidiFile(type=1, ticks_per_beat=480)
            for n, p in enumerate(mine[first:first + 15]):
                channel = n if n < 9 else n + 1
                track = mido.MidiTrack()
                song.tracks.append(track)
                setup = [mido.Message("program_change", program=p.program), mido.Message("control_change", control=10, value=int(64 + p.pan * 58)),
                         mido.Message("control_change", control=11, value=0)]
                order = {"note_off": 0, "pitchwheel": 1, "control_change": 2, "note_on": 3, "program_change": 0}
                last = 0
                for at, m in [(START, m) for m in setup] + sorted(p.events, key=lambda e: (e[0], order[e[1].type])):
                    tick = max(last, int(round((at - START) * 960)))  # 960 ticks to a second at the usual tempo
                    track.append(m.copy(channel=channel, time=tick - last))
                    last = tick
            mid, raw = os.path.join(folder, "part.mid"), os.path.join(folder, "part.raw")
            song.save(mid)
            subprocess.run(["fluidsynth", "-ni", "-q", "-R", "0", "-C", "0", "-g", "0.35", "-r", str(RATE), "-O", "float", "-T", "raw", "-F", raw, font, mid],
                           check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            sound = np.fromfile(raw, np.float32).reshape(-1, 2)[:total]
            mix[:len(sound)] += sound
    return mix


def cathedral(sound, seconds=5.5):
    """Reverberation: the sound of a very large stone room, made from fading noise that loses its highs first."""
    n = int(seconds * RATE)
    size = 1 << int(np.ceil(np.log2(len(sound) + n)))
    out = np.empty_like(sound)
    t = np.arange(n) / RATE
    for side in range(2):
        noise = rng.normal(size=n)
        spectrum = np.fft.rfft(noise)
        f = np.fft.rfftfreq(n, 1 / RATE)
        low = np.fft.irfft(spectrum * (f < 1200) * (f > 90), n) * 10 ** (-3 * t / seconds)
        high = np.fft.irfft(spectrum * (f >= 1200) / (1 + (f / 5000) ** 2), n) * 10 ** (-3 * t / (seconds * 0.5))
        room = (low * 1.2 + high) * np.minimum(1, t / 0.03)
        room /= np.sqrt(np.sum(room ** 2))
        out[:, side] = np.fft.irfft(np.fft.rfft(sound[:, side], size) * np.fft.rfft(room, size), size)[:len(sound)]
    return out


def main():
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    total = np.zeros((int((END - START) * RATE) + RATE, 2), np.float32)
    with tempfile.TemporaryDirectory() as folder:
        for name, (parts, level) in score().items():
            stem = render(parts, folder)
            loudest = np.sqrt((stem[np.abs(stem).max(1) > 1e-4] ** 2).mean())
            total += stem * (level * 0.1 / max(loudest, 1e-6))
            print(f"{name}: {len(parts)} parts")
    cut = [int((x - START) * RATE) for x in (FLAGS, STARS)]
    # The two sudden changes are sudden in the sound as well: the old echoes stop short.
    bounds = [0] + cut + [len(total)]
    room = np.zeros_like(total)
    for a, b in zip(bounds, bounds[1:]):
        piece = np.zeros_like(total)
        piece[a:b] = total[a:b]
        tail = cathedral(piece)
        if b < len(total):
            fade = int(0.35 * RATE)
            tail[b:b + fade] *= np.linspace(1, 0, fade)[:, None] ** 2
            tail[b + fade:] = 0
        room += tail
    mixed = total * 0.62 + room * 0.75

    t = START + np.arange(len(mixed)) / RATE
    level = np.interp(t, [START, BARS, BOXES, SHAPES, WISPS, FLAGS - 0.05, FLAGS, STARS - 0.02, STARS + 0.05, NEBULAE, NEBULAE + 20, WHITE, WHITE + 10, DONE - 6, DONE, END - 0.5, END],
                      [0.8, 0.8, 0.85, 0.85, 0.8, 0.95, 1.15, 1.15, 0.75, 0.75, 0.85, 1.1, 1.25, 1.2, 0.6, 0.0, 0.0])
    mixed *= level[:, None].astype(np.float32)
    mixed = mixed[:int((END - START) * RATE)]
    mixed *= 0.95 / np.percentile(np.abs(mixed), 99.98)
    mixed = np.tanh(mixed * 1.1) * 0.86         # rounds off the few highest peaks
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "f32le", "-ar", str(RATE), "-ac", "2", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", "5", "-metadata", "title=Stargate", OUT], input=mixed.astype("<f4").tobytes(), check=True)
    print("wrote", os.path.normpath(OUT))


if __name__ == "__main__":
    sys.exit(main())
