// Enso Soundscapes (Unity port) — a sound orb: a round metal instrument with an artificial
// horizon in the middle and a ring of colored gels, one for each note, which you can see through.
// The core can turn see-through too. The gels have a material of their own. InstrumentBody.cs loads the shape, and VoiceOrb.cs says what lights up.
Shader "Enso/Instrument"
{
    Properties
    {
        _Color ("The instrument's color", Color) = (1,1,1,1)
        _Fill ("The volume, 0 to 1", Float) = 0.4
        _Glow ("How brightly the light in it burns", Float) = 0
        _White ("Flash of the core", Float) = 0
        _Ghost ("How see-through the core is", Float) = 0
        _Aim ("Core pointed at", Float) = 0
        _Bank ("How far the horizon banks for the octave, in radians, right positive", Float) = 0
        _Dim ("Muted", Float) = 0
        _Count ("Number of plates", Float) = 12
        _OldCount ("Number of plates before the switch", Float) = 12
        _Wave ("How far the new plates have spread, 0 to 1", Float) = 1
        _Hot ("Plate pointed at, or -1", Float) = -1
        _Split ("Where the white line is, in turns clockwise from the top", Float) = 0
        _SplitGlow ("How much wider the line is", Float) = 0
        _North ("Which way is up on its face", Vector) = (0,1,0,0)
        [HideInInspector] _Source ("Blend", Float) = 5
        [HideInInspector] _Depth ("Write depth", Float) = 1
        [HideInInspector] _Sides ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull [_Sides] ZWrite [_Depth]
        Blend [_Source] OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"

            float4 _Color;
            float _Fill, _Glow, _White, _Ghost, _Aim, _Bank, _Dim, _Count, _OldCount, _Wave, _Hot, _Split, _SplitGlow;
            float4 _North;
            float4 _Tints[12], _OldTints[12]; // for each plate: its note's color
            float4 _Notes[12]; // for each plate: x = how strongly the music's note sounds, y = 1 when you play it, then fading

            float _FlashesAllowed; // 0 while "Photosensitive safe" is checked. See Photosensitive.cs

            #include "Mirrored.cginc"
            #include "Instrument.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 part : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 eye : TEXCOORD2;
                float part : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.at = v.vertex.xyz;
                o.normal = v.normal;
                o.eye = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz;
                o.part = v.part.x;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 wx = UnityObjectToWorldDir(float3(1, 0, 0));
                float3 wy = UnityObjectToWorldDir(float3(0, 1, 0));
                float3 wz = UnityObjectToWorldDir(float3(0, 0, 1));
                float cover;
                float3 c = saturate(Instrument(i.at, normalize(i.normal), i.eye, wx, wy, wz, i.part, _Time.y, cover));
                return float4(c, i.part < 0.5 ? 1.0 - 0.85 * _Ghost : cover);
            }
            ENDCG
        }
    }
}
