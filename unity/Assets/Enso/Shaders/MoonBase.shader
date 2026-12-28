// Enso Soundscapes (Unity port) — Moonbase Alpha's walls and roofs, in the same
// light as the ground around them. One picture colors them, by the model's UVs: middle
// gray (128, 128, 128) leaves them as they are, darker darkens them and lighter lightens them.
Shader "Enso/Moon Base"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _Painted ("Shows the picture (set when the model is imported)", Float) = 0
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
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "MoonLight.cginc"

            float _Brightness;
            float4 _Color;
            sampler2D _MoonBasePicture;
            float _MoonBasePainted;  // 0 if there is no picture

            #define NEUTRAL 0.2159 // middle gray as linear light

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR; // the materials' base colors, linear; alpha 1 = shows the picture
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : TEXCOORD2;
                float2 uv : TEXCOORD3;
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
                o.color = float4(v.color.rgb * _Color.rgb, v.color.a * _MoonBasePainted);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 color = i.color.rgb * lerp(1, tex2D(_MoonBasePicture, i.uv).rgb / NEUTRAL, i.color.a);
                return float4(MoonLight(i.world, normalize(i.normal)) * color * _Brightness, 1);
            }
            ENDCG
        }
    }
}
