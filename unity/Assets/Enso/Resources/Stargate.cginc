// Enso Soundscapes (Unity port) — what the parts of the light show share: EnsoStargateWalls, -Flags, -Stars,
// -Nebula and -Veil. StargateShow.cs runs them. All colors here are as they look on screen until ForScreen.
#include "UnityCG.cginc"
#include "OrbSurface.cginc"

sampler2D _Palette;                 // palette.png: rows from the top for bars, blocks, outlines, wisps and flags
static const float PaletteRows = 5, PaletteColors = 8;

float4 _StargateHead;               // the middle between your eyes, in the world
float4 _StargateRight;              // the way from your left eye to your right one

// -1 in the left eye, 1 in the right one, and 0 without a headset.
float Eye() { return clamp(dot(_WorldSpaceCameraPos - _StargateHead.xyz, _StargateRight.xyz) / 0.03, -1, 1); }

// One color of a row. which: any whole number, and in between two colors it mixes them.
float3 Paint(float row, float which)
{
    float a = floor(which), v = 1 - (row + 0.5) / PaletteRows;
    float3 one = tex2Dlod(_Palette, float4((frac(a / PaletteColors) * PaletteColors + 0.5) / PaletteColors, v, 0, 0)).rgb;
    float3 next = tex2Dlod(_Palette, float4((frac((a + 1) / PaletteColors) * PaletteColors + 0.5) / PaletteColors, v, 0, 0)).rgb;
    return lerp(one, next, smoothstep(0, 1, which - a));
}

// ---- Two ways of mixing colors, as in Affinity Photo. under: what is there already. c: the new color, and how much of it in a. ----

float3 LinearLight(float3 under, float4 c) { return lerp(under, saturate(under + 2 * c.rgb - 1), c.a); }

float3 PinLight(float3 under, float4 c)
{
    float3 mixed = max(min(under, 2 * c.rgb), 2 * c.rgb - 1);
    return lerp(under, mixed, c.a);
}

// Fine grain, so that glows on black don't show steps.
float3 ForScreen(float3 c, float2 pixel)
{
    float grain = frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715)))) - 0.5;
    return FromScreen(saturate(c + grain / 255));
}

// ---- Planes that you see edge-on, from one vanishing point to the other. They are worked out for each pixel
// from the way it looks, all in one drawing, which costs far less than drawing them over each other. ----

float _Travel;                      // meters that everything has moved toward you and past you
float _Blur;                        // meters that it moves while a frame shows
float _Nearest, _Gap;               // meters to the nearest plane, and from one to the next
float _Far;                         // meters to where things come out of the dark, ahead and behind
static const float PixelSize = 0.0009; // radians

struct Spot
{
    float along, across;            // meters: ahead of you, and up or right
    float wide, high;               // meters of the plane in one pixel, along and across
    float dark;                     // 1 near you, 0 at the vanishing points
    float side;                     // -1 left of you or below, 1 on the other side
};

// Where a look meets the plane at this distance. from, look: x is toward the planes, y across and z along.
Spot Meet(float3 from, float3 look, float plane)
{
    float side = look.x < 0 ? -1 : 1, slope = max(abs(look.x), 1e-4);
    float reach = (plane - from.x * side) / slope;
    Spot s;
    s.side = side;
    s.along = from.z + look.z * reach;
    s.across = from.y + look.y * reach;
    s.wide = PixelSize * reach / slope + _Blur * 0.5;
    s.high = PixelSize * reach;
    float far = abs(s.along) / _Far;
    s.dark = saturate(1 - far) * saturate(1 - far);
    return s;
}

// ---- The circles that you drop on the planes with the trigger. StargateShow.cs moves them along. ----

static const int DropsEach = 16, DropLists = 6;    // the most on one plane, and three planes on each side. The same in StargateShow.cs
float4 _Drops[96];                  // meters along and across, 1 / radius, and how much of it there is, 0 to 1
float4 _DropLooks[96];              // which effect, how far its ripples have run, and how strong they are
float4 _DropCounts[6];              // in x: how many on each plane

struct Water
{
    float4 effects;                 // how much of each: opposite colors, turned colors, brightened, negative
    float crest;                    // the light on the ripples
};

// What the circles do to this spot. They bend what is under them, as ripples do, by moving the spot.
Water Ripples(inout Spot s, int plane)
{
    Water w = (Water)0;
    int first = (s.side > 0 ? 3 + plane : plane) * DropsEach, count = (int)_DropCounts[first / DropsEach].x;
    float2 push = 0;
    for (int i = 0; i < count; i++)
    {
        float4 drop = _Drops[first + i];
        float2 from = float2(s.along, s.across) - drop.xy;
        float out_ = length(from) * drop.z;     // 0 in the middle, 1 at the edge
        if (out_ >= 1) continue;
        float4 look = _DropLooks[first + i];
        float inside = smoothstep(1, 0.93, out_) * drop.w, soft = saturate(0.35 / (s.wide * drop.z + 0.05));
        float wave = sin(out_ * 15 - look.y) * soft;
        push += from * wave * look.z * inside * (1 - out_ * 0.5);
        float4 mine = float4(look.x < 0.5, look.x > 0.5 && look.x < 1.5, look.x > 1.5 && look.x < 2.5, look.x > 2.5);
        w.effects = lerp(w.effects, mine, inside);
        w.crest = max(w.crest, inside * (smoothstep(0.86, 0.95, out_) * 0.95 + saturate(wave * wave * wave) * 0.35 * (1 - out_ * 0.6)));
    }
    s.along += push.x;
    s.across += push.y;
    return w;
}

// The colors of a plane under the circles.
float4 Rippled(float4 c, Water w, float dark)
{
    float high = max(c.r, max(c.g, c.b)), low = min(c.r, min(c.g, c.b));
    float3 color = c.rgb;
    color = lerp(color, high + low - c.rgb, w.effects.x);
    color = lerp(color, c.gbr, w.effects.y);
    color = lerp(color, saturate(c.rgb * 0.7 + high * 0.55), w.effects.z);
    color = lerp(color, 1 - c.rgb * c.a, w.effects.w);
    float much = lerp(c.a, saturate(c.a * 1.5), w.effects.z);
    much = lerp(much, max(0.25 * dark, 0.55 * saturate(dark - c.a)), w.effects.w); // light and dark trade places
    float crest = w.crest * dark;
    return float4(lerp(color, float3(0.85, 0.95, 1), crest), max(much, crest));
}

// ---- For "Photosensitive safe" ----

float _Calm;                        // 1 while it is checked

// Flashes of pure red are the riskiest ones, so it turns to coral.
float3 Softened(float3 c) { return lerp(c, max(c, c.r * 0.4), _Calm); }

struct appdata
{
    float4 vertex : POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f
{
    float4 pos : SV_POSITION;
    float3 look : TEXCOORD0;        // in the show's own directions: z is where you looked when it began
    UNITY_VERTEX_OUTPUT_STEREO
};

// A box that goes everywhere with your head.
v2f AllAround(appdata v)
{
    v2f o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(v2f, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.look = v.vertex.xyz;
    float3 way = mul((float3x3)unity_ObjectToWorld, v.vertex.xyz);
    o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + way, 1));
    return o;
}

float3 EyeInShow() { return mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz; }
