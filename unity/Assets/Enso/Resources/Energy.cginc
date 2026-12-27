// Enso Soundscapes (Unity port) — how the energy between the sun and Planet X crackles
// (EnsoEnergy.shader). Distances are in meters.

static const float FlowSpeed = 2.2;   // meters per second, toward Planet X
static const float JumpsPerSecond = 11;
static const float Sway = 0.035;      // how far the bolts stray from the straight line

float Rand2(float a, float b)
{
    float3 p = frac(float3(a, b, a) * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

// Random corners this far apart, joined by straight lines. -1 to 1.
float Jagged(float at, float seed)
{
    float corner = floor(at);
    return lerp(Rand2(corner, seed), Rand2(corner + 1, seed), at - corner) * 2 - 1;
}

// How far a bolt is from the straight line, this far along: up and to the side.
float2 Bolt(float along, float strand, float clock)
{
    float jump = floor(clock * JumpsPerSecond) % 512;
    float drift = along - clock * FlowSpeed * 0.5;
    float2 slow = float2(Jagged(drift * 3.1, strand * 7 + 3), Jagged(drift * 3.1, strand * 7 + 5));
    float2 quick = float2(Jagged(along * 13, jump + strand * 31), Jagged(along * 13, jump + strand * 31 + 600));
    return (slow * 0.6 + quick * 0.4) * Sway * (strand < 0.5 ? 0.6 : 1.3);
}

// How bright a bolt is, this far along: surges that run toward Planet X, and sparks.
float Surge(float along, float strand, float clock)
{
    float jump = floor(clock * JumpsPerSecond) % 512;
    float at = along * 1.3 - clock * FlowSpeed * 1.3 + strand * 17, low = floor(at), part = at - low;
    float wave = lerp(Rand2(low, strand + 11), Rand2(low + 1, strand + 11), part * part * (3 - 2 * part));
    float spark = step(0.82, Rand2(floor(along * 8), jump + strand * 57));
    // The first bolt is always there. The others come and go.
    float there = strand < 0.5 ? 1 : step(0.4, Rand2(floor(clock * 5 + strand * 0.37) % 512, strand + 90)) * 0.6;
    return (0.3 + 1.1 * wave * wave + 0.5 * spark) * there;
}
