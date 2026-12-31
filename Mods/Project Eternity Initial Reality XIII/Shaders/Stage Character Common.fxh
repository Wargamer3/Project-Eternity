// What the shaders of the characters share: their pictures, the lights of the scene and how a surface receives them.
#include "Stage Common.fxh"

#define LightCount 4
#define MeasuredNumberCount 9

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
    // The first light is the one that casts the shadow, unless the lamp does.
    float4 LightDirections[LightCount];
    float4 LightColors[LightCount];
    // Where a lamp is, then how fast it fades; its colour, then 0 without a lamp for this model, 1 with one, 2 when it is the one that casts the shadow.
    float4 LampPlace;
    float4 LampColor;
    // 1 in a place where the squares of the lights add up, as in FF13-2.
    float4 LightRoot;
    // From where the eyes of the model catch the light: it follows the bone of an eye.
    float4 CatchDirection;
    // The light that was measured in the place where the model stands: nine numbers for each colour (spherical harmonics).
    float4 MeasuredLight[MeasuredNumberCount];
    // The base of the skeleton, then 1 when there is some of that light.
    float4 MeasuredLightRoot;
};

// The settings that every material of a character has.
cbuffer CharacterMaterial
{
    float4 AmbientPower;
    // How much of the light of the place a material takes, how much of it it reflects on its outline, and what is left of this reflection seen from the front.
    float4 MeasuredLightShare;
    float4 NormalPower;
    float4 ReflectionRestrain;
};

