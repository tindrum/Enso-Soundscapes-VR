// The made-up room that the metal and plastic of the sound orbs mirror; for Instrument.cginc and Control.cginc.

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
