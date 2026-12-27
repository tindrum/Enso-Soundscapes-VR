// Enso Soundscapes (Unity port) — the bright circles where the energy beams meet the halo
// around Planet X. EnergyBeams.cs lays them there.
Shader "Enso/Beam End"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.62, 0.2, 1)
    }
    SubShader
    {
        // After the halo itself, which is drawn at the same time as other see-through things.
        Tags { "Queue" = "Transparent+1" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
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

            float4 _Color;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 disc : TEXCOORD0; // its place in a disc of radius 1
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 disc : TEXCOORD0;
                float3 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.disc = v.disc;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float far = dot(i.disc, i.disc);
                float3 color = lerp(float3(1, 0.93, 0.7), ToScreen(_Color.rgb), smoothstep(0, 0.6, far));
                float light = lerp(1, 0.55, smoothstep(0.2, 0.8, far)) * (1 - smoothstep(0.85, 1, far));
                return float4(FromScreen(color), light * OutsideBubble(i.world) * _Color.a);
            }
            ENDCG
        }
    }
}
