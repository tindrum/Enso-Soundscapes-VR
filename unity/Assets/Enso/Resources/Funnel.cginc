// Enso Soundscapes (Unity port) — the small black hole in the middle of the orbit menu, for
// EnsoFunnel.shader: a wireframe funnel, red and see-through at the edge, gray lines on solid black deeper down.

static const float FunnelDepth = 1.8; // times its radius

// How deep the funnel is this far from the middle, where 1 is the edge.
float FunnelZ(float far) { return FunnelDepth * (1 / (far + 0.25) - 0.8) / 3.2; }

// Where a corner goes. v.z is 0 on the funnel, and 1 or more for the corners of each sphere.
// what: for the funnel, its place on the disc and 0; for a sphere, the corner and how far it has faded in.
float3 FunnelPlace(float3 v, float clock, out float3 what)
{
    if (v.z < 0.5)
    {
        what = float3(v.xy, 0);
        return float3(v.xy, FunnelZ(length(v.xy)));
    }
    float t = frac(clock * 0.21 + v.z * 0.381);
    float far = 0.93 * sqrt(1 - t) + 0.02;       // slow at the edge, then swifter and swifter
    float turn = v.z * 2.4 + 2.2 * log(1 / far); // the same going round
    float size = 0.065 * (0.35 + 0.65 * far);
    what = float3(v.xy, saturate(t * 6));
    return float3(float2(sin(turn), cos(turn)) * far + v.xy * size, FunnelZ(far) - size);
}

// 1 on a line at every whole number, fading to 0. px: how much x changes from one pixel to the next.
float FunnelLine(float x, float px, float wide) { return 1 - saturate((abs(frac(x + 0.5) - 0.5) - wide) / max(px, 0.0001)); }

// pull: 0 to 1 as it swallows the menu. px: the width of a pixel, where the funnel's radius is 1.
float4 FunnelColor(float3 what, float px, float clock, float pull)
{
    if (what.z > 0) // a sphere
    {
        float r2 = dot(what.xy, what.xy);
        float light = 0.35 + 0.65 * saturate(dot(float3(what.xy, sqrt(saturate(1 - r2))), float3(-0.45, 0.6, 0.66)));
        return float4(float3(0.85, 0.83, 0.82) * light, what.z * saturate((1 - r2) * 4));
    }
    float far = max(length(what.xy), 0.012);
    float inward = log(1 / far);
    float deep = smoothstep(0.95, 0.4, far); // 0 at the edge, 1 well inside
    float spokes = FunnelLine(atan2(what.x, what.y) / 6.28318 * 16 + inward * 0.9, px / far * 2.55, 0.02);
    float rings = FunnelLine(inward * 3.4 - clock * 0.22, px / far * 3.4, 0.025);
    float wire = max(spokes, rings) * smoothstep(0.05, 0.3, far); // the very middle is black
    float3 lines = lerp(float3(0.85, 0.10, 0.07), float3(0.62, 0.63, 0.65), deep) * (0.75 + 0.35 * pull);
    wire *= lerp(0.8, 0.45, deep * (1 - pull));
    float black = lerp(0.12, 1, deep);
    float alpha = 1 - (1 - black) * (1 - wire); // the lines over the black
    float edge = saturate((1 - far) / max(px, 0.0001));
    return float4(lines * wire / alpha, alpha * edge);
}
