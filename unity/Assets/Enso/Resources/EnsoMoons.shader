// Enso Soundscapes (Unity port) — the rings and moons of all the planets in one go, as squares: a ring lies flat round
// its planet, and a moon always faces you. PlanetMoons.cs places them. They are drawn after the
// planets, which hide what is behind them.
Shader "Enso/Moons"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "Moons.cginc"

            struct appdata
            {
                float4 vertex : POSITION; // a ring: the corner itself. The others: the middle
                float4 color : COLOR;
                float4 part : TEXCOORD0;  // which corner (x, y), half the square's width for those that face you, and see frag
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 part : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                float3 toEye = normalize(_WorldSpaceCameraPos - at);
                float3 side = normalize(cross(float3(0, 1, 0), toEye) + float3(1e-5, 0, 0));
                at += (side * v.part.x + cross(toEye, side) * v.part.y) * v.part.z;
                o.pos = mul(UNITY_MATRIX_VP, float4(at, 1));
                o.color = v.color;
                o.part = v.part.xyw;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // 0 up to 1: a ring that begins there. 2: a moon. 3 to 4: a landing, and how far along it is.
                if (i.part.z < 1.5) return PlanetRing(i.part.xy, i.part.z, i.color);
                if (i.part.z < 2.5) return Moon(i.part.xy, i.color);
                return MoonLanding(i.part.xy, i.part.z - 3.0, i.color);
            }
            ENDCG
        }
    }
}
