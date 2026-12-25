// Enso Soundscapes (Unity port) — the shape and light of the auroras in EnsoAurora.shader.

// Where a point of a curtain is, in a box 1 wide from side to side, with the direction between the planets as z.
// curtain: 0 and 1 hang from planet to planet, 2 to 4 hang across that. along and up: 0 to 1.
float3 AuroraPlace(float along, float up, float curtain, float clock, float seed)
{
    float t = clock * 0.35 + seed * 1.7 + curtain * 2.1;
    float ends = sin(along * 3.14159);
    float wave = 0.11 * sin(along * 7 + t) + 0.05 * sin(along * 15 - t * 1.6);
    float3 p;
    if (curtain < 1.5)
        p = float3((curtain - 0.5) * 0.45 * ends + wave, 0, along - 0.5);
    else
        p = float3((along - 0.5) * 1.1, 0, (curtain - 3) * 0.26 + wave);
    // The hem rises and falls, and the curtain leans a little.
    p.y = up * (0.8 + 0.2 * sin(along * 5 - t)) - 0.4 + 0.06 * sin(along * 6 + t * 1.3);
    p.x += 0.08 * up * sin(t * 0.8 + along * 3);
    return p;
}

float4 AuroraColor(float4 color, float along, float up, float curtain, float clock, float seed)
{
    float t = clock * 0.5 + seed + curtain * 3.7;
    // Upright rays that slide along the curtain at different speeds.
    float rays = 0.5 + 0.28 * sin(along * 23 + t * 1.1) + 0.22 * sin(along * 41 - t * 1.7 + sin(along * 9 + t));
    float ends = sin(along * 3.14159);
    float hem = smoothstep(0, 0.28, up), top = 1 - up;
    float light = hem * top * top * (0.35 + 0.9 * rays * rays) * ends * ends;
    float3 glow = lerp(float3(0.15, 1, 0.55), float3(0.15, 0.65, 0.9), smoothstep(0.1, 0.45, up));
    glow = lerp(glow, float3(0.6, 0.25, 1), smoothstep(0.4, 0.85, up));
    glow = lerp(glow, color.rgb, 0.3);
    return float4(glow, saturate(0.7 * light * color.a));
}
