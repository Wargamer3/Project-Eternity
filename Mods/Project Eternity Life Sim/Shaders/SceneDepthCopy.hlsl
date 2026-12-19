// Copies the scene's depth buffer into a float target the decals can sample while the scene keeps drawing. A multisampled
// buffer gives its first sample: the decals only need the surface each pixel sees.

Texture2D<float> Depth : register(t0);
Texture2DMS<float> DepthSamples : register(t1);
RWTexture2D<float> Output : register(u0);

[numthreads(8, 8, 1)]
void CopyDepth(uint3 Pixel : SV_DispatchThreadID)
{
    uint Width;
    uint Height;
    Output.GetDimensions(Width, Height);
    if (Pixel.x >= Width || Pixel.y >= Height)
    {
        return;
    }

    Output[Pixel.xy] = Depth.Load(int3(Pixel.xy, 0));
}

[numthreads(8, 8, 1)]
void CopyDepthSamples(uint3 Pixel : SV_DispatchThreadID)
{
    uint Width;
    uint Height;
    Output.GetDimensions(Width, Height);
    if (Pixel.x >= Width || Pixel.y >= Height)
    {
        return;
    }

    Output[Pixel.xy] = DepthSamples.Load(int2(Pixel.xy), 0);
}
