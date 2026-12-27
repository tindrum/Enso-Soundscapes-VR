// Enso Soundscapes (Unity port) — draws the decorations as the main light sees them, storing
// how far along the light each one is. DecorationShadows.cs says where the picture looks.
Shader "Enso/Decoration Shadow"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite On ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Across, _Up, _Along; // from a place in the room to 0..1 across, up, and along the light

            struct v2f
            {
                float4 pos : SV_POSITION;
                float along : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float4 world = float4(mul(unity_ObjectToWorld, float4(vertex.xyz, 1)).xyz, 1);
                o.along = dot(world, _Along);
                float2 place = float2(dot(world, _Across), dot(world, _Up)) * 2 - 1;
                #if UNITY_UV_STARTS_AT_TOP
                place.y = -place.y;
                #endif
                #if defined(UNITY_REVERSED_Z)
                o.pos = float4(place, 1 - o.along, 1);
                #else
                o.pos = float4(place, o.along * 2 - 1, 1);
                #endif
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                return float4(i.along, 0, 0, 0);
            }
            ENDCG
        }
    }
}
