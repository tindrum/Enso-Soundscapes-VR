// Enso Soundscapes (Unity port) — the bubble around your head that keeps the sun and
// its energy out of your face. HeadBubble.cs sets it for all shaders at once.

float4 _HeadBubble; // the middle of your head in the world, and the bubble's radius in meters: 0 = no bubble

static const float BubbleEdge = 0.04; // meters over which things fade at its surface

// 1 outside the bubble, 0 inside.
float OutsideBubble(float3 world)
{
    if (_HeadBubble.w <= 0) return 1;
    return smoothstep(_HeadBubble.w, _HeadBubble.w + BubbleEdge, distance(world, _HeadBubble.xyz));
}
