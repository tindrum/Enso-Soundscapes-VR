// Enso Soundscapes (Unity port) — the blue barrier that the monolith comes and goes in. What
// happens when is in Monolith.cginc. With _Shield on, it is only the squares around where you shoot the monolith. The far sides are drawn first, so that they show through the gaps.
Shader "Enso/Monolith Barrier"
{
    Properties
    {
        _Size ("Width, height and depth, meters", Vector) = (1.46, 3.28, 0.36, 0)
        _Age ("Seconds since it started", Float) = 0
        _Leaving ("1 if the monolith is going away", Float) = 0
        _Heat ("Color: 0 blue, 1 yellow, 2 red", Range(0, 2)) = 0
        _Inside ("1 if you are inside the monolith", Float) = 0
        [Toggle] _Shield ("1 for the squares around a hit", Float) = 0
        _Clock ("Seconds, for what never stands still", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-10" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        ZWrite Off
        Offset -1, -1
        Blend One OneMinusSrcAlpha

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Monolith.cginc"

        float _Age, _Leaving, _Heat, _Clock, _Inside, _Shield;

        struct appdata
        {
            float4 vertex : POSITION; // a cube 1 across
            float3 normal : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct v2f
        {
            float4 pos : SV_POSITION;
            float3 place : TEXCOORD0; // on the full-size monolith, meters from its middle
            float3 normal : TEXCOORD1;
            float3 view : TEXCOORD2;
            float3 face : TEXCOORD3; // which way the face points on the monolith itself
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
            o.normal = UnityObjectToWorldNormal(v.normal);
            o.face = v.normal;
            o.view = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
            return o;
        }

        float4 frag(v2f i) : SV_Target
        {
            Spot s;
            s.v = normalize(i.view);
            s.n = normalize(i.normal);
            s.across = normalize(mul((float3x3)unity_ObjectToWorld, abs(i.face.x) > 0.5 ? float3(0, 0, 1) : float3(1, 0, 0)));
            s.up = normalize(mul((float3x3)unity_ObjectToWorld, abs(i.face.y) > 0.5 ? float3(0, 0, 1) : float3(0, 1, 0)));
            float3 u = (i.place / _Size.xyz + 0.5) * UNITS;
            if (_Shield > 0.5) return dot(s.n, s.v) < 0 ? 0 : Shield(u, i.face, _Clock, s);
            float3 solid = MonolithColor(i.place, s.n, s.v);
            if (dot(s.n, s.v) < 0) s.n = -s.n; // the far sides, and all of them from inside
            return Barrier(u, i.face, solid, _Age, _Leaving, _Heat, _Clock, _Inside, s);
        }
        ENDCG

        Pass
        {
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            ENDCG
        }
        Pass
        {
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            ENDCG
        }
    }
}
