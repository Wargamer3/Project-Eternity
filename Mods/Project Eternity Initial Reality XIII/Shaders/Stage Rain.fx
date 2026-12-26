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

// What it reflects, and what it reflects as well when the camera goes from one part of the place to another.
#define StageCube(PictureName) \
texture PictureName##Picture; \
samplerCUBE PictureName##Sampler = sampler_state \
{ \
    Texture = <PictureName##Picture>; \
    MinFilter = Linear; \
    MagFilter = Linear; \
    MipFilter = Linear; \
    AddressU = Clamp; \
    AddressV = Clamp; \
};

StageCube(Surroundings);
StageCube(OtherSurroundings);

cbuffer Lights
{
    float4 AmbientColor;
    // The first light is the one that casts the shadow.
    float4 LightDirections[LightCount];
    float4 LightColors[LightCount];
    // How far the water has run down the walls, how much it rains, then how much the wet parts reflect.
    float4 WeatherMove;
    // How much of the first surroundings is seen, beside the other ones.
    float4 ViewMix;
};

cbuffer Material
{
    // The share of the reflection that the alpha of the surroundings makes weaker.
    float4 AroundAlphaShare;
    // A light that it has everywhere, beside the one that is painted.
    float4 BakedAdded;
    float4 BakedScale;
    float4 BakedUv;
    // 1 when the colour of the vertices is the light of the place.
    float4 BakedVertexShare;
    float4 BaseColor;
    float4 DetailNormalPower;
    // How strong the lights of the effects are on it beside the others.
    float4 FlashShare;
    float4 FresnelBias;
    // 1 when the surroundings go over the colour before the lights, like a paint, then how bright they are.
    float4 LitShine;
    float4 NormalPower;
    float4 NormalUv;
    // 1 when the vertices say how strong the relief is.
    float4 NormalVertexShare;
    float4 OverColor;
    float4 OverMaskChannel;
    float4 OverMaskUv;
    float4 OverUv;
    float4 OverVertexShare;
    // 1 for a sky, that the fog of the place does not hide.
    float4 OwnFog;
    // How strongly its own colour goes over the light, then how much of the fog stays away, where the picture of what reflects is white.
    float4 OwnLight;
    float4 OwnLightChannel;
    // 1 when the lights add up as they are, without their squares.
    float4 PlainLight;
    // How much a puddle reflects; its share of the picture of the place, or 1 to spread puddles over what is flat; its size; 1 where there are puddles at all.
    float4 PuddleRange;
    // 1 when the height of the relief comes from its slope: the blue of its picture is something else.
    float4 RiseFromSlope;
    // How much the shadows darken it, beside the lights that they stop.
    float4 ShadowShare;
    float4 ShineRange;
    // 1 when the vertices say how much it reflects, in place of where the puddles are.
    float4 ShineVertexShare;
    float4 StandingShadowChannel;
    float4 StandingShadowColor;
    float4 StandingShadowUv;
    // What reaches it of the first light when nothing stops it.
    float4 SunShare;
    // How much the rings, the marks and the running water show, then how much it reflects where it is wet.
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

// The relief of a machine, whose height is not in its picture.
float3 RaiseBump(float3 Bump)
{
    float2 Slope = Bump.xy - 0.5;
    return float3(Bump.xy, lerp(Bump.z, 0.5 + sqrt(max(0.25 - dot(Slope, Slope), 0.0001)), RiseFromSlope.x));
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

    float BumpPower = NormalPower.x * lerp(1, Input.LastUv.z, NormalVertexShare.x);
    float3 Bump = AddBump(ReadBump(RaiseBump(tex2D(NormalSampler, ReadUv(Input, NormalUv.x)).xyz), BumpPower), ReadBump(tex2D(DetailNormalSampler, Input.FirstUv.xy).xyz, DetailNormalPower.x));
    // Which way it stands, before the water.
    float3 DryNormal = normalize(Tangent * Bump.x + Bitangent * Bump.y + FlatNormal * Bump.z);
    float Flatness = saturate(1.5 * DryNormal.y - 0.5);
    // As in the game, what leans turns away from its own side under the rain.
    float3 Ring = lerp(float3(0, 0, 1), tex2D(RippleSampler, Position.xz / RingSize).xyz, Flatness);
    Bump = AddBump(Bump, ReadBump(lerp(float3(0.5, 0.5, 1), Ring, WetShare.x), RainShare));
    float SideShare = abs(DryNormal.x);
    float2 Fall = float2(1, -Position.y / FlowSize - WeatherMove.x);
    float3 Water = lerp(tex2D(FlowSampler, float2(Position.x, Fall.y)).xyz, tex2D(FlowSampler, float2(Position.z, Fall.y)).xyz, SideShare);
    Bump = AddBump(Bump, ReadBump(Water, WetShare.z * RainShare));
    float3 Normal = normalize(Tangent * Bump.x + Bitangent * Bump.y + FlatNormal * Bump.z);

    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb * BaseColor.rgb;

    // The water makes the walls darker where it leaves its marks, everywhere where it doesn't rain on them.
    float2 Wall = float2(1, -Position.y) / StreakSize;
    float Mark = lerp(tex2D(StreakSampler, float2(Position.x / StreakSize, Wall.y)).x, tex2D(StreakSampler, float2(Position.z / StreakSize, Wall.y)).x, SideShare);
    Mark = lerp(1, lerp(Mark, 1, abs(DryNormal.y)), RainShare);
    Color *= 1 - Mark * 0.5 * WetShare.y;

    float OverShare = OverVertexShare.x * Input.LastUv.z + dot(tex2D(OverMaskSampler, ReadUv(Input, OverMaskUv.x)), OverMaskChannel);
    Color = lerp(Color, tex2D(OverSampler, ReadUv(Input, OverUv.x)).rgb * OverColor.rgb, OverShare);

    float Outline = pow(max(1 - abs(dot(View, Normal)), 0.0001), 5);
    float4 ShinePicture = tex2D(ShineSampler, Input.FirstUv.xy);
    float OwnShare = dot(ShinePicture, OwnLightChannel);
    float3 Reflected = reflect(View, Normal);
    float4 Around = lerp(texCUBE(OtherSurroundingsSampler, Reflected), texCUBE(SurroundingsSampler, Reflected), ViewMix.x);
    float DryShare = saturate(lerp(FresnelBias.x, 1, Outline)) * (ShinePicture.y * ShineRange.x + ShineRange.y) * lerp(1, Around.a, AroundAlphaShare.x)
        * lerp(1, PixelData.RainUv.x, ShineVertexShare.x);
    Color = lerp(Color, Around.rgb * LitShine.y, DryShare * LitShine.x);

    float StandingShadow = saturate(dot(tex2D(StandingShadowSampler, ReadUv(Input, StandingShadowUv.x)), StandingShadowChannel));
    float FacingShare = saturate(dot(FlatNormal, ShadowLight.xyz) * 4);
    float Shadow = (1 - ReadLitShare(Position, FlatNormal)) * FacingShare * ShadowDarkness.y;
    // Only the first light stops at the shadows.
    float LitShare = min(1 - Shadow, SunShare.x * (1 - StandingShadow * (1 - dot(StandingShadowColor.rgb, Brightness))));

    // The light adds up in its own scale, then comes back to the one of the pictures.
    float3 Baked = tex2D(BakedSampler, ReadUv(Input, BakedUv.x)).rgb * BakedScale.rgb * lerp(1, Input.Light.rgb, BakedVertexShare.x) + BakedAdded.rgb;
    float3 AddedLight = PixelData.EffectLight * (1 - max(StandingShadow, Shadow));
    for (int L = 0; L < SceneryLightCount; L++)
    {
        // Measured on two scenes of the game: the scenery takes the root of what the file of the place says, which these colours already are.
        AddedLight += LightColors[L].rgb * saturate(dot(Normal, LightDirections[L].xyz)) * lerp(LitShare, 1, min(L, 1));
    }

    float3 Light = lerp(sqrt(Baked * Baked + AmbientColor.rgb * AmbientColor.rgb + AddedLight), Baked + AmbientColor.rgb + AddedLight, PlainLight.x);
    Color *= lerp(Input.Light.rgb, 1, BakedVertexShare.x);
    float3 OwnColor = Color;
    Color *= Light;

    float WetFresnel = saturate(Outline * 0.8 + 0.2);
    float2 PuddlePlace = lerp(PixelData.RainUv.xy, Position.xz * PuddleRange.z, PuddleRange.y);
    float Puddle = tex2D(PuddleSampler, PuddlePlace).y;
    float PuddleShare = lerp(1, Puddle * PuddleRange.x * lerp(1, saturate(Normal.y), PuddleRange.y), RainShare * PuddleRange.w);
    // The water reflects where it rains, less where it leaves its marks.
    float WetReflection = WetFresnel * PuddleShare * RainShare * WetShare.w * lerp(1, Mark, WetShare.y) * WeatherMove.z;
    float3 Reflection = Around.rgb * (DryShare * (1 - LitShine.x) + WetReflection);
    Color += Reflection - Color * Reflection;

    // No shadow darkens what shines alone.
    float3 ShadowTint = 1 + max(StandingShadow, Shadow) * ShadowShare.x * (StandingShadowColor.rgb - 1);
    Color = lerp(Color * ShadowTint, OwnColor, OwnShare * OwnLight.x);
    return FinishPixelInFog(max(Color, 0), Alpha, Position, 1 - OwnFog.x, 1 - OwnShare * OwnLight.y);
}

technique Rain
{
    pass P0
    {
        VertexShader = compile vs_4_0 RainVS();
        PixelShader = compile ps_5_0 RainPS();
    }
}
