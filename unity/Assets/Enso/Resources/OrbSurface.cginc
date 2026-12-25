// Enso Soundscapes (Unity port) — the cell pattern used by EnsoOrb.shader.

static const float Cells = 1.7;            // higher makes more, smaller cells
static const float HueRange = 20.0 / 360;  // either side of the planet's color, in turns of the color wheel

float3 Hash3(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

float3 ToHsv(float3 c)
{
    float hi = max(c.r, max(c.g, c.b)), lo = min(c.r, min(c.g, c.b)), d = max(hi - lo, 1e-4);
    float h = hi == c.r ? (c.g - c.b) / d : hi == c.g ? 2 + (c.b - c.r) / d : 4 + (c.r - c.g) / d;
    return float3(h / 6, d / max(hi, 1e-4), hi);
}

float3 ToRgb(float3 c)
{
    float3 wheel = saturate(abs(frac(c.xxx + float3(0, 2.0 / 3, 1.0 / 3)) * 6 - 3) - 1);
    return c.z * lerp(float3(1, 1, 1), wheel, c.y);
}

// place: on a sphere of radius 1. facing: 1 in the middle of the planet as you see it, 0 at its edge.
float3 OrbSurface(float3 place, float facing, float3 color, float bright, float seed, float time)
{
    float3 p = place * Cells + 20 + seed * 7;
    float3 cell = floor(p);
    float nearest = 10, second = 10;
    float3 owner = cell;
    for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++)
            for (int z = -1; z <= 1; z++)
            {
                float3 c = cell + float3(x, y, z);
                // Each cell's center wanders around inside its own box.
                float3 h = Hash3(c);
                float3 d = c + 0.5 + 0.4 * sin(h * 6.2832 + time * (0.15 + 0.25 * h.yzx)) - p;
                float dist = dot(d, d);
                if (dist < nearest) { second = nearest; nearest = dist; owner = c; }
                else if (dist < second) second = dist;
            }
    nearest = sqrt(nearest);
    second = sqrt(second);

    float3 vary = Hash3(owner + 57);
    float3 hsv = ToHsv(color);
    hsv.x += (vary.x * 2 - 1) * HueRange;
    hsv.y = saturate(hsv.y * lerp(0.7, 1.5, vary.y));
    hsv.z = saturate(hsv.z * lerp(0.55, 1.1, vary.z));
    float3 c = ToRgb(hsv);

    // A little lighter toward each cell's center, with a dark seam between cells.
    c *= 1.12 - 0.3 * nearest;
    c *= lerp(0.45, 1, smoothstep(0.02, 0.12, second - nearest));
    c = lerp(c, float3(1, 1, 1), bright * 0.8);
    return c * lerp(0.45, 1.05, sqrt(facing));
}
