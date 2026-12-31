// The skin, hair, clothes, metal and eyes of the characters: one technique for each.
#include "Stage Character Common.fxh"

StagePicture(LayerColor, Wrap);
StagePicture(LayerNormal, Wrap);
// How much of a pixel follows the plain light instead of the tone picture.
StagePicture(ToneMask, Wrap);
// The water that runs down in the rain.
StagePicture(Flow, Wrap);
// The fine colours over a cloth of FF13-2.
StagePicture(FineColor, Wrap);

// What is left of the tone picture in a shadow.
static const float ShadowTone = 0.2;
// How much of the outline of the strands of FF13-2 is seen from the front.
static const float StrandOutline = 0.028;

cbuffer Material
{
    float4 BackColor;
    // 1 for the eyes of FF13-2, which catch the light another way.
    float4 CatchLight;
    float4 ColorLimit;
    float4 ColorScale;
    float4 DetailEverywhere;
    float4 DetailFade;
    // Which channels of the specular picture take the details away.
    float4 DetailFadeChannel;
    float4 DetailNormalPower;
    float4 DetailShininess;
    float4 DetailTint;
    // Which place on the pictures the grain of a body is at, the second or the third one.
    float4 GrainPlace;
    // How much stronger the shine of the skin gets on its outline.
    float4 EdgeShine;
    // Which place on the pictures the fine colours of a body are at, the second or the third one, then how strong they are.
    float4 FinePlace;
    float4 FuzzMask;
    float4 FuzzScale;
    // Which channels of the masks of a body make its colour brighter in the light, then which one says where it shows its colour by itself (GlowGain), without any light.
    float4 GainChannel;
    float4 GlowChannel;
    float4 GlowFromMask;
    // How much brighter the colour gets where it glows.
    float4 GlowGain;
    // How much of its colour the surroundings take instead of being added to it, then 1 when it does not show them at all.
    // Then 1 for the strands of FF13-2, which are drawn another way.
    float4 HairReflection;
    float4 LayerNormalPower;
    // The light that comes from behind and shows on the outline of a body: its colour, then how far behind it has to be.
    float4 LightThrough;
    // 1 when the surroundings take the place of the colour of a body on its outline, how much of them is seen from the front, how much of its colour stays, and the power of the outline.
    float4 MirrorEdge;
    // Which place on the pictures the second colours of a body are at, the second or the third one, then what says where they are: a channel of the picture of their masks, or the third one
    // of the grain.
    float4 OverPlace;
    float4 OverChannel;
    // Which channel of the specular picture reflects.
    float4 ReflectionChannel;
    float4 ReflectionScale;
    // 1 when the third channel of the normal picture is something else than the normal.
    float4 RiseFromSlope;
    // Which channel of the specular picture shines, then the strength of the shine.
    float4 ShineChannel;
    // How much a body shines where its masks say nothing, then how much it shines with the colours of its masks.
    float4 ShineEverywhere;
    float4 Shininess;
    // Which channel of the specular picture says how bright the back of the hair is, and which one chooses its tone picture when it is not the mask.
    float4 StrandBack;
    float4 StrandTone;
    // From the channel of the specular picture that says it to the power of the shine: scale and lowest value.
    float4 ShineRange;
    // How much narrower each colour of the masks makes the light that is reflected, then the third channel of the relief of a body.
    float4 PowerChannel;
    // 1 when the picture that cuts out the edges is at the second place on it.
    float4 AlphaPlace;
    // Which channel of the mask chooses the tone picture, then the share it has everywhere.
    float4 ToneChannel;
    // Which channels of the picture that chooses the tone picture of a body reflect too.
    float4 ToneReflection;
    // 1 for a body whose light goes through the tone picture.
    float4 IsToned;
};

cbuffer Weather
{
    // How far the water has run down; the last number is how much of it there is on the characters.
    float4 WeatherMove;
};

// How many times the picture of the water is repeated in a metre.
static const float WaterScale = 3;

float4 ShadeCloth(PixelInput Input, bool IsBehind)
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

float4 ClothPS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    return ShadeCloth(Input, IsBehind);
}

// The same cloth with worn edges, cut out by a picture. A technique of its own: the other cloths are drawn faster without it.
float4 SoftClothPS(PixelInput Input, bool IsBehind : SV_IsFrontFace, out uint Samples : SV_Coverage) : SV_TARGET0
{
    float Alpha = ReadAlpha(lerp(Input.FirstUv.xy, Input.FirstUv.zw, AlphaPlace.x)) * Input.Light.a;
    KeepAlpha(Alpha);
    Samples = 15;
    [branch]
    if (AlphaRange.z > 0)
    {
        return 0;
    }

    Samples = FilledSamples[uint(saturate(Alpha) * 4 + 0.5)];
    return ShadeCloth(Input, IsBehind);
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
    float3 Light = Color * (GetTonedLight(Surface, tex2D(ToneMaskSampler, Input.FirstUv.xy).x, ShadowTone) + Surface.Ambient) + GetSpecular(Surface, Power) * Strength;
    return FinishPixel(Light * Input.Light.rgb, Input.Light.a, Input.WorldPosition.xyz);
}

