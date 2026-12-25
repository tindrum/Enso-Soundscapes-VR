// Enso Soundscapes (Unity port) — the black hole in the middle of the orbit menu. See OrbitMenu.cs.
Shader "Enso/Funnel"
{
    Properties
    {
        _Clock ("Seconds, faster while it pulls", Float) = 0
        _Pull ("How far it has swallowed the menu", Range(0, 1)) = 0
        _Shown ("Shown", Range(0, 1)) = 1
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
            #pragma target 3.0
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "Funnel.cginc"

            float _Clock, _Pull, _Shown;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 what : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(float4(FunnelPlace(v.vertex.xyz, _Clock, o.what), 1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 c = FunnelColor(i.what, max(length(fwidth(i.what.xy)) * 0.7, 0.00001), _Clock, _Pull);
                c.a *= _Shown;
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = GammaToLinearSpace(c.rgb);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
