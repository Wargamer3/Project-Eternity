// The scenery made of two layers: a second one goes over the first as much as the vertices or a picture say. Some of it is lit by the lights of its place.
#include "Stage Scenery Common.fxh"

#define LightCount 4
#define SceneryLightCount 2

StagePicture(Color, Wrap);
// Goes over the colour again and again, to give it small details.
StagePicture(ColorDetail, Wrap);
StagePicture(Over, Wrap);
StagePicture(OverMask, Wrap);
StagePicture(OverReflectionMask, Wrap);
StagePicture(ReflectionMask, Wrap);
StagePicture(StandingShadow, Wrap);
StagePicture(Normal, Wrap);
// The colour light takes on a surface, from the side that faces it on the left to the one that turns away on the right.
StagePicture(Tone, Clamp);

cbuffer Lights
{
    float4 AmbientColor;
    // The first light is the one that casts the shadow.
    float4 LightDirections[LightCount];
    float4 LightColors[LightCount];
};

cbuffer Material
{
    float4 ColorDetailOffset;
    float4 ColorDetailUv;
    float4 ColorOffset;
    float4 ColorScale;
    float4 FresnelBias;
    float4 FresnelPower;
    float4 NormalInOver;
    float4 NormalPower;
    float4 NormalUv;
    // The light a material always has.
    float4 OwnAmbient;
    float4 OverColor;
    float4 OverMaskChannel;
    float4 OverMaskUv;
    float4 OverReflectionMaskChannel;
    // x: 1 when the colour of the second layer says how much it reflects, after y is added to it.
    float4 OverReflectionShift;
    float4 OverReflectivity;
    // 1 when the reflection of the second layer takes the place of the one of the first, 0 when it adds to it.
    float4 OverReplaces;
    float4 OverShine;
    float4 OverShininess;
    float4 OverUv;
    // How much the vertices say of the second layer.
    float4 OverVertexShare;
    float4 ReflectionColor;
    // How much brighter the reflection gets where its mask is.
    float4 ReflectionGain;
    float4 ReflectionMaskChannel;
    // 1 when each colour of the mask is the share of that colour of the reflection.
    float4 ReflectionMaskColored;
    float4 ReflectionMaskRange;
    float4 ReflectionMaskUv;
    float4 ReflectionRestrain;
    float4 Reflectivity;
    float4 ShineChannel;
    float4 Shininess;
    float4 StandingShadowChannel;
    float4 StandingShadowColor;
    // Added to what the picture says.
    float4 StandingShadowShift;
    float4 StandingShadowUv;
};

struct LayeredSurface
{
    float3 Color;
    float3 Normal;
    float3 Reflected;
    // The reflection and how much of each of its colours shows.
    float3 Reflection;
    float3 ReflectionShare;
    float3 Shine;
    float OverShare;
    // How much of the shadow of the characters is there, before its darkness.
    float LitShare;
    float3 ShadowTint;
};

LayeredSurface ReadSurface(PixelInput Input, float3 Normal, float OverShare)
{
    LayeredSurface Surface;
    Surface.Normal = Normal;
    Surface.OverShare = OverShare;

    float3 Color = (tex2D(ColorSampler, Input.FirstUv.xy).rgb + ColorOffset.x) * ColorScale.rgb;
    Color *= tex2D(ColorDetailSampler, ReadUv(Input, ColorDetailUv.x)).rgb + ColorDetailOffset.x;
    float3 OverPicture = tex2D(OverSampler, ReadUv(Input, OverUv.x)).rgb;
    Surface.Color = lerp(Color, OverPicture * OverColor.rgb, OverShare);

    float3 View = GetView(Input);
    Surface.Reflected = reflect(View, Normal);
    float4 Reflection = ReadReflectionAt(Surface.Reflected);
    float4 MaskPicture = tex2D(ReflectionMaskSampler, ReadUv(Input, ReflectionMaskUv.x));
    float Mask = dot(MaskPicture, ReflectionMaskChannel);
    float3 Share = lerp(Mask * ReflectionMaskRange.x + ReflectionMaskRange.y, MaskPicture.rgb, ReflectionMaskColored.x) * Reflectivity.rgb;
    float3 OverMask = dot(tex2D(OverReflectionMaskSampler, Input.FirstUv.xy), OverReflectionMaskChannel);
    OverMask = lerp(OverMask, OverPicture + OverReflectionShift.y, OverReflectionShift.x);
    Share = Share * (1 - OverShare * OverReplaces.x) + OverReflectivity.rgb * OverMask * OverShare;
    float Fresnel = saturate(lerp(FresnelBias.x, 1, pow(max(1 - saturate(abs(dot(View, Normal))), 0.0001), FresnelPower.x)));
    Surface.Reflection = Reflection.rgb * ReflectionColor.rgb * (1 + Mask * ReflectionGain.x);
    Surface.ReflectionShare = Share * Fresnel * (Reflection.a + ReflectionRestrain.x * (1 - Reflection.a));
    Surface.Shine = dot(MaskPicture, ShineChannel) * (1 - OverShare * OverReplaces.x) + OverShine.rgb * OverShare;

    float3 FlatNormal = normalize(Input.Normal);
    float FacingShare = saturate(dot(FlatNormal, ShadowLight.xyz) * 4);
    Surface.LitShare = 1 - (1 - ReadLitShare(Input.WorldPosition.xyz, FlatNormal)) * FacingShare;
    // The shadow of a character does not add to the one that is already there.
    float Shadow = (1 - Surface.LitShare) * ShadowDarkness.y;
    float StandingShadow = dot(tex2D(StandingShadowSampler, ReadUv(Input, StandingShadowUv.x)), StandingShadowChannel) + StandingShadowShift.x;
    Surface.ShadowTint = 1 + max(StandingShadow, Shadow) * (StandingShadowColor.rgb - 1);
    return Surface;
}

