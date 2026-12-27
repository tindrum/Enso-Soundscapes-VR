// Enso Soundscapes (Unity port) — the thin threads of the net in which the energy beams catch a planet. They
// weave to and fro between the beams, which spread out like the ropes of a hammock. BeamNet.cs says where the planets are.
Shader "Enso/Beam Net"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.42, 0.06, 1)
        _Net ("Number of the net", Float) = 0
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
                float4 beam : TEXCOORD0;
                float3 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            static const float Weave = 0.9; // how often a thread goes up and down between the two ends

            float3 Path(float t, float number, float count, float4 plasma)
            {
                float4 orb = _NetOrbs[(int)_Net];
                float u = t * 2 - 1, meters = dot(orb.xyz, _Along.xyz) + u * orb.w * NetLength;
                float height = sin(6.2832 * (number / count + u * Weave) + _Clock * 0.35); // they slide along slowly
                float jump = floor(_Clock * JumpsPerSecond) % 512;
                float2 stray = plasma.xy * (Rand2(jump, number + 11) * 2 - 1) + plasma.zw * (Rand2(jump, number + 31) * 2 - 1);
                return _Along.xyz * meters + NetPlace((int)_Net, meters, height) + float3(0, stray.x, 0) * 0.1 * orb.w * (1 - u * u);
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float t = v.beam.x;
                float3 at = Path(t, v.beam.z, v.beam.w, v.plasma);
                float3 way = Path(min(t + 0.01, 1), v.beam.z, v.beam.w, v.plasma) - Path(max(t - 0.01, 0), v.beam.z, v.beam.w, v.plasma);
                o.world = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                // A ribbon that faces your head, like the beams.
                float3 toHead = _HeadBubble.xyz - o.world, side = cross(mul((float3x3)unity_ObjectToWorld, way), toHead);
                o.world += side / max(length(side), 1e-4) * v.beam.y * max(0.006, 0.003 * length(toHead));
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.beam = v.beam;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float number = floor(i.beam.z + 0.5);
                float4 hold = _NetHolds[(int)_Net];
                float there = hold.x * (1 - hold.z) * smoothstep(0, 0.12, i.beam.x) * smoothstep(0, 0.12, 1 - i.beam.x);
                float across = i.beam.y * i.beam.y;
                // The closer it holds the planet, the warmer it glows.
                float surge = Surge(i.beam.x * 1.5, number) + 0.6 * hold.y;
                float core = exp(-across * 30), glow = exp(-across * 5) * (1 - across);
                float3 color = lerp(ToScreen(_Color.rgb), float3(1, 0.9, 0.62), saturate(core * surge * 0.8));
                return float4(FromScreen(color), saturate(core * (0.35 + 0.8 * surge) + glow * 0.3 * surge) * there * OutsideBubble(i.world) * _Color.a);
            }
            ENDCG
        }
    }
}
