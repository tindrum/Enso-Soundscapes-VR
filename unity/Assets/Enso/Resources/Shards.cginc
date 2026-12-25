// Enso Soundscapes (Unity port) — how the pieces in EnsoShards.shader move and burn.

float3 Turn(float3 p, float3 axis, float angle)
{
    float s = sin(angle), c = cos(angle);
    return p * c + cross(axis, p) * s + axis * dot(axis, p) * (1 - c);
}

// Where a point of a piece is now, with the planet's radius as 1.
float3 ShardPlace(float3 place, float4 middle, float4 axis, float age, float seconds, float fire)
{
    float outward = (1 - (1 - age) * (1 - age)) * lerp(0.35, 1.6, fire) * (0.6 + 0.6 * middle.w);
    return middle.xyz + Turn(place - middle.xyz, axis.xyz, axis.w * seconds) + normalize(middle.xyz) * outward;
}

// left: below 0 where the piece has already burned away.
float3 ShardColor(float3 place, float random, float facing, float3 color, float bright, float seed, float brokeAt, float age, float fire, out float left)
{
    float fromSeam;
    float3 c = OrbCells(place, color, seed, brokeAt, fromSeam);
    c = lerp(dot(c, float3(0.3, 0.5, 0.2)) * float3(0.8, 0.8, 0.8), c, max(fire, 1 - saturate(age * 5)));
    if (facing < 0) c *= 0.45; // the inside of the shell
    c = OrbShade(c, abs(facing), bright * (1 - saturate(age * 3)));

    // The fire eats inward from the edges, sooner on some pieces than on others.
    float burned = saturate((age - 0.1 - 0.12 * random) / 0.75);
    left = fromSeam - 0.9 * burned * burned - 0.0001 * step(0.0001, burned);
    float heat = exp(-6 * max(left, 0)) * saturate(age * 6) * lerp(0.25, 1, fire);
    float3 flame = lerp(float3(0.9, 0.18, 0.03), float3(1, 0.88, 0.55), heat * heat);
    return lerp(c, flame, saturate(heat * 1.3));
}
