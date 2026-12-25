// The layers of the effects: light, magic circles, sparks, and what bends or blurs the scene behind them.
// The stage chooses how each picture is repeated, so the samplers say nothing of it.
texture ColorPicture;
sampler ColorSampler : register(s0) = sampler_state
{
    Texture = <ColorPicture>;
};

// The one that pushes the first one around.
texture PushPicture;
sampler PushSampler : register(s1) = sampler_state
{
    Texture = <PushPicture>;
};

// What a glass shows: a picture, or the scene.
texture SeenPicture;
sampler SeenSampler : register(s2) = sampler_state
{
    Texture = <SeenPicture>;
};

// How far each pixel of the scene is.
texture DistancePicture;
sampler DistanceSampler : register(s3) = sampler_state
{
    Texture = <DistancePicture>;
};

// The colours of the light in some ice.
texture PrismPicture;
sampler PrismSampler : register(s4) = sampler_state
{
    Texture = <PrismPicture>;
};

cbuffer Vfx
{
    float4x4 ViewProjection;
    float4 CameraPosition;
    // How much closer to the camera the triangles count as.
    float4 Nearer;
    float4 Push;
    float4 PushSize;
    float4 PushMove;
    // Where the middle of a glass is on the screen, how much it bends along its normal and how big it shows what is behind it.
    float4 Bend;
    // How bright what a glass shows is.
    float4 SeenBrightness;
    float4 BlurColor;
    // The point a blur starts from, its strength, and how much wider than high the screen is.
    float4 BlurCenter;
    // The fog of the scene, for the layers that belong to the place: its colour, then where it starts, where it ends, the most it hides and how it thickens.
    float4 FogColor;
    float4 FogRange;
    float4 PixelSize;
    // How far the noise pushes the ice inside, nothing, how suddenly it whitens where it turns away, and how much of its colour is left.
    float4 IceShape;
    float4 IceContrast;
    // How much of the ice is seen over its prism.
    float4 IceMix;
    // How a layer thins out near what is behind it: how suddenly, how much for each metre, how much further it counts what is behind. Nothing when the first one is 0.
    float4 SoftEdge;
    // How the colour goes from the inner one to the outer one where the triangles turn away from the camera: its least share, how suddenly, whether it is the other way, and how much it hides.
    float4 Turned;
    float4 TurnedInnerColor;
    float4 TurnedOuterColor;
    // How much of the blur is seen in the middle, how far its ring is, and how much is seen there.
    float4 BlurRing;
    // How much of its light the stage is drawn with: the finish of the picture gives the rest back.
    float4 DrawnLight;
};

struct VfxVertex
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float4 Color : COLOR0;
    float4 Uv : TEXCOORD0;
};

// A point of a drawing that has many copies, then what each copy has of its own, see StageVfxMember.
struct FlockVertex
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float4 Color : COLOR0;
    float4 Uv : TEXCOORD0;
    float4 PlaceX : TEXCOORD1;
    float4 PlaceY : TEXCOORD2;
    float4 PlaceZ : TEXCOORD3;
    float4 SlopeX : TEXCOORD4;
    float4 SlopeY : TEXCOORD5;
    float4 SlopeZ : TEXCOORD6;
    float4 MemberColor : TEXCOORD7;
    float4 PictureWays : TEXCOORD8;
};

struct VfxPixel
{
    float4 Position : SV_POSITION;
    float4 Color : TEXCOORD0;
    float4 Uv : TEXCOORD1;
    // Its place on the screen, that is not divided yet, and its slope there.
    float4 ScreenPlace : TEXCOORD2;
    float2 Slope : TEXCOORD3;
    // How much it turns to the camera.
    float Facing : TEXCOORD4;
};

struct ScreenPixel
{
    float4 Position : SV_POSITION;
    float2 Uv : TEXCOORD0;
};

// The brightest colour of the picture before the glow, as in the other shaders of the stage.
static const float BrightestColor = 1.375;
static const int BlurSampleCount = 16;

