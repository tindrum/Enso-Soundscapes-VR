// Enso Soundscapes (Unity port) — thin threads that come loose from the energy beams when a planet pushes into them.
// Every fourth one is stiff, and cuts into the planet: the cut glows on its surface. BeamThreads.cs says where the planets are.
Shader "Enso/Beam Threads"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.42, 0.06, 1)
        _Net ("Number of the ring whose planet it is", Float) = 0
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

            float4 _Color;
            float _Net;

            struct appdata
            {
                float4 vertex : POSITION;  // not used
                float4 beam : TEXCOORD0;   // how far along (0 to 1), side (-1 or 1), number of the thread, and how many there are
                float4 plasma : TEXCOORD1; // how far two jagged lines are from straight there
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 beam : TEXCOORD0; // how far along, side, number, and how deep in the planet
                float3 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            static const float Threads = 16; // the ones after these are the glowing cuts. BeamThreads.cs knows this too
            static const float DeepestCut = 0.4; // in radiuses of the planet

            // inside: how deep in the planet the thread is here, in radiuses. A cut lies on the surface instead, right over its thread.
            float3 Path(float t, float number, float4 plasma, out float inside)
            {
                float4 orb = _NetOrbs[(int)_Net], hold = _NetHolds[(int)_Net];
                bool cut = number > Threads - 0.5;
                if (cut) number = (number - Threads) * 4 + 1;
                float stiff = abs(fmod(number, 4) - 1) < 0.5 ? 1 : 0;
                float slack = NetSlack(number + 30, hold.z), from = (t * 2 - 1) * slack * orb.w;
                if (cut) from *= 1.1 / slack; // only over the planet
                float middle = dot(orb.xyz, _Along.xyz), deep = stiff * DeepestCut * smoothstep(0.4, 0.9, hold.x);
                float3 push = NetPush((int)_Net, middle + from, NetSlide(number, Threads, hold.z + 3), slack, deep);
                // Seen from the middle of the planet:
                float3 at = _Along.xyz * from + push + Sideways() * hold.w * orb.w * (1 - hold.x);
                float far = length(at) / max(orb.w, 1e-3);
                inside = 1.01 - far;
                if (cut) push += at * (1.03 / max(far, 1e-3) - 1);
                float jump = floor(_Clock * JumpsPerSecond) % 512, angle = number * 2.4;
                float stray = dot(plasma.xy, float2(Rand2(jump, number + 11), Rand2(jump, number + 31)) * 2 - 1);
                float2 lane = float2(cos(angle), sin(angle)) * 0.012 + float2(0, stray * 0.02 * saturate((1 - abs(t * 2 - 1)) * 4)) * (cut ? 0 : 1);
                return _Along.xyz * (middle + from) + push + Sideways() * lane.x + float3(0, lane.y, 0);
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float t = v.beam.x;
                float inside, skip;
                float3 at = Path(t, v.beam.z, v.plasma, inside);
                float3 way = Path(min(t + 0.01, 1), v.beam.z, v.plasma, skip) - Path(max(t - 0.01, 0), v.beam.z, v.plasma, skip);
                o.world = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                // A ribbon that faces your head, like the beams.
                float3 toHead = _HeadBubble.xyz - o.world, side = cross(mul((float3x3)unity_ObjectToWorld, way), toHead);
                o.world += side / max(length(side), 1e-4) * v.beam.y * max(0.006, 0.003 * length(toHead)) * (v.beam.z > Threads - 0.5 ? 2 : 1);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.beam = float4(v.beam.xyz, inside);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float number = floor(i.beam.z + 0.5);
                float4 hold = _NetHolds[(int)_Net];
                float across = i.beam.y * i.beam.y, outside = OutsideBubble(i.world) * _Color.a;
                if (number > Threads - 0.5)
                {
                    // Hot where the thread has sunk in, and gone with the planet.
                    float deep = saturate(i.beam.w * 6) * step(hold.y, 0);
                    float hot = exp(-across * 14), warm = exp(-across * 3) * (1 - across);
                    return float4(FromScreen(lerp(float3(1, 0.3, 0.05), float3(1, 0.96, 0.8), hot)), saturate(hot + 0.5 * warm) * deep * outside);
                }
                // They come loose as they are pushed, and are one with the beams again at their ends, and when it is over.
                float there = smoothstep(0, 0.12, hold.x) * (1 - smoothstep(0.4, 1, hold.y)) * smoothstep(0, 0.15, i.beam.x) * smoothstep(0, 0.15, 1 - i.beam.x);
                float surge = Surge(i.beam.x * 1.5, number) + 0.5 * saturate(hold.x); // they glow with the strain
                float core = exp(-across * 30), glow = exp(-across * 5) * (1 - across);
                float3 color = lerp(ToScreen(_Color.rgb), float3(1, 0.9, 0.62), saturate(core * surge * 0.8));
                return float4(FromScreen(color), saturate(core * (0.35 + 0.8 * surge) + glow * 0.3 * surge) * there * outside);
            }
            ENDCG
        }
    }
}