struct LitSurface
{
    float3 Normal;
    float3 View;
    float3 Reflected;
    float FacingView;
    float LitShare;
    float3 Ambient;
    // The light of the place that the outline reflects.
    float3 OutlineLight;
    // How much of the ambient light comes from the surroundings.
    float SurroundingsShare;
    float3 LampDirection;
    float3 LampLight;
    float LampLitShare;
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

// The light of the place on one side of a model. Where a point is around the body counts too, so the light turns around the whole of it and not only around its folds.
float3 ReadMeasuredLight(float3 Position, float3 Normal)
{
    float3 Way = normalize(normalize(Position - MeasuredLightRoot.xyz) * 0.5 + Normal);
    float3 Light = MeasuredLight[0].rgb * 0.886227 - MeasuredLight[6].rgb * 0.247708;
    Light += (MeasuredLight[1].rgb * Way.y + MeasuredLight[2].rgb * Way.z + MeasuredLight[3].rgb * Way.x) * 1.023328;
    Light += (MeasuredLight[4].rgb * Way.x * Way.y + MeasuredLight[5].rgb * Way.y * Way.z + MeasuredLight[7].rgb * Way.x * Way.z) * 0.858086;
    return Light + MeasuredLight[6].rgb * Way.z * Way.z * 0.743125 + MeasuredLight[8].rgb * (Way.x * Way.x - Way.y * Way.y) * 0.429043;
}

LitSurface ReadSurface(PixelInput Input, float3 Normal)
{
    LitSurface Surface;
    Surface.Normal = Normal;
    Surface.View = normalize(Input.WorldPosition.xyz - CameraPosition.xyz);
    Surface.Reflected = reflect(Surface.View, Normal);
    Surface.FacingView = saturate(dot(-Surface.View, Normal));
    Surface.LampDirection = 0;
    Surface.LampLight = 0;
    [branch]
    if (LampColor.w > 0)
    {
        float3 LampWay = LampPlace.xyz - Input.WorldPosition.xyz;
        float LampDistance = max(length(LampWay), 0.001);
        Surface.LampDirection = LampWay / LampDistance;
        Surface.LampLight = LampColor.rgb / pow(LampDistance, LampPlace.w);
    }

    float LampShadow = saturate(LampColor.w - 1);
    // A shadow stronger than 1 only gets dark sooner: the light never goes under 0.
    float LitShare = max(1 - (1 - ReadLitShare(Input.WorldPosition.xyz, normalize(Input.Normal))) * ShadowDarkness.x, 0);
    Surface.LitShare = lerp(LitShare, 1, LampShadow);
    Surface.LampLitShare = lerp(1, LitShare, LampShadow);
    // The sides away from the light take more of the colour of the surroundings.
    Surface.SurroundingsShare = 1 - (0.5 + 0.5 * dot(Normal, lerp(LightDirections[0].xyz, Surface.LampDirection, LampShadow)) * ShadowSettings.w);
    Surface.SurroundingsShare *= AmbientPower.x * 0.5;
    Surface.Ambient = AmbientColor.rgb + texCUBElod(AmbientSampler, float4(Normal, 0)).rgb * Surface.SurroundingsShare;
    Surface.OutlineLight = 0;
    [branch]
    if (MeasuredLightRoot.w > 0)
    {
        // It is already the square of a light, see AddUp.
        float3 PlaceLight = ReadMeasuredLight(Input.WorldPosition.xyz, Normal) * MeasuredLightShare.x;
        Surface.Ambient = sqrt(max(Surface.Ambient * Surface.Ambient + PlaceLight, 0));
        float Outline = lerp(MeasuredLightShare.z, 1, pow(max(1 - abs(dot(Surface.View, Normal)), 0.0001), 5));
        Surface.OutlineLight = max(PlaceLight, 0) * Outline;
    }

    return Surface;
}

float4 ReadReflection(LitSurface Surface)
{
    float4 Reflection = texCUBE(SurroundingsSampler, Surface.Reflected);
    Reflection.a += ReflectionRestrain.x * (1 - Reflection.a);
    return Reflection;
}

// FF13 adds the lights as they are. FF13-2 adds them as the eye does: their squares and the one of the ambient light, then the root of the sum.
float3 AddUp(LitSurface Surface, float3 Light, float3 SquaredLight)
{
    float3 Whole = sqrt(SquaredLight + Surface.Ambient * Surface.Ambient);
    return lerp(Light, Whole - Surface.Ambient, LightRoot.x);
}

float3 GetPlainLight(LitSurface Surface)
{
    float3 Light = Surface.LampLight * saturate(dot(Surface.Normal, Surface.LampDirection)) * Surface.LampLitShare;
    float3 SquaredLight = Light * Surface.LampLight;
    for (int L = 0; L < LightCount; L++)
    {
        float LitShare = saturate(dot(Surface.Normal, LightDirections[L].xyz));
        if (L == 0)
        {
            LitShare *= Surface.LitShare;
        }

        Light += LightColors[L].rgb * LitShare;
        SquaredLight += LightColors[L].rgb * LightColors[L].rgb * LitShare;
    }

    return AddUp(Surface, Light, SquaredLight);
}

// ToneShare mixes the plain light with the tone picture, which softens the edge of the shade.
// ShadowTone is what is left of the tone in a shadow.
float3 GetTonedLight(LitSurface Surface, float ToneShare, float ShadowTone)
{
    float3 Light = 0;
    float3 SquaredLight = 0;
    [branch]
    if (LampColor.w > 0)
    {
        float LampFacing = dot(Surface.Normal, Surface.LampDirection);
        float LampToneFacing = 0.5 * (LampFacing + 1) * lerp(ShadowTone, 1, Surface.LampLitShare);
        float3 LampTone = tex2Dlod(ToneSampler, float4(1 - LampToneFacing, 0.5, 0, 0)).rgb;
        Light = Surface.LampLight * lerp(saturate(LampFacing) * Surface.LampLitShare, LampTone, ToneShare);
        SquaredLight = Light * Surface.LampLight * Surface.LampLitShare;
    }

    for (int L = 0; L < LightCount; L++)
    {
        float Facing = dot(Surface.Normal, LightDirections[L].xyz);
        float LitShare = 1;
        if (L == 0)
        {
            LitShare = Surface.LitShare;
        }

        float ToneFacing = 0.5 * (Facing + 1) * lerp(ShadowTone, 1, LitShare);
        float3 Tone = tex2Dlod(ToneSampler, float4(1 - ToneFacing, 0.5, 0, 0)).rgb;
        float3 AddedLight = LightColors[L].rgb * lerp(saturate(Facing) * LitShare, Tone, ToneShare);
        Light += AddedLight;
        // FF13-2 takes the shadow away once in the tone picture, then once more from what comes out of it.
        SquaredLight += LightColors[L].rgb * AddedLight * LitShare;
    }

    return AddUp(Surface, Light, SquaredLight);
}

// How much of the shine of a light the shadow leaves. In FF13-2, it also hides a part of the shine of the lights that cast none.
float GetShineShare(LitSurface Surface, int LightIndex)
{
    float ShineShare = lerp(1, sqrt(Surface.LitShare), LightRoot.x);
    if (LightIndex == 0)
    {
        ShineShare = Surface.LitShare;
    }

    return ShineShare;
}

float3 GetSpecular(LitSurface Surface, float Power)
{
    float3 Specular = Surface.LampLight * pow(max(saturate(dot(Surface.Reflected, Surface.LampDirection)), 0.0001), Power) * Surface.LampLitShare;
    for (int L = 0; L < LightCount; L++)
    {
        float Shine = pow(max(saturate(dot(Surface.Reflected, LightDirections[L].xyz)), 0.0001), Power);
        Specular += LightColors[L].rgb * Shine * GetShineShare(Surface, L);
    }

    return Specular;
}

// Most scenes have less lights than there is room for.
bool IsLightOn(int LightIndex)
{
    return dot(LightColors[LightIndex].rgb, 1) > 0;
}

// The shine as FF13-2 adds it: the root of the sum of the squares, so it spreads wider than the one of FF13.
float3 GetRootSpecular(LitSurface Surface, float Power)
{
    float3 Specular = Surface.LampLight * Surface.LampLight * pow(max(saturate(dot(Surface.Reflected, Surface.LampDirection)), 0.0001), Power) * Surface.LampLitShare;
    for (int L = 0; L < LightCount; L++)
    {
        [branch]
        if (IsLightOn(L))
        {
            float Shine = pow(max(saturate(dot(Surface.Reflected, LightDirections[L].xyz)), 0.0001), Power);
            float3 ShineColor = LightColors[L].rgb * GetShineShare(Surface, L);
            Specular += ShineColor * ShineColor * Shine;
        }
    }

    return sqrt(Specular);
}

// The spark in the eyes of FF13-2. It has the colour of the lights but not their place: it always comes from in front of the face, a little above.
float3 GetCatchLight(LitSurface Surface, float Power)
{
    float Spark = pow(max(saturate(dot(normalize(Surface.Normal + Surface.View * 0.5), CatchDirection.xyz)), 0.0001), Power);
    float3 Light = Surface.LampLight * Surface.LampLight * Surface.LampLitShare;
    for (int L = 0; L < LightCount; L++)
    {
        float LitShare = 1;
        if (L == 0)
        {
            LitShare = Surface.LitShare;
        }

        Light += LightColors[L].rgb * LightColors[L].rgb * LitShare;
    }

    return sqrt(Light * Spark);
}

// How bright the lights are on a surface, for the small hairs of FF13-2 to glow only where some comes.
float GetBrightness(LitSurface Surface)
{
    float3 Light = Surface.LampLight * Surface.LampLight * saturate(dot(Surface.Normal, Surface.LampDirection)) * Surface.LampLitShare;
    for (int L = 0; L < LightCount; L++)
    {
        float Facing = saturate(dot(Surface.Normal, LightDirections[L].xyz));
        if (L == 0)
        {
            Facing *= Surface.LitShare;
        }

        Light += LightColors[L].rgb * LightColors[L].rgb * Facing;
    }

    return dot(Light * 2 + Surface.Ambient, float3(0.299, 0.587, 0.114));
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

// The samples of a pixel that hair fills, when it fills none to all four of them.
static const uint FilledSamples[5] = { 0, 1, 9, 11, 15 };
