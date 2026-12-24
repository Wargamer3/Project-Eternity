// How blurred each point of a picture is, from its distance to the camera: zero where it is sharp, less than zero in front of the focus, more than zero behind it.
// Each entry point is compiled into its own .cso beside this file, which the mod embeds:
//     fxc /T cs_5_0 /O3 /E MeasureAmount /Fo "Stage Focus Amount.cso" "Stage Focus Amount.hlsl"
//     fxc /T cs_5_0 /O3 /E MeasureAmountSamples /Fo "Stage Focus Amount Samples.cso" "Stage Focus Amount.hlsl"

cbuffer Focus : register(b0)
{
    // Turns the depth buffer into a distance: DepthScale / (depth + DepthOffset).
    float DepthScale;
    float DepthOffset;
    // The nearest and the farthest distance where everything is sharp.
    float SharpStart;
    float SharpEnd;
    // Over how far the blur grows before the first one and after the second one, then the most it reaches on each side.
    float GrowthBefore;
    float GrowthAfter;
    float StrengthBefore;
    float StrengthAfter;
};

static const uint SampleCount = 4;

Texture2D<float> StageDepth : register(t0);
Texture2DMS<float> StageDepthSamples : register(t1);
RWTexture2D<float> AmountOutput : register(u0);

float2 GetAmounts(float Depth)
{
    float Distance = DepthScale / (Depth + DepthOffset);
    float2 Growth = float2((SharpStart - Distance) / GrowthBefore, (Distance - SharpEnd) / GrowthAfter);
    return saturate(Growth) * float2(StrengthBefore, StrengthAfter);
}

void WriteAmount(uint2 Pixel, float2 Amounts)
{
    AmountOutput[Pixel] = Amounts.x > Amounts.y ? -Amounts.x : Amounts.y;
}

[numthreads(8, 8, 1)]
void MeasureAmount(uint3 Pixel : SV_DispatchThreadID)
{
    WriteAmount(Pixel.xy, GetAmounts(StageDepth[Pixel.xy]));
}

[numthreads(8, 8, 1)]
void MeasureAmountSamples(uint3 Pixel : SV_DispatchThreadID)
{
    float2 Amounts = 0;
    for (uint S = 0; S < SampleCount; S++)
    {
        Amounts += GetAmounts(StageDepthSamples.Load(Pixel.xy, S));
    }

    WriteAmount(Pixel.xy, Amounts / SampleCount);
}
