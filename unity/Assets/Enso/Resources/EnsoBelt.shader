// Enso Soundscapes (Unity port) — the belt around a planet: field lines that dent
// where another planet comes too close, drift apart when it explodes, and return in lightning.
Shader "Enso/Belt"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Spin ("Turned, in radians", Float) = 0
        _Show ("How much is left, 0 to 1", Range(0, 1)) = 1
        _Reach ("How far it has grown from the middle, 0 to 1", Range(0, 1)) = 1
        _Zap ("Lightning, 0 to 1", Range(0, 1)) = 0
        _Release ("Drifted apart, 0 to 1", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "Belt.cginc"

            float4 _Color;
            float4 _Press[4], _Crush;
            float _Spin, _Show, _Reach, _Zap, _Release, _Clock;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 strand : TEXCOORD0; // along its field line (0 to 1), number of the line, strength
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 strand : TEXCOORD0; // and the dent in w
                float crushed : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float _FlashesAllowed; // see Photosensitive.cs
            float Tick() { return floor(frac(_Time.y / 60) * 60 * lerp(2, 18, _FlashesAllowed)); }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float dent;
                float3 at = BeltPlace(v.vertex.xyz, v.strand.x, v.strand.y, _Spin, _Press, _Crush, _Zap, Tick(), dent, o.crushed);
                at = BeltDrift(at, v.strand.x, v.strand.y, _Release, _Clock);
                o.pos = UnityObjectToClipPos(float4(at, 1));
                o.strand = float4(v.strand.xyz, dent);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 c = BeltColor(_Color, i.strand.z, i.strand.x, i.strand.y, i.strand.w, _Show, _Reach, _Zap, Tick());
                float hot = saturate(i.crushed * 1.5); // glowing where the energy beam presses
                c = float4(lerp(c.rgb, float3(1, 0.4, 0.08), hot * 0.85), saturate(c.a * (1 + hot)));
                return BeltFade(c, i.strand.x, i.strand.y, _Release, _Clock);
            }
            ENDCG
        }
    }
}
