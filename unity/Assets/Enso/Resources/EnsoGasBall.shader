// Enso Soundscapes (Unity port) — a see-through ball of glowing gas with a mottled skin:
// the faint sun in the middle of the rings, and the shroud of energy around Planet X.
// The mottling is Worley noise: each point is as bright as it is far from the nearest of
// many slowly wandering centers. For each pixel it also measures how much of the ball you
// look through, and leaves out the part inside the bubble around your head.
Shader "Enso/Gas Ball"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.5, 0.12, 1)
        _Radius ("Radius in meters", Float) = 0.45
        _Gas ("Strength of the gas, looking through the middle", Range(0, 1)) = 0.035
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Side that is left out", Float) = 2
        _Skin ("Strength of the skin, seen face-on", Range(0, 1)) = 0.006
        _Mottle ("Strength of the mottling", Range(0, 1)) = 0.05
        _Cells ("Cells per radius: more are smaller", Float) = 1.4
        _Pace ("How fast the cells wander", Float) = 0.1
        _Flow ("How fast they stream away from the sun, in cells per second", Float) = 0
        _Arrive ("Glow where the energy arrives", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        // The near side is drawn from outside, and the far side from inside, so each pixel is drawn once.
        Cull [_Cull] ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "OrbSurface.cginc"
            #include "HeadBubble.cginc"

            float4 _Color;
            float4 _ToSun; // in the world
            float _Radius, _Gas, _Skin, _Mottle, _Cells, _Pace, _Flow, _Arrive, _Clock;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // Where a ray enters and leaves a ball, as distances from the eye. Both are 0 if it misses.
            float2 Through(float3 eye, float3 dir, float3 middle, float radius)
            {
                float3 from = eye - middle;
                float b = dot(from, dir), root = b * b - dot(from, from) + radius * radius;
                if (root <= 0) return 0;
                root = sqrt(root);
                return max(float2(-b - root, -b + root), 0);
            }

            // What the skin adds where the ray crosses it: more when it is seen edge-on.
            float Skin(float3 eye, float3 dir, float3 middle, float at)
            {
                if (at <= 0) return 0;
                float3 world = eye + dir * at;
                float facing = abs(dot(dir, world - middle)) / _Radius;
                return _Skin / max(facing, 0.12) * OutsideBubble(world);
            }

            // Worley noise: the distance to the nearest center, about 0 to 1.
            float Worley(float3 p)
            {
                float3 cell = floor(p);
                float nearest = 10;
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                        for (int z = -1; z <= 1; z++)
                        {
                            float3 c = cell + float3(x, y, z), h = Hash3(c + 40);
                            float3 d = c + 0.5 + 0.45 * sin(h * 6.2832 + _Clock * _Pace * (0.6 + 0.8 * h.yzx)) - p;
                            nearest = min(nearest, dot(d, d));
                        }
                return sqrt(nearest);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos, dir = normalize(i.world - eye);
                float3 middle = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                float2 sun = Through(eye, dir, middle, _Radius);
                float seen = sun.y - sun.x;
                clip(seen - 1e-5);
                float2 bubble = Through(eye, dir, _HeadBubble.xyz, _HeadBubble.w);
                seen -= max(0, min(sun.y, bubble.y) - max(sun.x, bubble.x));
                float clear = pow(1 - _Gas, seen / (2 * _Radius));

                // The mottling is on the near side, or on the far side where the near one is behind you or in the bubble.
                float3 front = eye + dir * sun.x, back = eye + dir * sun.y;
                float3 world = sun.x > 0 && OutsideBubble(front) > 0.5 ? front : back;
                float3 place = (world - middle) / _Radius;
                float spot = Worley(place * _Cells + _ToSun.xyz * _Clock * _Flow);
                float veins = smoothstep(0.25, 0.95, spot);
                float arrive = _Arrive * pow(saturate(dot(place, _ToSun.xyz)), 6);
                clear *= 1 - saturate((_Mottle * veins * veins + arrive * (0.3 + veins)) * OutsideBubble(world));

                clear *= 1 - saturate(Skin(eye, dir, middle, sun.x) + Skin(eye, dir, middle, sun.y));
                float3 color = lerp(ToScreen(_Color.rgb), float3(1, 0.8, 0.4), saturate(veins * 0.35 + arrive));
                return float4(FromScreen(color), (1 - clear) * _Color.a);
            }
            ENDCG
        }
    }
}
