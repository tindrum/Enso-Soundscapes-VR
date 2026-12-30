// The rings and moons of the planets, and the light where a moon falls into the energy beam; see EnsoMoons.shader.
// p: the place on a square that is drawn, -1 to 1 both ways. All of them return a color that already allows for its alpha.

static const float MoonHalo = 1.8; // the square of a moon is this many times wider than the moon itself

// A flat ring like Saturn's, in bands with a dark gap. inner: where it begins, if it ends at 1.
float4 PlanetRing(float2 p, float inner, float4 color)
{
    float r = length(p), soft = max(fwidth(r), 0.004);
    float shape = smoothstep(inner - soft, inner + soft, r) * (1.0 - smoothstep(1.0 - 2.0 * soft, 1.0, r));
    float x = saturate((r - inner) / (1.0 - inner));
    float fine = saturate(1.0 - soft * 14.0 / (1.0 - inner)); // from far away the bands would only shimmer
    float bands = 0.5 + 0.28 * sin(x * 43.0) + 0.22 * sin(x * 19.0 + 1.3);
    float gap = 1.0 - 0.85 * fine * smoothstep(0.045, 0.02, abs(x - 0.66));
    float a = shape * color.a * gap * lerp(0.72, 0.42 + 0.58 * bands, fine);
    float3 c = lerp(color.rgb, float3(1.0, 1.0, 1.0), 0.1 + 0.2 * bands * fine);
    return float4(c * a, a);
}

// A little ball that glows a bit, shaded like the planets.
float4 Moon(float2 p, float4 color)
{
    float r = length(p) * MoonHalo, soft = max(fwidth(r), 0.01);
    float body = 1.0 - smoothstep(1.0 - soft, 1.0 + soft, r);
    float shade = lerp(0.45, 1.05, sqrt(sqrt(saturate(1.0 - r * r))));
    float halo = saturate((MoonHalo - r) / (MoonHalo - 1.0));
    halo *= halo * 0.4 * (1.0 - body);
    float a = (body + halo) * color.a;
    return float4(lerp(color.rgb, float3(1.0, 1.0, 1.0), 0.15) * lerp(1.0, shade, body) * a, a);
}

// The soft light where a moon meets the beam, in a circle that spreads. age: 0 to 1.
float4 MoonLanding(float2 p, float age, float4 color)
{
    float r = length(p), left = (1.0 - age) * (1.0 - age);
    float at = 0.9 * (1.0 - left), wide = 0.05;
    float circle = saturate(1.0 - abs(r - at) / wide);
    float light = (exp(-9.0 * r * r) * 0.9 + circle * circle * 0.7) * left * saturate((1.0 - r) * 5.0) * color.a;
    return float4(lerp(color.rgb, float3(1.0, 1.0, 1.0), 0.25) * light, light * 0.4);
}
