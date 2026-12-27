// Enso Soundscapes (Unity port) — everything in the bedroom beyond the monolith: walls, floor, furniture.
// Each material in Resources/EnsoBedroom/Materials uses this with its own color and pictures.
// It is drawn after the moon, over the depth that EnsoBedroomMask clears for it.
Shader "Enso/Bedroom"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Picture", 2D) = "white" {}
        [NoScaleOffset] [Normal] _BumpMap ("Relief (normal map, same tiling as the picture)", 2D) = "bump" {}
        _BumpScale ("Relief strength", Range(0, 3)) = 1
        _Gloss ("Gloss", Range(0, 1)) = 0.2
        _Metal ("Metal", Range(0, 1)) = 0
        [Enum(Off,0,Front,1,Back,2)] _Sides ("Hidden side", Float) = 2
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+320" "IgnoreProjector" = "True" "RenderType" = "Opaque" }
        Cull [_Sides]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "Bedroom.cginc"

            sampler2D _MainTex, _BumpMap;
            float4 _MainTex_ST;
            float4 _Color;
            float _BumpScale, _Gloss, _Metal;
            float _EnsoRoomWhite; // 1 while the white light still fills the room

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float4 light : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 uv : TEXCOORD0; // z: how much light gets here
                float3 normal : TEXCOORD1;
                float3 place : TEXCOORD2;
                float3 view : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = float3(TRANSFORM_TEX(v.uv, _MainTex), v.light.r);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.place = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.view = _WorldSpaceCameraPos - o.place;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 bump = UnpackNormal(tex2D(_BumpMap, i.uv.xy));
                bump.xy *= _BumpScale;
                float3 n = RoomBumps(normalize(i.normal), ddx(i.place), ddy(i.place), ddx(i.uv.xy), ddy(i.uv.xy), bump);
                float3 c = RoomColor(tex2D(_MainTex, i.uv.xy).rgb * _Color.rgb, n, normalize(i.view), i.uv.z, _Gloss, _Metal);
                return float4(lerp(saturate(c), 1, _EnsoRoomWhite), 1);
            }
            ENDCG
        }
    }
}
