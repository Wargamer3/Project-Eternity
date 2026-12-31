// The mood of a scene: brightness, contrast and strength of the colors of the stage, then a tint for its dark parts and one for its bright parts, then its color tables.
// Compiled into the .cso beside this file, which the scene library embeds:
//     fxc /T cs_5_0 /O3 /E FilterColors /Fo "Scene Colors.cso" "Scene Colors.hlsl"

cbuffer Colors : register(b0)
{
    float Brightness;
    float Contrast;
    float Saturation;
    // Each tint starts a register of its own.
    float3 DarkTint;
    float3 LightTint;
    // For each table, how many steps each color has (0 without any) and how much of it is seen.
    float4 Tables;
};

// How much each color counts in how bright it looks.
static const float3 LightShare = float3(0.299, 0.587, 0.114);

Texture2D<float4> Stage : register(t0);
// Red goes along a tile, green down it, and blue from one tile to the next.
Texture2D<float4> FirstTable : register(t1);
Texture2D<float4> SecondTable : register(t2);
RWTexture2D<unorm float4> StageOutput : register(u0);

// The color of a table between its steps: of the six pyramids that share out a cell, the one the color is in, from its darkest corner to its brightest.
float3 ReadTable(Texture2D<float4> Table, float Size, float3 Color)
{
    float3 Place = saturate(Color) * (Size - 1);
    float3 Low = min(floor(Place), Size - 2);
    float3 Share = Place - Low;
    // The largest share goes first, then the largest two.
    float3 IsAfter = step(Share.yzx, Share.xyz);
    float3 First = IsAfter * (1 - IsAfter.zxy);
    float3 Second = 1 - (1 - IsAfter) * IsAfter.zxy;
    float Largest = max(Share.x, max(Share.y, Share.z));
    float Smallest = min(Share.x, min(Share.y, Share.z));
    float Middle = Share.x + Share.y + Share.z - Largest - Smallest;
    float3 Corner[4] = { Low, Low + First, Low + Second, Low + 1 };
    float Weight[4] = { 1 - Largest, Largest - Middle, Middle - Smallest, Smallest };
    float3 Result = 0;
    for (int C = 0; C < 4; C++)
    {
        Result += Table[uint2(Corner[C].z * Size + Corner[C].x, Corner[C].y)].rgb * Weight[C];
    }

    return Result;
}

[numthreads(8, 8, 1)]
void FilterColors(uint3 Pixel : SV_DispatchThreadID)
{
    float3 Color = saturate((Stage[Pixel.xy].rgb * Brightness - 0.5) * Contrast + 0.5);
    float Light = dot(Color, LightShare);
    Color = lerp(Light, Color, Saturation) * lerp(DarkTint, LightTint, Light);
    float3 Seen = Color;
    if (Tables.x > 0)
    {
        Seen += (ReadTable(FirstTable, Tables.x, Color) - Color) * Tables.y;
    }

    if (Tables.z > 0)
    {
        Seen += (ReadTable(SecondTable, Tables.z, Color) - Color) * Tables.w;
    }

    StageOutput[Pixel.xy] = float4(Seen, 1);
}
