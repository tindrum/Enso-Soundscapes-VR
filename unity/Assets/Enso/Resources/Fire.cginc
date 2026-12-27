// Enso Soundscapes (Unity port) — what the fireball from the sun's volcanoes (EnsoFireball.shader) and its
// smoke (EnsoSmoke.shader) have in common. Needs OrbSurface.cginc.

float4 _Ball; // radius in meters, and the part of it that is left at the end

// Radius of the fireball. t: 0 = it has just left, 1 = burned out. It swells as it leaves the crater, then burns away.
float BallSize(float t)
{
    return _Ball.x * (0.45 + 0.75 * smoothstep(0, 0.12, t)) * lerp(1, _Ball.y, smoothstep(0.1, 1, t));
}

// Smooth noise, 0 to 1.
float Noise(float3 p)
{
    float3 c = floor(p), f = p - c;
    f = f * f * (3 - 2 * f);
    float sum = 0;
    for (int i = 0; i < 8; i++)
    {
        float3 corner = float3(i % 2, (i / 2) % 2, i / 4);
        float3 w = lerp(1 - f, f, corner);
        sum += Hash3(c + corner + 30).x * w.x * w.y * w.z;
    }
    return sum;
}
