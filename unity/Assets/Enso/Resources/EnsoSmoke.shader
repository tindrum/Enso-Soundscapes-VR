// Enso Soundscapes (Unity port) — the smoke that a fireball from the sun leaves behind. There is no wind and nothing
// falls here: each puff stays where the ball was, widens, and thins out to nothing. SunVolcano.cs says when.
Shader "Enso/Smoke"
{
    Properties
    {
        _Now ("Seconds since the fireball left, and meters from the middle of the sun to its surface", Vector) = (0, 0.5, 0, 0)
        _Flight ("How far the ball flies, how much it slows down, for how many seconds, and how long a puff lasts", Vector) = (4.4, 2.6, 5.5, 5)
        _Ball ("Radius of the ball in meters, and the part of it that is left at the end", Vector) = (0.11, 0.25, 0, 0)
        _Seed ("Makes each one different", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+2" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off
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
            #include "Fire.cginc"

            float4 _Now, _Flight;
            float _Seed;

            struct appdata
            {
                float4 vertex : POSITION; // corner of a puff, and how far along the trail it is, 0 to 1
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 at : TEXCOORD0;    // place in the puff, its number, and how old it is: 0 to 1
                float3 world : TEXCOORD1;
                float2 look : TEXCOORD2;  // how thick it is, and how much it still glows
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float along = v.vertex.z;
                // When the ball was there: Way() in SunVolcano.cs, the other way round.
                float born = -log(1 - along * (1 - exp(-_Flight.y))) / _Flight.y;
                float age = _Now.x - born * _Flight.z, old = saturate(age / _Flight.w);
                float first = BallSize(born), size = first * 0.9 + 0.05 + (first * 1.6 + 0.07) * (1 - exp(-3 * old));
                float3 h = Hash3(float3(along * 211, _Seed + 5, 2)) - 0.5;
                float3 at = float3(h.x * 0.5 * size, _Now.y + _Flight.x * along, h.z * 0.5 * size);
                float3 middle = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                float3 toHead = normalize(_HeadBubble.xyz - middle), right = normalize(cross(float3(0, 1, 0.01), toHead)), up = cross(toHead, right);
                o.world = middle - (right * v.vertex.x - up * v.vertex.y) * size * step(0, age) * step(old, 0.999);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.at = float4(v.vertex.xy, along, old);
                float thin = 1 - old;
                o.look = float2(0.55 * saturate(age * 5) * thin * thin, exp(-age * 2.2));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float far = dot(i.at.xy, i.at.xy);
                float cloud = Noise(float3(i.at.xy * 1.7 + _Seed, i.at.z * 97));
                float soft = saturate(1 - far) * saturate(1 - far);
                float thick = soft * smoothstep(0.15 + 0.35 * i.at.w, 0.75 + 0.2 * i.at.w, cloud + 0.35 * soft); // it wears away from its thin places
                float3 gray = lerp(float3(0.30, 0.28, 0.28), float3(0.56, 0.54, 0.53), cloud);
                float3 color = lerp(gray, float3(1, 0.42, 0.1), i.look.y * 0.75);
                return float4(FromScreen(color), thick * i.look.x * OutsideBubble(i.world));
            }
            ENDCG
        }
    }
}
