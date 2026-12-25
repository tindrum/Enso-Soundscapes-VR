// Enso Soundscapes (Unity port) — how a breaker's button moves in EnsoBreaker.shader.

// p.z says how far a point is carried along: 0 stays at the panel, 1 is the front of the button. In meters.
// The button leans upward as it comes out and is a little wider at its foot, because the panel always
// faces you: straight walls would be hidden behind the cap.
float3 BreakerPlace(float3 p, float pushed)
{
    float2 across = p.xy * (1 + 0.18 * pushed * (1 - abs(p.z)));
    if (p.z < 0) return float3(p.xy, -0.006); // the collar
    across.y += 0.011 * p.z * pushed;
    return float3(across, -0.004 - 0.026 * p.z * pushed);
}
