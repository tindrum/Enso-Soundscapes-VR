// Enso Soundscapes (Unity port) — the moon's surface, lit by three lights that
// are infinitely far away. MoonGround.cs sets their directions and colors. They
// exist only in this shader, so they light nothing else and can't be seen
// themselves. All three are added up in one pass to stay cheap on the headset.
Shader "Enso/Moon Ground"
{
    Properties
    {
        [NoScaleOffset] _Slopes ("Slopes of the land", 2D) = "black" {}
        [NoScaleOffset] _Dust ("Slopes of the fine dust", 2D) = "gray" {}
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

            sampler2D _Slopes, _Dust;
            float4 _DustScale; // x, y: repeats per meter of its two layers; z: steepness
            float4 _SunDir, _MagentaDir, _CyanDir;       // toward each light
            float4 _SunColor, _MagentaColor, _CyanColor; // linear, already times the ground's own color

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 dustUv : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                // The second layer is turned (3-4-5 triangle) so the repeats never line up.
                float2 p = v.vertex.xz;
                o.dustUv.xy = p * _DustScale.x;
                o.dustUv.zw = float2(0.8 * p.x - 0.6 * p.y, 0.6 * p.x + 0.8 * p.y) * _DustScale.y;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 a = tex2D(_Dust, i.dustUv.xy).rg * 2 - 1;
                float2 b = tex2D(_Dust, i.dustUv.zw).rg * 2 - 1;
                b = float2(0.8 * b.x + 0.6 * b.y, 0.8 * b.y - 0.6 * b.x); // turn its slopes back
                float2 slope = tex2D(_Slopes, i.uv).rg + (a + b) * _DustScale.z;
                float3 n = normalize(float3(-slope.x, 1, -slope.y));
                float3 light = saturate(dot(n, _SunDir.xyz)) * _SunColor.rgb
                             + saturate(dot(n, _MagentaDir.xyz)) * _MagentaColor.rgb
                             + saturate(dot(n, _CyanDir.xyz)) * _CyanColor.rgb;
                return float4(light, 1);
            }
            ENDCG
        }
    }
}
