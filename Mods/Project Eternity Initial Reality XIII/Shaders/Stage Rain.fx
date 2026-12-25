// The scenery of FF13-2, dry or in the rain: the light of the weather is painted in a picture of its own, water makes rings and puddles on what is flat, runs down the walls and
// reflects the surroundings.
#include "Stage Common.fxh"

#define LightCount 4
#define SceneryLightCount 2

#define StagePicture(PictureName) \
texture PictureName##Picture; \
sampler PictureName##Sampler = sampler_state \
{ \
    Texture = <PictureName##Picture>; \
    MinFilter = Anisotropic; \
    MagFilter = Linear; \
    MipFilter = Linear; \
    MaxAnisotropy = 8; \
    AddressU = Wrap; \
    AddressV = Wrap; \
}

StagePicture(Color);
// A second layer, that goes over the first one where a picture or the vertices say it.
StagePicture(Over);
StagePicture(OverMask);
// How much each part reflects.
StagePicture(Shine);
// The light that the place gets from the sky and from its lamps.
StagePicture(Baked);
StagePicture(StandingShadow);
StagePicture(Normal);
StagePicture(DetailNormal);
StagePicture(Puddle);
// Those of the weather: the rings that the drops make in the water, the marks of the water on the walls, the water that runs down.
StagePicture(Ripple);
StagePicture(Streak);
StagePicture(Flow);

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

cbuffer Lights
{
    float4 AmbientColor;
    // The first light is the one that casts the shadow.
    float4 LightDirections[LightCount];
    float4 LightColors[LightCount];
    // How far the water has run down the walls, how much it rains, then how much the wet parts reflect.
    float4 WeatherMove;
};

cbuffer Material
{
    float4 BakedScale;
    float4 BakedUv;
    // 1 when the colour of the vertices is the light of the place.
    float4 BakedVertexShare;
    float4 BaseColor;
    float4 DetailNormalPower;
    // How strong the lights of the effects are on it beside the others.
    float4 FlashShare;
    float4 FresnelBias;
    float4 NormalPower;
    float4 OverColor;
    float4 OverMaskChannel;
    float4 OverMaskUv;
    float4 OverVertexShare;
    // How much more a puddle reflects; its share of the picture of the place, or 1 to spread puddles over what is flat; its size.
    float4 PuddleRange;
    float4 ShineRange;
    float4 StandingShadowChannel;
    float4 StandingShadowColor;
    float4 StandingShadowUv;
    // How much the rings, the marks and the running water show, then 1 for a surface that reflects like water.
    float4 WetShare;
};

// What is flat has rings and puddles, what stands has running water.
static const float RingSize = 1.3;
static const float StreakSize = 5;
static const float FlowSize = 2.5;
static const float3 Brightness = float3(0.299, 0.587, 0.114);

struct RainVertexInput
{
    VertexInput Stage;
    // The position in the picture of the puddles, then how much it rains there.
    float3 RainUv : TEXCOORD2;
};

struct RainPixelInput
{
    PixelInput Stage;
    float3 RainUv : TEXCOORD6;
    float3 EffectLight : TEXCOORD7;
};

RainPixelInput RainVS(RainVertexInput Input)
{
    RainPixelInput Output;
    Output.Stage = StageVS(Input.Stage);
    Output.RainUv = Input.RainUv;
    // The lights of the effects add up with the others here, so lightning makes the dark ground white.
    float3 EffectLight = GetEffectLight(Output.Stage.WorldPosition.xyz, Output.Stage.Normal) - 1;
    Output.EffectLight = EffectLight * EffectLight * FlashShare.x;
    Output.Stage.Light = Input.Stage.Light;
    return Output;
}

float2 ReadUv(PixelInput Input, float UvIndex)
{
    float2 Uv = lerp(Input.FirstUv.xy, Input.FirstUv.zw, saturate(UvIndex));
    return lerp(Uv, Input.LastUv.xy, saturate(UvIndex - 1));
}

float3 ReadBump(float3 Bump, float Power)
{
    return normalize(float3((Bump.xy - 0.5) * max(Power, 0.0001), max(Bump.z - 0.5, 0.0001)));
}

float3 AddBump(float3 Bump, float3 AddedBump)
{
    return normalize(Bump * AddedBump.z + float3(AddedBump.xy, 0));
}

