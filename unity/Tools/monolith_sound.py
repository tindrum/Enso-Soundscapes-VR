#!/usr/bin/env python3
"""Makes Assets/Enso/Resources/EnsoMonolithBreak.ogg: the red shield around the monolith fails, and it goes.

    pip install numpy        (and ffmpeg on the path)
    python3 Tools/monolith_sound.py

For STRAIN seconds the shield strains under the beams. Then it gives way with a thump, and its squares go one by
one from the top down, each with a glassy ping, lower and lower. If you change STRAIN, change it in Monolith.cs too.
"""
import os
import subprocess

import numpy as np

RATE = 44100
STRAIN = 1.5                    # seconds before the first square goes
SQUARES, OVER = 60, 1.35        # pings, and the seconds they are spread over
LENGTH = 6.0
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/Enso/Resources/EnsoMonolithBreak.ogg")

rng = np.random.default_rng(1968)
t = np.arange(int(LENGTH * RATE)) / RATE


def band(x, low, high):
    """Only what lies between two pitches, in Hz, with soft edges."""
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    keep = 1 / (1 + (low / np.maximum(f, 1e-3)) ** 4) / (1 + (f / high) ** 4)
    return np.fft.irfft(np.fft.rfft(x) * keep, len(x))


def tone(pitch):
    return np.sin(2 * np.pi * np.cumsum(pitch) / RATE)


noise = rng.standard_normal(len(t))
sound = np.zeros(len(t))

# The strain: a low hum that is forced upward and shakes faster and faster, with sparks.
s = np.clip(t / STRAIN, 0, 1)
on = np.where(t < STRAIN, s ** 1.7, np.exp(-(t - STRAIN) * 30))
pitch = 62 * 2 ** (1.3 * s ** 2)
hum = tone(pitch) + 0.6 * tone(pitch * 2.01) + 0.4 * tone(pitch * 3.03) + 0.22 * tone(pitch * 5.07)
shake = 1 - 0.5 * s * (0.5 + 0.5 * tone(7 + 22 * s))
sparks = band(noise * (rng.random(len(t)) < 0.0015 + 0.006 * s) * 9, 1500, 9000)
sound += on * (0.20 * hum * shake + 0.35 * sparks)

# It gives way: a thump that drops, and a crack.
a = np.maximum(t - STRAIN, 0)
after = t >= STRAIN
sound += after * 0.85 * np.exp(-a * 3.2) * tone(np.where(after, 34 + 70 * np.exp(-a * 9), 34))
sound += after * 0.6 * np.exp(-a * 26) * band(noise, 300, 6000)

# The squares, from the top down.
for i in range(SQUARES):
    x = (i + rng.uniform(-1, 1)) / SQUARES
    at = STRAIN + 0.05 + OVER * min(max(x, 0), 1)
    first = int(at * RATE)
    k = np.arange(int(0.9 * RATE)) / RATE
    base = 2600 * 2 ** (-2.6 * x + rng.uniform(-0.25, 0.25))
    ping = sum(g * np.sin(2 * np.pi * base * r * k + rng.uniform(0, 6)) * np.exp(-k * d)
               for r, g, d in ((1, 1, 9), (2.76, 0.6, 15), (5.4, 0.35, 26)))
    zap = band(rng.standard_normal(len(k)), 1200, 9000) * np.exp(-k * 60)
    piece = (ping * 0.075 + zap * 0.16) * rng.uniform(0.5, 1) * np.minimum(k * 800, 1)
    piece = piece[: len(t) - first]
    sound[first: first + len(piece)] += piece

# What is left of it drains away.
sound += after * 0.22 * np.minimum(a * 4, 1) * np.exp(-a * 1.7) * band(noise, 90, 700)

# A wide, dark space around it.
echo = band(rng.standard_normal(int(3 * RATE)) * np.exp(-np.arange(int(3 * RATE)) / RATE * 2.4), 120, 3500)
echo *= np.linspace(1, 0, len(echo))
size = 1 << 19
wet = np.fft.irfft(np.fft.rfft(sound, size) * np.fft.rfft(echo / np.sqrt(np.sum(echo ** 2)), size), size)[: len(t)]
sound = np.tanh((sound + 0.45 * wet) * 1.1)
sound *= np.clip((LENGTH - t) / 1.0, 0, 1) ** 2
sound *= 0.9 / np.max(np.abs(sound))

subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(RATE), "-ac", "1", "-i", "-",
                "-c:a", "libvorbis", "-q:a", "6", OUT], input=(sound * 32767).astype("<i2").tobytes(), check=True)
