// Enso Soundscapes (Unity port) — Moonbase Alpha's walls and roofs, in the same
// light as the ground around them.
Shader "Enso/Moon Base"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Brightness ("Brightness compared with the ground", Float) = 1.5
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "MoonLight.cginc"

            float _Brightness;
            float4 _Color;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float3 color : COLOR; // the materials' base colors, linear
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 color : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = v.vertex.xyz; // the base is built in room coordinates
                o.normal = v.normal;
                o.color = v.color * _Color.rgb;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                return float4(MoonLight(i.world, normalize(i.normal)) * i.color * _Brightness, 1);
            }
            ENDCG
        }
    }
}
