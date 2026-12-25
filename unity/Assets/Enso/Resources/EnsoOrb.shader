// Enso Soundscapes (Unity port) — the surface of the planets on the rings: a
// Voronoi pattern of slowly shifting cells, each a little different from the
// planet's own color in hue, saturation and lightness. Worked out live for each
// pixel; that is affordable because the planets cover little of the view.
Shader "Enso/Orb"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Bright ("Whitening, 0 to 1", Float) = 0
        _Seed ("Pattern number", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        // Writes depth, so that the halo drawn afterward shows only around the planet.
        Cull Back ZWrite On
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "OrbSurface.cginc"

            float4 _Color;
            float _Bright, _Seed;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 local : TEXCOORD0;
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
                o.local = v.normal; // the mesh is a sphere, so this is also the place on its surface
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float facing = saturate(dot(normalize(i.normal), normalize(i.view)));
                // The color wheel is meant for colors as they look on screen, not for amounts of light.
                float3 color = _Color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                color = LinearToGammaSpace(color);
                #endif
                color = OrbSurface(normalize(i.local), facing, color, _Bright, _Seed, _Time.y);
                #ifndef UNITY_COLORSPACE_GAMMA
                color = GammaToLinearSpace(color);
                #endif
                return float4(color, _Color.a);
            }
            ENDCG
        }
    }
}
