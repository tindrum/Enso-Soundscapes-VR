// Enso Soundscapes (Unity port) — how the monolith looks, and the blue barrier that brings it and
// takes it away. The barrier is a grid of squares one unit wide, so the monolith shows as 1 x 4 x 9.
// Monolith.cs keeps the same times as the ones here.
#ifndef ENSO_MONOLITH
#define ENSO_MONOLITH

#define UNITS float3(4, 9, 1) // across, up and deep

float4 _Size;
float4 _MoonSunDir, _MoonMagentaDir, _MoonCyanDir, _MoonSunColor; // see MoonLight.cginc

float MonolithGlint(float3 n, float3 v, float3 toward)
{
    return pow(saturate(dot(n, normalize(v + toward))), 60);
}

// The solid monolith: black, with just enough sheen from the moon's lights and along its edges to show
// its shape. place is meters from its middle.
float3 MonolithColor(float3 place, float3 n, float3 v)
{
    float3 c = float3(0.0015, 0.0016, 0.002);
    c += saturate(dot(n, _MoonSunDir.xyz)) * _MoonSunColor.rgb * 0.005;
    c += MonolithGlint(n, v, _MoonSunDir.xyz) * float3(0.012, 0.0113, 0.0096);
    c += MonolithGlint(n, v, _MoonMagentaDir.xyz) * float3(0.008, 0.001, 0.008);
    c += MonolithGlint(n, v, _MoonCyanDir.xyz) * float3(0.001, 0.008, 0.008);
    float grazing = 1 - saturate(dot(n, v));
    c += grazing * grazing * grazing * grazing * grazing * float3(0.05, 0.055, 0.07);
    // How far this spot is from the nearest edge. On a face, one of the three distances is 0.
    float3 d = _Size.xyz * 0.5 - abs(place);
    float edge = max(min(d.x, d.y), min(max(d.x, d.y), d.z));
    float width = max(0.003, fwidth(edge));
    return c + saturate(1 - edge / width) * float3(0.05, 0.055, 0.065);
}

// ---- the barrier ----

float Chance(float3 at) // 0 to 1, always the same for the same place
{
    at = frac(at * float3(0.1031, 0.1130, 0.0973));
    at += dot(at, at.yzx + 33.33);
    return frac((at.x + at.y) * at.z);
}

float _FlashesAllowed; // 0 while "Photosensitive safe" is checked: then nothing blinks or hums. See Photosensitive.cs

// 0 before it starts, then blinks ever more on than off, and 1 once it has settled.
float Flicker(float age, float settle, float3 who)
{
    float on = saturate(age / settle);
    float blink = Chance(who + floor(age * 22) * 7.31);
    if (_FlashesAllowed < 0.5) return on;
    return on <= 0 ? 0 : on >= 1 ? 1 : step(blink, 0.25 + 0.75 * on) * (0.5 + 0.5 * on);
}

// When something at this height starts, if the first ones go at 0 and the last ones after spread
// seconds. In order of height, with this much of it left to chance. Arriving goes from the bottom
// up, and leaving from the top down.
float Turn(float up, float spread, float stray, float3 who)
{
    return spread * lerp(up, Chance(who + 3.7), stray);
}

// The color of the barrier, as strong as its lines: 0 is blue, 1 yellow, 1.5 orange and 2 red. On its way from
// blue to yellow it passes through pale gold, because plain mixing would make it gray.
float3 Heated(float heat)
{
    float3 c = lerp(float3(0.03, 0.22, 1), float3(0.95, 0.85, 0.6), smoothstep(0, 0.5, heat));
    c = lerp(c, float3(1, 0.62, 0.02), smoothstep(0.4, 1, heat));
    c = lerp(c, float3(1, 0.2, 0.01), smoothstep(1, 1.5, heat));
    return lerp(c, float3(0.9, 0.015, 0.008), smoothstep(1.5, 2, heat));
}