float4 RainPS(RainPixelInput PixelData) : SV_TARGET0
{
    PixelInput Input = PixelData.Stage;
    float Alpha = ReadAlpha(Input.FirstUv.xy) * Input.Light.a;
    KeepAlpha(Alpha);

    float3 Position = Input.WorldPosition.xyz;
    float3 View = normalize(Position - CameraPosition.xyz);
    float RainShare = saturate(PixelData.RainUv.z) * WeatherMove.y;
    float3 FlatNormal = normalize(Input.Normal);
    float3 Tangent = normalize(Input.Tangent.xyz);
    float3 Bitangent = cross(FlatNormal, Tangent) * sign(Input.Tangent.w);

    float3 Bump = AddBump(ReadBump(tex2D(NormalSampler, Input.FirstUv.xy).xyz, NormalPower.x), ReadBump(tex2D(DetailNormalSampler, Input.FirstUv.xy).xyz, DetailNormalPower.x));
    float Flatness = saturate(1.5 * dot(float3(Tangent.y, Bitangent.y, FlatNormal.y), Bump) - 0.5);
    float3 Ring = lerp(float3(0.5, 0.5, 1), tex2D(RippleSampler, Position.xz / RingSize).xyz, Flatness);
    Bump = AddBump(Bump, ReadBump(Ring, WetShare.x * RainShare));
    float SideShare = abs(FlatNormal.x);
    float2 Fall = float2(1, -Position.y / FlowSize - WeatherMove.x);
    float3 Water = lerp(tex2D(FlowSampler, float2(Position.x, Fall.y)).xyz, tex2D(FlowSampler, float2(Position.z, Fall.y)).xyz, SideShare);
    Bump = AddBump(Bump, ReadBump(Water, WetShare.z * RainShare));
    float3 Normal = normalize(Tangent * Bump.x + Bitangent * Bump.y + FlatNormal * Bump.z);

    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb * BaseColor.rgb;
    float OverShare = OverVertexShare.x * Input.LastUv.z + dot(tex2D(OverMaskSampler, ReadUv(Input, OverMaskUv.x)), OverMaskChannel);
    Color = lerp(Color, tex2D(OverSampler, Input.FirstUv.xy).rgb * OverColor.rgb, OverShare);

    // The water makes the walls darker where it leaves its marks, everywhere where it doesn't rain on them.
    float2 Wall = float2(1, -Position.y) / StreakSize;
    float Mark = lerp(tex2D(StreakSampler, float2(Position.x / StreakSize, Wall.y)).x, tex2D(StreakSampler, float2(Position.z / StreakSize, Wall.y)).x, SideShare);
    Mark = lerp(1, lerp(Mark, 1, abs(FlatNormal.y)), RainShare);
    Color *= 1 - Mark * 0.5 * WetShare.y;

    float StandingShadow = saturate(dot(tex2D(StandingShadowSampler, ReadUv(Input, StandingShadowUv.x)), StandingShadowChannel));
    float FacingShare = saturate(dot(FlatNormal, ShadowLight.xyz) * 4);
    float Shadow = (1 - ReadLitShare(Position, FlatNormal)) * FacingShare * ShadowDarkness.y;
    float LitShare = 1 - max(StandingShadow, Shadow);

    // The light adds up in its own scale, then comes back to the one of the pictures.
    float3 Baked = tex2D(BakedSampler, ReadUv(Input, BakedUv.x)).rgb * BakedScale.x * lerp(1, Input.Light.rgb, BakedVertexShare.x);
    float3 Light = Baked * Baked + AmbientColor.rgb * AmbientColor.rgb;
    Light += PixelData.EffectLight * LitShare;
    for (int L = 0; L < SceneryLightCount; L++)
    {
        Light += LightColors[L].rgb * saturate(dot(Normal, LightDirections[L].xyz)) * LitShare;
    }

    Color = sqrt(max(Color * Color * Light, 0.000001)) * lerp(Input.Light.rgb, 1, BakedVertexShare.x);

    float Outline = pow(max(1 - abs(dot(View, Normal)), 0.0001), 5);
    float Fresnel = saturate(lerp(FresnelBias.x, 1, Outline));
    float WetFresnel = saturate(Outline * 0.8 + 0.2);
    float ShineShare = tex2D(ShineSampler, Input.FirstUv.xy).y * ShineRange.x + ShineRange.y;
    float2 PuddlePlace = lerp(PixelData.RainUv.xy, Position.xz * PuddleRange.z, PuddleRange.y);
    float Puddle = tex2D(PuddleSampler, PuddlePlace).y;
    float PuddleShare = lerp(1 + Puddle * PuddleRange.x, lerp(1, Puddle * PuddleRange.x * saturate(FlatNormal.y), RainShare), PuddleRange.y);
    float4 Around = texCUBE(SurroundingsSampler, reflect(View, Normal));
    float3 DryReflection = Around.rgb * Around.a * Fresnel;
    float3 WetReflection = Around.rgb * WetFresnel * PuddleShare * WeatherMove.z;
    float3 Reflection = lerp(DryReflection, WetReflection, WetShare.w) * ShineShare;
    Color += Reflection - Color * saturate(Reflection);

    float3 ShadowTint = 1 + max(StandingShadow, Shadow) * (StandingShadowColor.rgb - 1);
    return FinishPixel(max(Color * ShadowTint, 0), Alpha, Position);
}

technique Rain
{
    pass P0
    {
        VertexShader = compile vs_4_0 RainVS();
        PixelShader = compile ps_5_0 RainPS();
    }
}
