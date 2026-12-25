// Enso Soundscapes (Unity port) — the halo around a sound orb: a ball of pearly
// haze with the orb's core inside. It is divided like a clock face into as many
// regions as there are notes to play, each tinted by its note's pitch. A white line
// marks where the octave starts over.
//
// The haze has real depth, worked out exactly rather than by stepping through it:
// it is thicker where you look through more of it, and its swirls lie on three
// shells, one inside the other, which slide past each other as you move.
Shader "Enso/Pearl Halo"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Strength ("How dense the haze is", Float) = 1
        _Core ("Size of the core compared with the halo", Float) = 0.55
        _Count ("Number of regions", Float) = 12
        _Hot ("Region pointed at, or -1", Float) = -1
        _Tinted ("How strongly the notes' colors show", Float) = 0
        _Split ("Where the white line is, in turns clockwise from the top", Float) = 0
        _SplitGlow ("How much brighter the line is", Float) = 0
        _White ("Flash toward white", Float) = 0
        _Facing ("From your head to the orb", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "DisableBatching" = "True" }
        Cull Back ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Color, _Facing;
            float _Strength, _Core, _Count, _Hot, _Split, _SplitGlow, _White;
            float _Tinted; // how much of a region's color comes from its note
            float4 _Tints[12]; // for each region: its note's color
            float4 _Notes[12]; // for each region: x = how strongly the music's note sounds, y = 1 when you play it, then fading

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 eye : TEXCOORD0; // from the orb's center, in halo radiuses
                float3 at : TEXCOORD1;  // the same, for this point on the surface
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 center = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                float radius = 0.5 * length(mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0)));
                o.eye = (_WorldSpaceCameraPos - center) / radius;
                o.at = (mul(unity_ObjectToWorld, v.vertex).xyz - center) / radius;
                return o;
            }

            #include "PearlHalo.cginc"

            float4 frag(v2f i) : SV_Target
            {
                return PearlHalo(i.eye, normalize(i.at - i.eye), normalize(_Facing.xyz), _Time.y);
            }
            ENDCG
        }
    }
}
