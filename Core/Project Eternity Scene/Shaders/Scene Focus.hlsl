// The depth of field of a scene: the stage out of the camera's focus is blurred by an amount that depends on its distance.
// Each entry point is compiled into its own .cso beside this file, which the scene library embeds:
//     fxc /T cs_5_0 /O3 /E MeasureBlur /Fo "Scene Focus Measure Blur.cso" "Scene Focus.hlsl"
// Colors are squared while they are blurred, so light adds up closer to how it does in a lens.

cbuffer Focus : register(b0)
{
    // Turns the depth buffer into a distance: DepthScale / (depth + DepthOffset).
    float DepthScale;
    float DepthOffset;
    float FocusDistance;
    float SharpDepth;
    // Radius of the blur infinitely far away and of the largest blur, in pixels of the stage.
    float FarRadius;
    float LargestRadius;
    // Side of a tile, in pixels of the half-size stage. It is at least the largest radius.
    float TileSize;
    float DepthSampleCount;
};

static const float MinTapCount = 16;
static const float MaxTapCount = 96;
static const float GoldenAngle = 2.39996323;

Texture2D<float> StageDepth : register(t0);
Texture2DMS<float> StageDepthSamples : register(t1);
Texture2D<float4> Stage : register(t2);
// The blur radius of each pixel of the stage: negative in front of the focus, positive behind it.
Texture2D<float> Blur : register(t3);
// The stage at half its size, with the blur radius of each pixel.
Texture2D<float4> SmallStage : register(t4);
// The largest blur radius of each tile, in front of the focus and behind it.
Texture2D<float2> Tiles : register(t5);
// What is out of focus behind the focus, or behind an object in front of it, then what is in front of the focus with how much it hides.
Texture2D<float4> Background : register(t6);
Texture2D<float4> Foreground : register(t7);

RWTexture2D<float> BlurOutput : register(u0);
RWTexture2D<float4> SmallStageOutput : register(u0);
RWTexture2D<float2> TilesOutput : register(u0);
RWTexture2D<float4> BackgroundOutput : register(u0);
RWTexture2D<float4> ForegroundOutput : register(u1);
RWTexture2D<unorm float4> StageOutput : register(u0);

float GetBlur(float Depth)
{
    float Distance = DepthScale / (Depth + DepthOffset);
    float DistanceFromFocus = Distance - FocusDistance;
    float Radius = min(FarRadius * max(abs(DistanceFromFocus) - SharpDepth, 0) / Distance, LargestRadius);
    return Radius * sign(DistanceFromFocus);
}

[numthreads(8, 8, 1)]
void MeasureBlur(uint3 Pixel : SV_DispatchThreadID)
{
    BlurOutput[Pixel.xy] = GetBlur(StageDepth[Pixel.xy]);
}

// A pixel on the edge of an object takes the average of what its samples see, so the edge stays as smooth as it was drawn.
// The edge of an object blurred in front of the focus belongs to it: an average with what is behind would pass for something sharp.
[numthreads(8, 8, 1)]
void MeasureBlurSamples(uint3 Pixel : SV_DispatchThreadID)
{
    float TotalBlur = 0;
    float NearestBlur = LargestRadius;
    for (uint S = 0; S < uint(DepthSampleCount); S++)
    {
        float SampleBlur = GetBlur(StageDepthSamples.Load(Pixel.xy, S));
        TotalBlur += SampleBlur;
        NearestBlur = min(NearestBlur, SampleBlur);
    }

    BlurOutput[Pixel.xy] = lerp(TotalBlur / DepthSampleCount, NearestBlur, smoothstep(0, 1.5, -NearestBlur));
}

// The most blurred of four pixels gives the small one its radius. Only the pixels blurred on the same side give it their color:
// what is sharp must not spread into what is behind it.
[numthreads(8, 8, 1)]
void ShrinkStage(uint3 Pixel : SV_DispatchThreadID)
{
    uint2 StageSize;
    Stage.GetDimensions(StageSize.x, StageSize.y);
    float3 ArrayColor[4];
    float ArrayBlur[4];
    float LargestBlur = 0;
    uint P;
    for (P = 0; P < 4; P++)
    {
        uint2 StagePixel = min(Pixel.xy * 2 + uint2(P % 2, P / 2), StageSize - 1);
        ArrayColor[P] = Stage[StagePixel].rgb;
        ArrayColor[P] *= ArrayColor[P];
        ArrayBlur[P] = Blur[StagePixel];
        if (abs(ArrayBlur[P]) > abs(LargestBlur))
        {
            LargestBlur = ArrayBlur[P];
        }
    }

    float3 TotalColor = 0;
    float TotalWeight = 0;
    for (P = 0; P < 4; P++)
    {
        float Weight = 1;
        if (LargestBlur != 0)
        {
            Weight = max(ArrayBlur[P] * sign(LargestBlur), 0);
        }

        TotalColor += ArrayColor[P] * Weight;
        TotalWeight += Weight;
    }

    SmallStageOutput[Pixel.xy] = float4(TotalColor / TotalWeight, LargestBlur / 2);
}

[numthreads(8, 8, 1)]
void MeasureTiles(uint3 Tile : SV_DispatchThreadID)
{
    uint2 SmallSize;
    SmallStage.GetDimensions(SmallSize.x, SmallSize.y);
    uint2 Start = Tile.xy * uint(TileSize);
    uint2 End = min(Start + uint(TileSize), SmallSize);
    float2 LargestBlur = 0;
    for (uint Y = Start.y; Y < End.y; Y++)
    {
        for (uint X = Start.x; X < End.x; X++)
        {
            float PixelBlur = SmallStage[uint2(X, Y)].a;
            LargestBlur = max(LargestBlur, float2(-PixelBlur, PixelBlur));
        }
    }

    TilesOutput[Tile.xy] = LargestBlur;
}

