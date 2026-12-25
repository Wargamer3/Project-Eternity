// The look of a film: bright parts that glow around themselves, dark edges, and grain.
// Each entry point is compiled into its own .cso beside this file, which the scene library embeds:
//     fxc /T cs_5_0 /O3 /E KeepBright /Fo "Scene Film Keep Bright.cso" "Scene Film.hlsl"
// Colors are squared while they spread, so light adds up closer to how it does in a lens.

cbuffer Film : register(b0)
{
    float Glow;
    // How bright a part has to be to glow, and how much of the glow comes from the widest pictures.
    float GlowFrom;
    float GlowSpread;
    float Vignette;
    float VignetteReach;
    float Grain;
    // Side of a grain, in pixels.
    float GrainSide;
    float GrainSeed;
    float3 GlowTint;
};

// What a glow of 1 multiplies the light it spreads by: a lamp is small, and its light is thin once spread.
static const float GlowGain = 2.5;
static const float GrainGain = 0.3;
static const float3 LightShare = float3(0.299, 0.587, 0.114);

Texture2D<float4> Stage : register(t0);
// A picture of the bright parts, and the one half its size with the glow of all the smaller ones.
Texture2D<float4> Bright : register(t1);
Texture2D<float4> SmallGlow : register(t2);

RWTexture2D<float4> LightOutput : register(u0);
RWTexture2D<unorm float4> StageOutput : register(u0);

// Half the size of the stage, with only what is bright enough to glow.
[numthreads(8, 8, 1)]
void KeepBright(uint3 Pixel : SV_DispatchThreadID)
{
    uint2 StageSize;
    Stage.GetDimensions(StageSize.x, StageSize.y);
    float3 Total = 0;
    for (uint P = 0; P < 4; P++)
    {
        float3 Color = Stage[min(Pixel.xy * 2 + uint2(P % 2, P / 2), StageSize - 1)].rgb;
        float Light = max(Color.r, max(Color.g, Color.b));
        float Kept = saturate((Light - GlowFrom) / max(1 - GlowFrom, 0.001));
        Total += Color * Color * Kept * Kept;
    }

    LightOutput[Pixel.xy] = float4(Total / 4, 1);
}

// Half the size of a picture of the bright parts. Sixteen pixels make each small one, so a point of light never flickers as it moves.
[numthreads(8, 8, 1)]
void Shrink(uint3 Pixel : SV_DispatchThreadID)
{
    static const float ArrayShare[4] = { 0.125, 0.375, 0.375, 0.125 };
    int2 BrightSize;
    Bright.GetDimensions(BrightSize.x, BrightSize.y);
    float3 Total = 0;
    for (int Y = 0; Y < 4; Y++)
    {
        for (int X = 0; X < 4; X++)
        {
            int2 BrightPixel = clamp(int2(Pixel.xy) * 2 + int2(X, Y) - 1, 0, BrightSize - 1);
            Total += Bright[BrightPixel].rgb * ArrayShare[X] * ArrayShare[Y];
        }
    }

    LightOutput[Pixel.xy] = float4(Total, 1);
}

// The small glow at a place of a picture twice its size, without a trace of its pixels.
float3 GetSmoothGlow(float2 Place)
{
    int2 GlowSize;
    SmallGlow.GetDimensions(GlowSize.x, GlowSize.y);
    float2 Corner = Place / 2 - 0.5;
    int2 FirstPixel = int2(floor(Corner));
    float2 Part = Corner - FirstPixel;
    float2 Rest = 1 - Part;
    float2 ArrayShare[4];
    ArrayShare[0] = Rest * Rest * Rest / 6;
    ArrayShare[1] = (4 - 6 * Part * Part + 3 * Part * Part * Part) / 6;
    ArrayShare[2] = (4 - 6 * Rest * Rest + 3 * Rest * Rest * Rest) / 6;
    ArrayShare[3] = Part * Part * Part / 6;
    float3 Total = 0;
    for (int Y = 0; Y < 4; Y++)
    {
        for (int X = 0; X < 4; X++)
        {
            int2 GlowPixel = clamp(FirstPixel + int2(X, Y) - 1, 0, GlowSize - 1);
            Total += SmallGlow[GlowPixel].rgb * ArrayShare[X].x * ArrayShare[Y].y;
        }
    }

    return Total;
}

// Spreads the glow of the smaller pictures under the bright parts of this one.
[numthreads(8, 8, 1)]
void Grow(uint3 Pixel : SV_DispatchThreadID)
{
    LightOutput[Pixel.xy] = float4(lerp(Bright[Pixel.xy].rgb, GetSmoothGlow(Pixel.xy + 0.5), GlowSpread), 1);
}

// The same number for the same cell, from 0 to 1, without a pattern.
float GetCellNoise(int2 Cell)
{
    uint3 Mixed = uint3(uint(Cell.x), uint(Cell.y), uint(GrainSeed)) * 1664525u + 1013904223u;
    Mixed.x += Mixed.y * Mixed.z;
    Mixed.y += Mixed.z * Mixed.x;
    Mixed.z += Mixed.x * Mixed.y;
    Mixed ^= Mixed >> 16u;
    Mixed.x += Mixed.y * Mixed.z;
    Mixed.y += Mixed.z * Mixed.x;
    return ((Mixed.x >> 8) + (Mixed.y >> 8)) / 33554432.0;
}

float GetGrain(float2 Place)
{
    if (GrainSide <= 1)
    {
        return GetCellNoise(int2(Place));
    }

    float2 Corner = Place / GrainSide;
    int2 Cell = int2(floor(Corner));
    float2 Part = smoothstep(0, 1, Corner - Cell);
    return lerp(lerp(GetCellNoise(Cell), GetCellNoise(Cell + int2(1, 0)), Part.x), lerp(GetCellNoise(Cell + int2(0, 1)), GetCellNoise(Cell + int2(1, 1)), Part.x), Part.y);
}

[numthreads(8, 8, 1)]
void Combine(uint3 Pixel : SV_DispatchThreadID)
{
    float2 StageSize;
    Stage.GetDimensions(StageSize.x, StageSize.y);
    float2 Place = Pixel.xy + 0.5;
    float3 Color = Stage[Pixel.xy].rgb;
    if (Glow > 0)
    {
        // The two lights add up without ever going past white.
        float3 Spread = saturate(GetSmoothGlow(Place) * GlowTint * Glow * GlowGain);
        Color = sqrt(1 - (1 - Color * Color) * (1 - Spread));
    }

    // 1 in the corners, whatever the shape of the picture.
    float EdgeDistance = length(Place / StageSize * 2 - 1) / sqrt(2);
    float EdgeStart = 1 - VignetteReach;
    Color *= 1 - Vignette * smoothstep(0, 1, saturate((EdgeDistance - EdgeStart) / max(VignetteReach, 0.001)));

    // Film shows its grain in the greys: a black stays black, and a white stays white.
    float Light = dot(Color, LightShare);
    Color += (GetGrain(Place) - 0.5) * Grain * GrainGain * 4 * Light * (1 - Light);
    StageOutput[Pixel.xy] = float4(saturate(Color), 1);
}
