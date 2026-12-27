// Enso Soundscapes (Unity port) — the dome on a hatch: green, and pulsing while the
// hatch's thing is inside, or red as the way out of the monolith. HatchDome.cs builds it.
Shader "Enso/Hatch Dome"
{
    Properties
    {
        _Light ("Brightness of the pulse, 0 to 1", Float) = 1
        _Halo ("Radius of the halo", Float) = 0.2
        _Exit ("1 = red like an exit sign, 0 = green", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Back ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"

            float _Light, _Halo, _Exit;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float3 corner : TEXCOORD0; // of the halo, -1 or 1 each way, and 1 if this is the halo
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 view : TEXCOORD1;
                float3 corner : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                if (v.corner.z > 0.5)
                {
                    // Faces you, and stands a little nearer than the dome so that the ground doesn't cut it.
                    float3 toward = normalize(_WorldSpaceCameraPos - at);
                    float3 right = normalize(cross(toward, abs(toward.y) > 0.99 ? float3(0, 0, 1) : float3(0, 1, 0)));
                    at += toward * _Halo + (right * v.corner.x + cross(right, toward) * v.corner.y) * _Halo;
                }
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = _WorldSpaceCameraPos - at;
                o.corner = v.corner;
                o.pos = mul(UNITY_MATRIX_VP, float4(at, 1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 color = lerp(float3(0.02, 1, 0.12), float3(1, 0.025, 0.01), _Exit);
                if (i.corner.z > 0.5)
                {
                    float near = saturate(1 - length(i.corner.xy));
                    float glow = near * near * near * 0.7 * _Light;
                    return float4(color * glow, glow * 0.4);
                }
                float facing = saturate(dot(normalize(i.normal), normalize(i.view)));
                float rim = 1 - facing;
                float3 c = color * (0.05 + 0.2 * rim * rim + _Light * (0.45 + 0.6 * rim * rim));
                c += pow(facing, 6) * _Light * 0.55 * lerp(1, color, _Exit); // a lamp inside, white in the green dome
                return float4(c, 0.55 + 0.35 * _Light);
            }
            ENDCG
        }
    }
}
