// Enso Soundscapes (Unity port) — a volcano that bulges out of the sun: a round patch of
// its surface, raised by z = H * exp(-r²/σm²) - C * exp(-r²/σc²). SunVolcano.cs sends H and C for each moment.
Shader "Enso/Volcano"
{
    Properties
    {
        _Shape ("Radius of the sun, width of the mountain, width of the crater", Vector) = (0.5, 0.19, 0.075, 0)
        _Now ("H, C, heat, and seconds since it began", Vector) = (0, 0, 0, 0)
        _Most ("The most that H gets to", Float) = 0.26
        _Seed ("Makes each one different", Float) = 0
    }
    SubShader
    {
        // It hides its own far side, so it writes depth. Its rim is see-through, to melt into the sun.
        Tags { "Queue" = "Transparent+1" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite On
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

            float4 _Shape, _Now;
            float _Most, _Seed;

            struct appdata
            {
                float4 vertex : POSITION; // how far from the middle (0 to 1), and the angle
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 at : TEXCOORD0; // meters from the middle, to the side and forward, how far that is, and how high
                float3 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Raised(float far)
            {
                return _Now.x * exp(-far * far / (_Shape.y * _Shape.y)) - _Now.y * exp(-far * far / (_Shape.z * _Shape.z));
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float far = v.vertex.x * _Shape.y * 2.2, z = Raised(far);
                float2 way = float2(cos(v.vertex.y), sin(v.vertex.y));
                // Ridges run down the slopes.
                z *= 1 + 0.10 * sin(v.vertex.y * 7 + _Seed) * smoothstep(0, _Shape.y * 0.5, far) + 0.06 * sin(v.vertex.y * 17 + _Seed * 3) * smoothstep(0, _Shape.y * 0.5, far);
                float bend = far / _Shape.x; // along the ball
                float3 up = float3(way.x * sin(bend), cos(bend), way.y * sin(bend));
                float4 at = float4(up * (_Shape.x * 1.005 + z), 1);
                o.world = mul(unity_ObjectToWorld, at).xyz;
                o.pos = UnityObjectToClipPos(at);
                o.at = float4(way * far, far, z);
                return o;
            }

            // How far a place is from the nearest seam between two cells: the glowing cracks.
            float Seam(float2 p)
            {
                float2 cell = floor(p);
                float nearest = 10, second = 10;
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                    {
                        float2 c = cell + float2(x, y);
                        float2 d = c + 0.5 + 0.42 * (Hash3(float3(c + 60, _Seed + 9)).xy * 2 - 1) - p;
                        float far = dot(d, d);
                        if (far < nearest) { second = nearest; nearest = far; } else if (far < second) second = far;
                    }
                return sqrt(second) - sqrt(nearest);
            }

            float4 frag(v2f i) : SV_Target
            {
                float far = i.at.z, grown = saturate(_Now.x / _Most), heat = _Now.z;
                // Lava runs down: the cells are drawn out along the slope, and slide outward.
                float around = atan2(i.at.y, i.at.x) / 6.2832 * 11;
                float seam = Seam(float2(abs(around) * 1.6, far * 26 - _Now.w * 0.9));
                float crack = 1 - smoothstep(0.02, 0.3, seam);
                float inside = 1 - smoothstep(_Shape.z * 0.7, _Shape.z * 1.25, far); // the crater
                float open = saturate(_Now.y / max(_Now.x, 0.01) * 1.6);
                float high = saturate(i.at.w / _Most);

                float3 color = lerp(float3(0.20, 0.045, 0.015), float3(0.55, 0.16, 0.03), high);     // crust
                color = lerp(color, float3(1, 0.45, 0.06), crack * (0.45 + 0.55 * heat));            // cracks
                float rim = exp(-pow((far - _Shape.z * 1.15) / (_Shape.z * 0.35), 2)) * open;
                color = lerp(color, float3(1, 0.62, 0.16), rim * 0.7);
                float pool = 0.75 + 0.25 * sin(_Now.w * 9 + i.at.x * 60) * sin(_Now.w * 7 + i.at.y * 60);
                color = lerp(color, lerp(float3(1, 0.4, 0.05), float3(1, 0.93, 0.6), heat * pool), inside * max(open, 0.35 * heat));
                // The foot takes the sun's own color, and thins out.
                float foot = smoothstep(_Shape.y * 1.7, _Shape.y * 0.8, far);
                color = lerp(float3(1, 0.5, 0.12), color, foot);
                float alpha = smoothstep(_Shape.y * 2.1, _Shape.y * 1.0, far) * saturate(grown * 2.5) * OutsideBubble(i.world);
                clip(alpha - 0.004);
                return float4(FromScreen(color), alpha);
            }
            ENDCG
        }
    }
}