// How one light falls on a body, with what the shadow leaves of it.
float3 GetBodyShare(LitSurface Surface, float3 LightDirection, float LitShare, float ToneShare)
{
    float Facing = dot(Surface.Normal, LightDirection);
    float3 Share = saturate(Facing);
    [branch]
    if (IsToned.x > 0)
    {
        float ToneFacing = 0.5 * (Facing + 1) * lerp(ShadowTone, 1, LitShare);
        Share = lerp(saturate(Facing) * LitShare, tex2Dlod(ToneSampler, float4(1 - ToneFacing, 0.5, 0, 0)).rgb, ToneShare);
    }

    float Behind = dot(Surface.View, LightDirection) + LightThrough.w;
    return (Share + LightThrough.rgb * saturate(Behind * saturate(1 - abs(Facing)))) * LitShare;
}

// The light on what FF13-2 makes its characters of, and on its hair.
float3 GetBodyLight(LitSurface Surface, float ToneShare)
{
    float3 Light = 0;
    float3 SquaredLight = 0;
    [branch]
    if (LampColor.w > 0)
    {
        Light = Surface.LampLight * GetBodyShare(Surface, Surface.LampDirection, Surface.LampLitShare, ToneShare);
        SquaredLight = Light * Surface.LampLight;
    }

    for (int L = 0; L < LightCount; L++)
    {
        [branch]
        if (IsLightOn(L))
        {
            float LitShare = 1;
            if (L == 0)
            {
                LitShare = Surface.LitShare;
            }

            float3 AddedLight = LightColors[L].rgb * GetBodyShare(Surface, LightDirections[L].xyz, LitShare, ToneShare);
            Light += AddedLight;
            SquaredLight += LightColors[L].rgb * AddedLight;
        }
    }

    return AddUp(Surface, Light, SquaredLight);
}

// The hair of FF13-2: the picture of the strands says where the surroundings and the lights shine, so none of them shows as a whole. Only its outline has them everywhere.
float3 ShadeStrands(LitSurface Surface, float3 Color, float4 Reflection, float3 Mask, float FuzzShare, float ToneShare)
{
    float Outline = lerp(StrandOutline, 1, pow(max(1 - abs(dot(Surface.View, Surface.Normal)), 0.0001), 5));
    float Strand = dot(Mask, ShineChannel.xyz);
    float3 Shown = Color * saturate(2 - Outline - Strand) + Reflection.rgb * Reflection.a * dot(Mask, ReflectionChannel.xyz);
    float3 Light = saturate(Shown + Surface.OutlineLight * Strand) * (GetBodyLight(Surface, ToneShare) + Surface.Ambient);
    Light += GetRootSpecular(Surface, Shininess.x) * Strand;
    return Light + ReadFuzz(Surface) * FuzzShare * GetBrightness(Surface);
}

