// Enso Soundscapes (Unity port) — how the belts in EnsoBelt.shader bend and crackle.
// OrbitBelt.cs repeats Squeeze, to know where a belt can be touched.

float Rand(float a, float b, float c)
{
    float3 p = frac(float3(a, b, c) * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.x + p.y) * p.z);
}

// How much of its size a belt keeps in this direction, with an orb pressing on it.
// press: the orb's place, with the belt's half-width as 1, and in w the room the orb needs around that.
float Squeeze(float3 toward, float4 press)
{
    float far = length(press.xyz);
    if (press.w <= 0 || far < 0.001) return 1;
    float deep = clamp(1 - (far - press.w), 0, 0.9);
    float wide = 1 - sqrt(1 - min(0.9, press.w * press.w / (far * far)));
    return 1 - deep * exp(-0.4 * (1 - dot(toward, press.xyz) / far) / max(wide, 0.001));
}

// The energy beam, pressing in from one side like a hammer on a metal bowl. crush: the direction to it, and how far
// away it runs, with the belt's half-width as 1. 0 = it isn't near. The belt gives way for most of what would
// stick out past the beam, in flat, creased dents. crushed: how hard it is pressed here.
float3 BeltCrush(float3 p, float along, float belt, float4 crush, out float crushed)
{
    crushed = 0;
    if (crush.w <= 0) return p;
    float over = dot(p, crush.xyz) - (crush.w - 0.10);
    if (over <= 0) return p;
    float crease = Rand(floor(along * 9), floor(belt * 0.5), 5) - 0.5;
    float give = over * (0.72 + 0.35 * crease) * exp(-2.5 * p.y * p.y);
    crushed = saturate(give * 3);
    return p - crush.xyz * give + float3(0, 1, 0) * crease * 0.14 * crushed;
}

// Where a point of the belt is now. along: 0 to 1 from end to end of its field line. dent: how hard it is pressed there.
float3 BeltPlace(float3 p, float along, float belt, float spin, float4 press[4], float4 crush, float zap, float tick, out float dent, out float crushed)
{
    float s = sin(spin), c = cos(spin);
    p = float3(p.x * c + p.z * s, p.y, p.z * c - p.x * s);
    float3 toward = p / max(length(p), 0.0001);
    float keep = 1;
    for (int i = 0; i < 4; i++) keep = min(keep, Squeeze(toward, press[i]));
    dent = 1 - keep;
    // Lightning: every corner of a line jumps to a new place several times a second.
    float corner = floor(along * 28 + 0.5);
    float3 jump = float3(Rand(corner, belt, tick), Rand(corner, belt + 40, tick), Rand(corner, belt + 80, tick)) * 2 - 1;
    p = BeltCrush(p * keep, along, belt, crush, crushed);
    return p + jump * 0.075 * max(max(zap, crushed * 0.35), saturate(dent * 1.5) * 0.4) * sin(along * 3.14159);
}

// Color and see-throughness of a point. show: how much of the belt is left. reach: how far out from the planet it has grown.
float4 BeltColor(float4 color, float strength, float along, float belt, float dent, float show, float reach, float zap, float tick)
{
    float out01 = sin(along * 3.14159);
    out01 *= out01;
    // The lines go out one after another, instead of all fading together.
    float lit = saturate((show - 0.8 * Rand(belt, 3, 7)) / 0.2);
    float alpha = strength * lerp(show, lit, zap);
    // Sparks jump along the lines.
    float spark = step(0.55, Rand(floor(along * 9), belt, tick));
    alpha *= lerp(1, 0.35 + 1.6 * spark, zap);
    if (belt > 27.5) alpha *= 1 - zap; // the skin between the lines doesn't join in
    float tip = 0;
    if (reach < 1)
    {
        float edge = reach * 1.1;
        alpha *= 1 - smoothstep(edge - 0.08, edge, out01);
        tip = saturate(1 - abs(out01 - edge + 0.08) * 8);
    }
    float glow = saturate(max(max(zap * spark, tip), dent * 1.2));
    return float4(lerp(color.rgb, float3(0.85, 0.94, 1), glow * 0.8), saturate(alpha * (1 + tip + dent)) * color.a);
}

// With its planet gone, nothing holds the belt together: it swells and sways slowly, like smoke.
float3 BeltDrift(float3 p, float along, float belt, float release, float clock)
{
    float eased = release * (2 - release);
    float a = along * 6.283 + belt * 0.9;
    float3 sway = float3(sin(a + clock * 1.1), sin(a * 1.3 + clock * 0.9 + 2), sin(a * 0.8 - clock + 4));
    return p * (1 + 0.35 * eased) + sway * 0.07 * eased * sin(along * 3.14159);
}

// And it dissolves from the middle outward, with a soft shimmer.
float4 BeltFade(float4 color, float along, float belt, float release, float clock)
{
    if (release <= 0) return color;
    float out01 = sin(along * 3.14159);
    float uneven = 0.12 * sin(along * 17 + belt * 5 + clock * 0.8);
    float left = smoothstep(-0.35, 0, out01 * out01 + uneven + 0.2 - release * 1.7);
    float shimmer = 1 + 0.5 * saturate(release * 4) * sin(along * 31 - clock * 2.5 + belt * 11);
    color.a = saturate(color.a * left * shimmer * (1 - release * release));
    return color;
}
