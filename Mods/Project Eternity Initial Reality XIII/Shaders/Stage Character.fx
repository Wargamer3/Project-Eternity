// The skin, hair, clothes, metal and eyes of the characters: one technique for each.
#include "Stage Common.fxh"

#define LightCount 4

#define StagePicture(PictureName, Address) \
texture PictureName##Picture; \
sampler PictureName##Sampler = sampler_state \
{ \
    Texture = <PictureName##Picture>; \
    MinFilter = Anisotropic; \
    MagFilter = Linear; \
    MipFilter = Linear; \
    MaxAnisotropy = 4; \
    AddressU = Address; \
    AddressV = Address; \
}

StagePicture(Color, Wrap);
StagePicture(Specular, Wrap);
StagePicture(Normal, Wrap);
StagePicture(DetailColor, Wrap);
StagePicture(DetailNormal, Wrap);
StagePicture(DetailSpecular, Wrap);
StagePicture(LayerColor, Wrap);
StagePicture(LayerNormal, Wrap);
// How much of a pixel follows the plain light instead of the tone picture.
StagePicture(ToneMask, Wrap);
StagePicture(Mask, Wrap);
// The colour light takes on a surface, from the side that faces it on the left to the one that turns away on the right.
StagePicture(Tone, Clamp);
// The glow of small hairs, from the front on the left to the outline on the middle.
StagePicture(Fuzz, Clamp);

