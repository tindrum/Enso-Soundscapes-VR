// The look of a sound orb, a round metal instrument; see EnsoInstrument.shader and
// the Blender model unity/Models/sound-orb.blend. Lengths are in the instrument's own radius, measured from its center, and
// its front faces -z. Nothing in the room lights it: the metal mirrors a made-up room with a
// bright ring overhead, so its highlights move when it tilts or you walk past.

#define TAU 6.2831853
#define CORE 0.27
#define PLATE_IN 0.33
#define PLATE_OUT 0.89
#define GEL_COVER 0.36 // how much an unlit note hides, 0 to 1
#define GEL_LIGHT 0.16 // and how much of its own color it adds on top
#define HORIZON_TRAVEL 1.08 // how far the horizon moves from the middle, in radii of the core: just out of sight at the ends
#define MOST_BANK 1.0471976 // 60 degrees; VoiceOrb.cs has it too
#define BAND_AT 0.16
#define BAND_HALF 0.05

// What the metal mirrors in one direction of the room. Rougher metal mirrors it more blurred.
float3 Mirrored(float3 d, float rough)
{
    float3 c = lerp(float3(0.10, 0.09, 0.085), float3(0.035, 0.05, 0.085), smoothstep(-0.15 - rough, 0.15 + rough, d.y));
    float strip = d.y / (0.10 + rough);
    c += float3(0.50, 0.56, 0.68) * exp(-strip * strip) * (0.55 / (1.0 + 2.0 * rough));
    float lamp = smoothstep(0.42 - rough, 0.60 + 0.5 * rough, d.y) * (1.0 - smoothstep(0.86 - 0.3 * rough, 0.97, d.y));
    c += float3(1.0, 0.96, 0.89) * lamp * (0.85 + 0.45 * sin(atan2(d.x, d.z + 0.0001) * 3.0));
    return c;
}

// The streaks of light on metal that was turned on a lathe: they fan out from the center.
float Fan(float3 along, float3 view, float3 light, float sharp)
{
    float t = dot(along, normalize(light + view));
    return pow(saturate(1.0 - t * t), sharp);
}

