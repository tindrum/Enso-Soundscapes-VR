// Enso Soundscapes (Unity port) — curtains of light in the space that two belts share.
Shader "Enso/Aurora"
{
    Properties
    {
        _Color ("Color, and brightness in alpha", Color) = (1,1,1,1)
        _Seed ("Makes each one different", Float) = 0
        _Clock ("Seconds", Float) = 0
        _Hot ("In the energy beam", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha One, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "Aurora.cginc"

            float4 _Color;
            float _Seed, _Clock, _Hot;

            struct appdata
            {
                float4 vertex : POSITION; // along the curtain, up it, and its number
                float2 sheet : TEXCOORD0;  // -1 to 1 through the curtain
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 at : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.at = float4(v.vertex.xyz, v.sheet.x);
                o.pos = UnityObjectToClipPos(float4(AuroraPlace(o.at.x, o.at.y, o.at.z, o.at.w, _Clock, _Seed), 1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                return AuroraColor(_Color, i.at.x, i.at.y, i.at.z, i.at.w, _Hot, _Clock, _Seed);
            }
            ENDCG
        }
    }
}