// One square, whose middle is cell, like a film of oil on water that is all its own: bands of its color, nearly white and dark, that wander and
// fold. A few waves that bend each other do it, which is much cheaper than real noise.
float3 OilFilm(float3 u, float3 cell, float heat, float clock)
{
    float own = Chance(cell + 1.9);
    float2 p = float2(u.x + u.z, u.y) * 3.1 + float2(own, Chance(cell + 6.3)) * 60; // each square shows another part of it
    clock += own * 90;
    p += 0.75 * sin(p.yx * 1.3 + float2(0.21, -0.17) * clock + float2(0, 2.1));
    p += 0.45 * sin(p.yx * 2.7 + float2(-0.13, 0.19) * clock + float2(4.2, 1.3));
    float thick = p.x + 0.6 * p.y + 0.5 * sin(p.x * 1.9 - p.y * 1.1 + clock * 0.11);
    float band = sin(thick * 3.1), other = sin(p.y * 1.7 - thick * 1.2);
    // Once it warms up, some of it is ahead and some behind, so that the colors run through each other.
    float3 main = Heated(clamp(heat + other * 0.3 * smoothstep(0, 0.3, heat), 0, 2));
    float3 c = main * 0.3;
    c = lerp(c, main * 0.25 + 0.4, 0.75 * smoothstep(0.62, 1, band));                          // nearly white
    c = lerp(c, main * 0.035 + 0.004, 0.85 * smoothstep(0.3, 0.95, -band));                    // dark
    return lerp(c, float3(0.028, 0.03, 0.034), 0.8 * smoothstep(0.6, 0.98, other) * smoothstep(0, 0.6, -band)); // dark gray
}

// One stretch of blue line. who is the middle of the stretch, so both faces it borders agree.
float BlueLine(float3 who, float age, float leaving, float clock)
{
    float up = leaving > 0.5 ? 1 - who.y / UNITS.y : who.y / UNITS.y;
    float lit = Flicker(age - Turn(up, 1.3, 0.3, who), 0.5, who);
    float hum = 0.88 + 0.12 * _FlashesAllowed * sin(clock * 31 + Chance(who) * 40);
    if (leaving > 0.5) return lit * hum * lerp(1, 0.16, smoothstep(2.1, 2.9, age)); // until it is as dim as the squares
    float gone = age - 2.7 - Turn(up, 1.1, 0.25, who);
    return lit * hum * (1 - Flicker(gone, 0.45, who + 11));
}

// Color and cover for one spot on the surface, ready to blend. u is the place in units from the
// bottom left front corner, n the face's own direction, and solid what the monolith looks like there.
// heat is its color (see Heated). clock never stands still, but age may. inside is 1 if you are in there.
float4 Barrier(float3 u, float3 n, float3 solid, float age, float leaving, float heat, float clock, float inside)
{
    // Along the face, how far to the nearest grid line, and the middle of the stretch of it.
    float3 flat = step(0.5, abs(n));                  // 1 along the axis that points out of the face
    float3 cell = lerp(clamp(floor(u), 0, UNITS - 1) + 0.5, round(u), flat);
    float3 nearest = round(u), off = abs(u - nearest) + flat * 100;
    float3 wide = max(fwidth(u), 0.0001);
    float core = 0, glow = 0;
    for (int k = 0; k < 3; k++)
    {
        float3 axis = float3(k == 0, k == 1, k == 2);
        float d = dot(off, axis);
        if (d > 50) continue;
        float lit = BlueLine(lerp(cell, nearest, axis), age, leaving, clock), w = max(0.012, dot(wide, axis));
        core = max(core, lit * saturate(1.5 - d / w));
        glow += lit * (exp(-d * 14) * 0.32 + exp(-d * 4) * 0.05);
    }
    float up = leaving > 0.5 ? 1 - cell.y / UNITS.y : cell.y / UNITS.y;
    float3 color = Heated(heat);
    float3 film = OilFilm(u, cell, heat, clock);
    float4 c = 0;
    if (leaving > 0.5)
    {
        // The squares cover the monolith completely by 2.7, when Monolith.cs takes it away behind them.
        float square = smoothstep(0, 0.6, age - 1.2 - Turn(up, 0.85, 0.3, cell));
        float hum = 0.9 + 0.1 * _FlashesAllowed * sin(clock * 17 + Chance(cell) * 40);
        c = float4(film * hum, 1) * square;
        float gone = Flicker(age - 3.0 - Turn(up, 1.1, 0.25, cell), 0.5, cell + 5);
        c *= 1 - gone;
        core *= 1 - gone;
        glow *= 1 - gone;
    }
    else
    {
        // The film, a square at a time, and all there by 2.7. Then it clears, and leaves the monolith.
        float square = smoothstep(0, 0.7, age - 1.2 - Turn(up, 0.75, 0.3, cell));
        float clear = smoothstep(0, 0.7, age - 2.5 - Turn(up, 1, 0.3, cell));
        // From inside there is only the film. EnsoMonolithInside.shader makes it dark in there meanwhile.
        c = inside > 0.5 ? float4(film, 1) * square * (1 - clear) : float4(lerp(film, solid, clear), 1) * square;
    }
    c.rgb += color * glow + lerp(color, float3(0.55, 0.8, 1), heat > 0 ? 0.6 * saturate(1 - heat) + 0.12 : 0.6) * core * 1.3;
    c.a = saturate(max(c.a, core * 0.9 + glow * 0.4));
    return c;
}
#endif
