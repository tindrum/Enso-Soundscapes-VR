// Enso Soundscapes (Unity port) — what the light show begins and ends with, all around you: darkness that
// covers the moon, and white light that comes first along the threads of a nebula, then everywhere.
Shader "Enso/Stargate Veil"
{
    Properties
    {
        [NoScaleOffset] _Threads ("Threads in the white light", 2D) = "gray" {}
        _Color ("Color", Color) = (0, 0, 0, 1)
        [HideInInspector] _Amount ("0 = clear, 1 = nothing else to see", Float) = 1
        [HideInInspector] _Thread ("How much the threads show, 0 to 1", Float) = 0
        [HideInInspector] _Clock ("Seconds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Overlay-90" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex AllAround
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "Stargate.cginc"

            sampler2D _Threads;
            float4 _Color;
            float _Amount, _Thread, _Clock;

            // The picture on all sides without a seam. It depends only on where you look, so it has no distance.
            float Threads(float3 look, float size)
            {
                float3 w = pow(abs(look), 4);
                w /= w.x + w.y + w.z;
                float2 move = float2(0.004, 0.0027) * _Clock;
                return tex2D(_Threads, look.zy * size + move).r * w.x + tex2D(_Threads, look.xz * size - move).r * w.y + tex2D(_Threads, look.xy * size + move.yx).r * w.z;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_Thread <= 0) return float4(_Color.rgb, _Amount);
                float thread = Threads(normalize(i.look), 0.6);
                float amount = saturate(_Amount * (1 + _Thread) - _Thread * (1 - thread) * (1 - _Amount * 0.93));
                float3 c = lerp(_Color.rgb, _Color.rgb * float3(0.9, 0.95, 1), _Thread * (1 - thread) * 0.55);
                return float4(c, amount);
            }
            ENDCG
        }
    }
}
