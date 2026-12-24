// What the shaders of the scenery share: their pictures, the position in them and the reflections.
#include "Stage Common.fxh"

#define StagePicture(PictureName, Address) \
texture PictureName##Picture; \
sampler PictureName##Sampler = sampler_state \
{ \
    Texture = <PictureName##Picture>; \
    MinFilter = Anisotropic; \
    MagFilter = Linear; \
    MipFilter = Linear; \
    MaxAnisotropy = 8; \
    AddressU = Address; \
    AddressV = Address; \
}

// The surroundings in front on the left half and behind on the right half, each half squeezed in a disc.
StagePicture(Reflection, Clamp);

float2 ReadUv(PixelInput Input, float UvIndex)
{
    float2 Uv = lerp(Input.FirstUv.xy, Input.FirstUv.zw, saturate(UvIndex));
    return lerp(Uv, Input.LastUv.xy, saturate(UvIndex - 1));
}

float4 ReadReflectionAt(float3 Direction)
{
    float2 Disc = float2(Direction.x, -Direction.y);
    float Half = 0;
    if (Direction.z < 0)
    {
        Disc.x = -Disc.x;
        Half = 0.5;
    }

    Disc = Disc / (abs(Direction.z) + 1) * 0.5 + 0.5;
    return tex2Dlod(ReflectionSampler, float4(Disc.x * 0.5 + Half, Disc.y, 0, 0));
}

float3 GetView(PixelInput Input)
{
    return normalize(Input.WorldPosition.xyz - CameraPosition.xyz);
}
