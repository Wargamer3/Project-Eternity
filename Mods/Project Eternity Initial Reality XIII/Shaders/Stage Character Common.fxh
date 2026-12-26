// What the shaders of the characters share: their pictures, the lights of the scene and how a surface receives them.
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
};

// How bright a light looks, for the ambient light to leave it its place.
static const float3 LightShare = float3(0.1047, 0.20548, 0.039916);

// The settings that every material of a character has.
cbuffer CharacterMaterial
{
    float4 AmbientPower;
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
    float3 Whole = sqrt(SquaredLight + Surface.Ambient * Surface.Ambient * saturate(1 - dot(SquaredLight, LightShare)));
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
        SquaredLight = Light * Surface.LampLight;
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
        SquaredLight += LightColors[L].rgb * AddedLight;
    }

    return AddUp(Surface, Light, SquaredLight);
}

float3 GetSpecular(LitSurface Surface, float Power)
{
    float3 Specular = Surface.LampLight * pow(max(saturate(dot(Surface.Reflected, Surface.LampDirection)), 0.0001), Power) * Surface.LampLitShare;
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

// The samples of a pixel that hair fills, when it fills none to all four of them.
static const uint FilledSamples[5] = { 0, 1, 9, 11, 15 };
