// Enso Soundscapes (Unity port) — the button of a circuit breaker (see BreakerButton.cs).
// _Out pushes the black cap out of the panel on its red walls.
Shader "Enso/Breaker"
{
    Properties
    {
        _Out ("How far it is out, 0 to 1", Float) = 0
        _Glow ("Lighter while pointed at, 0 to 1", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "Breaker.cginc"

            float _Out, _Glow;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(float4(BreakerPlace(v.vertex.xyz, _Out), 1));
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 c = i.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c + _Glow * i.color.a * 0.08, 1);
            }
            ENDCG
        }
    }
}
