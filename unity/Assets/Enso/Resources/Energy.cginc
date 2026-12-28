// Enso Soundscapes (Unity port) — the shape and crackle of the energy beams between the sun
// and the halo around Planet X (EnsoEnergy.shader). EnergyBeams.cs
// moves their ends. Distances are in meters, from the middle of the sun.

#define MostBeams 24

float4 _Starts[MostBeams]; // for each beam: the direction of its start from the middle of the sun
float4 _Ends[MostBeams];   // the direction of its end from the middle of the halo
float4 _Lives[MostBeams];  // how far it has grown, how far it has faded from the sun, and 1 if there is a beam
float4 _Along;             // from the sun to Planet X
float4 _Sizes;             // radius of the sun, radius of the halo, and how far apart their middles are
float _Clock, _Agitation;

// The planets that push into the beams, one for each ring. BeamThreads.cs sets these for all shaders.
#define MostNets 6
float4 _NetOrbs[MostNets];  // the middle of the planet on the rings, and its radius
float4 _NetHolds[MostNets]; // how deep it is in the beams, in radiuses; how far they have sprung back since they lost it (0 to 1); a random number; and 1, or -1 if it comes from behind

float _Letter;             // 1 while the ends of the beams draw a shape

static const float FlowSpeed = 2.2;     // meters per second, toward Planet X
static const float JumpsPerSecond = 11;
static const float Sway = 0.035;        // how far the beams stray
static const float SunFan = 0.75, HaloFan = 0.7; // how far from the surface they start to spread
static const float FanPart = 0.12;      // the part of a beam's corners in each fan. EnergyBeams.cs knows this too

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

float3 Sideways() { return float3(_Along.z, 0, -_Along.x); } // to the right, looking from the sun to Planet X

float3 Bezier(float3 a, float3 b, float3 c, float3 d, float t)
{
    float s = 1 - t;
    return a * (s * s * s) + b * (3 * s * s * t) + c * (3 * s * t * t) + d * (t * t * t);
}

// How far a planet that has run into the beams pushes a point of one aside. Without a planet the answer is 0: beams never move toward one.
// A beam is like a loose thread with an egg pressed into it. It lies against the front, it slides up or down as far as the front reaches through
// the line, and on both sides it runs straight back to where it still hangs undisturbed.
// meters: from the middle of the sun. slide: -1 to 1, where it ends up between the lowest and the highest place. slack: how far away it
// still hangs undisturbed, in radiuses. cut: how deep it has cut into the planet, likewise.
float3 NetPush(int net, float meters, float slide, float slack, float cut)
{
    float4 orb = _NetOrbs[net], hold = _NetHolds[net];
    float from = abs(meters - dot(orb.xyz, _Along.xyz)), end = orb.w * slack;
    if (hold.x <= 0 || from >= end) return 0;
    float3 front = Sideways() * hold.w;
    float left = orb.w * (1 - hold.x); // from the planet's middle to the line where the beams hang
    float angle = slide * acos(saturate(1 - hold.x));
    float3 out1 = front * cos(angle) + float3(0, sin(angle), 0);

    // In the plane through the planet's middle: a circle, and the straight line that touches it and goes to the end.
    float high = left * cos(angle), round = max(orb.w * (1 + 0.04 * saturate(hold.x * 8) - cut), high);
    float touch = max(0, atan2(end, high) - acos(saturate(round / length(float2(end, high)))));
    float lies = round * sin(touch);
    float3 at = from < lies ? out1 * sqrt(round * round - from * from) : lerp(out1 * round * cos(touch), front * left, (from - lies) / (end - lies));

    // When the planet is gone, it is flung a bit farther, springs back and swings until it is still.
    float t = hold.y;
    return (at - front * left) * (t > 0 ? exp(-3.5 * t) * (cos(10 * t) + 0.9 * sin(10 * t)) * (1 - t * t) : 1);
}

// Number i of so many threads that part round a planet: evenly spread, but not quite, and different for every planet.
float NetSlide(float i, float count, float seed) { return (i + Rand2(i + 5, seed)) / count * 2 - 1; }
float NetSlack(float i, float seed) { return lerp(2.2, 3.8, Rand2(i + 40, seed)); }

// A smooth path that leaves the sun straight outward, runs along the line, and comes down straight onto the halo.
float3 BeamPath(float t, float3 start, float3 end, float2 lane)
{
    float3 off = Sideways() * lane.x + float3(0, lane.y, 0);
    float from = _Sizes.x + SunFan, until = _Sizes.z - _Sizes.y - HaloFan;
    if (t < FanPart)
        return Bezier(start * _Sizes.x, start * (_Sizes.x + 0.32), _Along.xyz * (from - 0.35) + off, _Along.xyz * from + off, t / FanPart);
    if (t > 1 - FanPart)
    {
        float3 planet = _Along.xyz * _Sizes.z;
        // In a shape the beams come from straight in front instead, so that they don't loop outside its lines.
        float3 above = lerp(end * (_Sizes.y + 0.28), end * _Sizes.y - _Along.xyz * 0.28, _Letter);
        return Bezier(_Along.xyz * until + off, _Along.xyz * (until + 0.35) + off, planet + above, planet + end * _Sizes.y, (t - 1 + FanPart) / FanPart);
    }
    return _Along.xyz * lerp(from, until, (t - FanPart) / (1 - 2 * FanPart)) + off;
}