texture SurroundingsPicture;
samplerCUBE SurroundingsSampler = sampler_state
{
    Texture = <SurroundingsPicture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture AmbientPicture;
samplerCUBE AmbientSampler = sampler_state
{
    Texture = <AmbientPicture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};

cbuffer Lights
{
    float4 AmbientColor;
    // The first light is the one that casts the shadow.
    float4 LightDirections[LightCount];
    float4 LightColors[LightCount];
    // Where a lamp is, then how fast it fades; its colour, then how far it reaches (0 without a lamp).
    float4 LampPlace;
    float4 LampColor;
};

cbuffer Material
{
    float4 AmbientPower;
    float4 BackColor;
    float4 ColorLimit;
    float4 ColorScale;
    float4 DetailEverywhere;
    float4 DetailFade;
    // Which channels of the specular picture take the details away.
    float4 DetailFadeChannel;
    float4 DetailNormalPower;
    float4 DetailShininess;
    float4 DetailTint;
    // How much stronger the shine of the skin gets on its outline.
    float4 EdgeShine;
    float4 FuzzMask;
    float4 FuzzScale;
    float4 GlowFromMask;
    // How much brighter the colour gets where it glows.
    float4 GlowGain;
    float4 HairReflection;
    float4 LayerNormalPower;
    float4 NormalPower;
    // Which channel of the specular picture reflects.
    float4 ReflectionChannel;
    float4 ReflectionRestrain;
    float4 ReflectionScale;
    // 1 when the third channel of the normal picture is something else than the normal.
    float4 RiseFromSlope;
    // Which channel of the specular picture shines, then the strength of the shine.
    float4 ShineChannel;
    float4 Shininess;
    // From the channel of the specular picture that says it to the power of the shine: scale and lowest value.
    float4 ShineRange;
    // Which channel of the mask chooses the tone picture, then the share it has everywhere.
    float4 ToneChannel;
};

struct LitSurface
{
    float3 Normal;
    float3 View;
    float3 Reflected;
    float FacingView;
    float LitShare;
    float3 Ambient;
    float3 LampDirection;
    float3 LampLight;
};

float3 ReadBump(float2 Bump, float Power)
{
    float2 Slope = Bump - 0.5;
    float Rise = sqrt(max(0.25 - dot(Slope, Slope), 0.0001));
    return normalize(float3(Slope * Power, Rise));
}

float3 AddBump(float3 Bump, float3 AddedBump)
{
    return normalize(Bump * AddedBump.z + float3(AddedBump.xy, 0));
}

float3 TurnBump(PixelInput Input, float3 Bump, float Side)
{
    float3 Normal = normalize(Input.Normal) * Side;
    float3 Tangent = normalize(Input.Tangent.xyz) * Side;
    float3 Bitangent = cross(Normal, Tangent) * sign(Input.Tangent.w) * Side;
    return normalize(Tangent * Bump.x + Bitangent * Bump.y + Normal * Bump.z);
}

LitSurface ReadSurface(PixelInput Input, float3 Normal)
{
    LitSurface Surface;
    Surface.Normal = Normal;
    Surface.View = normalize(Input.WorldPosition.xyz - CameraPosition.xyz);
    Surface.Reflected = reflect(Surface.View, Normal);
    Surface.FacingView = saturate(dot(-Surface.View, Normal));
    Surface.LitShare = 1 - (1 - ReadLitShare(Input.WorldPosition.xyz, normalize(Input.Normal))) * ShadowDarkness.x;
    // The sides away from the light take more of the colour of the surroundings.
    float SurroundingsShare = 1 - (0.5 + 0.5 * dot(Normal, LightDirections[0].xyz) * ShadowSettings.w);
    Surface.Ambient = AmbientColor.rgb + texCUBElod(AmbientSampler, float4(Normal, 0)).rgb * SurroundingsShare * AmbientPower.x * 0.5;
    Surface.LampDirection = 0;
    Surface.LampLight = 0;
    [branch]
    if (LampColor.w > 0)
    {
        float3 LampWay = LampPlace.xyz - Input.WorldPosition.xyz;
        float LampDistance = max(length(LampWay), 0.001);
        Surface.LampDirection = LampWay / LampDistance;
        Surface.LampLight = LampColor.rgb * max(LampColor.w - LampDistance, 0) / (pow(LampDistance, LampPlace.w) * LampColor.w);
    }

    return Surface;
}

float4 ReadReflection(LitSurface Surface)
{
    float4 Reflection = texCUBE(SurroundingsSampler, Surface.Reflected);
    Reflection.a += ReflectionRestrain.x * (1 - Reflection.a);
    return Reflection;
}

float3 GetPlainLight(LitSurface Surface)
{
    float3 Light = Surface.LampLight * saturate(dot(Surface.Normal, Surface.LampDirection));
    for (int L = 0; L < LightCount; L++)
    {
        float LitShare = saturate(dot(Surface.Normal, LightDirections[L].xyz));
        if (L == 0)
        {
            LitShare *= Surface.LitShare;
        }

        Light += LightColors[L].rgb * LitShare;
    }

    return Light;
}

// ToneShare mixes the plain light with the tone picture, which softens the edge of the shade.
float3 GetTonedLight(LitSurface Surface, float ToneShare)
{
    float3 Light = 0;
    [branch]
    if (LampColor.w > 0)
    {
        float LampFacing = dot(Surface.Normal, Surface.LampDirection);
        float3 LampTone = tex2Dlod(ToneSampler, float4(0.5 - 0.5 * LampFacing, 0.5, 0, 0)).rgb;
        Light = Surface.LampLight * lerp(saturate(LampFacing), LampTone, ToneShare);
    }

    for (int L = 0; L < LightCount; L++)
    {
        float Facing = dot(Surface.Normal, LightDirections[L].xyz);
        float LitShare = 1;
        if (L == 0)
        {
            LitShare = Surface.LitShare;
        }

        float ToneFacing = 0.5 * (Facing + 1) * lerp(0.2, 1, LitShare);
        float3 Tone = tex2Dlod(ToneSampler, float4(1 - ToneFacing, 0.5, 0, 0)).rgb;
        Light += LightColors[L].rgb * lerp(saturate(Facing) * LitShare, Tone, ToneShare);
    }

    return Light;
}

float3 GetSpecular(LitSurface Surface, float Power)
{
    float3 Specular = Surface.LampLight * pow(max(saturate(dot(Surface.Reflected, Surface.LampDirection)), 0.0001), Power);
    for (int L = 0; L < LightCount; L++)
    {
        float Shine = pow(max(saturate(dot(Surface.Reflected, LightDirections[L].xyz)), 0.0001), Power);
        if (L == 0)
        {
            Shine *= Surface.LitShare;
        }

        Specular += LightColors[L].rgb * Shine;
    }

    return Specular;
}

float3 ReadFuzz(LitSurface Surface)
{
    return tex2Dlod(FuzzSampler, float4(0.5 - 0.5 * dot(-Surface.View, Surface.Normal), 0.5, 0, 0)).rgb;
}

// Triangles seen from behind are turned toward the camera.
float GetSide(bool IsBehind)
{
    float Side = 1;
    if (IsBehind)
    {
        Side = -1;
    }

    return Side;
}

float4 ClothPS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    float4 Specular = tex2D(SpecularSampler, Input.FirstUv.xy);
    float4 Bump = tex2D(NormalSampler, Input.FirstUv.xy);
    float DetailShare = lerp(DetailFade.x - dot(Specular, DetailFadeChannel), 1, DetailEverywhere.x);
    float3 Detail = tex2D(DetailColorSampler, Input.FirstUv.zw).rgb - 0.5;
    float3 DetailBump = ReadBump(tex2D(DetailNormalSampler, Input.FirstUv.zw).xy, DetailShare * DetailFade.y);
    float3 Normal = TurnBump(Input, AddBump(ReadBump(Bump.xy, NormalPower.x), DetailBump), GetSide(IsBehind));
    LitSurface Surface = ReadSurface(Input, Normal);

    float4 Reflection = ReadReflection(Surface);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb * (ColorScale.rgb + Specular.z * GlowFromMask.x * GlowGain.x);
    Color += Detail * DetailShare * DetailFade.z;
    Color += (Reflection.rgb - 0.5) * Reflection.a * Specular.y * ReflectionScale.x;

    float3 Light = Color * (GetPlainLight(Surface) + Surface.Ambient) + GetSpecular(Surface, Specular.x * ShineRange.x + ShineRange.y) * Bump.z;
    Light += ReadFuzz(Surface) * Specular.z * FuzzScale.x;
    Light = lerp(Light, Color, Specular.z * GlowFromMask.x);
    return FinishPixel(min(Light * Input.Light.rgb, ColorLimit.x), Input.Light.a, Input.WorldPosition.xyz);
}

