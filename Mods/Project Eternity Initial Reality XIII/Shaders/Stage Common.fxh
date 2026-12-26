// What every shader of the stage shares: the vertices, the pose and the shadow of the characters.
// Pictures, lights and the screen use the same colours: nothing is converted on the way.

#define BoneCount 240
#define EffectLightCount 4

cbuffer Pose
{
    float4x3 Bones[BoneCount];
};

cbuffer Frame
{
    float4x4 World;
    float4x4 ViewProjection;
    float4 CameraPosition;
    float4 FogColor;
    // Start, end, the most it hides (nothing without fog) and how it thickens between the two.
    float4 FogRange;
    float4x4 ShadowViewProjection;
    // How much of its light the stage is drawn with: the finish of the picture gives the rest back.
    float4 DrawnLight;
    // Size of a texel, height of the offset along the normal, depth offset, and whether a shadow is cast.
    float4 ShadowSettings;
    float4 ShadowLight;
    // How dark the shadow of the characters is on themselves, then on the scenery.
    float4 ShadowDarkness;
    float4 Opacity;
    // Alpha of the pixels that are drawn, lowest and highest, and whether hair only gives its distance.
    float4 AlphaRange;
    float4 UvOffset;
    // The lights of the effects: where they are, then how fast they fade; their colour, then how far they reach; how many there are.
    float4 EffectLightPlaces[EffectLightCount];
    float4 EffectLightColors[EffectLightCount];
    float4 EffectLightNumber;
};

struct VertexInput
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float4 Tangent : TANGENT0;
    float4 Light : COLOR0;
    float4 FirstUv : TEXCOORD0;
    float3 LastUv : TEXCOORD1;
    uint4 Joints : BLENDINDICES0;
    float4 Weights : BLENDWEIGHT0;
};

struct PixelInput
{
    float4 Position : SV_POSITION;
    float3 Normal : TEXCOORD0;
    float4 Tangent : TEXCOORD1;
    float4 Light : TEXCOORD2;
    float4 FirstUv : TEXCOORD3;
    float3 LastUv : TEXCOORD4;
    // The height in the model is in w.
    float4 WorldPosition : TEXCOORD5;
};

float4x3 BlendBones(VertexInput Input)
{
    return Bones[Input.Joints.x] * Input.Weights.x + Bones[Input.Joints.y] * Input.Weights.y
        + Bones[Input.Joints.z] * Input.Weights.z + Bones[Input.Joints.w] * Input.Weights.w;
}

// The colour of the shine that the lights of the effects make on a material, then how sharp it is.
float4 LampShine;

// Over 0 for the cloths that are lit on the side that the camera sees: how fast they turn from one side to the other.
float4 LampSides;

// The lights of the effects make brighter what the other lights already show.
float3 GetEffectLight(float3 Position, float3 Normal)
{
    float3 Light = 1;
    [branch]
    if (EffectLightNumber.x > 0)
    {
        float3 Facing = normalize(Normal);
        if (LampSides.x > 0)
        {
            Facing *= clamp(-dot(Facing, ViewProjection._14_24_34) * LampSides.x, -1, 1);
        }

        float3 Reflected = reflect(normalize(Position - CameraPosition.xyz), Facing);
        for (int L = 0; L < EffectLightCount; L++)
        {
            float3 Way = EffectLightPlaces[L].xyz - Position;
            float Distance = max(length(Way), 0.001);
            float Reach = max(EffectLightColors[L].w, 0.001);
            float Strength = max(Reach - Distance, 0) / (Reach * pow(Distance, EffectLightPlaces[L].w));
            float3 Shine = LampShine.rgb * pow(max(dot(Reflected, Way / Distance), 0.0001), LampShine.w);
            Light += step(L + 0.5, EffectLightNumber.x) * EffectLightColors[L].rgb * Strength * (saturate(dot(Facing, Way / Distance)) + Shine);
        }
    }

    return Light;
}

