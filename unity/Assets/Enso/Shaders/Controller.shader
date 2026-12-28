// Enso Soundscapes (Unity port) — the controllers in your hands. The scene has no
// Unity lights, so this brings its own: a soft light from above, one from where you
// look, and a bright edge that keeps dark plastic visible against the black sky.
// Property names are the ones glTFast fills in. There are no keywords, so a build
// can't leave out a variant that the headset's model turns out to need.
Shader "Enso/Controller"
{
    Properties
    {
        baseColorFactor ("Color", Color) = (1, 1, 1, 1)
        baseColorTexture ("Color picture", 2D) = "white" {}
        baseColorTexture_Rotation ("Color picture rotation", Vector) = (0, 0, 0, 0)
        baseColorTexture_texCoord ("Color picture UV set", Float) = 0
        [HDR] emissiveFactor ("Glow", Color) = (0, 0, 0, 1)
        emissiveTexture ("Glow picture", 2D) = "white" {}
        emissiveTexture_Rotation ("Glow picture rotation", Vector) = (0, 0, 0, 0)
        emissiveTexture_texCoord ("Glow picture UV set", Float) = 0
        alphaCutoff ("See-through below this alpha", Float) = 0
        _CullMode ("Hidden side (2 = back, 0 = none)", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_CullMode]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"

            sampler2D baseColorTexture, emissiveTexture;
            float4 baseColorTexture_ST, emissiveTexture_ST;
            float4 baseColorTexture_Rotation, emissiveTexture_Rotation;
            float baseColorTexture_texCoord, emissiveTexture_texCoord;
            float4 baseColorFactor, emissiveFactor;
            float alphaCutoff;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0; // xy: color, zw: glow
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Same sums as glTFast's own shaders.
            float2 Place(float2 uv, float4 st, float2 rotation)
            {
                return float2(uv.x * st.x + uv.y * rotation.y, uv.x * rotation.x + uv.y * st.y) + st.zw;
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv.xy = Place(baseColorTexture_texCoord < 0.5 ? v.uv0 : v.uv1, baseColorTexture_ST, baseColorTexture_Rotation.xy);
                o.uv.zw = Place(emissiveTexture_texCoord < 0.5 ? v.uv0 : v.uv1, emissiveTexture_ST, emissiveTexture_Rotation.xy);
                return o;
            }

            float4 frag(v2f i, float facing : VFACE) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 base = tex2D(baseColorTexture, i.uv.xy) * baseColorFactor;
                clip(base.a - alphaCutoff);
                float3 n = normalize(i.normal) * (facing < 0 ? -1 : 1);
                float3 toEye = normalize(_WorldSpaceCameraPos - i.world);
                float front = saturate(dot(n, toEye));
                float light = 0.25 + 0.45 * front + 0.45 * saturate(n.y * 0.5 + 0.5);
                float3 edge = pow(1 - front, 3) * float3(0.10, 0.13, 0.18);
                float3 glow = tex2D(emissiveTexture, i.uv.zw).rgb * emissiveFactor.rgb;
                return float4((base.rgb + 0.015) * light + edge + glow, 1); // solid, so the real room never shows through
            }
            ENDCG
        }
    }
}
