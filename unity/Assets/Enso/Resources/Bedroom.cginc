// Enso Soundscapes (Unity port) — how everything in the bedroom looks. There are no lamps in it and no Unity
// lights: the light comes from everywhere, a little more from above. Where it reaches less, in corners and
// under things, is worked out in Blender and stored in the models' vertex colors. A model without those is lit evenly.

// Softly from above and one side, so that carving, tufting and the combed plaster stand out.
#define ROOM_LIGHT float3(0.45, 0.74, -0.50)
#define ROOM_LIGHT2 float3(-0.62, 0.42, 0.66)

// What a shiny thing mirrors: bright walls, a ceiling of coffers, and a dark and light floor.
float3 RoomMirrored(float3 r, float blur)
{
    float up = smoothstep(-0.98 - 0.4 * blur, -0.35 + 0.5 * blur, r.y);
    float3 c = lerp(float3(0.27, 0.27, 0.28), float3(0.93, 0.92, 0.89), up);
    // The coffers, as soft dark lines overhead.
    float beams = saturate(r.y * 2.0 - 0.7) * (1.0 - blur);
    float2 at = r.xz / max(r.y, 0.05) * 1.6;
    float2 line2 = smoothstep(0.30, 0.48, abs(frac(at) - 0.5));
    c *= 1.0 - 0.45 * beams * max(line2.x, line2.y);
    c += 0.75 * pow(saturate(dot(r, ROOM_LIGHT)), lerp(24.0, 3.0, blur));
    return c;
}

// The bumps of a normal map, without needing tangents in the model. dx and dy: how the place and uv change from pixel to pixel.
float3 RoomBumps(float3 n, float3 dx, float3 dy, float2 uvx, float2 uvy, float3 bump)
{
    float3 a = cross(dy, n), b = cross(n, dx);
    float3 t = a * uvx.x + b * uvy.x, s = a * uvx.y + b * uvy.y;
    float size = max(dot(t, t), dot(s, s));
    if (size < 1e-20) return n;
    float side = dot(cross(dx, dy), n) < 0.0 ? -1.0 : 1.0;
    return normalize((t * bump.x + s * bump.y) * (side / sqrt(size)) + n * bump.z);
}

float3 RoomColor(float3 color, float3 n, float3 view, float light, float gloss, float metal)
{
    float3 r = reflect(-view, n);
    float shade = 0.71 + 0.07 * n.y + 0.40 * saturate(dot(n, ROOM_LIGHT) * 0.7 + 0.3) + 0.14 * saturate(dot(n, ROOM_LIGHT2));
    // Light that reaches a dark corner has bounced, so it is a little warmer.
    float3 reach = pow(float3(light, light, light), float3(0.92, 1.0, 1.10));
    float3 mirrored = RoomMirrored(r, 1.0 - gloss) * lerp(1.0, light, 0.8);
    float edge = pow(1.0 - saturate(dot(n, view)), 5.0);
    float3 plain = color * shade * reach + mirrored * gloss * (0.045 + 0.40 * edge);
    float3 shiny = color * mirrored * 1.15;
    return lerp(plain, shiny, metal);
}