// Hair hides what is behind it by the share of the samples it fills, so its parts can be drawn in any order.
float4 HairPS(PixelInput Input, bool IsBehind : SV_IsFrontFace, out uint Samples : SV_Coverage) : SV_TARGET0
{
    float4 Mask = tex2D(MaskSampler, Input.FirstUv.xy);
    float Alpha = dot(Mask, AlphaChannel) * Input.Light.a;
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
    float ReflectionShare = Reflection.a * Mask.x * (1 - HairReflection.y);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb;
    float4 Strand = tex2D(SpecularSampler, Input.FirstUv.xy);
    float ToneShare = dot(Mask.xyz, ToneChannel.xyz) + ToneChannel.w + dot(Strand, StrandTone);
    float FuzzShare = dot(Mask.xyz, FuzzMask.xyz);
    float3 Light;
    [branch]
    if (HairReflection.z > 0)
    {
        Reflection.a *= 1 - HairReflection.y;
        Light = ShadeStrands(Surface, Color, Reflection, Mask.xyz, FuzzShare, ToneShare);
    }
    else
    {
        Color = lerp(Color + (Reflection.rgb - 0.5) * ReflectionShare, lerp(Color, Reflection.rgb, ReflectionShare), HairReflection.x);
        Light = Color * (GetTonedLight(Surface, ToneShare, ShadowTone) + Surface.Ambient) + GetSpecular(Surface, Shininess.x) * Mask.x;
        Light += ReadFuzz(Surface) * FuzzShare;
    }

    if (IsBehind)
    {
        Light *= dot(Strand, StrandBack) * BackColor.rgb;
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
    float3 Bump = tex2D(NormalSampler, Input.FirstUv.zw).xyz;
    LitSurface Surface = ReadSurface(Input, TurnBump(Input, ReadBump(Bump.xy, NormalPower.x), GetSide(IsBehind)));

    float4 Reflection = ReadReflection(Surface);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb;
    float3 Shine;
    [branch]
    if (CatchLight.x > 0)
    {
        float4 Channels = float4(Specular, Bump.z);
        Color = abs(Color + (Reflection.rgb - 0.5) * Reflection.a * dot(Channels, ReflectionChannel));
        Shine = GetCatchLight(Surface, Shininess.x) * dot(Channels, ShineChannel);
    }
    else
    {
        Color += (Reflection.rgb - 0.5) * Reflection.a * Specular.y * ReflectionScale.x;
        Shine = GetSpecular(Surface, Shininess.x) * Bump.z;
    }

    float3 Light = Color * (GetTonedLight(Surface, 1, ShadowTone) + Surface.Ambient) + Shine;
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
    float3 Light = Color * (GetTonedLight(Surface, Mask.y, ShadowTone) + Surface.Ambient) + GetSpecular(Surface, Specular.z * ShineRange.x + ShineRange.y) * Bump.z;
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

// Drops of water over a body, seen from its sides. They follow it, slide down, and what faces the sky has none.
float3 AddWater(float3 Normal, float3 Position)
{
    float3 Place = (Position - World[3].xyz) * WaterScale;
    Place.y += WeatherMove.x;
    float2 Water = lerp(tex2D(FlowSampler, Place.xy).xy, tex2D(FlowSampler, Place.zy).xy, abs(Normal.x));
    float3 WaterBump = ReadBump(Water, max(saturate((1 - Normal.y) * 10) * WeatherMove.w, 0.0001));
    return AddBump(Normal, WaterBump);
}

// Anything that FF13-2 makes its characters of, but their hair and their eyes: skin, cloth, leather, metal and crystal. Their programs all do the same thing; what changes is what the
// channels of the masks and the third one of the relief say.
float4 ShadeBody(PixelInput Input, bool IsBehind, uniform bool IsWet)
{
    float4 Mask = tex2D(SpecularSampler, Input.FirstUv.xy);
    float4 Bump = tex2D(NormalSampler, Input.FirstUv.xy);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb;
    float4 Channels = float4(Mask.xyz, Bump.z);
    float3 ToneChoice = tex2D(ToneMaskSampler, Input.FirstUv.xy).xyz;
    float3 Normal = ReadBump(Bump.xy, NormalPower.x);
    float3 Grain = 0;
    [branch]
    if (GrainPlace.x + GrainPlace.y > 0)
    {
        Grain = tex2D(DetailNormalSampler, Input.FirstUv.zw * GrainPlace.x + Input.LastUv.xy * GrainPlace.y).xyz;
        Normal = AddBump(Normal, ReadBump(Grain.xy, DetailNormalPower.x));
    }

    [branch]
    if (OverPlace.x + OverPlace.y > 0)
    {
        float2 OverUv = Input.FirstUv.zw * OverPlace.x + Input.LastUv.xy * OverPlace.y;
        float OverShare = dot(float4(tex2D(DetailSpecularSampler, OverUv).xyz, Grain.z), OverChannel);
        Color = lerp(Color, tex2D(DetailColorSampler, OverUv).rgb, OverShare);
    }

    Normal = TurnBump(Input, Normal, GetSide(IsBehind));
    if (IsWet)
    {
        Normal = AddWater(Normal, Input.WorldPosition.xyz);
    }

    LitSurface Surface = ReadSurface(Input, Normal);

    float4 Reflection = ReadReflection(Surface);
    float Outline = pow(max(1 - abs(dot(Surface.View, Surface.Normal)), 0.0001), 5);
    Outline = max(lerp(1, lerp(MirrorEdge.y, 1, Outline), MirrorEdge.x), 0.0001);
    float3 Shown = Color * lerp(1, saturate(1 - Outline + MirrorEdge.z), MirrorEdge.x);
    Shown += (Reflection.rgb - 0.5 * (1 - MirrorEdge.x)) * Reflection.a * pow(Outline, MirrorEdge.w) * (dot(Channels, ReflectionChannel) + dot(ToneChoice, ToneReflection.xyz));
    Shown += Color * dot(Channels, GainChannel) + Surface.OutlineLight * MeasuredLightShare.y;
    [branch]
    if (FinePlace.z > 0)
    {
        Shown += (tex2D(FineColorSampler, Input.FirstUv.zw * FinePlace.x + Input.LastUv.xy * FinePlace.y).rgb - 0.5) * FinePlace.z;
    }

    float ToneShare = ToneChannel.w + dot(ToneChoice, ToneChannel.xyz);
    float3 Light = Shown * (GetBodyLight(Surface, ToneShare) + Surface.Ambient);
    Light += GetRootSpecular(Surface, max(ShineRange.y + dot(Channels, PowerChannel), 0.6)) * (dot(Channels, ShineChannel) + ShineEverywhere.x + Mask.xyz * ShineEverywhere.y);
    [branch]
    if (dot(FuzzMask, 1) > 0)
    {
        Light += ReadFuzz(Surface) * (dot(Mask.xyz, FuzzMask.xyz) + FuzzMask.w) * GetBrightness(Surface);
    }

    Light = lerp(Light, Color * GlowGain.x, dot(Channels, GlowChannel));
    return FinishPixel(min(Light * Input.Light.rgb, ColorLimit.x), Input.Light.a, Input.WorldPosition.xyz);
}

float4 BodyPS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    return ShadeBody(Input, IsBehind, false);
}

// The same with edges cut out by a picture.
float4 SoftBodyPS(PixelInput Input, bool IsBehind : SV_IsFrontFace, out uint Samples : SV_Coverage) : SV_TARGET0
{
    float Alpha = ReadAlpha(lerp(Input.FirstUv.xy, Input.FirstUv.zw, AlphaPlace.x)) * Input.Light.a;
    KeepAlpha(Alpha);
    Samples = 15;
    [branch]
    if (AlphaRange.z > 0)
    {
        return 0;
    }

    Samples = FilledSamples[uint(saturate(Alpha) * 4 + 0.5)];
    return ShadeBody(Input, IsBehind, false);
}

// The same for the skin of someone in the rain.
float4 WetBodyPS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    return ShadeBody(Input, IsBehind, true);
}

