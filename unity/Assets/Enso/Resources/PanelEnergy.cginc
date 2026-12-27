// Enso Soundscapes (Unity port) — how a pop-out panel turns into energy and back.
// EnsoPanelEnergy.shader draws the panel as a grid of little blocks, and these say
// where each block is and how it looks. Going: the blocks light up, shrink to sparks,
// and pour down into its hatch. Coming back: they grow in place, with a shimmer.
// PanelHatch.cs knows how long each takes; keep HideSeconds and RezSeconds there in step.
//
// From far away the sparks take longer (flight, in seconds), climb higher, spread wider
// and slow down before they land, so that you can follow them. far: 0 beside the hatch, 1 from 8 m on.

static const float ENERGY_PI = 3.14159265;

float EnergyRandom(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

// How far a block has turned into energy, 0 to 1. order: 0 for the first blocks to go, 1 for the last.
float EnergyDerez(float order, float age) { return smoothstep(0.0, 0.35, age - 0.7 * order); }

// How far along its way to the hatch a spark is, 0 to 1. up: 0 at the panel's bottom edge, 1 at the top.
float EnergyPull(float order, float up, float random, float age, float flight, float far)
{
    float start = max(0.75 + 0.5 * up + 0.2 * random, 0.7 * order + 0.3);
    start += far * EnergyRandom(random * 13.0); // strung out into a long stream instead of one clump
    return saturate((age - start) / flight);
}

// The point above the hatch that everything bends toward on its way.
float3 EnergyAbove(float3 from, float3 hatch, float far)
{
    return hatch + float3(0.0, lerp(min(1.2, 0.6 * distance(from, hatch)), 3.5, far), 0.0);
}

// Whatever would fly through your head parts and passes on both sides of it. on: how far along its way it is.
float3 EnergyAround(float3 p, float3 head, float on)
{
    float2 away = p.xz - head.xz;
    float d = max(length(away), 0.001), room = 0.7 * smoothstep(0.0, 0.3, on) * (1.0 - smoothstep(0.7, 1.0, on));
    p.xz = head.xz + away / d * sqrt(d * d + room * room);
    return p;
}

// The way down: up and over, then straight down into the hatch, in a tightening swirl. World space.
float3 EnergyPath(float3 from, float3 hatch, float3 head, float pull, float random, float far)
{
    float e = lerp(pull * pull, pull * pull * (3.0 - 2.0 * pull), far);
    float3 above = EnergyAbove(from, hatch, far);
    float3 p = lerp(lerp(from, above, e), lerp(above, hatch, e), e);
    float turn = random * 2.0 * ENERGY_PI + pull * 7.0, wide = lerp(0.1, 0.3, far) * sin(ENERGY_PI * e) * (0.4 + random);
    return EnergyAround(p + float3(cos(turn), 0.5 * far * cos(turn * 0.7), sin(turn)) * wide, head, e);
}

// Coming back. diagonal: 0 at the bottom left, 1 at the top right.
float EnergyRezStart(float order, float diagonal) { return 0.5 * order + 0.2 * diagonal; }
float EnergyRezSize(float order, float diagonal, float age) { return smoothstep(0.0, 0.3, age - EnergyRezStart(order, diagonal)); }
float EnergyRezHeat(float order, float diagonal, float age)
{
    float cooling = 1.0 - smoothstep(0.1, 0.45, age - EnergyRezStart(order, diagonal));
    float band = diagonal + 0.3 - age * 1.6; // a glint that crosses the panel once
    return max(cooling, 0.45 * exp(-60.0 * band * band));
}

float _FlashesAllowed; // 0 while "Photosensitive safe" is checked. See Photosensitive.cs
float EnergyBeats() { return lerp(2.0, 9.0, _FlashesAllowed); } // how often the threads change each second

// A crackling thread from the panel's lower part to the hatch. along: 0 at the panel, 1 at the hatch.
float3 EnergyBolt(float3 from, float3 hatch, float3 head, float along, float bolt, float age, float far)
{
    float beat = floor(age * EnergyBeats() + bolt * 0.37), at = floor(along * 24.0 + 0.5);
    float seed = beat * 17.0 + bolt * 71.0;
    float3 jag = float3(EnergyRandom(seed + at), EnergyRandom(seed + at + 31.0), EnergyRandom(seed + at + 57.0)) - 0.5;
    float3 bend = float3(EnergyRandom(seed + 3.0), 0.5, EnergyRandom(seed + 5.0)) - 0.5;
    float3 above = EnergyAbove(from, hatch, far);
    float3 p = lerp(lerp(from, above, along), lerp(above, hatch, along), along);
    return EnergyAround(p + (jag * 0.07 + bend * 0.25) * (1.0 + 3.0 * far) * sin(ENERGY_PI * along), head, along);
}

float EnergyBoltLight(float bolt, float age, float flight)
{
    float t = age * EnergyBeats() + bolt * 0.37;
    float lit = step(0.4, EnergyRandom(floor(t) * 3.0 + bolt * 7.0)) * sin(ENERGY_PI * frac(t));
    return lit * smoothstep(0.7, 1.0, age) * (1.0 - smoothstep(0.95, 1.35, age - flight));
}

// Pale blue energy that turns green as it reaches the hatch.
float3 EnergyColor(float pull, float random)
{
    float3 blue = lerp(float3(0.45, 0.75, 1.0), float3(0.8, 0.95, 1.0), random);
    return lerp(blue, float3(0.25, 1.0, 0.45), smoothstep(0.35, 0.95, pull));
}
