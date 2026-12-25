// Enso Soundscapes (Unity port) — how the control panel turns into energy and back.
// EnsoPanelEnergy.shader draws the panel as a grid of little blocks, and these say
// where each block is and how it looks. Going: the blocks light up, shrink to sparks,
// and pour down into Hatch 12. Coming back: they grow in place, with a shimmer.
// PanelHatch.cs knows how long each takes; keep HideSeconds and RezSeconds there in step.

static const float ENERGY_PI = 3.14159265;

float EnergyRandom(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

// How far a block has turned into energy, 0 to 1. order: 0 for the first blocks to go, 1 for the last.
float EnergyDerez(float order, float age) { return smoothstep(0.0, 0.35, age - 0.7 * order); }

// How far along its way to the hatch a spark is, 0 to 1. up: 0 at the panel's bottom edge, 1 at the top.
float EnergyPull(float order, float up, float random, float age)
{
    float start = max(0.75 + 0.5 * up + 0.2 * random, 0.7 * order + 0.3);
    return saturate((age - start) / 0.75);
}

// The way down: up and over, then straight down into the hatch, in a tightening swirl. World space.
float3 EnergyPath(float3 from, float3 hatch, float pull, float random)
{
    float e = pull * pull;
    float3 above = hatch + float3(0.0, min(1.2, 0.6 * distance(from, hatch)), 0.0);
    float3 p = lerp(lerp(from, above, e), lerp(above, hatch, e), e);
    float turn = random * 2.0 * ENERGY_PI + pull * 7.0, wide = 0.1 * sin(ENERGY_PI * e) * (0.4 + random);
    return p + float3(cos(turn), 0.0, sin(turn)) * wide;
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

// A crackling thread from the panel's lower part to the hatch. along: 0 at the panel, 1 at the hatch.
float3 EnergyBolt(float3 from, float3 hatch, float along, float bolt, float age)
{
    float beat = floor(age * 9.0 + bolt * 0.37), at = floor(along * 24.0 + 0.5);
    float seed = beat * 17.0 + bolt * 71.0;
    float3 jag = float3(EnergyRandom(seed + at), EnergyRandom(seed + at + 31.0), EnergyRandom(seed + at + 57.0)) - 0.5;
    float3 bend = float3(EnergyRandom(seed + 3.0), 0.5, EnergyRandom(seed + 5.0)) - 0.5;
    float3 above = hatch + float3(0.0, min(1.2, 0.6 * distance(from, hatch)), 0.0);
    float3 p = lerp(lerp(from, above, along), lerp(above, hatch, along), along);
    return p + (jag * 0.07 + bend * 0.25) * sin(ENERGY_PI * along);
}

float EnergyBoltLight(float bolt, float age)
{
    float t = age * 9.0 + bolt * 0.37;
    float lit = step(0.4, EnergyRandom(floor(t) * 3.0 + bolt * 7.0)) * sin(ENERGY_PI * frac(t));
    return lit * smoothstep(0.7, 1.0, age) * (1.0 - smoothstep(1.7, 2.1, age));
}

// Pale blue energy that turns green as it reaches the hatch.
float3 EnergyColor(float pull, float random)
{
    float3 blue = lerp(float3(0.45, 0.75, 1.0), float3(0.8, 0.95, 1.0), random);
    return lerp(blue, float3(0.25, 1.0, 0.45), smoothstep(0.35, 0.95, pull));
}