// p, n: the place and the way the surface faces. eye: where you look from. wx, wy, wz: which way the
// instrument's own axes point in the room. part: 0 core, 1 smooth metal, 2 plates, 3 outside of the wall, 4 back.
// cover: how much it hides what is behind it. The light of the gels already allows for that.
float3 Instrument(float3 p, float3 n, float3 eye, float3 wx, float3 wy, float3 wz, float part, float time, out float cover)
{
    cover = 1.0;
    float3 fine = fwidth(p); // the size of a pixel here
    float3 view = normalize(eye - p);
    float r = max(length(p.xy), 0.0001);
    float turn = atan2(p.x, p.y) / TAU;            // clockwise from the top
    float3 around = float3(p.y, -p.x, 0.0) / r;    // clockwise along the ring
    float3 lamp1 = float3(dot(wx, float3(-0.3, 0.9, -0.3)), dot(wy, float3(-0.3, 0.9, -0.3)), dot(wz, float3(-0.3, 0.9, -0.3)));
    float3 steel = lerp(float3(0.62, 0.64, 0.68), _Color.rgb, 0.30);

    if (part < 0.5)
    {
        // An artificial horizon, as a flat screen shows it: the airplane stays still and the world moves behind it.
        // Louder dips the nose, so more ground shows. A deeper octave banks left, which turns the horizon clockwise.
        // It is always upright, however the instrument is rolled.
        float2 north = _North.xy;
        float2 q = float2(dot(p.xy, float2(north.y, -north.x)), dot(p.xy, north)) / CORE;
        float soft = max(length(fine.xy) / CORE, 0.004);
        float cb = cos(_Bank), sb = sin(_Bank);
        float2 w = float2(cb * q.x + sb * q.y, cb * q.y - sb * q.x); // turned with the world
        float above = w.y - (_Fill * 2.0 - 1.0) * HORIZON_TRAVEL;
        float3 sky = lerp(float3(0.16, 0.45, 0.90), float3(0.03, 0.17, 0.60), saturate(above * 0.8));
        float3 ground = lerp(float3(0.36, 0.17, 0.055), float3(0.17, 0.075, 0.025), saturate(-above * 0.8));
        float3 c = lerp(ground, sky, smoothstep(-soft, soft, above));
        // Lines for the pitch, and the horizon itself.
        float rung = floor(abs(above) / 0.36 + 0.5);
        float offRung = abs(abs(above) - rung * 0.36);
        float bars = step(0.5, rung) * (1.0 - smoothstep(0.012, 0.012 + soft, offRung)) * (1.0 - smoothstep(0.20, 0.20 + soft, abs(w.x)));
        c = lerp(c, float3(1.0, 1.0, 1.0), 0.55 * bars);
        c = lerp(c, float3(1.0, 1.0, 1.0), 1.0 - smoothstep(0.018, 0.018 + soft, abs(above)));
        // The meridian: upright at the middle octave. It shows the bank even when the horizon is out of sight.
        c = lerp(c, float3(0.0, 0.0, 0.0), 1.0 - smoothstep(0.024, 0.024 + soft, abs(w.x)));
        // A mark on the edge for each octave that the meridian can point at, from C1 to C6.
        float round1 = length(q), bearing = atan2(q.x, q.y);
        float octaveMark = MOST_BANK * 0.4, half1 = MOST_BANK * 0.2;
        float offMark = abs(frac((bearing + half1) / octaveMark + 0.5) - 0.5) * octaveMark * round1;
        float marks = (1.0 - smoothstep(0.018, 0.018 + soft, offMark)) * smoothstep(0.80 - soft, 0.80, round1) * step(abs(bearing), MOST_BANK + 0.05);
        c = lerp(c, float3(1.0, 1.0, 1.0), 0.85 * marks);
        // The airplane: two wings and a dot, in yellow with a black edge.
        float2 wing = float2(max(abs(abs(q.x) - 0.48) - 0.20, 0.0), q.y);
        float plane = min(length(wing) - 0.030, round1 - 0.055);
        c = lerp(c, float3(0.0, 0.0, 0.0), 1.0 - smoothstep(0.022, 0.022 + soft, plane));
        c = lerp(c, float3(1.0, 0.62, 0.02), 1.0 - smoothstep(0.0, soft, plane));
        // Gray when muted, a little brighter while the instrument sounds, and behind glass.
        c = lerp(c, dot(c, float3(0.3, 0.59, 0.11)) * float3(0.8, 0.8, 0.85), 0.75 * _Dim);
        c *= 0.75 + 0.45 * _Glow + 0.25 * _Aim;
        float3 m = reflect(-view, n);
        c += Mirrored(wx * m.x + wy * m.y + wz * m.z, 0.02) * (0.03 + 0.5 * pow(1.0 - saturate(dot(n, view)), 4.0));
        return lerp(c, float3(1.0, 1.0, 1.0), saturate(_White * 0.85));
    }

    float rough = 0.12;
    if (part > 2.5 && part < 3.5)
    {
        // Ridges round the rim, to look like something you could turn. They fade out where they'd be too fine to see.
        float ridge = turn * 72.0 * TAU;
        // Between two smooth grooves, a band of enamel in the instrument's color, which you can tell it by in a stack.
        float fromBand = abs(p.z - BAND_AT) - BAND_HALF;
        float knurled = smoothstep(0.012, 0.02, fromBand);
        n = normalize(n + around * sin(ridge) * 0.55 * knurled * (1.0 - smoothstep(0.6, 2.0, (fine.x + fine.y) * 72.0)));
        if (fromBand < 0.012)
        {
            float3 m = reflect(-view, n);
            float3 band = _Color.rgb * (0.30 + 0.9 * _Glow + 0.5 * Mirrored(wx * m.x + wy * m.y + wz * m.z, 0.15));
            return band * lerp(0.12, 1.0, 1.0 - smoothstep(-0.004, 0.0, fromBand));
        }
    }

    if (part > 1.5 && part < 2.5)
    {
        // The notes: one gel for each, lit from both sides. After a switch, the new ones spread out from the core.
        if (dot(n, view) < 0.0) n = -n;
        float across01 = (r - PLATE_IN) / (PLATE_OUT - PLATE_IN);
        float older = _Wave < 1.0 && across01 > _Wave ? 1.0 : 0.0;
        float count = older > 0.5 ? _OldCount : _Count;
        float at = turn * count;
        float nearestRegion = floor(at + 0.5);
        float side = at - nearestRegion;
        int index = int(clamp(nearestRegion - count * floor(nearestRegion / count) + 0.5, 0.0, 11.0));
        float3 tint = older > 0.5 ? _OldTints[index].rgb : _Tints[index].rgb;
        float2 note = older > 0.5 ? float2(0.0, 0.0) : _Notes[index].xy;
        float hot = older < 0.5 && abs(float(index) - _Hot) < 0.5 ? 1.0 : 0.0;

        // Each plate has rounded edges, with a dark gap between it and the next.
        float fromSeam = (0.5 - abs(side)) / count * TAU * r;
        float fromEnd = min(r - PLATE_IN, PLATE_OUT - r);
        float bevel = 1.0 - smoothstep(0.004, 0.028, fromSeam);
        float gap = max(1.0 - smoothstep(0.002, 0.008, fromSeam), 1.0 - smoothstep(0.0, 0.006, fromEnd));
        n = normalize(n + around * sign(side) * bevel * 0.8);

        float3 m = reflect(-view, n);
        float3 mirrored = Mirrored(wx * m.x + wy * m.y + wz * m.z, 0.30);
        float brushed = 0.85 + 0.15 * sin(r * 430.0) * (1.0 - smoothstep(0.002, 0.006, max(fine.x, fine.y)));
        float fan = 0.55 * Fan(around, view, lamp1, 90.0) + 0.25 * Fan(around, view, float3(0.8, -0.2, -0.5), 50.0);
        float3 c = tint * (0.42 + 1.1 * mirrored) * brushed + (tint * 0.6 + 0.4) * fan * 0.30;
        c = lerp(c, float3(1.0, 1.0, 1.0), 0.14 * hot);

        // The music's notes light their plates softly. Yours flash, a little way round the color wheel, and fade.
        c = lerp(c, tint * 0.75 + 0.35, 0.62 * saturate(note.x));
        float played = note.y * note.y;
        float strike = played * played * played;
        float3 gray = float3(0.57735, 0.57735, 0.57735);
        float3 turned = max(tint * 0.643 + cross(gray, tint) * 0.766 + gray * dot(gray, tint) * 0.357, 0.0);
        turned /= max(0.001, max(turned.r, max(turned.g, turned.b)));
        turned = lerp(turned, float3(1.0, 1.0, 1.0), saturate(0.15 + 0.6 * strike));
        c = lerp(c, turned, saturate(played * 1.6));
        c = lerp(c, float3(0.09, 0.10, 0.12) * (0.5 + 2.0 * mirrored), _Dim * 0.8);
        c *= 1.0 - 0.85 * gap;
        float front = _Wave < 1.0 ? exp(-abs(across01 - _Wave) * 22.0) * (1.0 - _Wave) : 0.0;
        c = lerp(c, float3(1.0, 1.0, 1.0), front);

        // Where the octave starts over: white, in a magenta glow.
        float2 way = float2(sin(_Split * TAU), cos(_Split * TAU));
        float aside = abs(p.x * way.y - p.y * way.x);
        float ahead = step(0.0, dot(p.xy, way));
        float wide = 1.0 + 0.6 * _SplitGlow;
        float glow1 = aside / (0.075 * wide), line2 = aside / (0.020 * wide);
        float halo = 0.9 * ahead * exp(-glow1 * glow1), bar = ahead * exp(-line2 * line2 * line2 * line2);
        c = lerp(lerp(c, float3(1.0, 0.02, 0.55), halo), float3(1.0, 1.0, 1.0), bar);

        // A gel hides little of what is behind it but glows in its color. A note that sounds is more solid.
        float solid = max(max(0.6 * saturate(note.x), saturate(played * 1.6)), max(front, max(0.8 * halo, bar)));
        cover = lerp(GEL_COVER, 0.95, solid);
        cover = max(cover, 0.55 * gap);
        return c * min(1.0, cover + GEL_LIGHT * (1.0 - solid) * (1.0 - gap));
    }

    float back = part > 3.5 ? 1.0 : 0.0;
    if (back > 0.5) { rough = 0.25; steel *= 0.55; }
    float3 m2 = reflect(-view, n);
    float3 metal = steel * (0.16 + 1.25 * Mirrored(wx * m2.x + wy * m2.y + wz * m2.z, rough));
    metal += steel * 0.45 * Fan(around, view, lamp1, 60.0) * (0.35 + 0.65 * back);
    // The ring round the core is enamel in the instrument's color.
    float ring1 = (1.0 - back) * (1.0 - step(PLATE_IN + 0.02, r));
    metal = lerp(metal, _Color.rgb * (0.25 + 0.5 * _Glow + 0.8 * Mirrored(wx * m2.x + wy * m2.y + wz * m2.z, rough)), 0.8 * ring1);
    // Light from the core and the plates spills onto the metal between them.
    metal += _Color.rgb * _Glow * 0.30 * (1.0 - smoothstep(CORE, PLATE_IN + 0.05, r)) * (1.0 - back);
    return metal;
}
