// The light of a snap indication ring; see EnsoSnapRing.shader. The bloom is a wide, soft tube round
// the ring, brightest where you look through its middle. A real bloom would cost a pass over the whole picture.
// p, n: the place and the way the surface faces, in the orb's own radius. eye: where you look from.
// halo: 0 on the ring itself, 1 on the tube. The color it returns already allows for its alpha.
float4 SnapRing(float3 p, float3 n, float3 eye, float halo, float3 color, float light)
{
    float over = saturate((light - 1.0) / 1.6); // only in the flash
    if (halo < 0.5)
    {
        // Lighter as it gets brighter, up to a white-hot flash.
        float3 c = lerp(color, float3(1.0, 1.0, 1.0), 0.22 * saturate(light) + 0.6 * over);
        return float4(c * light, saturate(light));
    }
    float3 along = normalize(float3(p.y, -p.x, 0.0));
    float3 view = normalize(eye - p);
    float3 across = view - along * dot(view, along);
    float middle = saturate(dot(n, across) / max(length(across), 0.05));
    float soft = pow(middle, 6.0) * 0.42 + middle * middle * middle * 0.05;
    float3 c = lerp(color, float3(1.0, 1.0, 1.0), 0.25 * over) * soft * light;
    return float4(c, saturate(soft * light) * 0.4);
}
