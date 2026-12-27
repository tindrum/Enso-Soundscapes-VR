#!/usr/bin/env python3
"""Makes the pictures in Assets/Enso/Resources/EnsoStargate that the light show in StargateShow.cs uses.

Nebulae/ and Wonders/ are NASA pictures, downloaded from images.nasa.gov and cropped to a square. Nothing is
painted over: the shader fades their edges to black. SOURCES.txt there says who to credit.
wisps.png, white-threads.png and palette.png are the ones to repaint, if you want other shapes and colors.

    pip install numpy pillow
    python3 Tools/stargate_pictures.py            # everything
    python3 Tools/stargate_pictures.py palette    # only what has this in its name
"""
import io
import json
import os
import sys
import urllib.request

import numpy as np
from PIL import Image, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/Enso/Resources/EnsoStargate")

# name: (NASA's id, middle of the crop across and down, its size, all as parts of the picture's shorter side)
NEBULAE = {
    "orion": ("PIA01322", 0.5, 0.5, 1.0),
    "crab": ("GSFC_20171208_Archive_e002159", 0.5, 0.5, 1.0),
    "cassiopeia-a": ("PIA03519", 0.665, 0.5, 1.0),
    "tarantula": ("PIA14415", 0.52, 0.5, 0.97),
    "tarantula-infrared": ("PIA13118", 0.68, 0.5, 1.0),
    "mystic-mountain": ("PIA15985", 0.55, 0.5, 1.0),
    "cosmic-cliffs": ("carina_nebula", 0.62, 0.5, 1.0),
    "carina-pillars": ("PIA03515", 0.68, 0.5, 1.0),
    "horsehead": ("GSFC_20171208_Archive_e001518", 0.5, 0.5, 1.0),
    "veil": ("GSFC_20171208_Archive_e000607", 0.95, 0.5, 1.0),
}
WONDERS = {
    "pinwheel-galaxy": ("PIA15630", 0.5, 0.5, 1.0),
    "barred-galaxy": ("GSFC_20171208_Archive_e002154", 0.86, 0.5, 1.6),
    "sombrero-galaxy": ("PIA15226", 0.87, 0.42, 1.3),
    "whirlpool-galaxy": ("PIA04230", 0.5, 0.56, 1.0),
    "supernova-bubble": ("GSFC_20171208_Archive_e001934", 0.525, 0.47, 0.72),
    "southern-ring": ("southern_ring_nebula", 0.525, 0.52, 0.95),
}
WHITE = "GSFC_20171208_Archive_e000699"         # the nitrogen-rich nebula NGC 6153


def nasa(nasa_id):
    listing = json.load(urllib.request.urlopen("https://images-api.nasa.gov/asset/" + nasa_id, timeout=60))
    links = [i["href"].replace("http:", "https:") for i in listing["collection"]["items"]]
    best = next(x for size in ("~large.jpg", "~orig.jpg") for x in links if x.endswith(size))
    return Image.open(io.BytesIO(urllib.request.urlopen(best, timeout=120).read())).convert("RGB")


def square(image, x, y, size, pixels):
    """A size above 1 is for wide pictures, and adds black above and below."""
    short = min(image.size)
    half = int(short * size / 2)
    x, y = (int(c * short) if size > 1 else int(min(max(c * short, half), whole - half)) for c, whole in zip((x, y), image.size))
    return image.crop((x - half, y - half, x + half, y + half)).resize((pixels, pixels), Image.LANCZOS)


def noise(n, exponent, rng, lowest=1.0):
    """Clouds that repeat without a seam, n x n, evenly spread from 0 to 1."""
    f = np.hypot(np.fft.fftfreq(n)[:, None], np.fft.rfftfreq(n)[None]) * n
    size = np.where(f >= lowest, np.maximum(f, 1) ** -exponent, 0)
    v = np.fft.irfft2(np.fft.rfft2(rng.normal(size=(n, n))) * size, (n, n))
    return np.argsort(np.argsort(v.ravel())).reshape(n, n) / (n * n - 1.0)


def wisps(n=512):
    """Red: soft clouds. Green: thin threads. Blue: other clouds, to bend the first two with."""
    rng = np.random.default_rng(1968)
    threads = np.zeros((n, n))
    for lowest, weight in ((2, 0.55), (5, 0.3), (11, 0.15)):
        ridge = 1 - np.abs(noise(n, 2.2, rng, lowest) * 2 - 1)
        threads += weight * ridge ** 7
    threads = np.clip(threads / np.percentile(threads, 99.7), 0, 1)
    rgb = np.stack([noise(n, 1.9, rng), threads, noise(n, 2.4, rng)], 2)
    return Image.fromarray((rgb * 255).astype(np.uint8))


