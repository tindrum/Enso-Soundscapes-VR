// Enso Soundscapes (Unity port) — the light on the moon, shared by the ground and
// the base. MoonGround.cs sets the lights and MoonBase.cs the shadow map. The
// lights exist only here, so they light nothing else and can't be seen.
// All three are added up in one pass to stay cheap on the headset.
#ifndef ENSO_MOON_LIGHT
#define ENSO_MOON_LIGHT

float4 _MoonSunDir, _MoonMagentaDir, _MoonCyanDir;       // toward each light
float4 _MoonSunColor, _MoonMagentaColor, _MoonCyanColor; // linear, already times the ground's own color
sampler2D _MoonShadow;    // height below which each spot is in the main light's shadow
float4 _MoonShadowScale;  // x: map widths per meter; y: height of a full-brightness pixel; z: one pixel

float3 MoonLight(float3 world, float3 n)
{
    // Look one pixel out from walls, so that they aren't shaded by their own building.
    float2 uv = world.xz * _MoonShadowScale.x + 0.5 + n.xz * _MoonShadowScale.z;
    float top = tex2Dlod(_MoonShadow, float4(uv, 0, 0)).r * _MoonShadowScale.y;
    float onMap = all(abs(uv - 0.5) < 0.5) ? 1 : 0;
    float sun = 1 - onMap * smoothstep(0.001, 0.006, top - world.y);
    return saturate(dot(n, _MoonSunDir.xyz)) * sun * _MoonSunColor.rgb
         + saturate(dot(n, _MoonMagentaDir.xyz)) * _MoonMagentaColor.rgb
         + saturate(dot(n, _MoonCyanDir.xyz)) * _MoonCyanColor.rgb;
}
#endif
