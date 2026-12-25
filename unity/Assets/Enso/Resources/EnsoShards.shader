// Enso Soundscapes (Unity port) — a planet that has shattered along the seams of its
// cells. PlanetShatter.cs cuts the pieces once; this shader moves them, so a burst
// costs the processor nothing after its first frame. The pieces fly outward, twirl
// slowly, burn from their edges inward, and fade.
Shader "Enso/Shards"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Bright ("Whitening when it broke, 0 to 1", Float) = 0
        _Seed ("Pattern number", Float) = 0
        _BrokeAt ("Time it broke, which holds the cells still", Float) = 0
        _Age ("Age: 0 whole, 1 gone", Range(0, 1)) = 0
        _Seconds ("Seconds since it broke", Float) = 0
        _Fire ("1 burns, 0 crumbles to gray", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite On
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "OrbSurface.cginc"
            #include "Shards.cginc"

            float4 _Color;
            float _Bright, _Seed, _BrokeAt, _Age, _Seconds, _Fire;

            struct appdata
            {
                float4 vertex : POSITION;     // on a sphere of radius 1
                float4 middle : TEXCOORD0;    // of its piece, and a random number from 0 to 1
                float4 axis : TEXCOORD1;      // that the piece twirls around, and how fast in radians per second
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 place : TEXCOORD0;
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
                float4 at = float4(ShardPlace(v.vertex.xyz, v.middle, v.axis, _Age, _Seconds, _Fire), 1);
                o.pos = UnityObjectToClipPos(at);
                o.place = float4(v.vertex.xyz, v.middle.w);
                o.normal = UnityObjectToWorldNormal(Turn(v.vertex.xyz, v.axis.xyz, v.axis.w * _Seconds));
                o.view = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, at).xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float facing = dot(normalize(i.normal), normalize(i.view));
                float left;
                float3 c = ShardColor(normalize(i.place.xyz), i.place.w, facing, ToScreen(_Color.rgb), _Bright, _Seed, _BrokeAt, _Age, _Fire, left);
                clip(left);
                return float4(FromScreen(c), _Color.a * (1 - smoothstep(0.7, 1, _Age)));
            }
            ENDCG
        }
    }
}
