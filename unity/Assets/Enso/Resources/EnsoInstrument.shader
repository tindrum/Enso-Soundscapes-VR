// Enso Soundscapes (Unity port) — a sound orb: a round metal instrument with a ball of
// light in the middle and a ring of anodized plates, one for each note. Solid, so
// it hides what is behind it, except that the core can turn see-through. InstrumentBody.cs loads the shape, and VoiceOrb.cs says what lights up.
Shader "Enso/Instrument"
{
    Properties
    {
        _Color ("The instrument's color", Color) = (1,1,1,1)
        _Fill ("How full the core is, 0 to 1", Float) = 0.4
        _Glow ("How brightly the light in it burns", Float) = 0
        _White ("Flash of the core", Float) = 0
        _Ghost ("How see-through the core is", Float) = 0
        _Aim ("Core pointed at", Float) = 0
        _Roll ("How far the core has rolled, in turns", Float) = 0
        _Rolling ("How clearly the roll shows", Float) = 0
        _Dim ("Muted", Float) = 0
        _Count ("Number of plates", Float) = 12
        _OldCount ("Number of plates before the switch", Float) = 12
        _Wave ("How far the new plates have spread, 0 to 1", Float) = 1
        _Hot ("Plate pointed at, or -1", Float) = -1
        _Split ("Where the white line is, in turns clockwise from the top", Float) = 0
        _SplitGlow ("How much wider the line is", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Back ZWrite On
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"

            float4 _Color;
            float _Fill, _Glow, _White, _Ghost, _Aim, _Roll, _Rolling, _Dim, _Count, _OldCount, _Wave, _Hot, _Split, _SplitGlow;
            float4 _Tints[12], _OldTints[12]; // for each plate: its note's color
            float4 _Notes[12]; // for each plate: x = how strongly the music's note sounds, y = 1 when you play it, then fading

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
                return float4(saturate(Instrument(i.at, normalize(i.normal), i.eye, wx, wy, wz, i.part, _Time.y)), i.part < 0.5 ? 1.0 - 0.85 * _Ghost : 1.0);
            }
            ENDCG
        }
    }
}
