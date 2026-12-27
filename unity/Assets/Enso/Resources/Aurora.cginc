// Enso Soundscapes (Unity port) — the shape and light of the auroras in EnsoAurora.shader.

// Each curtain is several sheets close together, so that it has some depth when you see it edge-on.
// Where a point of a curtain is, in a box 1 wide from side to side, with the direction between the planets as z.
// sheet: -1 to 1, from one face of the curtain to the other. curtain: 0 and 1 hang from planet to planet, 2 to 4 hang across that. along and up: 0 to 1.
float3 AuroraPlace(float along, float up, float curtain, float sheet, float clock, float seed)
{
    float t = clock * 0.35 + seed * 1.7 + curtain * 2.1 + sheet * 0.35;
    float ends = sin(along * 3.14159);
    float wave = 0.11 * sin(along * 7 + t) + 0.05 * sin(along * 15 - t * 1.6);
    float thick = sheet * 0.055 * ends * (0.7 + 0.5 * sin(along * 11 + t * 1.4)); // swells and narrows
    float3 p;
    if (curtain < 1.5)
        p = float3((curtain - 0.5) * 0.45 * ends + wave + thick, 0, along - 0.5);
    else
        p = float3((along - 0.5) * 1.1, 0, (curtain - 3) * 0.26 + wave + thick);
    // The hem rises and falls, and the curtain leans a little.
    p.y = up * (0.8 + 0.2 * sin(along * 5 - t)) - 0.4 + 0.06 * sin(along * 6 + t * 1.3);
    p.x += 0.08 * up * sin(t * 0.8 + along * 3);
    return p;
}

float4 AuroraColor(float4 color, float along, float up, float curtain, float sheet, float hot, float clock, float seed)
{
    float t = clock * (0.5 + 1.1 * hot) + seed + curtain * 3.7 + sheet * 0.8;
    // Upright rays that slide along the curtain at different speeds.
    float rays = 0.5 + 0.28 * sin(along * 23 + t * 1.1) + 0.22 * sin(along * 41 - t * 1.7 + sin(along * 9 + t));
    float ends = sin(along * 3.14159);
    float hem = smoothstep(0, 0.28, up), top = 1 - up;
    float light = hem * top * top * (0.35 + 0.9 * rays * rays) * ends * ends;
    float3 glow = lerp(float3(0.15, 1, 0.55), float3(0.15, 0.65, 0.9), smoothstep(0.1, 0.45, up));
    glow = lerp(glow, float3(0.6, 0.25, 1), smoothstep(0.4, 0.85, up));
    glow = lerp(glow, color.rgb, 0.3);
    // In the energy beam: yellow at the hem, then orange and red, with magenta at the top and in patches.
    float3 fire = lerp(float3(1, 0.85, 0.25), float3(1, 0.42, 0.05), smoothstep(0.08, 0.3, up));
    fire = lerp(fire, float3(1, 0.10, 0.06), smoothstep(0.25, 0.5, up));
    fire = lerp(fire, float3(1, 0.06, 0.75), max(smoothstep(0.45, 0.75, up), 0.9 * smoothstep(0.35, 0.8, sin(along * 8 + t * 0.7 + curtain * 2))));
    glow = lerp(glow, fire, hot);
    // The middle sheet is the brightest, and the outer ones make it look deep.
    float share = 0.55 - 0.33 * abs(sheet);
    return float4(glow, saturate((0.7 + 0.5 * hot) * light * share * color.a));
}