float ReadOverShare(PixelInput Input)
{
    return OverVertexShare.x * Input.LastUv.z + dot(tex2D(OverMaskSampler, ReadUv(Input, OverMaskUv.x)), OverMaskChannel);
}

float4 FinishLayers(PixelInput Input, float3 Light, float3 ShadowTint)
{
    return FinishPixel(max(Light * ShadowTint, 0), ReadAlpha(Input.FirstUv.xy) * Input.Light.a, Input.WorldPosition.xyz);
}

// The reflection takes the place of the colour.
float4 LayersPS(PixelInput Input) : SV_TARGET0
{
    LayeredSurface Surface = ReadSurface(Input, normalize(Input.Normal), ReadOverShare(Input));
    float3 Color = lerp(Surface.Color, Surface.Reflection, Surface.ReflectionShare);
    return FinishLayers(Input, Color * Input.Light.rgb, Surface.ShadowTint);
}

// The reflection brightens the colour, less where it is bright already.
float4 LayersScreenPS(PixelInput Input) : SV_TARGET0
{
    LayeredSurface Surface = ReadSurface(Input, normalize(Input.Normal), ReadOverShare(Input));
    float3 Shine = Surface.Reflection * Surface.ReflectionShare;
    float3 Color = Surface.Color * Input.Light.rgb;
    return FinishLayers(Input, Color + Shine - Color * saturate(Shine), Surface.ShadowTint);
}

// The reflection makes the colour lighter or darker.
float4 LayersShiftPS(PixelInput Input) : SV_TARGET0
{
    LayeredSurface Surface = ReadSurface(Input, normalize(Input.Normal), ReadOverShare(Input));
    float3 Color = Surface.Color + (Surface.Reflection - 0.5) * Surface.ReflectionShare;
    return FinishLayers(Input, Color * Input.Light.rgb, Surface.ShadowTint);
}

// Lit by the two lights of the place, on the bumps of the second layer.
float4 LayersLitPS(PixelInput Input) : SV_TARGET0
{
    float OverShare = ReadOverShare(Input);
    float3 Bump = tex2D(NormalSampler, ReadUv(Input, NormalUv.x)).xyz - 0.5;
    Bump = normalize(float3(Bump.xy * NormalPower.x * Input.LastUv.z * lerp(1, OverShare, NormalInOver.x), Bump.z));
    float3 Normal = normalize(Input.Normal);
    float3 Tangent = normalize(Input.Tangent.xyz);
    Normal = normalize(Tangent * Bump.x + cross(Normal, Tangent) * sign(Input.Tangent.w) * Bump.y + Normal * Bump.z);

    LayeredSurface Surface = ReadSurface(Input, Normal, OverShare);
    float Power = lerp(Shininess.x, OverShininess.x, OverShare);
    float3 Light = AmbientColor.rgb + OwnAmbient.rgb;
    float3 Shine = 0;
    for (int L = 0; L < SceneryLightCount; L++)
    {
        float LitShare = 1;
        if (L == 0)
        {
            LitShare = 1 - (1 - Surface.LitShare) * ShadowDarkness.y;
        }

        float Facing = 0.5 * (dot(Surface.Normal, LightDirections[L].xyz) + 1) * lerp(0.2, 1, LitShare);
        Light += LightColors[L].rgb * tex2Dlod(ToneSampler, float4(1 - Facing, 0.5, 0, 0)).rgb;
        Shine += LightColors[L].rgb * pow(max(saturate(dot(Surface.Reflected, LightDirections[L].xyz)), 0.0001), Power) * LitShare;
    }

    float3 Color = lerp(Surface.Color, Surface.Reflection, Surface.ReflectionShare);
    return FinishLayers(Input, (Color * Light + Shine * Surface.Shine) * Input.Light.rgb, Surface.ShadowTint);
}

technique Layers
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 LayersPS();
    }
}

technique LayersScreen
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 LayersScreenPS();
    }
}

technique LayersShift
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 LayersShiftPS();
    }
}

technique LayersLit
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 LayersLitPS();
    }
}
