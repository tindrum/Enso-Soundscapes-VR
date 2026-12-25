// Enso Soundscapes (Unity port) — the control panel as little blocks of itself, turning
// into energy that pours into Hatch 12, or shimmering back into place. PanelHatch.cs
// takes a picture of the panel for it. Everything moves here, in one draw call.
Shader "Enso/Panel Energy"
{
    Properties
    {
        _MainTex ("Picture of the panel", 2D) = "black" {}
        _Panel ("Panel width, height, and color where the picture is empty", Vector) = (1,1,0,0)
        _Plain ("Color where the picture is empty", Color) = (0.1,0.1,0.12,1)
        _Block ("Half the size of a block", Vector) = (0.01,0.01,0,0)
        _Hatch ("Hatch 12, in the world", Vector) = (0,0,0,0)
        _Head ("Your head, in the world", Vector) = (0,1.6,0,0)
        _Far ("0 beside the hatch, 1 far from it", Float) = 0
        _Flight ("Seconds a spark takes to the hatch", Float) = 0.75
        _Age ("Seconds since it began", Float) = 0
        _Rez ("0 leaves, 1 comes back", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "PanelEnergy.cginc"

            sampler2D _MainTex;
            float4 _Panel, _Plain, _Block, _Hatch, _Head;
            float _Far, _Flight, _Age, _Rez;

            // Thin things keep some width from far away, or they would flicker between pixels.
            float Thick(float meters, float3 at) { return max(meters, 0.0022 * distance(_WorldSpaceCameraPos, at)); }

            struct appdata
            {
                float4 vertex : POSITION;     // a block's middle on the panel, and its place in the order, 0 to 1
                float4 corner : TEXCOORD0;    // which corner, -1 or 1 each way; a random number; and 1 for a bolt
                UNITY_VERTEX_INPUT_INSTANCE_ID // (a bolt has its number as the order, and its x corner runs along it)
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;        // on the picture, and on the block
                float4 look : TEXCOORD1;      // energy color, and how much of it
                float2 shape : TEXCOORD2;     // 0 a solid block to 1 a soft spark, and brightness
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float2 cell = v.vertex.xy, corner = v.corner.xy;
                float order = v.vertex.z, random = v.corner.z;
                float2 on = cell / _Panel.xy + 0.5;
                float3 at;
                o.uv = float4(on + corner * _Block.xy / _Panel.xy, corner);
                if (v.corner.w > 0.5)
                {
                    float along = corner.x * 0.5 + 0.5, light = EnergyBoltLight(order, _Age, _Flight + 0.8 * _Far) * (1 - _Rez);
                    float3 from = mul(unity_ObjectToWorld, float4(cell, 0, 1)).xyz;
                    at = EnergyBolt(from, _Hatch.xyz, _Head.xyz, along, order, _Age, _Far);
                    float3 way = EnergyBolt(from, _Hatch.xyz, _Head.xyz, along + 0.04, order, _Age, _Far) - at;
                    float3 side = normalize(cross(way + float3(0, -1e-4, 0), _WorldSpaceCameraPos - at) + 1e-6);
                    at += side * corner.y * Thick(0.006, at) * step(0.01, light);
                    o.uv.zw = float2(0, corner.y);
                    o.look = float4(EnergyColor(along, 0.7), 1);
                    o.shape = float2(1, light);
                }
                else if (_Rez > 0.5)
                {
                    float diagonal = (on.x + on.y) * 0.5;
                    float size = EnergyRezSize(order, diagonal, _Age);
                    at = mul(unity_ObjectToWorld, float4(cell + corner * _Block.xy * size * 1.01, 0, 1)).xyz;
                    o.look = float4(EnergyColor(0, random), EnergyRezHeat(order, diagonal, _Age));
                    o.shape = float2(0, 1);
                }
                else
                {
                    float gone = EnergyDerez(order, _Age), pull = EnergyPull(order, on.y, random, _Age, _Flight, _Far);
                    float2 stray = float2(EnergyRandom(random * 91), EnergyRandom(random * 47)) - 0.5;
                    float3 from = mul(unity_ObjectToWorld, float4(cell + stray * 0.03 * gone, -(0.02 + 0.07 * random) * gone, 1)).xyz;
                    float3 middle = EnergyPath(from, _Hatch.xyz, _Head.xyz, pull, random, _Far);
                    // A block lies flat on the panel. A spark faces you, stretched along the way it goes.
                    float3 flat = mul((float3x3)unity_ObjectToWorld, float3(corner * _Block.xy * lerp(1.01, 0.4, gone), 0));
                    float3 way = EnergyPath(from, _Hatch.xyz, _Head.xyz, pull + 0.03, random, _Far) - middle;
                    float speed = length(way);
                    float3 toward = _WorldSpaceCameraPos - middle;
                    float3 side = normalize(cross(way, toward) + 1e-6);
                    float wide = Thick(0.004, middle);
                    float3 streak = way / max(speed, 1e-5) * corner.y * clamp(speed * 0.7, Thick(0.005, middle), lerp(0.07, 0.2 * saturate(length(toward) * 0.5), _Far)) + side * corner.x * wide;
                    at = middle + lerp(flat, streak, smoothstep(0, 0.12, pull)) * step(pull, 0.999);
                    o.look = float4(EnergyColor(pull, random), gone);
                    o.shape = float2(gone, lerp(1, sqrt(0.004 / wide), gone)); // wider but dimmer, or a far stream is a white blob
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(at, 1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 picture = tex2D(_MainTex, i.uv.xy);
                float3 c = lerp(_Plain.rgb, picture.rgb, picture.a);
                float spark = saturate(1 - dot(i.uv.zw, i.uv.zw));
                float solid = lerp(1, spark * spark, i.shape.x) * i.shape.y;
                // White-hot in the middle, and partly see-through, so that sparks add up to light.
                float3 hot = lerp(i.look.rgb, 1, 0.5 * spark * i.shape.x);
                c = lerp(c, hot * hot, i.look.a);
                return float4(c * solid, solid * lerp(1, 0.4, i.look.a * i.shape.x));
            }
            ENDCG
        }
    }
}
