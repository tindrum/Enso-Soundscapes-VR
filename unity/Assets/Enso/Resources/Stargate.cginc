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

// The same for a whole number: only one look at the picture.
float3 PaintOne(float row, float which)
{
    return tex2Dlod(_Palette, float4((frac(which / PaletteColors) * PaletteColors + 0.5) / PaletteColors, 1 - (row + 0.5) / PaletteRows, 0, 0)).rgb;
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

// ---- What you drop on the planes with the trigger. StargateShow.cs moves it along. ----

static const int DropsEach = 16, DropLists = 6;    // the most on one plane, and three planes on each side. The same in StargateShow.cs
float4 _Drops[96];                  // meters along and across, 1 / the radius of a circle that has all of it inside, and how much of it there is, 0 to 1
float4 _DropLooks[96];              // in x what it is, a number of the list below. For ripples: how far they have run, and how strong they are.
                                    // For the black triangle: the way it points, along and across. For the rest: its color
// 0 to 3: ripples that change the colors, for the clouds
static const float WholeNote = 4, HalfNote = 5, Gel = 6, Square = 7, Triangle = 8, Hexagon = 9, Plus = 10, BlackTriangle = 11; // the same in StargateShow.cs
float4 _DropCounts[6];              // in x: how many on each plane. In y: how many of them are ripples
// Drops that were let go one after another are near each other. A spot that is far from a whole bunch of them skips it at once.
static const int Bunch = 4;         // must stay 4, because >> 2 below divides by it. The same in StargateShow.cs
float4 _DropBoxes[24];              // the box around each bunch: its middle along and across, and half its size along and across

bool Misses(int bunch, float2 at)
{
    float4 box_ = _DropBoxes[bunch];
    return any(abs(at - box_.xy) >= box_.zw);
}

struct Water
{
    float4 effects;                 // how much of each: opposite colors, turned colors, brightened, negative
    float crest;                    // the light on the ripples
};

// What the rippling circles do to this spot. They bend what is under them, as ripples do, by moving the spot.
Water Ripples(inout Spot s, int plane)
{
    Water w = (Water)0;
    int on = s.side > 0 ? 3 + plane : plane, first = on * DropsEach, count = (int)_DropCounts[on].x;
    if (_DropCounts[on].y < 0.5) return w;
    float2 push = 0, at = float2(s.along, s.across);
    for (int i = 0; i < count; i++)
    {
        if ((i & (Bunch - 1)) == 0 && Misses((first + i) >> 2, at)) { i += Bunch - 1; continue; }
        float4 drop = _Drops[first + i];
        float2 from = at - drop.xy;
        float out_ = length(from) * drop.z;     // 0 in the middle, 1 at the edge
        float4 look = _DropLooks[first + i];
        if (out_ >= 1 || look.x > 3.5) continue;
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
    if (dot(w.effects, 1) + w.crest <= 0) return c;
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

// How far p is outside a box around 0. Negative inside.
float Box(float2 p, float2 half_)
{
    float2 q = abs(p) - half_;
    return length(max(q, 0)) + min(max(q.x, q.y), 0);
}

// The same for a shape with this many equal sides, and a corner at the top if they are uneven. radius: to its corners.
float Polygon(float2 p, float sides, float radius)
{
    float slice = 6.28319 / sides, turn = atan2(p.x, p.y);
    turn = abs(frac(turn / slice + 0.5) - 0.5) * slice;
    return length(p) * cos(slice / 2 - turn) - radius * cos(slice / 2);
}

// About the same for an ellipse that is turned by this angle.
float Ellipse(float2 p, float2 radius, float angle)
{
    float2 t = float2(cos(angle), sin(angle));
    p = float2(p.x * t.x + p.y * t.y, p.y * t.x - p.x * t.y);
    float a = length(p / radius), b = length(p / (radius * radius));
    return a * (a - 1) / max(b, 1e-4);
}

// Notes, shapes, colored circles and triangles, for one plane. They go over what is there: what is behind is multiplied by keep,
// and no darker than light. No edge of theirs gets a ring.
struct Things
{
    float3 keep, light;
};

float3 Over(float3 under, Things t) { return max(under * t.keep, t.light); }

Things Dropped(Spot s, int plane)
{
    Things t;
    t.keep = 1;
    t.light = 0;
    int on = s.side > 0 ? 3 + plane : plane, first = on * DropsEach, count = (int)_DropCounts[on].x;
    if (count - _DropCounts[on].y < 0.5) return t;
    float soft = max(s.wide, 0.012);
    float2 at = float2(s.along, s.across);
    for (int i = 0; i < count; i++)
    {
        if ((i & (Bunch - 1)) == 0 && Misses((first + i) >> 2, at)) { i += Bunch - 1; continue; }
        float4 drop = _Drops[first + i];
        float2 from = at - drop.xy;
        float out_ = length(from) * drop.z;     // 0 in the middle, 1 at the edge
        if (out_ >= 1) continue;
        float4 look = _DropLooks[first + i];
        if (look.x < 3.5) continue;
        float reach = 1 / drop.z;               // meters
        if (look.x > BlackTriangle - 0.5)
        {
            float2 p = float2(dot(from, float2(look.z, -look.y)), dot(from, look.yz)); // y is the way it points
            float left = 1 - 0.93 * drop.w * saturate(0.5 - Polygon(p, 3, reach * 0.95) / max(soft, s.high));
            t.keep *= left;
            t.light *= left;
            continue;
        }
        if (look.x > Gel - 0.5 && look.x < Gel + 0.5)
        {
            // Like colored glass: it multiplies what is behind it. On black it glows a little, or you wouldn't see it.
            float glass = drop.w * saturate((1 - out_) * reach / soft);
            t.keep *= lerp(1, look.yzw, glass);
            t.light = max(t.light * lerp(1, look.yzw, glass), look.yzw * 0.2 * glass * s.dark);
            continue;
        }
        // Neon. p: right and up as you see them from inside.
        float2 p = float2(-from.x * s.side, from.y);
        float edge, thin, size;
        if (look.x < HalfNote + 0.5)
        {
            // An oval with a slanted hole, and a stem on the half note.
            size = reach / 3.1;                 // half the height of its head
            bool half_ = look.x > WholeNote + 0.5;
            edge = max(Ellipse(p, size * float2(half_ ? 1.35 : 1.65, 1), half_ ? 0.42 : 0), -Ellipse(p, size * (half_ ? float2(1.2, 0.5) : float2(0.95, 0.62)), half_ ? 0.55 : 2.1));
            if (half_) edge = min(edge, Box(p - size * float2(1.2, 1.55), size * float2(0.09, 1.25)));
            thin = size * 0.25;
        }
        else
        {
            size = reach / 1.6;
            if (look.x < Square + 0.5) edge = Box(p, size * 0.75);
            else if (look.x < Triangle + 0.5) edge = Polygon(p, 3, size);
            else if (look.x < Hexagon + 0.5) edge = Polygon(p, 6, size);
            else edge = min(Box(p, size * float2(1, 0.33)), Box(p, size * float2(0.33, 1)));
            edge = abs(edge) - 0.045;
            thin = 0.09;
        }
        float tube = saturate(0.5 - edge / soft) * saturate(thin / soft * 1.5 + 0.15);
        float halo = 0.22 / (0.22 + max(edge, 0));
        float glow = halo * halo * halo * 0.6 * saturate(thin / soft * 2 + 0.2) * smoothstep(1, 0.7, out_);
        t.light = max(t.light, saturate(look.yzw * saturate(tube + glow) + tube * tube * 0.35) * drop.w * s.dark);
    }
    return t;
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
