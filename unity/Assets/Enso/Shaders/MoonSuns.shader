// Enso Soundscapes (Unity port) — the three lights as plain round suns in the sky.
// MoonSuns.cs makes one square for each; this turns the squares to face you,
// infinitely far away, and cuts out discs with an edge one pixel wide. A disc
// is never drawn less than MIN_PIXELS wide, because smaller ones would flicker
// as your head moves.
Shader "Enso/Moon Suns"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"

            #define MIN_PIXELS 2.0
            #define DISTANCE 200.0 // past the edge of the land, so that hills can hide a sun

            float4 _MoonSunDir, _MoonMagentaDir, _MoonCyanDir;

            struct appdata
            {
                float4 vertex : POSITION;  // x, y: place on the square, in radians from the middle; z: which light
                float4 color : COLOR;     // a: how strongly it shows
                float2 size : TEXCOORD0;   // x: radius of the disc in radians
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 disc : TEXCOORD0;   // x, y: place on the square; z: radius
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 toward = v.vertex.z < 0.5 ? _MoonSunDir.xyz : v.vertex.z < 1.5 ? _MoonMagentaDir.xyz : _MoonCyanDir.xyz;
                float3 across = normalize(cross(float3(0, 1, 0), toward));
                float3 up = cross(toward, across);
                // Measured from each eye, so both see it in the same direction: infinitely far away.
                float3 world = _WorldSpaceCameraPos + (toward + across * v.vertex.x + up * v.vertex.y) * DISTANCE;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.color = v.color;
                o.disc = float3(v.vertex.xy, v.size.x);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float pixel = max(length(ddx(i.disc.xy)), length(ddy(i.disc.xy)));
                float radius = max(i.disc.z, pixel * MIN_PIXELS * 0.5);
                return float4(i.color.rgb, i.color.a * saturate((radius - length(i.disc.xy)) / pixel + 0.5));
            }
            ENDCG
        }
    }
}
