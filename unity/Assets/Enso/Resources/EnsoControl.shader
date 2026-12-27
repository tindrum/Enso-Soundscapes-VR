// Enso Soundscapes (Unity port) — the octave dial, the volume slider and the covered switch on the sides of a
// sound orb. The see-through cover and the glow have a material of their own. OrbControls.cs moves the parts.
Shader "Enso/Control"
{
    Properties
    {
        _Color ("The instrument's color", Color) = (1,1,1,1)
        _Tip ("How brightly the tip of the switch and the slider's panel glow", Float) = 0
        _Lit ("Pointed at", Float) = 0
        [HideInInspector] _Behind ("Blend with what is behind", Float) = 0
        [HideInInspector] _Depth ("Write depth", Float) = 1
        [HideInInspector] _Sides ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull [_Sides] ZWrite [_Depth]
        Blend One [_Behind]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"

            float4 _Color;
            float _Tip, _Lit;

            #include "Mirrored.cginc"
            #include "Control.cginc"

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
                float3 view : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 part : TEXCOORD2; // and which side of the orb it is on: 1 for the right
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.view = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz - v.vertex.xyz;
                o.normal = v.normal;
                o.part = float2(v.part.x, step(0, v.vertex.x));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 wx = UnityObjectToWorldDir(float3(1, 0, 0));
                float3 wy = UnityObjectToWorldDir(float3(0, 1, 0));
                float3 wz = UnityObjectToWorldDir(float3(0, 0, 1));
                return saturate(Control(normalize(i.normal), normalize(i.view), wx, wy, wz, i.part.x, _Color.rgb, _Tip, i.part.y, _Lit));
            }
            ENDCG
        }
    }
}
