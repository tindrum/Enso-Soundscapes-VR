// Enso Soundscapes (Unity port) — the line from the sun to Planet X, where the planets
// get their turn: beams of orange energy that crackle along it. Inside the bubble around your head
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

            float4 _Color;
            float _White;

            struct appdata
            {
                float4 vertex : POSITION; // only the white line uses this
                float4 beam : TEXCOORD0;  // how far along (0 to 1), side (-1 or 1), number of the beam, and strand
                float4 plasma : TEXCOORD1; // how far two jagged lines are from straight there
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 beam : TEXCOORD0; // how far along, side, number, and brightness
                float3 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world;
                float show = 1;
                if (_White > 0.5) world = mul(unity_ObjectToWorld, v.vertex).xyz;
                else
                {
                    float3 way;
                    float3 at = BeamPlace(v.beam.x, v.beam.z, v.beam.w, v.plasma, show, way);
                    world = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                    // A ribbon that faces your head, not each eye, so both eyes see the same one. Wider far away, to stay visible.
                    float3 toHead = _HeadBubble.xyz - world;
                    float3 side = cross(mul((float3x3)unity_ObjectToWorld, way), toHead);
                    float wide = max(0.013, 0.0055 * length(toHead)) * (v.beam.w > 0.5 ? 0.6 : 1) * step(0.001, show);
                    world += side / max(length(side), 1e-4) * v.beam.y * wide;
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.world = world;
                o.beam = float4(v.beam.xyz, show);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float outside = OutsideBubble(i.world);
                if (_White > 0.5) return float4(_Color.rgb, _Color.a * (1 - outside));

                float beam = floor(i.beam.z + 0.5), tip;
                float there = BeamThere(i.beam.x, beam, tip) * i.beam.w * outside;
                float across = i.beam.y * i.beam.y;
                float surge = Surge(BeamMeters(i.beam.x), beam) + tip;
                float core = exp(-across * 45), glow = exp(-across * 6) * (1 - across);
                float3 color = lerp(ToScreen(_Color.rgb), float3(1, 0.9, 0.62), saturate(core * surge));
                return float4(FromScreen(color), saturate(core * (0.4 + surge) + glow * 0.3 * surge) * there * _Color.a);
            }
            ENDCG
        }
    }
}