VfxPixel VfxVS(VfxVertex Input)
{
    VfxPixel Output;
    Output.Position = mul(float4(Input.Position, 1), ViewProjection);
    Output.ScreenPlace = Output.Position;
    float3 ToCamera = CameraPosition.xyz - Input.Position;
    float4 Closer = mul(float4(Input.Position + ToCamera / max(length(ToCamera), 0.0001) * Nearer.x, 1), ViewProjection);
    if (Closer.w > 0.0001)
    {
        Output.Position.z = Closer.z / Closer.w * Output.Position.w;
    }

    // The game puts the fog in the colour that multiplies the picture.
    float FogShare = min(pow(saturate((Output.Position.w - FogRange.x) / max(0.001, FogRange.y - FogRange.x)), max(0.001, FogRange.w)), FogRange.z);
    Output.Facing = dot(ToCamera, Input.Normal) / max(length(ToCamera) * length(Input.Normal), 0.0001);
    float TurnedShare = saturate(lerp(pow(clamp(abs(Turned.z - abs(Output.Facing)), 0.0001, 1), Turned.y), 1, Turned.x));
    float4 TurnedColor = lerp(TurnedOuterColor, TurnedInnerColor, abs(Turned.z - TurnedShare));
    TurnedColor.a *= Turned.w * (TurnedShare - 1) + 1;
    Output.Color = Input.Color * TurnedColor;
    Output.Color.rgb = lerp(Output.Color.rgb, FogColor.rgb, FogShare);
    Output.Uv = Input.Uv;
    Output.Slope = mul(float4(Input.Normal, 0), ViewProjection).xy;
    return Output;
}

VfxPixel IceVS(FlockVertex Input)
{
    VfxVertex Placed;
    float4 Point = float4(Input.Position, 1);
    Placed.Position = float3(dot(Point, Input.PlaceX), dot(Point, Input.PlaceY), dot(Point, Input.PlaceZ));
    float3x3 SlopeTurn = float3x3(Input.SlopeX.xyz, Input.SlopeY.xyz, Input.SlopeZ.xyz);
    Placed.Normal = mul(SlopeTurn, Input.Normal);
    Placed.Color = Input.Color * Input.MemberColor;

    // What is inside the ice slides behind what is on it when the camera moves. The game has no direction for the pictures of its ice: it takes the same one everywhere.
    float3 PictureWay = mul(SlopeTurn, float3(-1, -1, -1));
    PictureWay /= max(length(PictureWay), 0.0001);
    float3 FromCamera = Placed.Position - CameraPosition.xyz;
    FromCamera /= max(length(FromCamera), 0.0001);
    float3 Slope = Placed.Normal / max(length(Placed.Normal), 0.0001);
    float2 DeepShift = float2(dot(cross(PictureWay, Slope), FromCamera), dot(PictureWay, FromCamera)) * IceShape.y;
    Placed.Uv = float4(float2(Input.SlopeX.w, Input.SlopeY.w) + Input.Uv.x * Input.PictureWays.xy + Input.Uv.y * Input.PictureWays.zw, DeepShift);
    return VfxVS(Placed);
}

VfxPixel VfxScreenVS(VfxVertex Input)
{
    VfxPixel Output;
    Output.Position = float4(Input.Position.xy, 0, 1);
    Output.ScreenPlace = Output.Position;
    Output.Color = Input.Color;
    Output.Uv = Input.Uv;
    Output.Slope = 0;
    Output.Facing = 1;
    return Output;
}

ScreenPixel ScreenVS(float3 Position : POSITION0, float2 Uv : TEXCOORD0)
{
    ScreenPixel Output;
    Output.Position = float4(Position, 1);
    Output.Uv = Uv;
    return Output;
}

float4 FinishVfx(float4 Color)
{
    return float4(clamp(Color.rgb, 0, BrightestColor) * DrawnLight.x, saturate(Color.a));
}

// How much of a layer is left near what is behind it.
float4 Soften(VfxPixel Input, float4 Color)
{
    [branch]
    if (SoftEdge.x > 0)
    {
        float FreeDepth = tex2Dlod(DistanceSampler, float4(Input.Position.xy * PixelSize.xy, 0, 0)).x + SoftEdge.z - Input.ScreenPlace.w;
        Color.a *= pow(max(saturate(FreeDepth * SoftEdge.y), 0.0001), SoftEdge.x);
    }

    return Color;
}

float4 PlainPS(VfxPixel Input) : SV_TARGET0
{
    return FinishVfx(Soften(Input, tex2D(ColorSampler, Input.Uv.xy) * Input.Color));
}

float4 ReadPushed(VfxPixel Input, float2 PushedBy)
{
    return tex2D(ColorSampler, (Input.Uv.xy + PushedBy * Push.x) * PushSize.xy + PushMove.xy);
}

float4 WarpPS(VfxPixel Input) : SV_TARGET0
{
    return FinishVfx(Soften(Input, ReadPushed(Input, tex2D(PushSampler, Input.Uv.zw).xy) * Input.Color));
}