float4 ShadeWeapon(PixelInput Input, bool IsBehind)
{
    float4 Mask = tex2D(SpecularSampler, Input.FirstUv.xy);
    float4 Bump = tex2D(NormalSampler, Input.FirstUv.xy);
    LitSurface Surface = ReadSurface(Input, TurnBump(Input, ReadBump(Bump.xy, NormalPower.x), GetSide(IsBehind)));

    float4 Reflection = ReadReflection(Surface);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb + (Reflection.rgb - 0.5) * Reflection.a * dot(Mask, ReflectionChannel);
    float ToneShare = ToneChannel.w + dot(tex2D(ToneMaskSampler, Input.FirstUv.xy).xyz, ToneChannel.xyz);
    float3 MainLight = GetTonedLight(Surface, ToneShare, ShadowTone);
    float Strength = dot(float4(Mask.xyz, Bump.z), ShineChannel);
    float3 Light = Color * (MainLight + Surface.Ambient) + GetSpecular(Surface, ShineRange.y + dot(Mask.xyz, PowerChannel.xyz)) * Strength;
    Light += ReadFuzz(Surface) * dot(Mask.xyz, FuzzMask.xyz) * saturate(dot(MainLight + AmbientColor.rgb, 0.33333));
    return FinishPixel(Light * Input.Light.rgb, Input.Light.a, Input.WorldPosition.xyz);
}

// The weapon of a hero. A picture says how much its parts shine; its lights can be softened by the tone picture, and its outline glows in the light.
float4 WeaponPS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    return ShadeWeapon(Input, IsBehind);
}

// The same with edges cut out by a picture.
float4 SoftWeaponPS(PixelInput Input, bool IsBehind : SV_IsFrontFace, out uint Samples : SV_Coverage) : SV_TARGET0
{
    float Alpha = ReadAlpha(lerp(Input.FirstUv.xy, Input.FirstUv.zw, AlphaPlace.x)) * Input.Light.a;
    KeepAlpha(Alpha);
    Samples = 15;
    [branch]
    if (AlphaRange.z > 0)
    {
        return 0;
    }

    Samples = FilledSamples[uint(saturate(Alpha) * 4 + 0.5)];
    return ShadeWeapon(Input, IsBehind);
}

technique Armor
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 ArmorPS();
    }
}

technique Weapon
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 WeaponPS();
    }
}

technique Body
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 BodyPS();
    }
}

technique SoftBody
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_5_0 SoftBodyPS();
    }
}

// What is cut out without being soft is drawn once: only a soft edge needs its distance apart.
technique CutBody
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_5_0 SoftBodyPS();
    }
}

technique WetBody
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 WetBodyPS();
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

technique SoftCloth
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_5_0 SoftClothPS();
    }
}

technique SoftWeapon
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_5_0 SoftWeaponPS();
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
