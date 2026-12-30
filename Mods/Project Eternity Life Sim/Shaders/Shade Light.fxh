// The color of the shade by the way a surface faces: the sky's light comes from above, and from below the one the ground sends back, in its own
// color. GroundShare, which SkyDraw gives, is the second for each unit of the first: 1 where every side gets the same light.
float3 GroundShare = float3(1, 1, 1);

// Colors the sky's light. Above is how much of what the surface faces is sky rather than ground, Open the share of the sky nothing hides: where
// little of it comes in, no sun reaches the ground either.
float3 ShadeColor(float Above, float Open)
{
    return lerp(lerp(1.0, GroundShare, saturate(Open)), 1.0, saturate(Above));
}

// The part of the sky's light a surface gets.
float3 ShadeShare(float3 Normal, float Open)
{
    return ShadeColor(Normal.y * 0.5 + 0.5, Open) * Open;
}
