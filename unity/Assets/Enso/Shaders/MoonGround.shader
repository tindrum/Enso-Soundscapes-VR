// Enso Soundscapes (Unity port) — the moon's surface: the lay of the land plus
// small craters, in the light from MoonLight.cginc. Two pictures color it: one for
// all of the land, and a sharper one for the area around the base. In both,
// middle gray (128, 128, 128) leaves the ground as it is, darker darkens it
// and lighter lightens it.
Shader "Enso/Moon Ground"
{
    Properties
    {
        [NoScaleOffset] _Slopes ("Slopes of the land", 2D) = "black" {}
        [NoScaleOffset] [Normal] _Craters ("Small craters (normal map)", 2D) = "bump" {}
        [NoScaleOffset] _LandColor ("Color of all the land", 2D) = "gray" {}
        [NoScaleOffset] _BaseColor ("Color around the base", 2D) = "gray" {}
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

            sampler2D _Slopes, _Craters, _LandColor, _BaseColor;
            float4 _DustScale; // x, y: repeats per meter of its two layers; z: steepness
            float4 _DustFade;  // x: how far out the dust's craters begin, meters; y: 1 / how far they take to reach full depth
            float4 _BaseScale; // x: picture widths per meter; y: 1 / width of the faded border, in half pictures

            #define NEUTRAL 0.2159 // middle gray as linear light

            // How steeply the small craters rise to the picture's right and to its top.
            float2 CraterSlope(float2 uv)
            {
                float3 n = UnpackNormal(tex2D(_Craters, uv));
                return -n.xy / max(n.z, 0.1);
            }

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
                float3 world : TEXCOORD2;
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
                o.world = v.vertex.xyz; // the land is built in room coordinates
                // The second layer is turned (3-4-5 triangle) so the repeats never line up.
                float2 p = v.vertex.xz;
                o.dustUv.xy = p * _DustScale.x;
                o.dustUv.zw = float2(0.8 * p.x - 0.6 * p.y, 0.6 * p.x + 0.8 * p.y) * _DustScale.y;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 a = CraterSlope(i.dustUv.xy);
                float2 b = CraterSlope(i.dustUv.zw);
                b = float2(0.8 * b.x + 0.6 * b.y, 0.8 * b.y - 0.6 * b.x); // turn its slopes back
                // Around the base the craters are filled level, so the light falls on them as on flat ground.
                float depth = _DustScale.z * smoothstep(0, 1, (length(i.world.xz) - _DustFade.x) * _DustFade.y);
                float2 slope = tex2D(_Slopes, i.uv).rg + (a + b) * depth;
                float3 n = normalize(float3(-slope.x, 1, -slope.y));

                float2 place = i.world.xz * _BaseScale.x;
                float2 border = saturate((1 - abs(place) * 2) * _BaseScale.y);
                float3 nearby = tex2D(_BaseColor, place + 0.5).rgb / NEUTRAL;
                float3 color = tex2D(_LandColor, i.uv).rgb / NEUTRAL * lerp(1, nearby, border.x * border.y);
                return float4(MoonLight(i.world, n) * color, 1);
            }
            ENDCG
        }
    }
}