def white_threads(n=512):
    """The veins inside NGC 6153, without its overall shape, joined to its own other half so that it repeats."""
    grey = nasa(WHITE).convert("L")
    w, h = grey.size
    part = grey.crop((int(w * 0.30), int(h * 0.29), int(w * 0.30) + 560, int(h * 0.29) + 560)).resize((n, n), Image.LANCZOS)
    v = np.asarray(part, np.float32)
    # The stars in front of it have to go. Where a star was, what is around it flows in.
    small = np.asarray(part.filter(ImageFilter.GaussianBlur(9)), np.float32)
    star = Image.fromarray(((v - small > 22) | (v > 243)).astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(17))
    star = np.asarray(star.filter(ImageFilter.GaussianBlur(4)), np.float32) / 255
    f = np.hypot(np.fft.fftfreq(n)[:, None], np.fft.rfftfreq(n)[None]) * n
    x = np.linspace(-1, 1, n)
    edge = np.clip((1 - np.abs(x)) * 3, 0, 1)
    edge = edge * edge * (3 - 2 * edge)

    def threads(a):  # what is brighter than its surroundings
        return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-(f / 90) ** 2) * (1 - np.exp(-(f / 6) ** 2)), (n, n))
    around = np.exp(-(f / 9) ** 2)
    blur = lambda a: np.fft.irfft2(np.fft.rfft2(a) * around, (n, n))
    v = v * (1 - star) + star * blur(v * (1 - star)) / np.maximum(blur(1 - star), 0.05)
    joined = threads(v)
    for axis in (0, 1):  # at its edges, each side turns into the middle of the same picture
        joined = np.moveaxis(joined, axis, 0)
        joined = (joined * edge[:, None] + np.roll(joined, n // 2, 0) * (1 - edge)[:, None]) / np.hypot(edge, 1 - edge)[:, None]
        joined = np.moveaxis(joined, 0, axis)
    low, high = np.percentile(joined, [8, 99.5])
    return Image.fromarray((np.clip((joined - low) / (high - low), 0, 1) * 255).astype(np.uint8))


# From top to bottom: bars, blocks, outlines, wisps, flags. Any number of colors in each.
PALETTE = [
    ["#ff2e88", "#19e0ff", "#ffb000", "#7a3cff", "#ff4a1c", "#24ff9a", "#f4f7ff", "#2f6bff"],
    ["#ff2010", "#1540ff", "#ffd800", "#fff6e6", "#ff2010", "#ffd800", "#1540ff", "#fff6e6"],
    ["#00ffd0", "#ff3cac", "#ffe14a", "#5b6cff", "#ff6a2b", "#9dff3c", "#c44bff", "#35b8ff"],
    ["#1b0a5e", "#6a1bd1", "#e0309a", "#ff8a4c", "#ffe3a1", "#58e6d0", "#1476e0", "#120a52"],
    ["#ff0038", "#ff00c8", "#1600ff", "#00f0ff", "#00ff5e", "#f6ff00", "#ff6a00", "#8c00ff"],
]


def palette(cell=32):
    image = Image.new("RGB", (8 * cell, len(PALETTE) * cell))
    for row, colors in enumerate(PALETTE):
        for i, c in enumerate(colors):
            image.paste(c, (i * cell, row * cell, (i + 1) * cell, (row + 1) * cell))
    return image


def main():
    wanted = sys.argv[1:]

    def save(name, make, **how):
        if wanted and not any(w in name for w in wanted):
            return
        path = os.path.join(OUT, name)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        make().save(path, **how)
        print(name, os.path.getsize(path) // 1024, "KB")

    for folder, pictures, pixels in (("Nebulae", NEBULAE, 1024), ("Wonders", WONDERS, 512)):
        for name, (nasa_id, x, y, size) in pictures.items():
            save(f"{folder}/{name}.jpg", lambda: square(nasa(nasa_id), x, y, size, pixels), quality=92)
    save("wisps.png", wisps)
    save("white-threads.png", white_threads)
    save("palette.png", palette)


if __name__ == "__main__":
    main()
