// Enso Soundscapes (Unity port) — the monolith: black, with just enough sheen from the moon's
// lights and along its edges to show its shape. Monolith.cs moves it.
Shader "Enso/Monolith"
{
    Properties
    {
        _Size ("Width, height and depth, meters", Vector) = (1, 2.25, 0.25, 0)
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

            float4 _Size;
            float4 _MoonSunDir, _MoonMagentaDir, _MoonCyanDir, _MoonSunColor; // see MoonLight.cginc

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

            float Glint(float3 n, float3 v, float3 toward)
            {
                return pow(saturate(dot(n, normalize(v + toward))), 60);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(i.view);
                float3 c = float3(0.0015, 0.0016, 0.002);
                c += saturate(dot(n, _MoonSunDir.xyz)) * _MoonSunColor.rgb * 0.005;
                c += Glint(n, v, _MoonSunDir.xyz) * float3(0.05, 0.047, 0.04);
                c += Glint(n, v, _MoonMagentaDir.xyz) * float3(0.02, 0.002, 0.02);
                c += Glint(n, v, _MoonCyanDir.xyz) * float3(0.002, 0.02, 0.02);
                float grazing = 1 - saturate(dot(n, v));
                c += grazing * grazing * grazing * grazing * grazing * float3(0.05, 0.055, 0.07);
                // How far this spot is from the nearest edge. On a face, one of the three distances is 0.
                float3 d = _Size.xyz * 0.5 - abs(i.place);
                float edge = max(min(d.x, d.y), min(max(d.x, d.y), d.z));
                float width = max(0.003, fwidth(edge));
                c += saturate(1 - edge / width) * float3(0.05, 0.055, 0.065);
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