float4 WarpByAlphaPS(VfxPixel Input) : SV_TARGET0
{
    return FinishVfx(ReadPushed(Input, tex2D(PushSampler, Input.Uv.zw).aa) * Input.Color);
}

// Some pictures cut out by how bright they are and not by how much they cover: Push.x is then 1.
float4 MaskedPS(VfxPixel Input) : SV_TARGET0
{
    float4 Mask = tex2D(PushSampler, Input.Uv.zw);
    return FinishVfx(Soften(Input, float4(tex2D(ColorSampler, Input.Uv.xy).rgb, lerp(Mask.a, Mask.r, Push.x)) * Input.Color));
}

float4 GlassPS(VfxPixel Input) : SV_TARGET0
{
    float Amount = tex2D(ColorSampler, Input.Uv.xy).a;
    float2 Place = (Input.ScreenPlace.xy - Input.Slope * 0.01 * Bend.z) / Input.ScreenPlace.w;
    Place += (Bend.xy - Place) * (Bend.w - 1) * Amount;
    float3 Seen = tex2D(SeenSampler, Place * float2(0.5, -0.5) + 0.5).rgb;
    return FinishVfx(float4(Seen * SeenBrightness.x, Amount) * Input.Color);
}

// Ice inside ice, white where it turns away from the camera, over the colours of a prism.
float4 IcePS(VfxPixel Input) : SV_TARGET0
{
    float2 InnerUv = Input.Uv.xy + tex2D(PushSampler, Input.Uv.xy).xy * IceShape.x + Input.Uv.zw;
    float Turning = 1 - pow(clamp(Input.Facing, 0.0001, 1), IceShape.z);
    float3 Inner = lerp(tex2D(SeenSampler, InnerUv).rgb, 1, Turning);
    float4 Ice = (float4(Inner * tex2D(ColorSampler, Input.Uv.xy).rgb, 1) - 0.5) * IceContrast + 0.5;
    Ice = lerp(dot(Ice.rgb, float3(0.3, 0.589, 0.109)), Ice, IceShape.w);
    // The prism is under the ice, and always there.
    float4 Prism = float4(tex2D(PrismSampler, Input.Uv.xy).rgb * Turning, 2);
    return FinishVfx(Soften(Input, lerp(Prism, Ice, IceMix) * Input.Color));
}

float4 ScreenPS(VfxPixel Input) : SV_TARGET0
{
    return FinishVfx(tex2D(ColorSampler, Input.Uv.xy) * Input.Color);
}

float4 SceneCopyPS(ScreenPixel Input) : SV_TARGET0
{
    return float4(min(tex2D(SeenSampler, Input.Uv).rgb / DrawnLight.x, BrightestColor), 1);
}

float4 BlurPS(ScreenPixel Input) : SV_TARGET0
{
    float2 FromCenter = Input.Uv - BlurCenter.xy;
    float3 Color = 0;
    for (int S = 0; S < BlurSampleCount; S++)
    {
        Color += tex2D(SeenSampler, FromCenter * (1 - BlurCenter.z * S / (BlurSampleCount - 1)) + BlurCenter.xy).rgb;
    }

    float Share = BlurColor.a;
    if (BlurRing.y > 0)
    {
        // The ring is measured in halves of the height of the screen.
        Share *= lerp(BlurRing.x, BlurRing.z, saturate(length(FromCenter * float2(BlurCenter.w, 1)) * 2 / BlurRing.y));
    }

    return FinishVfx(float4(Color / BlurSampleCount * BlurColor.rgb, Share));
}

#define VfxTechnique(TechniqueName, VertexFunction, PixelFunction) \
technique TechniqueName \
{ \
    pass P0 \
    { \
        VertexShader = compile vs_4_0 VertexFunction(); \
        PixelShader = compile ps_4_0 PixelFunction(); \
    } \
}

VfxTechnique(Plain, VfxVS, PlainPS)
VfxTechnique(Warp, VfxVS, WarpPS)
VfxTechnique(WarpByAlpha, VfxVS, WarpByAlphaPS)
VfxTechnique(Masked, VfxVS, MaskedPS)
VfxTechnique(Glass, VfxVS, GlassPS)
VfxTechnique(Ice, IceVS, IcePS)
VfxTechnique(Screen, VfxScreenVS, ScreenPS)
VfxTechnique(SceneCopy, ScreenVS, SceneCopyPS)
VfxTechnique(Blur, ScreenVS, BlurPS)