float4 SkinPS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    float4 Specular = tex2D(SpecularSampler, Input.FirstUv.xy);
    float4 Bump = tex2D(NormalSampler, Input.FirstUv.xy);
    float4 DetailSpecular = tex2D(DetailSpecularSampler, Input.FirstUv.zw);
    float4 Layer = tex2D(LayerColorSampler, Input.LastUv.xy);
    float3 DetailBump = ReadBump(tex2D(DetailNormalSampler, Input.FirstUv.zw).xy, DetailNormalPower.x);
    float3 LayerBump = ReadBump(tex2D(LayerNormalSampler, Input.LastUv.xy).xy, LayerNormalPower.x);
    float3 Normal = TurnBump(Input, AddBump(AddBump(ReadBump(Bump.xy, NormalPower.x), DetailBump), LayerBump), GetSide(IsBehind));
    LitSurface Surface = ReadSurface(Input, Normal);

    float4 Reflection = ReadReflection(Surface);
    float3 Detail = tex2D(DetailColorSampler, Input.FirstUv.zw).rgb * (DetailTint.x + DetailTint.w * DetailSpecular.z);
    float3 Color = lerp(tex2D(ColorSampler, Input.FirstUv.xy).rgb, Detail, DetailSpecular.y);
    Color = lerp(Color, Layer.yyy, Layer.x);
    Color += (Reflection.rgb - 0.5) * Reflection.a * Specular.y * ReflectionScale.x;

    float FrontPower = lerp(Specular.x * ShineRange.x + ShineRange.y, DetailShininess.x, DetailSpecular.y);
    float Power = lerp(Specular.z * 64 + 3, FrontPower, Surface.FacingView);
    float Strength = (1 + (1 - Surface.FacingView) * EdgeShine.x * (1 - Specular.z)) * lerp(Bump.z, DetailSpecular.x, DetailSpecular.y);
    float3 Light = Color * (GetTonedLight(Surface, tex2D(ToneMaskSampler, Input.FirstUv.xy).x) + Surface.Ambient) + GetSpecular(Surface, Power) * Strength;
    return FinishPixel(Light * Input.Light.rgb, Input.Light.a, Input.WorldPosition.xyz);
}

// The samples of a pixel that hair fills, when it fills none to all four of them.
static const uint FilledSamples[5] = { 0, 1, 9, 11, 15 };

// Hair hides what is behind it by the share of the samples it fills, so its parts can be drawn in any order.
float4 HairPS(PixelInput Input, bool IsBehind : SV_IsFrontFace, out uint Samples : SV_Coverage) : SV_TARGET0
{
    float4 Mask = tex2D(MaskSampler, Input.FirstUv.xy);
    float Alpha = Mask.y * Input.Light.a;
    KeepAlpha(Alpha);
    Samples = 15;
    [branch]
    if (AlphaRange.z > 0)
    {
        return 0;
    }

    Samples = FilledSamples[uint(saturate(Alpha) * 4 + 0.5)];
    float3 Bump = tex2D(NormalSampler, Input.FirstUv.zw).xyz - 0.5;
    float3 Normal = TurnBump(Input, normalize(float3(Bump.xy * NormalPower.x, Bump.z)), GetSide(IsBehind));
    LitSurface Surface = ReadSurface(Input, Normal);

    float4 Reflection = ReadReflection(Surface);
    float ReflectionShare = Reflection.a * Mask.x;
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb;
    Color = lerp(Color + (Reflection.rgb - 0.5) * ReflectionShare, lerp(Color, Reflection.rgb, ReflectionShare), HairReflection.x);

    float3 Light = Color * (GetTonedLight(Surface, dot(Mask.xyz, ToneChannel.xyz) + ToneChannel.w) + Surface.Ambient) + GetSpecular(Surface, Shininess.x) * Mask.x;
    Light += ReadFuzz(Surface) * dot(Mask.xyz, FuzzMask.xyz);
    if (IsBehind)
    {
        Light *= tex2D(SpecularSampler, Input.FirstUv.xy).x * BackColor.rgb;
    }

    return FinishPixel(Light * Input.Light.rgb, 1, Input.WorldPosition.xyz);
}

