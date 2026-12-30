// Enso Soundscapes (Unity port) — the front of the monolith with the Mandelbrot set on it (MonolithFractal.cs). It is drawn
// right after the solid monolith, on the same surface, and leaves the depth alone, so that the shield and the barrier still cover it.
Shader "Enso/Monolith Fractal"
{
    Properties
    {
        _Picture0 ("Oldest picture", 2D) = "black" {}
        _Picture1 ("", 2D) = "black" {}
        _Picture2 ("", 2D) = "black" {}
        _Picture3 ("", 2D) = "black" {}
        _Picture4 ("Newest picture", 2D) = "black" {}
        _Shown ("How far it has faded in", Range(0, 1)) = 0
        _Size ("Width, height and depth, meters", Vector) = (1.46, 3.28, 0.36, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Geometry+1" "RenderType" = "Opaque" }
        ZWrite Off
        Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "Monolith.cginc"
            #include "MonolithFractal.cginc"

            float _Shown;

            struct appdata
            {
                float4 vertex : POSITION; // meters from the middle of the face
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 place : TEXCOORD0; // on the full-size monolith, meters from its middle
                float3 normal : TEXCOORD1;
                float3 view : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = float3(v.vertex.xy, -_Size.z * 0.5);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 edge = saturate((_Size.xy * 0.5 - abs(i.place.xy)) / 0.02 - 0.2); // a thin black rim
                float3 c = Calmed(Fractal(i.place.xy / _Size.y)) * edge.x * edge.y * _Shown;
                return float4(c + MonolithColor(i.place, normalize(i.normal), normalize(i.view)), 1);
            }
            ENDCG
        }
    }
}
