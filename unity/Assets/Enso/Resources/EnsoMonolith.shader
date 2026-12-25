// Enso Soundscapes (Unity port) — the solid monolith. Its look is in Monolith.cginc, shared
// with the barrier that brings it (EnsoMonolithBarrier.shader).
Shader "Enso/Monolith"
{
    Properties
    {
        _Size ("Width, height and depth, meters", Vector) = (1.46, 3.28, 0.36, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "Monolith.cginc"

            struct appdata
            {
                float4 vertex : POSITION; // a cube 1 across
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
                o.place = v.vertex.xyz * _Size.xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                return float4(MonolithColor(i.place, normalize(i.normal), normalize(i.view)), 1);
            }
            ENDCG
        }
    }
}
