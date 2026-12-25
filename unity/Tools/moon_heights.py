"""Turns NASA's Apollo 15 landing site model into the small height map the app loads.

    pip install numpy
    python3 unity/Tools/moon_heights.py images/Apollo_15-Landing_Site.stl \
        unity/Assets/Enso/Resources/EnsoMoon/apollo15-heights.bytes

The model is a 512 x 512 grid of heights (one every half unit) with walls and a flat
base added for 3D printing. This keeps only the top, at full height: MoonGround.cs
does the scaling. Output: 512 x 512 unsigned 16-bit little-endian values, west to
east, then south to north, where 0 to 65535 means 0 to 24 model units.
"""
import sys

import numpy as np

SIZE, HALF, SPACING, FULL_SCALE = 512, 127.75, 0.5, 24.0
STEP = 0.0246  # the model's heights come in steps this big


def top_surface(path):
    data = open(path, "rb").read()
    count = int.from_bytes(data[80:84], "little")
    record = np.dtype([("normal", "<f4", 3), ("corners", "<f4", (3, 3)), ("extra", "<u2")])
    tris = np.frombuffer(data, record, count, 84)["corners"].astype(np.float64)
    a, b, c = tris[:, 0], tris[:, 1], tris[:, 2]
    # Seen from above, twice each triangle's area. The top winds one way, the base the other.
    area = (b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (b[:, 1] - a[:, 1]) * (c[:, 0] - a[:, 0])
    heights = np.full((SIZE, SIZE), np.nan)
    for t in tris[area < -1e-6]:
        x, y, z = (t[:, 0] + HALF) / SPACING, (t[:, 1] + HALF) / SPACING, t[:, 2]
        x0, y0 = (max(0, int(np.ceil(v.min() - 1e-3))) for v in (x, y))
        x1, y1 = (min(SIZE - 1, int(np.floor(v.max() + 1e-3))) for v in (x, y))
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        d = (y[1] - y[2]) * (x[0] - x[2]) + (x[2] - x[1]) * (y[0] - y[2])
        u = ((y[1] - y[2]) * (gx - x[2]) + (x[2] - x[1]) * (gy - y[2])) / d
        v = ((y[2] - y[0]) * (gx - x[2]) + (x[0] - x[2]) * (gy - y[2])) / d
        w = 1 - u - v
        inside = (u > -1e-3) & (v > -1e-3) & (w > -1e-3)
        cells = heights[y0:y1 + 1, x0:x1 + 1]
        cells[inside] = np.fmax(cells[inside], (u * z[0] + v * z[1] + w * z[2])[inside])
    assert not np.isnan(heights).any(), "the model has holes in its top"
    return heights


def smooth_steps(heights):
    """Low light would show the model's height steps as contour lines. Smooth them
    away without moving any point by more than one step."""
    h = heights.copy()
    for _ in range(200):
        p = np.pad(h, 1, mode="edge")
        blurred = (p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:] + 4 * h) / 8
        h = np.clip(blurred, heights - STEP, heights + STEP)
    return h


if __name__ == "__main__":
    h = smooth_steps(top_surface(sys.argv[1]))
    np.round(h / FULL_SCALE * 65535).astype("<u2").tofile(sys.argv[2])
    print(f"heights {h.min():.2f} to {h.max():.2f} model units")
