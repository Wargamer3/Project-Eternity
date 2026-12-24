// Depth of the characters seen from their light.
#include "Stage Common.fxh"

struct ShadowPixel
{
    float4 Position : SV_POSITION;
    float2 Uv : TEXCOORD0;
    float Depth : TEXCOORD1;
};

ShadowPixel ShadowVS(VertexInput Input)
{
    ShadowPixel Output;
    float4 WorldPosition = mul(float4(mul(float4(Input.Position, 1), BlendBones(Input)), 1), World);
    Output.Position = mul(WorldPosition, ShadowViewProjection);
    Output.Uv = Input.FirstUv.xy;
    Output.Depth = Output.Position.z;
    return Output;
}

float4 ShadowPS(ShadowPixel Input) : SV_TARGET0
{
    clip(ReadAlpha(Input.Uv) - AlphaRange.x);
    return Input.Depth;
}

technique Shadow
{
    pass P0
    {
        VertexShader = compile vs_4_0 ShadowVS();
        PixelShader = compile ps_4_0 ShadowPS();
    }
}
