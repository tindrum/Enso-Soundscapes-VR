// Enso Soundscapes (Unity port) — the flaming ball that a volcano on the sun throws out, with a
// trail of fire behind it, and embers that fly up and fall back. SunVolcano.cs says where they are.
Shader "Enso/Fireball"
{
    Properties
    {
        _Now ("How far it has burned (0 to 1), seconds, meters flown, and length of the trail", Vector) = (0, 0, 0, 0)
        _Base ("Meters from the middle of the sun to the crater", Float) = 0.6
        _Size ("Radius in meters", Float) = 0.11
        _Seed ("Makes each one different", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+2" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Back ZWrite Off
        Blend SrcAlpha One, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "UnityCG.cginc"
            #include "OrbSurface.cginc"
            #include "HeadBubble.cginc"

            float4 _Now;
            float _Base, _Size, _Seed;

            struct appdata
            {
                float4 vertex : POSITION; // latitude and longitude on the ball, or the corner of an ember, and its number from 1
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 at : TEXCOORD0; // place on the ball, or in the ember, and how far back in the trail. Embers have -1 there
                float3 world : TEXCOORD1;
                float3 normal : TEXCOORD2;
                float light : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float _FlashesAllowed; // 0 while "Photosensitive safe" is checked: then the flames lick slowly. See Photosensitive.cs

            // Smooth noise, 0 to 1.
            float Noise(float3 p)
            {
                float3 c = floor(p), f = p - c;
                f = f * f * (3 - 2 * f);
                float sum = 0;
                for (int i = 0; i < 8; i++)
                {
                    float3 corner = float3(i % 2, (i / 2) % 2, i / 4);
                    float3 w = lerp(1 - f, f, corner);
                    sum += Hash3(c + corner + 30).x * w.x * w.y * w.z;
                }
                return sum;
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float number = v.vertex.z;
                if (number < 0.5)
                {
                    float3 ball = float3(cos(v.vertex.x) * cos(v.vertex.y), sin(v.vertex.x), cos(v.vertex.x) * sin(v.vertex.y));
                    float back = saturate(-ball.y); // 1 at the tip of the trail
                    float size = _Size * (0.45 + 0.75 * smoothstep(0, 0.35, _Now.x)) * (1 - 0.55 * smoothstep(0.6, 1, _Now.x));
                    float3 at = ball * size;
                    at.y -= back * back * (_Now.w + size);
                    float lick = Noise(float3(ball.xz * 3, ball.y * 2 + _Now.y * lerp(2, 7, _FlashesAllowed) + _Seed)) - 0.5;
                    at.xz *= (1 - 0.35 * back) * (1 + lick * (0.35 + 0.9 * back));
                    at.y += _Base + _Now.z;
                    o.normal = normalize(mul((float3x3)unity_ObjectToWorld, float3(ball.x, ball.y * (1 - back), ball.z) + 0.001));
                    o.world = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                    o.at = float4(ball, back);
                    o.light = 1 - smoothstep(0.55, 1, _Now.x);
                }
                else
                {
                    // Embers leave one after another, slow down as they rise, and fall back to the sun.
                    float3 h = Hash3(float3(number, _Seed + 3, 8)), g = Hash3(float3(number, _Seed + 17, 3));
                    float age = _Now.y - h.x * 0.5, life = 1 + 1.4 * h.y, turn = g.x * 6.2832;
                    float t = saturate(age / life);
                    float speed = 0.7 + 1.1 * h.z, wide = 0.12 + 0.38 * g.y;
                    float3 at = float3(cos(turn) * wide * age, _Base + speed * age - 0.75 * age * age, sin(turn) * wide * age);
                    float3 middle = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                    float3 toHead = normalize(_HeadBubble.xyz - middle), right = normalize(cross(float3(0, 1, 0.01), toHead)), up = cross(toHead, right);
                    float size = (0.004 + 0.008 * g.z) * step(0, age) * step(t, 0.999);
                    o.world = middle - (right * v.vertex.x - up * v.vertex.y) * size * 2;
                    o.normal = toHead;
                    o.at = float4(v.vertex.xy, t, -1);
                    o.light = (1 - t) * (0.7 + 0.3 * _FlashesAllowed * sin(_Now.y * 30 + number));
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float outside = OutsideBubble(i.world);
                if (i.at.w < -0.5)
                {
                    float far = dot(i.at.xy, i.at.xy);
                    float3 ember = lerp(float3(1, 0.85, 0.45), float3(1, 0.25, 0.04), i.at.z);
                    return float4(FromScreen(ember), saturate(1 - far) * saturate(1 - far) * i.light * outside);
                }
                float back = i.at.w;
                float3 p = float3(i.at.xyz * float3(2.6, 2.2, 2.6)) + float3(0, _Now.y * lerp(1, 5, _FlashesAllowed) + _Seed, 0);
                float flame = Noise(p) * 0.65 + Noise(p * 2.3) * 0.35;
                float hot = saturate(1.15 - back * 1.1 - _Now.x * 0.55 + (flame - 0.5) * 1.5);
                float3 color = lerp(float3(0.8, 0.09, 0.02), float3(1, 0.45, 0.06), smoothstep(0.1, 0.5, hot));
                color = lerp(color, float3(1, 0.92, 0.62), smoothstep(0.55, 0.95, hot));
                float facing = saturate(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world)));
                float alpha = smoothstep(0, 0.45, facing) * (1 - 0.95 * smoothstep(0.35, 1, back)) * saturate(0.35 + hot) * i.light;
                return float4(FromScreen(color), alpha * outside);
            }
            ENDCG
        }
    }
}
