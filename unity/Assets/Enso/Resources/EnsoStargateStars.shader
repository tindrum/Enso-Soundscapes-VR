// Enso Soundscapes (Unity port) — the light show's stars, evenly spread all around you and at every
// distance. The ones that come closer are bluer, and the ones that go away are redder.
Shader "Enso/Stargate Stars"
{
    Properties
    {
        _Size ("Radius of a star, meters", Float) = 0.035
        _Smallest ("How small it can look, radians", Float) = 0.0014
        _Drift ("Meters per second that stars come closer or go away", Float) = 0.5
        _Bright ("Brightness", Range(0, 4)) = 2.2
        [HideInInspector] _Shown ("0 to 1", Float) = 1
        [HideInInspector] _Grown ("How far they have spread: 1 at first", Float) = 1
        [HideInInspector] _Clock ("Seconds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Overlay-70" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend One One, Zero One
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "Stargate.cginc"

            float _Size, _Smallest, _Drift, _Bright, _Shown, _Grown, _Clock;

            struct star
            {
                float4 vertex : POSITION;   // meters from the middle
                float3 corner : TEXCOORD0;  // of its square, -1 or 1 each way, and its number from 0 to 1
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct point_
            {
                float4 pos : SV_POSITION;
                float2 corner : TEXCOORD0;
                float3 color : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            point_ vert(star v)
            {
                point_ o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(point_, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 h = Hash3(float3(v.corner.z * 977 + 1, v.corner.z * 313 + 5, 7));
                float moving = h.x * h.x * h.x * (h.y < 0.5 ? -1 : 1); // most hardly move
                float away = length(v.vertex.xyz);
                float3 at = v.vertex.xyz * _Grown + v.vertex.xyz / away * moving * _Drift * _Clock * 3;
                float3 world = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                float3 toYou = _WorldSpaceCameraPos - world;
                float far = length(toYou);
                toYou /= max(far, 1e-3);
                float3 right = normalize(cross(float3(0, 1, 0.001), toYou)), up = cross(toYou, right);
                float real = _Size * lerp(0.6, 1.7, h.z * h.z), size = clamp(real, _Smallest * far, 0.006 * far); // never a large disc
                world += (right * v.corner.x + up * v.corner.y) * size * 3; // three times the star, for its glow
                float3 shift = moving < 0 ? float3(0.35, 0.6, 1) : float3(1, 0.42, 0.24);
                float3 own = lerp(float3(1, 0.86, 0.68), float3(0.78, 0.88, 1), h.y);
                o.color = lerp(own, shift, saturate(abs(moving) * 2.2));
                o.color *= saturate(real / size * 1.5 + 0.12) * (0.55 + 0.45 * h.z) * _Shown * _Bright * smoothstep(0.5, 1.6, far);
                o.corner = v.corner.xy;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                return o;
            }

            float4 frag(point_ i) : SV_Target
            {
                float r = length(i.corner), glow = saturate(1 - r);
                float light = smoothstep(0.42, 0.2, r) + glow * glow * glow * 0.6;
                return float4(FromScreen(saturate(i.color * light)), 0);
            }
            ENDCG
        }
    }
}
