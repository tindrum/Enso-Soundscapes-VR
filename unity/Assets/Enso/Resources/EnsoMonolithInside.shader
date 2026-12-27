// Enso Soundscapes (Unity port) — the inside of the monolith: almost black, with only bright things
// showing through. It is the same box, seen from within. Drawn over everything else, except for the green dome of
// its hatch (see HatchDome.cs). It works without a copy of the screen, which would be slow on the headset.
Shader "Enso/Monolith Inside"
{
    Properties
    {
        _Size ("Width, height and depth, meters", Vector) = (1.46, 3.28, 0.36, 0)
        _Dark ("How dark it is, 0 to 1", Range(0, 1)) = 1
        _Swallows ("Light it swallows: anything dimmer is gone", Range(0, 1)) = 0.4
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+900" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Front
        ZWrite Off
        ColorMask RGB

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Monolith.cginc"

        float _Dark, _Swallows;

        struct appdata
        {
            float4 vertex : POSITION; // a cube 1 across
            float3 normal : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct v2f
        {
            float4 pos : SV_POSITION;
            float3 place : TEXCOORD0; // meters from its middle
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
            o.place = v.vertex.xyz * _Size.xyz;
            o.normal = -UnityObjectToWorldNormal(v.normal); // toward you
            o.view = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
            return o;
        }

        float4 swallow(v2f i) : SV_Target { return float4(_Swallows.xxx * _Dark, 0); }
        float4 wall(v2f i) : SV_Target { return float4(MonolithColor(i.place, normalize(i.normal), normalize(i.view)) * _Dark, 0); }
        ENDCG

        Pass // takes the same amount of light away everywhere
        {
            BlendOp RevSub
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment swallow
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            ENDCG
        }
        Pass // the faint shine of the walls, where nothing brighter is left
        {
            BlendOp Max
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment wall
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            ENDCG
        }
    }
}
