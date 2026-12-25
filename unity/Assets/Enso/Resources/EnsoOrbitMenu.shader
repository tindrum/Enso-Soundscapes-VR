// Enso Soundscapes (Unity port) — the round menu around a tempo orb. See OrbitMenu.cs.
Shader "Enso/Orbit Menu"
{
    Properties
    {
        _Color ("Color of the ring", Color) = (1,1,1,1)
        _Shape ("Hole, radius, slices, shown", Vector) = (0.1, 0.3, 4, 1)
        _Size ("Smaller while it appears", Float) = 1
        _Extent ("Half the width of what is drawn, in meters", Float) = 1
        _Clock ("Seconds", Float) = 0
        _Drawn ("How far it is drawn into the black hole", Range(0, 1)) = 0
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
            #pragma target 3.0
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "OrbitMenu.cginc"

            float4 _Color, _Shape;
            float _Size, _Extent, _Clock, _Drawn;
            float _Reach[8], _Lit[8], _Able[8];

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 at : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.at = v.vertex.xy * _Extent;
                o.pos = UnityObjectToClipPos(float4(o.at * _Size, 0, 1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float stretch;
                float2 at = MenuDrawnIn(i.at, _Shape.y, _Drawn, stretch);
                float px = max(length(fwidth(i.at)) * 0.7, 0.00001) * min(stretch, 6);
                float4 c = MenuColor(at, px, _Color.rgb, _Shape, _Reach, _Lit, _Able, _Clock);
                if (_Drawn > 0) c *= saturate(length(i.at) / _Shape.x); // darker and fainter on the way down
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = GammaToLinearSpace(c.rgb);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
