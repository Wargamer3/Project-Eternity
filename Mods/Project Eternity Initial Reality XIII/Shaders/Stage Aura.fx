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

struct AuraPixel
{
    float4 Position : SV_POSITION;
    float3 Normal : TEXCOORD0;
    float3 ToCamera : TEXCOORD1;
    float2 Uv : TEXCOORD2;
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
    return Output;
}

float4 AuraPS(AuraPixel Input) : SV_TARGET0
{
    float Facing = abs(dot(normalize(Input.Normal), normalize(Input.ToCamera)));
    float Outline = min(abs(AuraRim.z - Facing), 1);
    Outline = saturate(AuraRim.x + (1 - AuraRim.x) * pow(max(Outline, 0.0001), AuraRim.y));
    float4 Color = lerp(AuraOuterColor, AuraInnerColor, abs(AuraRim.z - Outline));
    Color.a *= 1 + AuraRim.w * (Outline - 1);
    Color *= AuraColor * tex2D(ColorSampler, Input.Uv);
    return float4(clamp(Color.rgb, 0, BrightestColor) * DrawnLight.x, saturate(Color.a));
}

technique Aura
{
    pass P0
    {
        VertexShader = compile vs_4_0 AuraVS();
        PixelShader = compile ps_4_0 AuraPS();
    }
}
