// The mood of a scene: brightness, contrast and strength of the colors of the stage, then a tint for its dark parts and one for its bright parts.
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
};

// How much each color counts in how bright it looks.
static const float3 LightShare = float3(0.299, 0.587, 0.114);

Texture2D<float4> Stage : register(t0);
RWTexture2D<unorm float4> StageOutput : register(u0);

[numthreads(8, 8, 1)]
void FilterColors(uint3 Pixel : SV_DispatchThreadID)
{
    float3 Color = saturate((Stage[Pixel.xy].rgb * Brightness - 0.5) * Contrast + 0.5);
    float Light = dot(Color, LightShare);
    Color = lerp(Light, Color, Saturation) * lerp(DarkTint, LightTint, Light);
    StageOutput[Pixel.xy] = float4(Color, 1);
}