// Gathers the light each pixel receives from the blurred discs around it.
[numthreads(8, 8, 1)]
void BlurStage(uint3 Pixel : SV_DispatchThreadID)
{
    int2 SmallSize;
    SmallStage.GetDimensions(SmallSize.x, SmallSize.y);
    if (any(int2(Pixel.xy) >= SmallSize))
    {
        return;
    }

    int2 TileCount = (uint2(SmallSize) + uint(TileSize) - 1) / uint(TileSize);
    int2 PixelTile = Pixel.xy / uint(TileSize);
    float NearRadius = 0;
    for (int Y = -1; Y <= 1; Y++)
    {
        for (int X = -1; X <= 1; X++)
        {
            NearRadius = max(NearRadius, Tiles[clamp(PixelTile + int2(X, Y), 0, TileCount - 1)].x);
        }
    }

    float4 Center = SmallStage[Pixel.xy];
    float CenterRadius = max(Center.a, 0);
    float DiscRadius = max(NearRadius, CenterRadius);
    if (DiscRadius < 0.25)
    {
        BackgroundOutput[Pixel.xy] = Center;
        ForegroundOutput[Pixel.xy] = 0;
        return;
    }

    // What is behind a blurred pixel can't cover it more than its own blur; what is in front covers it as far as its own disc goes.
    float4 TotalBackground = float4(Center.rgb, 1);
    if (Center.a < 0)
    {
        // An object in front of the focus lets what is behind it show through its thin parts: its own color is only used when nothing else is around.
        TotalBackground *= 0.01;
    }

    float4 TotalForeground = 0;
    // A tap for every three pixels of the disc, within limits.
    float TapCount = clamp(ceil(DiscRadius * DiscRadius), MinTapCount, MaxTapCount);
    float TapArea = DiscRadius * DiscRadius / TapCount;
    for (uint T = 0; T < uint(TapCount); T++)
    {
        float TapDistance = sqrt((T + 0.5) / TapCount) * DiscRadius;
        float2 Direction;
        sincos(T * GoldenAngle, Direction.y, Direction.x);
        int2 TapPixel = clamp(int2(round(float2(Pixel.xy) + Direction * TapDistance)), 0, SmallSize - 1);
        float4 Tap = SmallStage[TapPixel];
        float BackgroundWeight = saturate(min(Tap.a, CenterRadius) - TapDistance + 1) * saturate(Tap.a * 4);
        if (Center.a < 0)
        {
            BackgroundWeight = saturate(1 - Tap.a * 2 / Center.a);
        }

        TotalBackground += float4(Tap.rgb, 1) * BackgroundWeight;
        float TapRadius = max(-Tap.a, 0);
        float ForegroundWeight = saturate(TapRadius - TapDistance + 1) * saturate(TapRadius * 2) * TapArea / max(TapRadius * TapRadius, TapArea);
        TotalForeground += float4(Tap.rgb, 1) * ForegroundWeight;
    }

    BackgroundOutput[Pixel.xy] = float4(TotalBackground.rgb / TotalBackground.a, Center.a);
    float3 ForegroundColor = TotalForeground.rgb / max(TotalForeground.a, 0.0001);
    // Half the disc of an edge falls outside the object: doubled, the object is whole up to its edge and fades out beyond it.
    ForegroundOutput[Pixel.xy] = float4(ForegroundColor, 1) * saturate(TotalForeground.a * 2);
}

// Puts the blurred light back over the stage at its full size. A sharp pixel keeps its exact color.
[numthreads(8, 8, 1)]
void CombineStage(uint3 Pixel : SV_DispatchThreadID)
{
    int2 SmallSize;
    Background.GetDimensions(SmallSize.x, SmallSize.y);
    float3 Color = Stage[Pixel.xy].rgb;
    float PixelBlur = Blur[Pixel.xy];
    float2 SmallPlace = (float2(Pixel.xy) + 0.5) / 2 - 0.5;
    int2 SmallPixel = int2(floor(SmallPlace));
    float2 Share = SmallPlace - SmallPixel;
    float4 TotalBackground = 0;
    float4 TotalForeground = 0;
    float TotalWeight = 0;
    for (uint N = 0; N < 9; N++)
    {
        // A tent over the small pixels around this one smooths what the taps left between them.
        int2 Neighbor = int2(N % 3, N / 3) - 1 + int2(round(Share));
        float2 Reach = saturate(1 - abs(Neighbor - Share) / 1.5);
        float Weight = Reach.x * Reach.y;
        TotalWeight += Weight;
        int2 NeighborPixel = clamp(SmallPixel + Neighbor, 0, SmallSize - 1);
        TotalForeground += Foreground[NeighborPixel] * Weight;
        float4 NeighborBackground = Background[NeighborPixel];
        // A neighbor that isn't blurred on the same side belongs to another object: its color must not leave a line around it.
        float BackgroundWeight = Weight * saturate(NeighborBackground.a * 2 * sign(PixelBlur) / max(abs(PixelBlur), 0.01));
        TotalBackground += float4(NeighborBackground.rgb, 1) * BackgroundWeight;
    }

    TotalForeground /= TotalWeight;
    float BackgroundShare = smoothstep(0.25, 1.5, abs(PixelBlur)) * step(0.0001, TotalBackground.a);
    if (BackgroundShare > 0 || TotalForeground.a > 0)
    {
        float3 Light = lerp(Color * Color, TotalBackground.rgb / max(TotalBackground.a, 0.0001), BackgroundShare);
        Light = Light * (1 - TotalForeground.a) + TotalForeground.rgb;
        Color = sqrt(Light);
    }

    StageOutput[Pixel.xy] = float4(Color, 1);
}
