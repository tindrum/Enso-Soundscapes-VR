// Enso Soundscapes (Unity port) — keeps the moon out of the bedroom. The room stands where moon base, hills and
// planets are, and those must only show through its doorway. So its walls are drawn twice more, depth only:
//   first, before the moon, as if they were right in front of your eyes (_Far 0), so that no moon is drawn behind them,
//   then, after the moon, as if they were endlessly far away (_Far 1), so that everything in the room can be.
Shader "Enso/Bedroom Mask"
{
    Properties { _Far ("Far away instead of close", Float) = 0 }
    SubShader
    {
        Tags { "Queue" = "Background" "IgnoreProjector" = "True" "RenderType" = "Opaque" }
        ColorMask 0
        ZTest Always
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"

            float _Far;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                #if defined(UNITY_REVERSED_Z)
                float farthest = 0;
                #else
                float farthest = 0.9999;
                #endif
                o.pos.z = o.pos.w * (_Far > 0.5 ? farthest : UNITY_NEAR_CLIP_VALUE * 0.9999);
                return o;
            }

            float4 frag(v2f i) : SV_Target { return 0; }
            ENDCG
        }
    }
}