// The same, and pushed aside wherever a planet has run into the beams.
float3 BeamPathPushed(float t, float3 start, float3 end, float2 lane, float beam)
{
    float3 at = BeamPath(t, start, end, lane), off = 0;
    float meters = dot(at, _Along.xyz);
    for (int i = 0; i < MostNets; i++)
    {
        if (_NetHolds[i].x <= 0) continue;
        float seed = _NetHolds[i].z;
        off += NetPush(i, meters, beam < 5.5 ? NetSlide(beam, 6, seed) : NetSlide(beam - 6, MostBeams - 6, seed + 9), NetSlack(beam, seed), 0);
    }
    return at + off;
}

// Meters along the line, about.
float BeamMeters(float t) { return t * (_Sizes.z - _Sizes.x - _Sizes.y); }

// How far a beam is from its path: up and to the side. plasma: two jagged lines that EnergyBeams.cs worked out
// beforehand. At every jump they are mixed anew, so the same two give a different spark each time.
float2 Stray(float along, float strand, float4 plasma)
{
    float jump = floor(_Clock * JumpsPerSecond) % 512;
    float drift = along - _Clock * FlowSpeed * 0.5;
    float2 slow = float2(Jagged(drift * 3.1, strand * 7 + 3), Jagged(drift * 3.1, strand * 7 + 5));
    float4 mix = float4(Rand2(jump, strand), Rand2(jump, strand + 200), Rand2(jump, strand + 400), Rand2(jump, strand + 600)) * 2 - 1;
    float2 quick = plasma.xy * mix.xy + plasma.zw * mix.zw;
    return (slow * 0.4 + quick * 0.75) * Sway * (1 + _Agitation);
}

// Where a corner of a ribbon's middle line is. strand: 0 = the beam, 1 and 2 = twigs at the halo, 3 = a twig at the sun.
// show: how bright the strand is now, 0 to 1. way: the direction of the beam there.
float3 BeamPlace(float t, float beam, float strand, float4 plasma, out float show, out float3 way)
{
    float3 a = _Starts[(int)beam].xyz, b = _Ends[(int)beam].xyz;
    show = _Lives[(int)beam].z;
    if (strand > 0.5)
    {
        // A twig lives for a moment, then comes back somewhere else.
        float life = _Clock * 1.7 + Rand2(beam, strand) * 9, turn = floor(life) % 512;
        float2 off = float2(Rand2(turn, beam * 5 + strand), Rand2(turn, beam * 5 + strand + 300)) - 0.5;
        float3 aside = Sideways() * off.x + float3(0, off.y, 0);
        if (strand > 2.5) a = normalize(a + aside * 0.6); else b = normalize(b + aside * 0.9);
        show *= sin(frac(life) * 3.14159) * (1 - _Letter); // they would blur the shape
    }
    float angle = beam * 2.4;
    float2 lane = float2(cos(angle), sin(angle)) * 0.007 * sqrt(beam + 1); // side by side, not all in one place
    float3 at = BeamPathPushed(t, a, b, lane, beam);
    way = normalize(BeamPathPushed(min(t + 0.004, 1), a, b, lane, beam) - BeamPathPushed(max(t - 0.004, 0), a, b, lane, beam));
    float free = saturate(min(t * 18, (1 - t) * 9)); // held at both ends, and calmer near the small halo
    float2 stray = Stray(BeamMeters(t), beam + strand * 40, plasma) * free * (strand > 0.5 ? 0.7 : 1);
    return at + float3(0, stray.x, 0) + Sideways() * stray.y;
}

// How bright a beam is, this far along: surges that run toward Planet X, and sparks.
float Surge(float along, float beam)
{
    float jump = floor(_Clock * JumpsPerSecond) % 512;
    float at = along * 1.3 - _Clock * FlowSpeed * 1.3 + beam * 17, low = floor(at), part = at - low;
    float wave = lerp(Rand2(low, beam + 11), Rand2(low + 1, beam + 11), part * part * (3 - 2 * part));
    float spark = step(0.82, Rand2(floor(along * 8), jump + beam * 57));
    return 0.35 + 1.0 * wave * wave + 0.5 * spark;
}

// What is there of a beam that is still growing, or fading out from the sun. tip: a glow where it ends.
float BeamThere(float t, float beam, out float tip)
{
    float2 life = _Lives[(int)beam].xy;
    tip = life.x < 1.09 ? saturate(1 - abs(t - life.x) * 25) : 0;
    return (life.x < 1.09 ? 1 - smoothstep(life.x - 0.03, life.x, t) : 1) * (life.y > 0 ? smoothstep(life.y - 0.06, life.y + 0.06, t) : 1)
        * (1 - 0.8 * _Letter * smoothstep(1 - FanPart * 1.5, 1 - FanPart * 0.4, t)); // dimmer in front of a shape, so that the circles draw it
}