float4 AccessoryPS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    float3 Specular = tex2D(SpecularSampler, Input.FirstUv.xy).rgb;
    float4 Bump = tex2D(NormalSampler, Input.FirstUv.xy);
    LitSurface Surface = ReadSurface(Input, TurnBump(Input, ReadBump(Bump.xy, NormalPower.x), GetSide(IsBehind)));

    float4 Reflection = ReadReflection(Surface);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb + (Reflection.rgb - 0.5) * Specular * Reflection.a;
    float3 Light = Color * (GetPlainLight(Surface) + Surface.Ambient) + GetSpecular(Surface, Bump.z * 64 + 1) * Specular;
    return FinishPixel(Light * Input.Light.rgb, Input.Light.a, Input.WorldPosition.xyz);
}

float4 EyePS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    float3 Specular = tex2D(SpecularSampler, Input.FirstUv.zw).rgb;
    float3 Bump = ReadBump(tex2D(NormalSampler, Input.FirstUv.zw).xy, NormalPower.x);
    LitSurface Surface = ReadSurface(Input, TurnBump(Input, Bump, GetSide(IsBehind)));

    float4 Reflection = ReadReflection(Surface);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb + (Reflection.rgb - 0.5) * Reflection.a * Specular.y * ReflectionScale.x;
    float3 Light = Color * (GetTonedLight(Surface, 1) + Surface.Ambient) + GetSpecular(Surface, Shininess.x) * Specular.z;
    return FinishPixel(Light * Input.Light.rgb, Input.Light.a, Input.WorldPosition.xyz);
}

// An object the game puts in a place. A part of it can glow by itself.
float4 ObjectPS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    float3 Specular = tex2D(SpecularSampler, Input.FirstUv.xy).rgb;
    float3 Bump = tex2D(NormalSampler, Input.FirstUv.xy).xyz - 0.5;
    Bump.z = lerp(Bump.z, sqrt(max(0.25 - dot(Bump.xy, Bump.xy), 0.0001)), RiseFromSlope.x);
    LitSurface Surface = ReadSurface(Input, TurnBump(Input, normalize(float3(Bump.xy * NormalPower.x, Bump.z)), GetSide(IsBehind)));

    float Shine = dot(Specular, ShineChannel.xyz);
    float Glow = Specular.y * GlowFromMask.x;
    float4 Reflection = ReadReflection(Surface);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb * (1 + Glow * 3);
    Color += (Reflection.rgb - 0.5) * Reflection.a * Shine * ReflectionScale.x;

    float3 Light = Color * (GetPlainLight(Surface) + Surface.Ambient) + GetSpecular(Surface, Shininess.x) * Shine * ShineChannel.w;
    return FinishPixel(lerp(Light, Color, Glow) * Input.Light.rgb, Input.Light.a, Input.WorldPosition.xyz);
}

// Hair and leather threads made of one picture, whose alpha is beside their shine. They fill the samples of a pixel like the other hair.
float4 SoftStrandsPS(PixelInput Input, bool IsBehind : SV_IsFrontFace, out uint Samples : SV_Coverage) : SV_TARGET0
{
    float3 Specular = tex2D(SpecularSampler, Input.FirstUv.xy).rgb;
    float Alpha = Specular.y * Input.Light.a;
    KeepAlpha(Alpha);
    Samples = 15;
    [branch]
    if (AlphaRange.z > 0)
    {
        return 0;
    }

    Samples = FilledSamples[uint(saturate(Alpha) * 4 + 0.5)];
    float2 Mask = tex2D(ToneMaskSampler, Input.FirstUv.xy).xy;
    float3 Bump = tex2D(NormalSampler, Input.FirstUv.xy).xyz;
    LitSurface Surface = ReadSurface(Input, TurnBump(Input, ReadBump(Bump.xy, NormalPower.x), GetSide(IsBehind)));

    float4 Reflection = ReadReflection(Surface);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb + (Reflection.rgb - 0.5) * Reflection.a * Specular.x;
    float3 Light = Color * (GetTonedLight(Surface, Mask.y) + Surface.Ambient) + GetSpecular(Surface, Specular.z * ShineRange.x + ShineRange.y) * Bump.z;
    if (IsBehind)
    {
        Light *= Mask.x * BackColor.rgb;
    }

    return FinishPixel(Light * Input.Light.rgb, 1, Input.WorldPosition.xyz);
}