PixelInput StageVS(VertexInput Input)
{
    PixelInput Output;
    float4x3 Bone = BlendBones(Input);
    float3 ModelPosition = mul(float4(Input.Position, 1), Bone);
    float4 WorldPosition = mul(float4(ModelPosition, 1), World);
    Output.Position = mul(WorldPosition, ViewProjection);
    Output.Normal = mul(mul(Input.Normal, (float3x3)Bone), (float3x3)World);
    Output.Tangent = float4(mul(mul(Input.Tangent.xyz, (float3x3)Bone), (float3x3)World), Input.Tangent.w);
    Output.Light = float4(Input.Light.rgb * GetEffectLight(WorldPosition.xyz, Output.Normal), Input.Light.a);
    Output.FirstUv = Input.FirstUv + float4(UvOffset.xy, 0, 0);
    Output.LastUv = Input.LastUv;
    Output.WorldPosition = float4(WorldPosition.xyz, ModelPosition.y);
    return Output;
}

texture AlphaPicture;
sampler AlphaSampler = sampler_state
{
    Texture = <AlphaPicture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

float4 AlphaChannel;

float ReadAlpha(float2 Uv)
{
    return dot(tex2D(AlphaSampler, Uv), AlphaChannel);
}

// Keeps only the pixels that are there enough to be drawn.
void KeepAlpha(float Alpha)
{
    clip(Alpha - AlphaRange.x);
    clip(AlphaRange.y - Alpha);
}

texture ShadowPicture;
sampler ShadowSampler = sampler_state
{
    Texture = <ShadowPicture>;
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

float ReadShadowRow(float2 Texel, float Depth, float Share)
{
    float2 Uv = Texel * ShadowSettings.x;
    float First = step(Depth, tex2Dlod(ShadowSampler, float4(Uv, 0, 0)).x);
    float Second = step(Depth, tex2Dlod(ShadowSampler, float4(Uv + float2(ShadowSettings.x, 0), 0, 0)).x);
    float Third = step(Depth, tex2Dlod(ShadowSampler, float4(Uv + float2(ShadowSettings.x * 2, 0), 0, 0)).x);
    float Fourth = step(Depth, tex2Dlod(ShadowSampler, float4(Uv + float2(ShadowSettings.x * 3, 0), 0, 0)).x);
    return First * (1 - Share) + Second + Third + Fourth * Share;
}

// 1 in the light, 0 in the shadow of a character.
float ReadLitShare(float3 Position, float3 Normal)
{
    float4 ShadowPosition = mul(float4(Position + Normal * ShadowSettings.y, 1), ShadowViewProjection);
    float2 Uv = ShadowPosition.xy * float2(0.5, -0.5) + 0.5;
    float2 Border = min(Uv, 1 - Uv);
    float IsCovered = step(0.01, min(Border.x, Border.y)) * step(ShadowPosition.z, 0.999) * ShadowSettings.w;
    float Depth = ShadowPosition.z - ShadowSettings.z;

    float2 Texel = Uv / ShadowSettings.x - 0.5;
    float2 Corner = floor(Texel);
    float2 Share = Texel - Corner;
    Corner -= 0.5;
    float LitShare = ReadShadowRow(Corner, Depth, Share.x) * (1 - Share.y) + ReadShadowRow(Corner + float2(0, 1), Depth, Share.x)
        + ReadShadowRow(Corner + float2(0, 2), Depth, Share.x) + ReadShadowRow(Corner + float2(0, 3), Depth, Share.x) * Share.y;
    return lerp(1, LitShare / 9, IsCovered);
}

// The brightest colour of the picture before the glow, measured on the game's own pictures. What is over white makes the glow stronger.
static const float BrightestColor = 1.375;

// FogPart: how much of the fog reaches the material. FogLimit: how much of the most it can hide it hides at last.
float4 FinishPixelInFog(float3 Color, float Alpha, float3 Position, float FogPart, float FogLimit)
{
    // How far in front of the camera, as the game measures it.
    float Depth = mul(float4(Position, 1), ViewProjection).w;
    float FogShare = min(pow(saturate((Depth - FogRange.x) / max(0.001, FogRange.y - FogRange.x)), FogRange.w), FogRange.z * FogLimit);
    return float4(clamp(lerp(Color, FogColor.rgb, FogShare * FogPart), 0, BrightestColor) * DrawnLight.x, Alpha * Opacity.x);
}

float4 FinishPixel(float3 Color, float Alpha, float3 Position)
{
    return FinishPixelInFog(Color, Alpha, Position, 1, 1);
}
