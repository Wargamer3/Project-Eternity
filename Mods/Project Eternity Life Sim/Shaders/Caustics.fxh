// The animated net of light the water focuses: sixteen tiling frames in a square atlas.
texture CausticMap;
sampler CausticSampler = sampler_state
{
    Texture = (CausticMap);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

// The mip level a frame is read at. The last levels are left out: their texels would be as wide as the threads.
float CausticLevel(float2 Uv)
{
    return clamp(log2(max(length(ddx(Uv)), length(ddy(Uv))) * 256.0), 0.0, 4.0);
}

// Each frame is read half a texel inside its cell, at the size of the level's texels, so the frames beside it never show.
float CausticFrame(float2 Uv, float Index, float Level)
{
    float2 Cell = float2(fmod(Index, 4), floor(Index / 4));
    float Texel = exp2(ceil(Level)) / 256.0;
    float2 Inside = frac(Uv) * (1.0 - Texel) + 0.5 * Texel;
    return tex2Dlod(CausticSampler, float4((Cell + Inside) * 0.25, 0, Level)).r;
}

// Frame counts the frames since the animation began.
float AnimatedCaustic(float2 Uv, float Level, float Frame)
{
    float Index = floor(fmod(Frame, 16));
    return lerp(CausticFrame(Uv, Index, Level), CausticFrame(Uv, fmod(Index + 1, 16), Level), frac(Frame));
}
