// The sun's shadow cascades, which CharacterShadow fills and binds, each the depth the sun sees in one layer of CascadeMaps: the first
// holds the near slice of the view, the others stand around the eye. A surface asks SunShadow how much of the sun reaches it, and
// multiplies only its direct sunlight by it. The answer counts the cloud layer too, so every surface lies in the same clouds' shadows.

#include "Cloud Layer.fxh"

// Toward the sun in the sky, for the clouds' shadows: the cascades' own CascadeSun is kept off the horizon.
float3 CloudSun = float3(0, 1, 0);

// 1 once the cascades hold this frame's casters.
float CascadeCast;
// Where each cascade ends: the view depth for the first, the distance from the eye for the others.
float4 CascadeSplit = float4(384, 1152, 3072, 7680);
// The share of each cascade's reach, at its far end, over which the next one takes over.
float CascadeBlend = 0.12;
// The world size of one texel of each cascade.
float4 CascadeTexel = float4(0.4, 1.2, 3.2, 7.0);
// How far, in each cascade's depth, a surface may lie behind the depth it holds and still count as lit.
float4 CascadeDepthBias = float4(0.0001, 0.0001, 0.0001, 0.0001);
// One texel of the maps in texture coordinates.
float CascadeUvTexel = 1.0 / 2048.0;
// Toward the sun.
float3 CascadeSun = float3(0, 1, 0);
float4x4 CascadeViews[4];
matrix CameraView;

Texture2DArray<float> CascadeMaps;
// Bound by CharacterShadow: a linear comparison, so each read weighs the four texels around it.
SamplerComparisonState CascadeCompare : register(s15);

// The point a cascade tests for World: lifted along the surface's normal as the sun grazes it, and toward the sun, by multiples of
// the cascade's texel, so a surface never shadows itself across the filter's reach.
float3 CascadePoint(int Index, float3 World, float3 Normal, float NormalLift, float SunLift)
{
    float Texel = CascadeTexel[Index];
    float Facing = saturate(dot(Normal, CascadeSun));
    float Grazing = sqrt(saturate(1.0 - Facing * Facing));
    return World + Normal * (Texel * NormalLift * (0.5 + 1.5 * Grazing)) + CascadeSun * (Texel * SunLift);
}

// The share of the sun cascade Index lets through at World: nine comparisons one texel apart, weighed as a tent, each itself the
// blend of four texels, so a shadow's edge fades over about four texels.
float CascadeLight(int Index, float3 World, float3 Normal, float NormalLift, float SunLift)
{
    float4 Clip = mul(float4(CascadePoint(Index, World, Normal, NormalLift, SunLift), 1), CascadeViews[Index]);
    float3 Ndc = Clip.xyz / Clip.w;
    float2 Uv = Ndc.xy * float2(0.5, -0.5) + 0.5;
    if (Uv.x < 0.0 || Uv.y < 0.0 || Uv.x > 1.0 || Uv.y > 1.0 || Ndc.z < 0.0 || Ndc.z > 1.0)
    {
        return 1.0;
    }

    float Here = Ndc.z - CascadeDepthBias[Index];
    float Lit = 0.0;
    [unroll]
    for (int Y = -1; Y <= 1; Y++)
    {
        [unroll]
        for (int X = -1; X <= 1; X++)
        {
            float Weight = (2.0 - abs(X)) * (2.0 - abs(Y));
            float2 Tap = Uv + float2(X, Y) * CascadeUvTexel;
            Lit += Weight * CascadeMaps.SampleCmpLevelZero(CascadeCompare, float3(Tap, Index), Here);
        }
    }

    return Lit / 16.0;
}

// Finds the cascade that holds World and how far World lies into it: the first holds a slice of the view's depth, the others stand
// around the eye and hold the points within their reach of it. Index is -1 past the last one.
void CascadeAt(float3 World, out int Index, out float Start, out float End, out float Measure)
{
    float3 Seen = mul(float4(World, 1), CameraView).xyz;
    float Depth = -Seen.z;
    float Distance = length(Seen);
    Index = -1;
    Start = 0.0;
    End = CascadeSplit.x;
    Measure = Depth;
    if (Depth < CascadeSplit.x)
    {
        Index = 0;
    }
    else if (Distance < CascadeSplit.y)
    {
        Index = 1;
        Start = CascadeSplit.x;
        End = CascadeSplit.y;
        Measure = Distance;
    }
    else if (Distance < CascadeSplit.z)
    {
        Index = 2;
        Start = CascadeSplit.y;
        End = CascadeSplit.z;
        Measure = Distance;
    }
    else if (Distance < CascadeSplit.w)
    {
        Index = 3;
        Start = CascadeSplit.z;
        End = CascadeSplit.w;
        Measure = Distance;
    }
}

