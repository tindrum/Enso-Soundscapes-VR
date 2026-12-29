// Enso Soundscapes (Unity port) — the light show's flags: planes above and below you, with rows of jagged
// edges like the flag of Nepal over and over. Your two eyes get slightly different colors, which makes
// ones that no screen can show: they shimmer like silk.
Shader "Enso/Stargate Flags"
{
    Properties
    {
        [NoScaleOffset] _Palette ("Colors", 2D) = "white" {}
        _Nearest ("Meters to the nearest plane", Float) = 3.5
        _Gap ("Meters between planes", Float) = 0.5
        _Far ("Meters to where things appear", Float) = 110
        _Pennant ("Length of one flag, meters", Float) = 11
        _Row ("Width of a row of flags, meters", Float) = 8
        _Band ("Width of one band of color, meters", Float) = 0.95
        _Shimmer ("Difference between your eyes, in colors", Range(0, 1)) = 0.45
        _Bright ("Brightness", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Overlay-80" "IgnoreProjector" = "True" "RenderType" = "Opaque" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex AllAround
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "Stargate.cginc"

            float _Pennant, _Row, _Band, _Shimmer, _Bright;

            float4 Flags(Spot s, float plane, float eye)
            {
                float side = saturate(1.35 - abs(s.across) / 24);
                if (side * s.dark <= 0) return 0; // too far away to see
                float along = (s.along + _Travel * (1 + 0.2 * plane)) / _Pennant + plane * 0.37;
                float x = s.across + (plane - 1) * _Row * 0.2, row = floor(x / _Row + 0.5);
                float out_ = abs(x - row * _Row) / (_Row / 2); // 0 on the pole in the middle of a row, 1 at its edge
                along += row * 0.5;
                // Two pennants, one above the other: each starts wide and narrows to a point.
                float place = frac(along);
                float edge = place < 0.55 ? 1 - place / 0.55 : 0.82 * (1 - (place - 0.55) / 0.45);
                float inside = edge - out_;
                float ripple = 0.05 * sin(along * 6.2832 + _Travel * 0.21);
                float band = (inside + ripple) * (_Row / 2) / _Band - _Travel * 0.055;
                float number = floor(band), f = band - number;
                float soft = clamp((s.wide * _Row / _Pennant + s.high) / _Band, 0.02, 0.5);
                float strip = smoothstep(0, soft, f) * smoothstep(0, soft, 0.74 - f);
                strip = lerp(strip, 0.62, smoothstep(0.2, 0.5, soft));
                float3 color = Paint(4, number + plane * 3 + row + eye * _Shimmer * (0.6 + 0.4 * plane));
                color = lerp(color, 1, 0.5 * smoothstep(0.12, 0, abs(f - 0.37)));
                float rim = inside * (_Row / 2), width = max(0.09, s.high + s.wide * _Row / _Pennant); // a bright edge around each flag
                float glow = 0.35 / (0.35 + abs(rim));
                float lit = inside > 0 ? 1 : 0.1; // and little light outside it
                float line_ = saturate(1.2 - abs(rim) / width) + glow * glow * glow * 0.4;
                color = lerp(color, float3(1, 1, 1), saturate(line_) * 0.75);
                return float4(color, saturate(max(strip * lit, line_)) * side * s.dark);
            }

            float4 Plane(float3 from, float3 look, int plane, float eye, out Things things)
            {
                Spot s = Meet(from, look, _Nearest + _Gap * plane);
                things = Dropped(s, plane);
                Water water = Ripples(s, plane);
                return Rippled(Flags(s, plane, eye), water, s.dark);
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 look = normalize(i.look).yxz, from = EyeInShow().yxz; // the planes lie flat here
                float eye = Eye();
                Things onBack, onMiddle, onFront;
                float4 back = Plane(from, look, 2, eye, onBack), middle = Plane(from, look, 1, -eye, onMiddle), front = Plane(from, look, 0, eye, onFront);
                float3 c = Over(back.rgb * back.a, onBack);
                c = Over(LinearLight(c, float4(middle.rgb, middle.a * 0.8)), onMiddle);
                c = Over(PinLight(c, float4(front.rgb, front.a * 0.85)), onFront);
                return float4(ForScreen(Softened(c) * _Bright, i.pos.xy), 1);
            }
            ENDCG
        }
    }
}
