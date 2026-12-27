// Enso Soundscapes (Unity port) — filaments of the energy beam that reach for a planet that comes too
// close, land on its front and spread over it, until it is crushed. BeamClasp.cs says where the planet is.
Shader "Enso/Beam Clasp"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.42, 0.06, 1)
        _Orb ("Middle of the planet on the rings, and its radius", Vector) = (0, 0, 0, 0.1)
        _Clasp ("How firmly it is held, 0 to 1", Range(0, 1)) = 0
        _Land ("Nearest and farthest that filaments land, and how far they creep, in radians from the front", Vector) = (0.175, 0.349, 0.66, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "OrbSurface.cginc"
            #include "HeadBubble.cginc"
            #include "Energy.cginc"

            float4 _Color, _Orb, _Land;
            float _Clasp;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 beam : TEXCOORD0;   // how far along (0 to 1), side (-1 or 1), number of the filament, and how many there are
                float4 plasma : TEXCOORD1; // how far two jagged lines are from straight there
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 beam : TEXCOORD0;
                float3 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            static const float Flight = 0.7; // the part of a filament that crosses the gap. The rest lies on the planet

            float3 Path(float t, float number, float count, float4 plasma)
            {
                float side = dot(_Orb.xyz, Sideways()) > 0 ? -1 : 1;
                float3 front = Sideways() * side; // from the planet to the beam
                // Each one sways round the front, and lets go now and then to land somewhere else.
                float turn = floor(_Clock * 1.3 + Rand2(number, 3) * 7) % 512;
                float around = (number + 0.7 * Rand2(number, turn)) / count * 6.2832 + 0.25 * sin(_Clock * 2 + number * 2.4);
                float3 out1 = _Along.xyz * cos(around) + float3(0, sin(around), 0);
                float spread = saturate(_Clasp * 2 - 1); // once they have landed
                float land = lerp(_Land.x, _Land.y, Rand2(number, turn + 90));
                float reach = lerp(land, _Land.z, (0.25 + 0.75 * spread) * (0.4 + 0.6 * Rand2(number, turn + 200)));

                float3 from = _Along.xyz * (dot(_Orb.xyz, _Along.xyz) + cos(around) * _Orb.w * (0.8 + 1.2 * Rand2(number, 60)));
                float3 at;
                if (t < Flight)
                {
                    float3 normal = front * cos(land) + out1 * sin(land), to = _Orb.xyz + normal * _Orb.w * 1.01;
                    float gap = length(to - from);
                    at = Bezier(from, from + _Along.xyz * sign(-cos(around)) * gap * 0.35 + float3(0, sin(around), 0) * gap * 0.3, to + normal * gap * 0.35, to, t / Flight);
                }
                else
                {
                    float angle = lerp(land, reach, (t - Flight) / (1 - Flight));
                    at = _Orb.xyz + (front * cos(angle) + out1 * sin(angle)) * _Orb.w * 1.01;
                }
                float free = saturate(min(t * 8, abs(t - Flight) * 6)) * (t < Flight ? 1 : 0.25);
                float jump = floor(_Clock * JumpsPerSecond) % 512;
                float2 stray = plasma.xy * (Rand2(jump, number + 11) * 2 - 1) + plasma.zw * (Rand2(jump, number + 31) * 2 - 1);
                return at + (_Along.xyz * stray.x + float3(0, stray.y, 0)) * 0.05 * free;
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float t = v.beam.x;
                float3 at = Path(t, v.beam.z, v.beam.w, v.plasma);
                float3 way = Path(min(t + 0.02, 1), v.beam.z, v.beam.w, v.plasma) - Path(max(t - 0.02, 0), v.beam.z, v.beam.w, v.plasma);
                o.world = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                // A ribbon that faces your head, like the beams.
                float3 toHead = _HeadBubble.xyz - o.world, side = cross(mul((float3x3)unity_ObjectToWorld, way), toHead);
                o.world += side / max(length(side), 1e-4) * v.beam.y * max(0.009, 0.004 * length(toHead));
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.beam = v.beam;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float number = floor(i.beam.z + 0.5), grown = saturate(_Clasp * 2) * 1.1; // across the gap in the first half
                float there = 1 - smoothstep(grown - 0.1, grown, i.beam.x);
                float across = i.beam.y * i.beam.y;
                float surge = Surge(i.beam.x * 0.8, number) + _Clasp * smoothstep(0.5, 0.8, i.beam.x);
                float core = exp(-across * 45), glow = exp(-across * 6) * (1 - across);
                float3 color = lerp(ToScreen(_Color.rgb), float3(1, 0.9, 0.62), saturate(core * surge));
                return float4(FromScreen(color), saturate(core * (0.4 + surge) + glow * 0.3 * surge) * there * OutsideBubble(i.world) * _Color.a);
            }
            ENDCG
        }
    }
}
