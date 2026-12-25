// The look of a sound orb's halo; see PearlHalo.shader. Lengths are in halo
// radiuses, measured from the orb's center.

#define TAU 6.2831853

// Slow swirls, about -1 to 1.
float Swirl(float3 p, float t)
{
    p += 0.55 * sin(p.yzx * 2.3 + float3(t * 0.21, t * 0.17, t * 0.13));
    p += 0.35 * sin(p.zxy * 4.1 + float3(1.7, 4.2, 2.9));
    return sin(p.x * 3.1 + p.y * 2.2) * cos(p.z * 2.7 - p.y * 1.4);
}

float4 PearlHalo(float3 eye, float3 dir, float3 facing, float time)
{
    // How close this line of sight passes to the center, and how much haze it goes through
    // before it leaves the ball or meets the solid core.
    float mid = -dot(eye, dir);
    float3 nearest = eye + dir * mid;
    float miss2 = dot(nearest, nearest);
    float halfWay = sqrt(max(0.0, 1.0 - miss2));
    float toCore = sqrt(max(0.0, _Core * _Core - miss2));
    float thick = toCore > 0.0 ? halfWay - toCore : 2.0 * halfWay;

    // Which region of the clock face this is, seen flat from where you stand.
    float3 right = normalize(cross(float3(0, 1, 0), facing));
    float3 up = cross(facing, right);
    float3 flatAt = eye - dir * (dot(eye, facing) / dot(dir, facing));
    float turn = atan2(dot(flatAt, right), dot(flatAt, up)) / TAU * _Count;
    float nearestRegion = floor(turn + 0.5);
    float region = nearestRegion - _Count * floor(nearestRegion / _Count);
    float fromSeam = (0.5 - abs(turn - nearestRegion)) / _Count * TAU * length(flatAt);
    float outside = toCore > 0.0 ? 0.0 : 1.0; // the haze in front of the core plays nothing, so it isn't marked
    float seam = outside * (1.0 - smoothstep(0.0, 0.035, fromSeam));
    float hot = _Hot >= 0.0 && abs(region - _Hot) < 0.5 ? outside : 0.0;
    int index = (int)clamp(region + 0.5, 0.0, 11.0);
    float2 note = _Notes[index].xy * outside;
    float lit = note.x;
    float played = note.y * note.y;       // a note of yours: bright at once, then fading
    float strike = played * played * played; // and brightest for the first moment

    // The line where the octave starts over stands out from the core to the rim: white, in a magenta glow.
    // Magenta is the one color that the spectrum of the notes leaves out, between its violet and its red.
    float2 lineWay = float2(sin(_Split * TAU), cos(_Split * TAU));
    float2 flat2 = float2(dot(flatAt, right), dot(flatAt, up));
    float across = abs(flat2.x * lineWay.y - flat2.y * lineWay.x);
    float along = dot(flat2, lineWay);
    float wide = 1.0 + _SplitGlow;
    float reach = outside * step(0.0, along) * (1.0 - smoothstep(0.9, 1.0, along));
    float split = exp(-pow(across / (0.022 * wide), 2.0)) * reach;
    float splitGlow = exp(-pow(across / (0.085 * wide), 2.0)) * reach;

    // Swirls on three shells, the outermost first.
    float haze = 0.0, film = 0.0;
    for (int k = 0; k < 3; k++)
    {
        float r = 1.0 - 0.17 * k;
        float3 p = nearest - dir * sqrt(max(0.0, r * r - miss2));
        float s = Swirl(p * (1.0 + 0.35 * k) + k * 2.6, time);
        haze += s / 3.0;
        film += s * (0.5 - 0.12 * k);
    }

    // Mother-of-pearl: the shade drifts through soft pinks, greens and blues with the angle
    // you see the surface at. It is fainter over the notes, whose own colors tell you their pitch.
    float edge = 1.0 - halfWay;
    float shade = film * 0.35 + edge * 0.9;
    float3 pearl = 0.5 + 0.5 * cos(TAU * (shade + float3(0.0, 0.33, 0.67)));
    float light = 1.0 + 0.16 * haze - 0.22 * seam;
    float3 base = lerp(_Color.rgb, _Tints[index].rgb, _Tinted * outside);
    float3 c = base * light * lerp(float3(1, 1, 1), 0.55 + 0.9 * pearl, lerp(0.32, 0.08, outside));
    c += pow(max(0.0, haze), 3.0) * lerp(0.6, 0.25, outside);
    // Your notes turn a little way round the color wheel, about 50 degrees, and get much lighter.
    const float3 gray = float3(0.57735, 0.57735, 0.57735);
    float3 turned = c * 0.643 + cross(gray, c) * 0.766 + gray * dot(gray, c) * 0.357;
    turned = max(turned, 0.0);
    turned /= max(0.001, max(turned.r, max(turned.g, turned.b))); // as bright as the color goes
    float whiter = saturate(0.12 + 0.3 * strike + 0.5 * strike * (haze + 0.3 * edge)); // the pearl's swirls stay visible
    turned = lerp(turned, float3(1, 1, 1), whiter);
    c = lerp(c, float3(1, 1, 1), saturate(lerp(0.18, 0.04, outside) * edge + 0.25 * hot + 0.32 * lit + _White));
    c = lerp(c, turned, saturate(played * 1.6));
    c = lerp(c, float3(1.0, 0.02, 0.55), 0.9 * splitGlow);
    c = lerp(c, float3(1, 1, 1), split);

    float density = _Strength * (1.0 + 1.2 * outside) * (1.0 + 0.45 * haze) * (1.0 + 0.7 * hot + 1.8 * lit + 7.0 * played + 0.8 * _White);
    float a = 1.0 - exp(-density * (thick * 0.4 + 0.35 * edge * edge));
    a *= smoothstep(0.0, 0.22, halfWay); // no hard outline
    a = max(a, 0.95 * max(split, splitGlow));
    return float4(c, saturate(a));
}
