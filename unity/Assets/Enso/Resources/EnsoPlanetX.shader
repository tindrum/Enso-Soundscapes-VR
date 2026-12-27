// Enso Soundscapes (Unity port) — the surface of Planet X: Saturn's moon Dione, with
// fissures that glow along its real chasms. Tools/planet_x.py made the picture.
Shader "Enso/Planet X"
{
    Properties
    {
        _Surface ("Ground, fissures and flicker pattern", 2D) = "gray" {}
        _Ice ("Color of the ground", Color) = (0.70, 0.73, 0.82, 1)
        _Glow ("Glow of the fissures", Range(0, 2)) = 1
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
            #include "OrbSurface.cginc"

            sampler2D _Surface;
            float4 _Ice, _ToSun; // _ToSun: in the world
            float _Glow, _Clock;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 map = tex2D(_Surface, i.uv).rgb, normal = normalize(i.normal);
                float sunny = dot(normal, _ToSun.xyz);

                // The map has its own small shadows, so this only rounds the ball: light from the sun's side, above and to the right.
                float3 lamp = normalize(_ToSun.xyz + float3(0, 0.8, 0) + cross(_ToSun.xyz, float3(0, 1, 0)) * 0.9);
                float light = 0.10 + 0.90 * saturate(dot(normal, lamp) * 1.1);
                float ground = saturate((map.r - 0.5) * 1.7 + 0.56);
                float3 color = _Ice.rgb * ground * light;
                color *= lerp(1, 0.2, smoothstep(0.1, 0.7, map.g)); // charred beside the fissures
                color += float3(1, 0.42, 0.08) * ground * 0.35 * pow(saturate(sunny), 5); // lit by the energy that arrives

                // Surges spread from where the energy arrives. Each stretch also flickers by itself.
                float surge = 0.5 + 0.5 * sin(sunny * 7 + _Clock * 2.6 + map.b * 5);
                float own = 0.5 + 0.5 * sin(_Clock * (1.1 + map.b * 0.8) + map.b * 40);
                float power = _Glow * (0.6 + 0.3 * surge + 0.2 * own);
                float core = smoothstep(0.78, 0.97, map.g), edge = smoothstep(0.45, 0.95, map.g), spill = map.g * map.g * map.g;
                color += float3(0.85, 0.13, 0.02) * spill * 0.55 * power;
                color = lerp(color, float3(1, 0.36, 0.05), saturate(edge * power));
                color = lerp(color, float3(1, 0.88, 0.50), saturate(core * power));
                return float4(FromScreen(saturate(color)), 1);
            }
            ENDCG
        }
    }
}
