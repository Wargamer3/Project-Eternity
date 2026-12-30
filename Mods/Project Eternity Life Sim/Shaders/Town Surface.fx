float4x4 World;
float4x4 NormalTransform;
float4x4 ViewProjection;
float3 Eye;
float3 Ambient;
float3 TowardSun;
float3 SunColor;
float3 TowardFill;
float3 FillColor;
float3 Tint;
// How far the texture of moving water has drifted.
float2 UvShift;
float2 FogRange;
float3 FogTint;
float AlphaCut;
#include "Sun Shadows.fxh"
#include "Sky Occlusion.fxh"
#include "Screen Light.fxh"
#include "Shade Light.fxh"
#include "Lit Windows.fxh"
#include "Lamp Cells.fxh"
#include "Model Lamps.fxh"
// The house a window belongs to, or -1 for the other surfaces.
float HouseNumber;
texture Albedo;
sampler SurfaceSampler = sampler_state
{
    Texture = (Albedo);
    Filter = Anisotropic;
    MaxAnisotropy = 8;
    AddressU = Wrap;
    AddressV = Wrap;
};
struct SurfaceVertex
{
    float3 Position : POSITION0;
    float4 Color : COLOR0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
};
// Sky carries the light of the sky and the fill, Sun the one the sun adds where the cascades let it through.
struct SurfacePixel
{
    float4 Position : SV_Position;
    float4 Color : COLOR0;
    float3 Sun : COLOR1;
    float3 Sky : COLOR2;
    float2 Uv : TEXCOORD0;
    float3 ToEye : TEXCOORD1;
    float3 Place : TEXCOORD2;
    float3 Normal : TEXCOORD3;
};
SurfacePixel VS(SurfaceVertex vertex)
{
    SurfacePixel output;
    float4 position = mul(float4(vertex.Position, 1), World);
    float3 normal = mul(vertex.Normal, (float3x3)NormalTransform);
    normal *= rsqrt(max(dot(normal, normal), 1e-20));
    output.Position = mul(position, ViewProjection);
    output.Color = float4(vertex.Color.rgb * Tint, vertex.Color.a);
    output.Sky = Ambient * ShadeShare(normal, 1.0) + saturate(dot(normal, TowardFill)) * FillColor;
    output.Sun = saturate(dot(normal, TowardSun)) * SunColor;
    output.Uv = vertex.Uv + UvShift;
    output.ToEye = Eye - position.xyz;
    output.Place = position.xyz;
    output.Normal = normal;
    return output;
}
float4 PS(SurfacePixel input) : SV_Target
{
    float4 texel = tex2D(SurfaceSampler, input.Uv);
    float windowRank = GetWindowRank(round(input.Color.a * 255.0), HouseNumber);
    if (HouseNumber > -0.5)
    {
        input.Color.a = 1.0;
    }

    float4 surface = texel * input.Color;
    clip(surface.a - AlphaCut);
    float3 light = input.Sky * SkyOpen(input.Place) + input.Sun * SunShadow(input.Place, normalize(input.Normal), 1.0, 1.0);
    light += LightFromScreen(LightFromLamps(input.Place, normalize(input.Normal), false));
    surface.rgb *= LightToScreen(light);
    surface.rgb = ShineWindow(surface.rgb, texel.rgb, windowRank);
    float haze = saturate((length(input.ToEye) - FogRange.x) / max(FogRange.y, 1));
    return float4(lerp(surface.rgb, FogTint, haze * haze), surface.a);
}
// A whole structure merged into one mesh: each vertex carries its texture's slice of AlbedoArray in its third coordinate.
Texture2DArray AlbedoArray;
sampler ArraySampler = sampler_state
{
    Texture = (AlbedoArray);
    Filter = Anisotropic;
    MaxAnisotropy = 8;
    AddressU = Wrap;
    AddressV = Wrap;
};
struct MergedVertex
{
    float3 Position : POSITION0;
    float4 Color : COLOR0;
    float3 Normal : NORMAL0;
    float3 Uvw : TEXCOORD0;
};
struct MergedPixel
{
    float4 Position : SV_Position;
    float4 Color : COLOR0;
    float3 Sun : COLOR1;
    float3 Sky : COLOR2;
    float3 Uvw : TEXCOORD0;
    float3 ToEye : TEXCOORD1;
    float3 Place : TEXCOORD2;
    float3 Normal : TEXCOORD3;
};
MergedPixel MergedVS(MergedVertex vertex)
{
    MergedPixel output;
    float4 position = mul(float4(vertex.Position, 1), World);
    float3 normal = mul(vertex.Normal, (float3x3)NormalTransform);
    normal *= rsqrt(max(dot(normal, normal), 1e-20));
    output.Position = mul(position, ViewProjection);
    output.Color = float4(vertex.Color.rgb * Tint, vertex.Color.a);
    output.Sky = Ambient * ShadeShare(normal, 1.0) + saturate(dot(normal, TowardFill)) * FillColor;
    output.Sun = saturate(dot(normal, TowardSun)) * SunColor;
    output.Uvw = vertex.Uvw;
    output.ToEye = Eye - position.xyz;
    output.Place = position.xyz;
    output.Normal = normal;
    return output;
}
float4 MergedPS(MergedPixel input) : SV_Target
{
    float4 texel = AlbedoArray.Sample(ArraySampler, input.Uvw);
    // The merged surfaces are all opaque: their alpha is the rank of a window, or 255.
    float4 surface = float4(texel.rgb * input.Color.rgb, 1.0);
    float3 light = input.Sky * SkyOpen(input.Place) + input.Sun * SunShadow(input.Place, normalize(input.Normal), 1.0, 1.0);
    light += LightFromScreen(LightFromLamps(input.Place, normalize(input.Normal), false));
    surface.rgb *= LightToScreen(light);
    surface.rgb = ShineWindow(surface.rgb, texel.rgb, round(input.Color.a * 255.0));
    float haze = saturate((length(input.ToEye) - FogRange.x) / max(FogRange.y, 1));
    return float4(lerp(surface.rgb, FogTint, haze * haze), surface.a);
}
technique TownSurface
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_1 PS();
    }
}
technique TownMerged
{
    pass
    {
        VertexShader = compile vs_4_0 MergedVS();
        PixelShader = compile ps_4_1 MergedPS();
    }
}
