// Enso Soundscapes (Unity port) — the line from the sun to Planet X, where the planets
// get their turn: orange energy that crackles along it. Inside the bubble around your head
// it is a plain white line instead, drawn by the same shader with _White at 1.
Shader "Enso/Energy"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.42, 0.06, 1)
        _White ("The plain line inside the bubble", Float) = 0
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

            float4 _Color, _Along; // _Along: from the sun to Planet X
            float _White, _Clock;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 bolt : TEXCOORD0; // meters along, side (-1 or 1), number of the bolt, how free it is to stray
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 bolt : TEXCOORD0;
                float3 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at = v.vertex.xyz;
                if (_White < 0.5)
                {
                    float2 stray = Bolt(v.bolt.x, v.bolt.z, _Clock) * v.bolt.w;
                    at += float3(0, stray.x, 0) + cross(float3(0, 1, 0), _Along.xyz) * stray.y;
                }
                float3 world = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                if (_White < 0.5)
                {
                    // A ribbon that faces your head, not each eye, so both eyes see the same one. Wider far away, to stay visible.
                    float3 toHead = _HeadBubble.xyz - world;
                    float3 side = cross(mul((float3x3)unity_ObjectToWorld, _Along.xyz), toHead);
                    float wide = max(0.016, 0.007 * length(toHead)) * (v.bolt.z < 0.5 ? 1 : 0.6);
                    world += side / max(length(side), 1e-4) * v.bolt.y * wide;
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.world = world;
                o.bolt = v.bolt.xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float outside = OutsideBubble(i.world);
                if (_White > 0.5) return float4(_Color.rgb, _Color.a * (1 - outside));

                float across = i.bolt.y * i.bolt.y;
                float surge = Surge(i.bolt.x, i.bolt.z, _Clock);
                float core = exp(-across * 45), glow = exp(-across * 6) * (1 - across);
                float3 color = lerp(_Color.rgb, float3(1, 0.9, 0.62), saturate(core * surge));
                return float4(FromScreen(color), saturate(core * (0.45 + surge) + glow * 0.4 * surge) * outside * _Color.a);
            }
            ENDCG
        }
    }
}
