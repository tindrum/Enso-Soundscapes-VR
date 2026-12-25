// Enso Soundscapes (Unity port) — the light on the moon, shared by the ground and
// the base. MoonGround.cs sets the lights; MoonBase.cs and OrbShadows.cs draw the
// shadow maps. The lights exist only here, so they light nothing else. All three
// are added up in one pass to stay cheap on the headset.
#ifndef ENSO_MOON_LIGHT
#define ENSO_MOON_LIGHT

float4 _MoonSunDir, _MoonMagentaDir, _MoonCyanDir;       // toward each light
float4 _MoonSunColor, _MoonMagentaColor, _MoonCyanColor; // linear, already times the ground's own color
sampler2D _MoonShadow;    // height below which each spot is in the main light's shadow
float4 _MoonShadowScale;  // x: map widths per meter; y: height of a full-brightness pixel; z: one pixel
sampler2D _OrbShadow;     // the tempo orbs as seen from the hidden light that casts their shadows
float4 _OrbShadowAcross, _OrbShadowUp; // from a place in the room to a place in that picture
float _OrbShadowBelow;    // the orbs' height: anything higher is not in their shadow

float4 _Monolith;         // where the monolith stands (x, z), and half its width and depth
float4 _MonolithShade;    // which way its width runs (x, z), how high it reaches, and how solid its shadow is, 0 to 1

// How much of the main light the monolith leaves, 0 to 1. Worked out instead of drawn on the
// shadow map, which has no room for anything this tall. The edges get softer with distance.
float PastMonolith(float3 world)
{
    float level = length(_MoonSunDir.xz);
    float2 dir = _MoonSunDir.xz / level, to = _Monolith.xy - world.xz;
    float ahead = dot(to, dir), aside = abs(to.x * dir.y - to.y * dir.x);
    float halfWidth = _Monolith.z * abs(dir.x * _MonolithShade.y - dir.y * _MonolithShade.x)
                    + _Monolith.w * abs(dot(dir, _MonolithShade.xy));
    float soft = 0.004 + 0.006 * max(ahead, 0);
    float ray = world.y + ahead * _MoonSunDir.y / level; // height of the light on its way past
    return 1 - _MonolithShade.w * step(0, ahead) * smoothstep(-soft, soft, halfWidth - aside) * smoothstep(-soft, soft, _MonolithShade.z - ray);
}

float3 MoonLight(float3 world, float3 n)
{
    // Look one pixel out from walls, so that they aren't shaded by their own building.
    float2 uv = world.xz * _MoonShadowScale.x + 0.5 + n.xz * _MoonShadowScale.z;
    float top = tex2Dlod(_MoonShadow, float4(uv, 0, 0)).r * _MoonShadowScale.y;
    float onMap = all(abs(uv - 0.5) < 0.5) ? 1 : 0;
    float sun = 1 - onMap * smoothstep(0.001, 0.006, top - world.y);
    float2 seen = float2(dot(world, _OrbShadowAcross.xyz) + _OrbShadowAcross.w, dot(world, _OrbShadowUp.xyz) + _OrbShadowUp.w);
    sun *= 1 - tex2Dlod(_OrbShadow, float4(seen, 0, 0)).r * step(world.y, _OrbShadowBelow);
    if (_MonolithShade.w > 0) sun *= PastMonolith(world);
    return saturate(dot(n, _MoonSunDir.xyz)) * sun * _MoonSunColor.rgb
         + saturate(dot(n, _MoonMagentaDir.xyz)) * _MoonMagentaColor.rgb
         + saturate(dot(n, _MoonCyanDir.xyz)) * _MoonCyanColor.rgb;
}
#endif
