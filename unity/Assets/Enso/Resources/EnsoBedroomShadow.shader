// Enso Soundscapes (Unity port) — the soft shadow that a piece of furniture brings along, on the floor under it.
Shader "Enso/Bedroom Shadow"
{
    Properties { _MainTex ("Shadow, white where there is none", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent+340" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Blend Zero SrcColor, Zero One
        ZWrite Off
        Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _EnsoRoomWhite;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return float4(lerp(tex2D(_MainTex, i.uv).rrr, 1, _EnsoRoomWhite), 1);
            }
            ENDCG
        }
    }
}
