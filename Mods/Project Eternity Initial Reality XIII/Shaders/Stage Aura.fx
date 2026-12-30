// A character drawn again as light, stronger or in another colour where they turn away from the camera.
#include "Stage Common.fxh"

texture ColorPicture;
sampler ColorSampler = sampler_state
{
    Texture = <ColorPicture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

// It moves the picture of the aura around.
texture PushPicture;
sampler PushSampler = sampler_state
{
    Texture = <PushPicture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

// What the glass is made of: the scene behind it, a picture inside it, and its surroundings.
texture ScenePicture;
sampler SceneSampler = sampler_state
{
    Texture = <ScenePicture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

texture SeenPicture;
sampler SeenSampler = sampler_state
{
    Texture = <SeenPicture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

texture SurroundingsPicture;
sampler SurroundingsSampler = sampler_state
{
    Texture = <SurroundingsPicture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

cbuffer Aura
{
    float4 AuraColor;
    // The least light, how fast it grows toward the outline, 1 to count from the outline, and how much of it is seen only there.
    float4 AuraRim;
    float4 AuraInnerColor;
    float4 AuraOuterColor;
    // How much bigger than the character it is, how much closer to the camera it counts as, then where the picture starts.
    float4 AuraShape;
    // How the picture goes on the model, across then down.
    float4 AuraUv;
};

cbuffer Coat
{
    // The same for the picture that pushes the other one, or for the scene in the edges of the glass.
    float4 PushStart;
    float4 PushUv;
    // How far the picture is pushed, then its size and its place after that.
    float4 Push;
    float4 PushSize;
    float4 PushMove;
    // How far the scene pushes the picture inside the glass, how deep it is, how suddenly it whitens where it turns away, and how much of its colour is left.
    float4 IceShape;
    float4 IceContrast;
    // How much of the glass is seen over what is in its edges.
    float4 IceMix;
};

cbuffer Dissolve
{
    // How the noise, the picture and the one of the edges go on the model: where each starts, then across and down.
    float4 DissolveStart[3];
    float4 DissolveAxis[3];
    // How much is eaten, then how much is left at the left and at the right of the pictures.
    float4 Dissolving;
    // The colour of the edges, then how much of their own colour they keep.
    float4 EdgeColor;
    // How much the first colour of the noise counts, how much is seen where it is eaten and where it is whole, and how bright the edges are.
    float4 DissolveShape;
};

struct AuraPixel
{
    float4 Position : SV_POSITION;
    float3 Normal : TEXCOORD0;
    float3 ToCamera : TEXCOORD1;
    float2 Uv : TEXCOORD2;
    float2 PushUv : TEXCOORD3;
};

AuraPixel AuraVS(VertexInput Input)
{
    AuraPixel Output;
    float4x3 Bone = BlendBones(Input);
    float3 WorldPosition = mul(float4(mul(float4(Input.Position, 1), Bone), 1), World).xyz;
    Output.Normal = normalize(mul(mul(Input.Normal, (float3x3)Bone), (float3x3)World));
    WorldPosition += Output.Normal * AuraShape.x;
    Output.ToCamera = CameraPosition.xyz - WorldPosition;
    Output.Position = mul(float4(WorldPosition, 1), ViewProjection);
    float4 Closer = mul(float4(WorldPosition + normalize(Output.ToCamera) * AuraShape.y, 1), ViewProjection);
    if (Closer.w > 0.0001)
    {
        Output.Position.z = Closer.z / Closer.w * Output.Position.w;
    }

    Output.Uv = Input.FirstUv.x * AuraUv.xy + Input.FirstUv.y * AuraUv.zw + AuraShape.zw;
    Output.PushUv = Input.FirstUv.x * PushUv.xy + Input.FirstUv.y * PushUv.zw + PushStart.xy;
    return Output;
}

// Stronger or in another colour where it turns away from the camera.
float4 GetTurnedColor(AuraPixel Input)
{
    float Facing = abs(dot(normalize(Input.Normal), normalize(Input.ToCamera)));
    float Outline = min(abs(AuraRim.z - Facing), 1);
    Outline = saturate(AuraRim.x + (1 - AuraRim.x) * pow(max(Outline, 0.0001), AuraRim.y));
    float4 Color = lerp(AuraOuterColor, AuraInnerColor, abs(AuraRim.z - Outline));
    Color.a *= 1 + AuraRim.w * (Outline - 1);
    return Color * AuraColor;
}

float4 FinishAura(float4 Color)
{
    return float4(clamp(Color.rgb, 0, BrightestColor) * DrawnLight.x, saturate(Color.a));
}

float4 AuraPS(AuraPixel Input) : SV_TARGET0
{
    return FinishAura(GetTurnedColor(Input) * tex2D(ColorSampler, Input.Uv));
}

float4 AuraWarpPS(AuraPixel Input) : SV_TARGET0
{
    float PushedBy = tex2D(PushSampler, Input.PushUv).a * Push.x;
    return FinishAura(GetTurnedColor(Input) * tex2D(ColorSampler, (Input.Uv + PushedBy) * PushSize.xy + PushMove.xy));
}

// The scene as the game keeps it, where nothing is brighter than white.
float3 ReadScene(float2 Uv)
{
    return tex2D(SceneSampler, Uv).rgb / BrightestColor;
}

// A glass that shows the scene in pieces, black and white where it faces the camera, with all its colours in the edges.
float4 AuraIcePS(AuraPixel Input) : SV_TARGET0
{
    float3 Normal = normalize(Input.Normal);
    float3 FromCamera = -normalize(Input.ToCamera);
    float Turning = 1 - pow(clamp(-dot(FromCamera, Normal), 0.0001, 1), IceShape.z);

    // What is inside slides behind the surface when the camera moves. The game has the same direction for its pictures everywhere.
    float3 PictureWay = 0.57735;
    float2 DeepShift = float2(dot(cross(PictureWay, Normal), FromCamera), dot(PictureWay, FromCamera)) * IceShape.y;
    float3 Inner = tex2D(SeenSampler, Input.Uv + ReadScene(Input.Uv).xy * IceShape.x + DeepShift).rgb;
    float4 Ice = (float4(ReadScene(Input.Uv) * lerp(Turning, 1, Inner), 1) - 0.5) * IceContrast + 0.5;
    Ice = lerp(dot(Ice.rgb, float3(0.3, 0.589, 0.109)), Ice, IceShape.w);
    float4 Edges = float4((ReadScene(Input.PushUv) + tex2D(SurroundingsSampler, FromCamera.xy).rgb) * Turning, 2);
    return FinishAura(lerp(Edges, Ice, IceMix) * AuraColor);
}

float2 PlaceOnModel(float2 Uv, int Picture)
{
    return DissolveStart[Picture].xy + Uv.x * DissolveAxis[Picture].xy + Uv.y * DissolveAxis[Picture].zw;
}

static const float3 Luminance = float3(0.3, 0.59, 0.11);
// How sharp the edges of what is eaten are.
static const float DissolveSharpness = 40;

// A noise eats the picture away, with edges that shine in the colours of another one.
float4 AuraDissolvePS(AuraPixel Input) : SV_TARGET0
{
    float3 Noise = tex2D(PushSampler, PlaceOnModel(Input.Uv, 0)).rgb;
    float3 Eaten = pow(max(Noise, 0.0001), 1 / max(1 - Dissolving.x, 0.001)) * DissolveSharpness;
    float EatenLight = dot(Eaten, Luminance);
    // This one counts on the model itself, before the move of the pictures.
    float Left = lerp(Dissolving.z, Dissolving.y, abs(Input.PushUv.x));
    float Share = (Left - lerp(EatenLight, Eaten.r, DissolveShape.x)) * (DissolveShape.z - DissolveShape.y) + DissolveShape.y;
    float3 Edges = min(Eaten, 1 - Eaten) * DissolveShape.w;
    Edges = lerp(dot(Edges, Luminance), Edges, EdgeColor.a);
    Edges = Edges * (tex2D(SeenSampler, PlaceOnModel(Input.Uv, 2)).rgb - EdgeColor.rgb) + EdgeColor.rgb;
    return FinishAura(float4(tex2D(ColorSampler, PlaceOnModel(Input.Uv, 1)).rgb + Edges, Share) * AuraColor);
}

#define AuraTechnique(TechniqueName, PixelFunction) \
technique TechniqueName \
{ \
    pass P0 \
    { \
        VertexShader = compile vs_4_0 AuraVS(); \
        PixelShader = compile ps_4_0 PixelFunction(); \
    } \
}

AuraTechnique(Aura, AuraPS)
AuraTechnique(AuraWarp, AuraWarpPS)
AuraTechnique(AuraIce, AuraIcePS)
AuraTechnique(AuraDissolve, AuraDissolvePS)
