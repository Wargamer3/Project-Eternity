// What a place does to the finished picture: its bright parts glow, its colours are replaced by those of the place, and its edges get darker.
#define FinishPicture(PictureName) \
texture PictureName##Picture; \
sampler PictureName##Sampler = sampler_state \
{ \
    Texture = <PictureName##Picture>; \
    MinFilter = Linear; \
    MagFilter = Linear; \
    MipFilter = Point; \
    AddressU = Clamp; \
    AddressV = Clamp; \
}

FinishPicture(Source);
FinishPicture(Colors);
FinishPicture(Curve);
FinishPicture(Glow0);
FinishPicture(Glow1);
FinishPicture(Glow2);
FinishPicture(Glow3);
FinishPicture(Glow4);
FinishPicture(Glow5);

cbuffer Finish
{
    // Size of a pixel of the picture that is read.
    float4 SourcePixel;
    // From a pixel to the next one of a blur, and how much light it keeps.
    float4 BlurStep;
    // Brightness that glows fully, how much light is left out of the glow, and the strength of the glow.
    float4 GlowSettings;
    // Where the edges begin, their curve and how dark they get.
    float4 EdgeSettings;
};

struct FinishPixel
{
    float4 Position : SV_POSITION;
    float2 Uv : TEXCOORD0;
};

FinishPixel FinishVS(float3 Position : POSITION0, float2 Uv : TEXCOORD0)
{
    FinishPixel Output;
    Output.Position = float4(Position, 1);
    Output.Uv = Uv;
    return Output;
}

// Reads four pixels by four, as the glow is a quarter of the picture. How suddenly they start to glow comes from their distance.
float4 BrightPS(FinishPixel Input) : SV_TARGET0
{
    float3 Color = tex2D(SourceSampler, Input.Uv + SourcePixel.xy * float2(-1, -1)).rgb;
    Color += tex2D(SourceSampler, Input.Uv + SourcePixel.xy * float2(1, -1)).rgb;
    Color += tex2D(SourceSampler, Input.Uv + SourcePixel.xy * float2(-1, 1)).rgb;
    Color += tex2D(SourceSampler, Input.Uv + SourcePixel.xy * float2(1, 1)).rgb;
    float Curve = tex2D(CurveSampler, Input.Uv).r;
    return float4(saturate(pow(max(Color * 0.25 / GlowSettings.x, 0.0001), Curve) - GlowSettings.y), 1);
}

float4 CopyPS(FinishPixel Input) : SV_TARGET0
{
    return tex2D(SourceSampler, Input.Uv);
}

float4 BlurPS(FinishPixel Input) : SV_TARGET0
{
    const float Weights[5] = { 16.0 / 31, 4.0 / 31, 2.0 / 31, 1.0 / 31, 0.5 / 31 };
    float4 Color = tex2D(SourceSampler, Input.Uv) * Weights[0];
    for (int P = 1; P < 5; P++)
    {
        Color += (tex2D(SourceSampler, Input.Uv + BlurStep.xy * P) + tex2D(SourceSampler, Input.Uv - BlurStep.xy * P)) * Weights[P];
    }

    return Color * BlurStep.z;
}

float4 FinishPS(FinishPixel Input) : SV_TARGET0
{
    float3 Color = tex2D(SourceSampler, Input.Uv).rgb;
    float3 Glow = tex2D(Glow0Sampler, Input.Uv).rgb + tex2D(Glow1Sampler, Input.Uv).rgb + tex2D(Glow2Sampler, Input.Uv).rgb;
    Glow += tex2D(Glow3Sampler, Input.Uv).rgb + tex2D(Glow4Sampler, Input.Uv).rgb + tex2D(Glow5Sampler, Input.Uv).rgb;
    Glow = saturate(Glow * GlowSettings.z);
    Color = Color + Glow - Color * Glow;

    // The picture of the colours has one pixel for each of the 256 values of a channel.
    float3 Place = (Color * 255 + 0.5) / 256;
    Color.r = tex2D(ColorsSampler, float2(Place.r, 0.5)).r;
    Color.g = tex2D(ColorsSampler, float2(Place.g, 0.5)).g;
    Color.b = tex2D(ColorsSampler, float2(Place.b, 0.5)).b;

    float2 FromCenter = Input.Uv * 2 - 1;
    float Edge = saturate(saturate(dot(FromCenter, FromCenter) + EdgeSettings.x - 1) * 2);
    float Light = pow(max(1 - Edge * EdgeSettings.z, 0.0001), EdgeSettings.y);
    // The brightest parts keep their light.
    return float4(Color * lerp(Color * Color, 1, Light), 1);
}

technique Bright
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 BrightPS();
    }
}

technique Copy
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 CopyPS();
    }
}

technique Blur
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 BlurPS();
    }
}

technique Finish
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 FinishPS();
    }
}
