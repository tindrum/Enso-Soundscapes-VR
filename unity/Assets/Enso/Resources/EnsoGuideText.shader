// Enso Soundscapes (Unity port) — the letters on the monolith and on Hatch 6. Unlike the
// text on the panels, things in front hide them, and they fade out at the ends of the
// window that they scroll through. GuideLetters.cs places them.
Shader "Enso/Guide Text"
{
    Properties
    {
        _MainTex ("Font Texture", 2D) = "white" {}
        _Window ("Bottom and top of the window, and how far in from them letters fade, meters above the floor", Vector) = (-100, 100, 0.001, 0)
        _Shown ("How visible, 0 to 1", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off
        Offset -1, -1
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Window;
            float _Shown;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR; // linear
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : TEXCOORD0;
                float3 at : TEXCOORD1; // place in the font's picture, and height above the floor
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.at = float3(v.uv, mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).y);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // The font's picture has no smaller copies, so small letters would shimmer. Average four spots instead.
                float2 dx = ddx(i.at.xy) * 0.25, dy = ddy(i.at.xy) * 0.25;
                float a = tex2D(_MainTex, i.at.xy + dx + dy).a + tex2D(_MainTex, i.at.xy + dx - dy).a
                        + tex2D(_MainTex, i.at.xy - dx + dy).a + tex2D(_MainTex, i.at.xy - dx - dy).a;
                float inside = saturate((i.at.z - _Window.x) / _Window.z) * saturate((_Window.y - i.at.z) / _Window.z);
                return float4(i.color.rgb, i.color.a * a * 0.25 * inside * _Shown);
            }
            ENDCG
        }
    }
}
