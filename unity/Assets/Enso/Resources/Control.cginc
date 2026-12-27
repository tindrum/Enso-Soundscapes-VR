// The look of the dial, slider and switch on the sides of a sound orb; see EnsoControl.shader. Nothing in the
// room lights them, as with the rest of the orb: they are shaded from above and mirror the same made-up room.

// n, view: the way the surface faces, and the way to your eye. wx, wy, wz: which way its own axes point in the
// room. part: 0 black panel, 1 gray plastic, 2 cap in the instrument's color, 3 black plastic, 4 white marks, 5 metal,
// 6 tip of the switch, 7 blue cover, 8 glow round the tip. tip: how brightly that glows. right: the surface is on the orb's right
// side, where the slider's panel glows softly along with the tip. lit: 1 while you point at it.
// The color it returns already allows for its alpha.
float4 Control(float3 n, float3 view, float3 wx, float3 wy, float3 wz, float part, float3 color, float tip, float right, float lit)
{
    if (part > 7.5)
    {
        float middle = saturate(dot(n, view));
        float soft = middle * middle * middle * 0.55 * tip;
        return float4(float3(0.04, 0.28, 1.0) * soft, soft * 0.4);
    }
    if (dot(n, view) < 0.0) n = -n; // the inside of the cover
    float3 up = wx * n.x + wy * n.y + wz * n.z;
    float3 m = reflect(-view, n);
    float3 way = wx * m.x + wy * m.y + wz * m.z;
    float light = 0.30 + 0.70 * saturate(0.5 + 0.5 * dot(up, normalize(float3(-0.3, 0.9, -0.3))));
    float edge = pow(1.0 - saturate(dot(n, view)), 4.0);
    float3 c;
    if (part < 0.5) c = float3(0.030, 0.032, 0.037) * light + 0.05 * Mirrored(way, 0.35) + float3(0.004, 0.035, 0.16) * tip * right;
    else if (part < 1.5) c = float3(0.40, 0.44, 0.43) * light + 0.07 * Mirrored(way, 0.30);
    else if (part < 2.5) c = color * light + (0.06 + 0.4 * edge) * Mirrored(way, 0.08);
    else if (part < 3.5) c = float3(0.008, 0.008, 0.010) * light + (0.12 + 0.4 * edge) * Mirrored(way, 0.18);
    else if (part < 4.5) c = float3(0.80, 0.80, 0.80) * (0.35 + 0.65 * light);
    else if (part < 5.5) c = float3(0.66, 0.67, 0.70) * (0.14 + 1.2 * Mirrored(way, 0.10));
    else if (part < 6.5) c = lerp(float3(0.02, 0.06, 0.14) * light + 0.15 * Mirrored(way, 0.05), float3(0.25, 0.70, 1.0), saturate(tip));
    else
    {
        // Blue plastic that you can see through, darker where you look along it.
        float cover = lerp(0.42, 0.85, saturate(edge * 2.0));
        c = float3(0.004, 0.045, 0.75) * (0.45 + 0.75 * light) * cover + float3(0.0, 0.10, 0.45) * 0.35 * tip
            + (0.10 + 0.6 * edge) * Mirrored(way, 0.06) + float3(0.05, 0.08, 0.12) * lit;
        return float4(c, cover);
    }
    return float4(c + (0.03 + c * 0.5) * lit, 1.0);
}