// Metal cut out by a picture of its own. The third channel of its normals says how much it shines.
float4 SoftMetalPS(PixelInput Input, bool IsBehind : SV_IsFrontFace, out uint Samples : SV_Coverage) : SV_TARGET0
{
    float Alpha = tex2D(MaskSampler, Input.FirstUv.zw).y * Input.Light.a;
    KeepAlpha(Alpha);
    Samples = 15;
    [branch]
    if (AlphaRange.z > 0)
    {
        return 0;
    }

    Samples = FilledSamples[uint(saturate(Alpha) * 4 + 0.5)];
    float3 Bump = tex2D(NormalSampler, Input.FirstUv.xy).xyz;
    LitSurface Surface = ReadSurface(Input, TurnBump(Input, ReadBump(Bump.xy, NormalPower.x), GetSide(IsBehind)));

    float4 Reflection = ReadReflection(Surface);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb + (Reflection.rgb - 0.5) * Reflection.a * Bump.z * ReflectionScale.x;
    float3 Light = Color * (GetPlainLight(Surface) + Surface.Ambient) + GetSpecular(Surface, Shininess.x) * Bump.z * ShineChannel.w;
    return FinishPixel(Light * Input.Light.rgb, 1, Input.WorldPosition.xyz);
}

// The armour of a creature: engravings of their own over the metal, on the second position in the pictures. It glows by itself where the first channel says it,
// and the outline of its cloth glows in the light.
float4 ArmorPS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    float Alpha = ReadAlpha(Input.FirstUv.xy) * Input.Light.a;
    KeepAlpha(Alpha);
    float4 Specular = tex2D(SpecularSampler, Input.FirstUv.xy);
    float4 Bump = tex2D(NormalSampler, Input.FirstUv.xy);
    float2 Slope = Bump.xy - 0.5;
    float Rise = lerp(Bump.z - 0.5, sqrt(max(0.25 - dot(Slope, Slope), 0.0001)), RiseFromSlope.x);
    float3 Engraving = tex2D(DetailNormalSampler, Input.FirstUv.zw).xyz - 0.5;
    Engraving = normalize(float3(Engraving.xy * DetailNormalPower.x, Engraving.z));
    float3 Normal = TurnBump(Input, AddBump(normalize(float3(Slope * NormalPower.x, Rise)), Engraving), GetSide(IsBehind));
    LitSurface Surface = ReadSurface(Input, Normal);

    float Glow = Specular.x * GlowFromMask.x;
    float4 Reflection = ReadReflection(Surface);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb * (1 + Glow * GlowGain.x);
    Color = lerp(Color, tex2D(DetailColorSampler, Input.FirstUv.zw).rgb, tex2D(DetailSpecularSampler, Input.FirstUv.zw).y);
    Color += (Reflection.rgb - 0.5) * Reflection.a * dot(Specular, ReflectionChannel);

    float3 PlainLight = GetPlainLight(Surface);
    float Strength = dot(float4(Specular.xyz, Bump.z), ShineChannel);
    float3 Light = Color * (PlainLight + Surface.Ambient) + GetSpecular(Surface, Specular.y * ShineRange.x + ShineRange.y) * Strength;
    Light += ReadFuzz(Surface) * FuzzScale.x * saturate(dot(PlainLight + AmbientColor.rgb, 0.33333));
    Light = lerp(Light, Color, Glow);
    return FinishPixel(Light * Input.Light.rgb, Alpha, Input.WorldPosition.xyz);
}

technique Armor
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 ArmorPS();
    }
}

technique Cloth
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 ClothPS();
    }
}

technique Skin
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 SkinPS();
    }
}

technique Hair
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_5_0 HairPS();
    }
}

technique Accessory
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 AccessoryPS();
    }
}

technique Object
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 ObjectPS();
    }
}

technique Eye
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 EyePS();
    }
}

technique SoftStrands
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_5_0 SoftStrandsPS();
    }
}

technique SoftMetal
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_5_0 SoftMetalPS();
    }
}
