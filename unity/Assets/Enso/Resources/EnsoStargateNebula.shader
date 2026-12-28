// Enso Soundscapes (Unity port) — one of the light show's pictures from space, on a sphere around you. Its
// bright parts bulge toward you, so that it has depth. Any square picture works: its edges fade to black here.
Shader "Enso/Stargate Nebula"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Picture", 2D) = "black" {}
        _Depth ("How far bright gas comes toward you, as a part of the distance", Range(0, 0.8)) = 0.42
        _Black ("What counts as black in the picture", Range(0, 0.3)) = 0.07
        _Bright ("Brightness", Range(0, 3)) = 1.15
        [HideInInspector] _Wide ("From its middle to its edge, in radians", Float) = 0.7
        [HideInInspector] _Shown ("0 to 1", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Overlay-60" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcColor, Zero One
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "Stargate.cginc"

            sampler2D _MainTex;
            float _Depth, _Black, _Bright, _Shown, _Wide;

            struct piece
            {
                float4 pos : SV_POSITION;
                float2 at : TEXCOORD0;      // -1 to 1 across the picture
                UNITY_VERTEX_OUTPUT_STEREO
            };

            piece vert(appdata v)
            {
                piece o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(piece, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.at = v.vertex.xy;
                float3 c = tex2Dlod(_MainTex, float4(v.vertex.xy * 0.5 + 0.5, 0, 4)).rgb;
                float near = saturate(dot(c, float3(0.4, 0.4, 0.3)) * 2) * saturate(1.2 - length(v.vertex.xy));
                // On a sphere of size 1 around the object, which is where your head was when the picture came.
                float outward = length(v.vertex.xy), turn = min(outward * _Wide, 3);
                float3 place = float3(v.vertex.xy * (sin(turn) / max(outward, 1e-4)), cos(turn));
                o.pos = UnityObjectToClipPos(float4(place * (1 - near * _Depth), 1));
                return o;
            }

            float4 frag(piece i) : SV_Target
            {
                float3 c = ToScreen(tex2D(_MainTex, i.at * 0.5 + 0.5).rgb);
                c = saturate((c - _Black) / (1 - _Black));
                float edge = smoothstep(1, 0.35, length(i.at));
                return float4(saturate(FromScreen(Softened(saturate(c * _Bright))) * edge * _Shown), 0);
            }
            ENDCG
        }
    }
}
