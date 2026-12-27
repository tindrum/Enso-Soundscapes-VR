#!/usr/bin/env python3
"""Makes Assets/Enso/Resources/EnsoPlanetX/planet-x.png, the surface of Planet X.

The ground is the real map of Saturn's moon Dione, from the Cassini and Voyager
spacecraft (NASA / JPL / Space Science Institute, published by the USGS Astrogeology
Science Center, public domain):
https://astrogeology.usgs.gov/search/map/dione_cassini_voyager_global_mosaic_154m

The glowing fissures follow Dione's real chasms. TRACES below holds rough points along
them; between those points, the script finds its own way along the bright cliffs.

    pip install numpy scipy pillow scikit-image
    python3 Tools/planet_x.py Dione_Cassini_Voyager_mosaic_global_154m.tif

Red: brightness of the ground. Green: fissures, 1 in the middle, falling to 0 beside them.
Blue: a slow random pattern that tells the parts of the fissures apart, so they flicker separately.
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates
from scipy.spatial import cKDTree
from skimage.graph import route_through_array

Image.MAX_IMAGE_PIXELS = None
W, H = 2048, 1024
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/Enso/Resources/EnsoPlanetX/planet-x.png")

# On a map 2000 wide and 1000 high: strength, whether it thins out at the start and at the end, and points.
TRACES = [
    (1.0, 1, 0, [(1840, 255), (1760, 262), (1700, 280), (1660, 305)]),
    (1.0, 0, 0, [(1660, 305), (1645, 350), (1625, 410), (1618, 470)]),
    (1.0, 0, 1, [(1618, 470), (1640, 515), (1690, 565), (1755, 610)]),
    (0.6, 0, 1, [(1660, 305), (1610, 285), (1560, 275)]),
    (0.7, 0, 0, [(1618, 470), (1560, 445), (1500, 430), (1440, 410)]),
    (1.0, 0, 1, [(1440, 410), (1370, 420), (1320, 470), (1280, 530), (1240, 590), (1170, 640), (1110, 670)]),
    (0.6, 0, 1, [(1320, 470), (1300, 530), (1250, 625)]),
    (0.8, 0, 0, [(1440, 410), (1445, 470), (1420, 540), (1380, 590)]),
    (1.0, 0, 1, [(1380, 590), (1350, 650), (1290, 730), (1215, 795), (1130, 870), (1010, 915), (830, 915), (700, 905), (600, 885)]),
    (0.7, 1, 0, [(1250, 240), (1330, 290), (1390, 335), (1440, 410)]),
    (0.6, 1, 1, [(1080, 780), (1150, 740), (1170, 690)]),
    (0.6, 1, 1, [(1000, 455), (1130, 455), (1250, 410)]),
    (0.9, 1, 1, [(500, 420), (480, 470), (455, 540), (445, 610), (445, 670)]),
    (0.9, 1, 1, [(180, 60), (190, 130), (175, 200), (190, 260), (205, 350), (240, 450), (270, 530), (330, 600)]),
    (0.7, 1, 1, [(610, 170), (620, 270), (645, 380), (640, 480)]),
    (0.7, 1, 1, [(650, 100), (760, 115), (870, 150), (950, 195)]),
    (0.6, 1, 1, [(520, 500), (560, 580), (590, 700)]),
    (0.7, 1, 1, [(1510, 700), (1530, 790), (1560, 860)]),
]
TWIGS = 70           # short side cracks
REACH = 0.13         # how far beside a full-strength fissure the green channel falls to 0, in radii


def sphere(x, y, w, h):
    lon, lat = (x / w - 0.5) * 2 * np.pi, (0.5 - y / h) * np.pi
    return np.stack([np.sin(lon) * np.cos(lat), np.sin(lat), -np.cos(lon) * np.cos(lat)], -1)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def noise(p, scale, rnd):
    """Smooth random numbers on the sphere, about -1 to 1."""
    total = 0
    for _ in range(24):
        way = rnd.normal(size=3)
        total = total + np.sin(p @ (way / np.linalg.norm(way) * scale * rnd.uniform(0.6, 1.4)) + rnd.uniform(0, 7))
    return total / 5


def main():
    rnd = np.random.default_rng(12)
    source = Image.open(sys.argv[1]).convert("L")
    land = np.asarray(source.resize((W, H), Image.LANCZOS), np.float32) / 255
    small = np.asarray(source.resize((2000, 1000), Image.LANCZOS), np.float32) / 255

    # The cheapest way runs along bright cliffs. The noise keeps it jagged where there are none.
    bright = gaussian_filter(small, 1.2) - gaussian_filter(small, 12)
    cost = np.exp(-9 * bright) + 0.8 * rnd.random(small.shape)

    points, widths = [], []

    def follow(stops, strength, thin_in, thin_out):
        way = []
        for (x0, y0), (x1, y1) in zip(stops, stops[1:]):
            way += route_through_array(cost, (y0, x0), (y1, x1), fully_connected=True, geometric=True)[0]
        way = np.array(way, float)
        t = np.linspace(0, 1, len(way))
        width = np.full(len(way), strength)
        if thin_in: width *= smooth(-0.05, 0.35, t)
        if thin_out: width *= 1 - smooth(0.65, 1.05, t)
        fine = np.linspace(0, len(way) - 1, len(way) * 3)
        at = np.arange(len(way))
        points.append(sphere(np.interp(fine, at, way[:, 1]) + 0.5, np.interp(fine, at, way[:, 0]) + 0.5, 2000, 1000))
        widths.append(np.interp(fine, at, width))
        return way

    ways = [follow(stops, s, a, b) for s, a, b, stops in TRACES]
    for _ in range(TWIGS):
        way = ways[rnd.integers(len(ways))]
        y, x = way[rnd.integers(len(way))]
        a, far = rnd.uniform(0, 2 * np.pi), rnd.uniform(25, 75)
        x1 = x + np.cos(a) * far / max(0.3, np.cos((0.5 - y / 1000) * np.pi))
        y1 = y + np.sin(a) * far
        if 5 < x1 < 1995 and 60 < y1 < 940:
            follow([(int(x), int(y)), (int(x1), int(y1))], rnd.uniform(0.3, 0.5), 0, 1)
    points, widths = np.concatenate(points), np.concatenate(widths)

    gx, gy = np.meshgrid(np.arange(W) + 0.5, np.arange(H) + 0.5)
    p = sphere(gx, gy, W, H)

    # Each fissure swells and narrows along its length.
    widths = widths * np.clip(0.85 + 0.3 * noise(points, 22, rnd), 0.35, 1.2)
    wide = widths > 0.08
    points, widths = points[wide], widths[wide]
    # In groups of about the same width, because a wide fissure can outshine a thin one that is nearer.
    fissure = np.zeros(W * H)
    group = np.minimum((widths * 8).astype(int), 9)
    for g in np.unique(group):
        far, who = cKDTree(points[group == g]).query(p.reshape(-1, 3), distance_upper_bound=REACH * 1.3, workers=-1)
        reach = np.append(widths[group == g], 1)[who] * REACH
        fissure = np.maximum(fissure, np.clip(1 - far / reach, 0, 1))
    fissure = fissure.reshape(H, W)

    # The map is smeared at the poles, so ground from the equator takes its place there.
    turned = np.stack([p[..., 0], p[..., 2], -p[..., 1]], -1)
    lat, lon = np.arcsin(np.clip(turned[..., 1], -1, 1)), np.arctan2(turned[..., 0], -turned[..., 2])
    other = map_coordinates(land, [(0.5 - lat / np.pi) * H - 0.5, ((lon / 2 / np.pi + 0.5) * W - 0.5 + W * 0.25) % W], order=1, mode="nearest")
    north = np.degrees(np.arcsin(p[..., 1]))
    polar = np.maximum(smooth(66, 74, north), smooth(77, 82, -north))
    land = land * (1 - polar) + other * polar

    part = 0.5 + 0.25 * noise(p, 7, rnd)
    out = np.stack([land, fissure, part], -1)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)).save(OUT)


main()