// One comparison of the cascade that holds World, without the tent or the blend between cascades: for the many small leaves, where
// the four texels the sampler weighs are enough.
float CascadeShadowSingle(float3 World, float3 Normal, float NormalLift, float SunLift)
{
    if (CascadeCast < 0.5)
    {
        return 1.0;
    }

    int Index;
    float Start;
    float End;
    float Measure;
    CascadeAt(World, Index, Start, End, Measure);
    if (Index < 0)
    {
        return 1.0;
    }

    float4 Clip = mul(float4(CascadePoint(Index, World, Normal, NormalLift, SunLift), 1), CascadeViews[Index]);
    float3 Ndc = Clip.xyz / Clip.w;
    float2 Uv = Ndc.xy * float2(0.5, -0.5) + 0.5;
    if (Uv.x < 0.0 || Uv.y < 0.0 || Uv.x > 1.0 || Uv.y > 1.0 || Ndc.z < 0.0 || Ndc.z > 1.0)
    {
        return 1.0;
    }

    return CascadeMaps.SampleCmpLevelZero(CascadeCompare, float3(Uv, Index), Ndc.z - CascadeDepthBias[Index]);
}

// The share of the sun the cascades let through at World, from the cascade that holds it, blended into the next one near its far end
// and into full light past the last one.
float CascadeShadow(float3 World, float3 Normal, float NormalLift, float SunLift)
{
    if (CascadeCast < 0.5)
    {
        return 1.0;
    }

    int Index;
    float Start;
    float End;
    float Measure;
    CascadeAt(World, Index, Start, End, Measure);
    if (Index < 0)
    {
        return 1.0;
    }

    float Lit = CascadeLight(Index, World, Normal, NormalLift, SunLift);
    float Fade = (End - Start) * CascadeBlend;
    float Handover = saturate((Measure - (End - Fade)) / max(Fade, 0.001));
    [branch]
    if (Handover > 0.0)
    {
        float Next = 1.0;
        if (Index < 3)
        {
            Next = CascadeLight(Index + 1, World, Normal, NormalLift, SunLift);
        }
        Lit = lerp(Lit, Next, Handover);
    }

    return Lit;
}

// How much of the sun the cascades decide at World: 1 where they hold it, falling to 0 as the last one fades out, and 0 everywhere when
// they are off. The ground's older stand-ins for shadow, the canopy shade and the baked shade of the hills, keep the rest.
float SunShadowCoverage(float3 World)
{
    if (CascadeCast < 0.5)
    {
        return 0.0;
    }

    float Distance = length(mul(float4(World, 1), CameraView).xyz);
    float Fade = (CascadeSplit.w - CascadeSplit.z) * CascadeBlend;
    return 1.0 - saturate((Distance - (CascadeSplit.w - Fade)) / max(Fade, 0.001));
}

// The share of the sun the cascades let through at World where they reach, the stand-in Fallback past them. The clouds are left out,
// for a surface that weighs them itself.
float CascadeShadowOr(float Fallback, float3 World, float3 Normal, float NormalLift, float SunLift)
{
    return lerp(saturate(Fallback), 1.0, SunShadowCoverage(World)) * CascadeShadow(World, Normal, NormalLift, SunLift);
}

// The sunlight the cloud layer lets through at World, found where the ray toward the sun crosses it.
float CloudSunlight(float3 World)
{
    float3 Sun = normalize(CloudSun + float3(0, 0.00001, 0));
    float Rise = max(Sun.y, 0.08);
    float2 Place = World.xz + CloudAnchor + Sun.xz / Rise * (CloudBase - World.y);
    float Density = CloudDensity(Place, 3, 0.0);
    float Depth = lerp(0.62, 0.38, saturate((Cloud - 0.5) * 2.0));
    return 1.0 - smoothstep(0.0, 1.0, Density) * Depth;
}

// The share of the sun that reaches World: what the cascades and the clouds let through.
float SunShadow(float3 World, float3 Normal, float NormalLift, float SunLift)
{
    return CascadeShadow(World, Normal, NormalLift, SunLift) * CloudSunlight(World);
}

// SunShadow from one comparison of the cascade that holds World.
float SunShadowSingle(float3 World, float3 Normal, float NormalLift, float SunLift)
{
    return CascadeShadowSingle(World, Normal, NormalLift, SunLift) * CloudSunlight(World);
}
