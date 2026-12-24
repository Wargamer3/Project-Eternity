// How suddenly each point of a picture starts to glow: what is far glows sooner than what is near. One value for four pixels by four, as the first glow is a quarter of the picture.
// It also keeps the distance itself, which the mists of a place need.
// Each entry point is compiled into its own .cso beside this file, which the mod embeds:
//     fxc /T cs_5_0 /O3 /E MeasureCurve /Fo "Stage Glow Curve.cso" "Stage Glow Curve.hlsl"
//     fxc /T cs_5_0 /O3 /E MeasureCurveSamples /Fo "Stage Glow Curve Samples.cso" "Stage Glow Curve.hlsl"

cbuffer Curve : register(b0)
{
    // Turns the depth buffer into a distance: DepthScale / (depth + DepthOffset).
    float DepthScale;
    float DepthOffset;
    float NearCurve;
    float FarCurve;
    // Distance where the far curve is reached, and how fast the one gives way to the other.
    float FarDistance;
    float DistancePower;
    float2 Unused;
};

Texture2D<float> StageDepth : register(t0);
Texture2DMS<float> StageDepthSamples : register(t1);
RWTexture2D<float> CurveOutput : register(u0);
RWTexture2D<float> DistanceOutput : register(u1);

float4 GetDistances(float4 Depths)
{
    return DepthScale / (Depths + DepthOffset);
}

float GetCurve(float Distance)
{
    return lerp(NearCurve, FarCurve, pow(saturate(Distance / FarDistance), DistancePower));
}

void WritePixel(uint2 Pixel, float4 Distances)
{
    CurveOutput[Pixel] = (GetCurve(Distances.x) + GetCurve(Distances.y) + GetCurve(Distances.z) + GetCurve(Distances.w)) / 4;
    DistanceOutput[Pixel] = dot(Distances, 0.25);
}

[numthreads(8, 8, 1)]
void MeasureCurve(uint3 Pixel : SV_DispatchThreadID)
{
    uint2 Corner = Pixel.xy * 4 + 1;
    float4 Depths = float4(StageDepth[Corner], StageDepth[Corner + uint2(2, 0)], StageDepth[Corner + uint2(0, 2)], StageDepth[Corner + 2]);
    WritePixel(Pixel.xy, GetDistances(Depths));
}

[numthreads(8, 8, 1)]
void MeasureCurveSamples(uint3 Pixel : SV_DispatchThreadID)
{
    uint2 Corner = Pixel.xy * 4 + 1;
    float2 Upper = float2(StageDepthSamples.Load(Corner, 0), StageDepthSamples.Load(Corner + uint2(2, 0), 0));
    float2 Lower = float2(StageDepthSamples.Load(Corner + uint2(0, 2), 0), StageDepthSamples.Load(Corner + 2, 0));
    WritePixel(Pixel.xy, GetDistances(float4(Upper, Lower)));
}
