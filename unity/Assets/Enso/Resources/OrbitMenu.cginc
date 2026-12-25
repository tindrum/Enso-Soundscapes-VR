// Enso Soundscapes (Unity port) — draws the round menu in EnsoOrbitMenu.shader: a disc of
// slices like a simple space station, with a hole in the middle. A slice can stretch outward.

// While the black hole swallows the menu, everything runs inward and round, the nearest parts first and ever faster.
// Returns the place on the whole menu that is seen at p now. OrbitMenu.cs moves the words the same way.
// drawn: 0 to 1. stretch: how much finer the picture gets there.
float2 MenuDrawnIn(float2 p, float radius, float drawn, out float stretch)
{
    float far = max(length(p), 0.0001);
    float was = sqrt(far * far + drawn * radius * radius);
    float turn = 2.2 * drawn * (1 - far / was);
    float s = sin(turn), c = cos(turn);
    stretch = was / far;
    return float2(p.x * c - p.y * s, p.x * s + p.y * c) * stretch;
}

// p: from the middle, in meters. px: the width of a pixel there. shape: radius of the hole, of the menu, number of
// slices, and how much the menu has appeared. Slice 0 is at the top, and the others follow clockwise.
float4 MenuColor(float2 p, float px, float3 ring, float4 shape, float reach[8], float lit[8], float able[8], float clock)
{
    float hole = shape.x, radius = shape.y, n = shape.z, depth = radius - hole;
    float far = length(p);
    float turn = atan2(p.x, p.y) / 6.28318 * n + 0.5;
    int i = (int)(turn - n * floor(turn / n) + 0.001);
    i = min(i, (int)n - 1);
    float inSlice = frac(turn) - 0.5; // -0.5 to 0.5 across the slice
    float grown = reach[i], on = lit[i], can = able[i];
    float outer = radius * grown;
    // Meters to the nearest edge of the slice: positive inside.
    float side = far * sin((0.5 - abs(inSlice)) * 6.28318 / n) - depth * 0.03;
    float inside = min(min(far - hole, outer - far), side);
    float solid = saturate(inside / px + 0.5);

    float up = (far - hole) / max(outer - hole, 0.0001); // 0 at the hole, 1 at the outer edge
    float3 steel = lerp(float3(0.10, 0.115, 0.14), float3(0.17, 0.19, 0.225), up);
    steel += (ring * 0.35 + 0.06) * min(on, 1);
    float alpha = 0.82;

    // Hull lines: a groove along the hole and one near the rim, and small windows between it and the edge.
    float line1 = 1 - saturate(abs(far - hole - depth * 0.1) / (px + depth * 0.008));
    float line2 = 1 - saturate(abs(outer - far - depth * 0.16) / (px + depth * 0.008));
    steel -= 0.07 * max(line1, line2);
    float across = inSlice * 24;
    float window = step(abs(frac(across) - 0.5), 0.27) * step(abs(outer - far - depth * 0.085), depth * 0.022) * step(abs(inSlice), 0.42);
    float blink = 0.55 + 0.45 * sin(floor(across) * 2.4 + i * 1.7 + clock * 0.9);
    steel = lerp(steel, lerp(ring, 1, 0.4), window * (0.25 + 0.6 * blink) * (0.25 + 0.75 * can));

    // While a slice is pulled out, light runs outward along it.
    float pulled = saturate((grown - 1) * 4);
    float run = frac(far / depth * 1.5 - clock * 1.6);
    steel += ring * pulled * 0.35 * smoothstep(0.55, 1, run) * step(far, outer - depth * 0.2);

    // The rim of each slice.
    float rim = 1 - saturate((inside - px) / (px + depth * 0.012));
    float3 edge = lerp(float3(0.25, 0.27, 0.3), lerp(ring, 1, 0.25 + 0.5 * min(on, 1)), 0.25 + 0.75 * can);
    steel = lerp(steel, edge, rim * (0.55 + 0.45 * min(on, 1)));
    alpha = lerp(alpha, 1, rim);
    steel += saturate(on - 1) * 0.7; // chosen

    return float4(saturate(steel), alpha * solid * shape.w);
}
