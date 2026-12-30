// Enso Soundscapes (Unity port) — how the newest few pictures of the Mandelbrot set lie over each other on the monolith, each stretched to
// where it belongs by now. The last is the newest and sharpest. See MandelbrotRide.cs.
#ifndef ENSO_MONOLITH_FRACTAL
#define ENSO_MONOLITH_FRACTAL
#include "Monolith.cginc" // for _FlashesAllowed

#define PICTURES 5 // as in MandelbrotRide.cs

sampler2D _Picture0, _Picture1, _Picture2, _Picture3, _Picture4;
float4 _Places[PICTURES]; // how it is turned and stretched (x, y), and where its middle is (z, w)
float4 _Shapes[PICTURES]; // half its width, half its height, and how far it has faded in

#define SOFT 0.05 // the edge of a picture fades into the one below over this much, in heights of the view

// at is a place on the face, in heights of the monolith from its middle.
float3 Over(float3 below, sampler2D picture, float2 at, float4 place, float4 shape)
{
    float2 p = float2(place.x * at.x - place.y * at.y, place.y * at.x + place.x * at.y) + place.zw;
    float2 room = saturate((shape.xy - abs(p)) / SOFT);
    return lerp(below, tex2D(picture, p / shape.xy * 0.5 + 0.5).rgb, room.x * room.y * shape.z);
}

float3 Fractal(float2 at)
{
    float3 c = Over(float3(0, 0, 0), _Picture0, at, _Places[0], _Shapes[0]);
    c = Over(c, _Picture1, at, _Places[1], _Shapes[1]);
    c = Over(c, _Picture2, at, _Places[2], _Shapes[2]);
    c = Over(c, _Picture3, at, _Places[3], _Shapes[3]);
    return Over(c, _Picture4, at, _Places[4], _Shapes[4]);
}

// Its brightness: at most this much is let through while that is checked, so that no light and dark that pass a spot count as a flash.
#define CALM_BRIGHT 0.45
float3 Calmed(float3 c)
{
    return c * lerp(CALM_BRIGHT, 1, _FlashesAllowed);
}
#endif
