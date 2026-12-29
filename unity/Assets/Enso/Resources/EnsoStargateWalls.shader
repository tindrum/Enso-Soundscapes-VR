// Enso Soundscapes (Unity port) — the light show's walls: three planes of light on each side of you, that rush
// from the vanishing point ahead to the one behind. Bars turn into blocks, then outlines of shapes, then wisps.
Shader "Enso/Stargate Walls"
{
    Properties
    {
        [NoScaleOffset] _Palette ("Colors", 2D) = "white" {}
        [NoScaleOffset] _Wisps ("Clouds (red), threads (green), and what bends them (blue)", 2D) = "gray" {}
        _Nearest ("Meters to the nearest plane", Float) = 5
        _Gap ("Meters between planes", Float) = 2.5
        _Far ("Meters to where things appear", Float) = 130
        _Tall ("Meters the planes reach up and down", Float) = 9
        _Glow ("Meters the neon glows", Range(0.05, 1)) = 0.5
        _Bright ("Brightness", Range(0, 2)) = 1
        [HideInInspector] _Turns ("Travel at which blocks start and finish taking over, then outlines", Vector) = (0, 1, 2, 3)
        [HideInInspector] _Crowding ("Travel at which the first bars come, and at which there are most", Vector) = (0, 1, 0, 0)
        [HideInInspector] _Wispy ("0 shapes, 1 wisps", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Overlay-80" "IgnoreProjector" = "True" "RenderType" = "Opaque" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex AllAround
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "Stargate.cginc"

            sampler2D _Wisps;
            float _Tall, _Glow, _Bright, _Wispy;
            float4 _Turns, _Crowding;
            static const float Column = 8; // meters of wall that belong together

            // Neon: a tube with a soft edge, and light around it. edge: distance to the tube. soft: size of a pixel there.
            float2 Neon(float edge, float thin, float soft)
            {
                float tube = saturate(0.5 - edge / soft) * saturate(thin / soft * 1.5 + 0.15);
                float halo = _Glow / (_Glow + max(edge, 0));
                return float2(tube, halo * halo * halo * 0.85 * saturate(thin / soft * 2 + 0.2));
            }

            // One plane: its color, and in a how much of it there is. white: the hot middle of the tubes.
            float4 Lights(Spot s, float plane, out float white)
            {
                white = 0;
                float along = s.along + _Travel * (1 + 0.17 * plane) + plane * 31;
                float column = floor(along / Column), wall = plane * 7 + s.side * 23 + 60;
                // What is in a column is settled where it comes out of the dark, so that nothing changes before your eyes.
                float born = ((column + 0.5) * Column - plane * 31 - _Far * 0.9) / (1 + 0.17 * plane);
                float crowd = saturate((born - _Crowding.x) / (_Crowding.y - _Crowding.x)) * 0.8 + 0.2;
                if (born < _Crowding.x) return 0;
                float3 h = Hash3(float3(column, wall, 11));
                float turned = saturate((born - _Turns.x) / (_Turns.y - _Turns.x)) + saturate((born - _Turns.z) / (_Turns.w - _Turns.z));
                float act = floor(min(turned + h.x, 2.999)); // new things show up among the old ones first
                float2 p = float2(along - (column + 0.5) * Column, s.across);
                float soft = max(s.wide, 0.012);
                float2 light = 0;
                float3 color = 0;
                float window = smoothstep(Column / 2, Column / 2 - 1.6, abs(p.x)); // no glow is cut off at the end of a column

                if (act < 0.5)
                {
                    if (h.y > crowd) return 0;
                    float3 g = Hash3(float3(column, wall, 23));
                    if (g.x < 0.5)
                    {
                        // Upright bars, 2 to 7 side by side.
                        float count = 2 + floor(g.y * 6), apart = lerp(0.42, 0.8, g.z);
                        float bar = clamp(round(p.x / apart + (count - 1) / 2), 0, count - 1);
                        float3 b = Hash3(float3(column * 3 + bar, wall, 61));
                        p.x -= (bar - (count - 1) / 2) * apart;
                        p.y -= (h.z - 0.5) * 3;
                        light = Neon(Box(p, float2(0.03 + 0.05 * b.y, lerp(1.2, 5, b.z * h.z + 0.2))), 0.08, soft);
                        light *= saturate(1.6 - s.wide / apart);
                        color = PaintOne(0, floor((b.x > 0.75 ? b.y : g.z) * 8));
                    }
                    else
                    {
                        // Five lines, as for sheet music, with a few notes on them.
                        float rise = (h.z - 0.5) * 5, apart = lerp(0.3, 0.62, g.y);
                        p.y -= rise;
                        float staff = clamp(round(p.y / apart), -2, 2);
                        float2 q = float2(p.x, p.y - staff * apart);
                        light = Neon(Box(q, float2(Column / 2 - 1.1, 0.016)), 0.04, max(s.high, 0.012) + 0.004);
                        color = PaintOne(0, floor(g.z * 8));
                        float beat = clamp(floor(p.x / 1.2), -2, 1);
                        float3 b = Hash3(float3(column * 5 + beat, wall, 83));
                        float2 n = p - float2((beat + 0.5) * 1.2, (floor(b.x * 9) - 4) * apart / 2);
                        float2 note = b.y < 0.6 ? Neon(length(n * float2(0.8, 1)) - apart * 0.36, 0.2, soft) * smoothstep(0.6, 0.35, abs(n.x)) : 0;
                        color = lerp(color, PaintOne(0, floor(b.z * 8)), saturate((note.x + note.y) / max(note.x + note.y + light.x + light.y, 1e-3) * 1.6 - 0.3));
                        light = saturate(light * (1 - note.x) + note);
                    }
                }
                else if (act < 1.5)
                {
                    // Blocks with dark lines between them, after Piet Mondrian.
                    float2 low = float2(-Column / 2, -5.5), high = float2(Column / 2, 5.5);
                    float3 id = float3(column, wall, 101);
                    for (int cut = 0; cut < 4; cut++)
                    {
                        float3 c = Hash3(id);
                        bool upright = cut % 2 == 0;
                        float at = upright ? lerp(low.x, high.x, 0.22 + 0.56 * c.x) : lerp(low.y, high.y, 0.22 + 0.56 * c.y);
                        bool above = (upright ? p.x : p.y) > at;
                        if (upright) { if (above) low.x = at; else high.x = at; }
                        else { if (above) low.y = at; else high.y = at; }
                        id += float3(0, above ? 17 : 5, 13);
                    }
                    float3 c = Hash3(id + 9);
                    if (c.x > 0.56) return 0;
                    float edge = Box(p - (low + high) / 2, (high - low) / 2 - 0.14);
                    light = Neon(edge, 0.5, soft);
                    light.x *= lerp(0.55, 1, smoothstep(-0.7, 0, edge)); // brightest along its edge
                    color = PaintOne(1, floor(c.y * 8));
                    window = smoothstep(Column / 2, Column / 2 - 0.14, abs(p.x));
                }
                else
                {
                    // Outlines of rectangles, triangles, pentagons and hexagons, turning slowly.
                    // Every stack of them has its own height and spacing, so that they don't come at you in rows.
                    float3 stack = Hash3(float3(column * 2 + floor(p.x / 4), wall, 171));
                    float apart = lerp(4, 5.6, stack.x), lift = (stack.y - 0.5) * apart;
                    float2 cell = float2(floor(p.x / 4), floor((p.y - lift) / apart + 0.5));
                    float3 a = Hash3(float3(column * 2 + cell.x, cell.y + wall, 131)), b = Hash3(float3(column * 2 + cell.x, cell.y + wall, 151));
                    if (a.x > 0.8) return 0;
                    float2 q = p - float2((cell.x + 0.5) * 4, cell.y * apart + lift + (frac(b.x * 7.3) - 0.5) * (apart - 4));
                    window = smoothstep(2, 1.6, max(abs(q.x), abs(q.y)));
                    float turn = (b.x - 0.5) * 1.6 * (_Travel * 0.012 + b.y * 6), radius = lerp(0.7, 1.45, a.z), sides = floor(b.z * 5) + 2;
                    float2 t = float2(cos(turn), sin(turn));
                    q = float2(q.x * t.x - q.y * t.y, q.x * t.y + q.y * t.x);
                    float edge = sides < 2.5 ? Box(q, radius * float2(0.95, 0.55)) : Polygon(q, sides, radius);
                    float inner = abs(edge) - 0.035, second = abs(edge + 0.26) - 0.012; // and a thin one inside
                    light = max(Neon(inner, 0.07, soft), Neon(second, 0.03, soft) * 0.7);
                    color = PaintOne(2, floor(a.y * 8));
                }
                white = light.x * light.x * window;
                float edgeOfWall = smoothstep(_Tall, _Tall * 0.6, abs(s.across));
                white *= edgeOfWall * s.dark;
                return float4(color, saturate(light.x + light.y) * window * edgeOfWall * s.dark);
            }

            float4 Wisps(Spot s, float plane)
            {
                float2 at = float2((s.along + _Travel * (0.8 + 0.25 * plane)) / 34, s.across / 17 + plane * 0.37 + s.side * 0.21);
                float level = clamp(log2(max(s.wide / 34, s.high / 17) * 512), 0, 7);
                float3 bend = tex2Dlod(_Wisps, float4(at * 0.55 + _Travel * 0.0006, 0, level)).rgb;
                float3 w = tex2Dlod(_Wisps, float4(at + (bend.rb - 0.5) * 0.34, 0, level)).rgb;
                float amount = smoothstep(0.42, 0.95, w.r) * 0.75 + w.g * (0.35 + 0.65 * bend.b);
                float3 color = Paint(3, 1 + 5.5 * saturate(w.r * 0.65 + bend.b * 0.55 - 0.15)) + w.g * w.g * 0.35;
                return float4(saturate(color), saturate(amount) * smoothstep(_Tall, _Tall * 0.35, abs(s.across)) * s.dark);
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 look = normalize(i.look), from = EyeInShow(), c = 0;
                float wispy = _Wispy;
                float4 layer[3];
                float3 white3[3];
                Things things[3];
                for (int n = 0; n < 3; n++)
                {
                    float plane = 2 - n, white = 0; // the farthest first
                    Spot s = Meet(from, look, _Nearest + _Gap * plane);
                    float4 l = 0;
                    things[n] = Dropped(s, 2 - n);
                    Water water = Ripples(s, 2 - n);
                    // Nothing of its own shows above and below a wall, or at its ends in the dark. That is much of what you see.
                    bool lit = abs(s.across) < _Tall && s.dark > 0;
                    if (lit && wispy < 1) l = Lights(s, plane, white);
                    l.a *= 1 - wispy;
                    if (lit && wispy > 0)
                    {
                        float4 w = Wisps(s, plane);
                        w.a *= wispy;
                        l = float4(lerp(l.rgb, w.rgb, w.a / max(l.a + w.a, 1e-3)), max(l.a, w.a));
                    }
                    white *= 1 - max(water.effects.x, max(water.effects.y, water.effects.w)); // the hot middle would hide the change
                    white3[n] = white * (1 - wispy) * 0.4;
                    layer[n] = Rippled(l, water, s.dark);
                }
                // From far to near: a plane, and then what you dropped on it.
                float3 hot = white3[0] * things[0].keep, middle = Over(layer[1].rgb * layer[1].a * 0.8, things[1]);
                hot = (hot + white3[1]) * things[1].keep;
                hot = (hot + white3[2]) * things[2].keep;
                c = Over(layer[0].rgb * layer[0].a, things[0]);
                c = Over(LinearLight(c, layer[1]), things[1]);
                c = PinLight(c, layer[2]);
                // Those two can swallow a light glow, so a little of every plane is simply added.
                c = max(c, middle);
                c = max(c, layer[2].rgb * layer[2].a * 0.9);
                c = Over(c, things[2]);
                return float4(ForScreen(Softened(saturate(c + hot)) * _Bright, i.pos.xy), 1);
            }
            ENDCG
        }
    }
}
