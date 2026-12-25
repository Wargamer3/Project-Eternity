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
FinishPicture(Amount);
FinishPicture(Blurred);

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
    // How much brighter the picture is before its glow, then what the picture is multiplied by after it, what is added, and how much of its colours goes away.
    float4 PictureSettings;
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

// The brightest colour of the picture before the glow, as in the other shaders of the stage. The glow uses the same scale.
static const float BrightestColor = 1.375;

float3 ReadScene(float2 Uv)
{
    return min(tex2D(SourceSampler, Uv).rgb * PictureSettings.x, BrightestColor);
}

// Reads four pixels by four, as the glow is a quarter of the picture. How suddenly they start to glow comes from their distance.
float4 BrightPS(FinishPixel Input) : SV_TARGET0
{
    float3 Color = ReadScene(Input.Uv + SourcePixel.xy * float2(-1, -1));
    Color += ReadScene(Input.Uv + SourcePixel.xy * float2(1, -1));
    Color += ReadScene(Input.Uv + SourcePixel.xy * float2(-1, 1));
    Color += ReadScene(Input.Uv + SourcePixel.xy * float2(1, 1));
    float Curve = tex2D(CurveSampler, Input.Uv).r;
    return float4(saturate(pow(max(Color * 0.25 / GlowSettings.x, 0.0001), Curve) - GlowSettings.y) * BrightestColor, 1);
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

// Reads four pixels by four, and keeps with them the most blurred of what is in front of the focus.
float4 FocusShrinkPS(FinishPixel Input) : SV_TARGET0
{
    float3 Color = ReadScene(Input.Uv + SourcePixel.xy * float2(-1, -1));
    Color += ReadScene(Input.Uv + SourcePixel.xy * float2(1, -1));
    Color += ReadScene(Input.Uv + SourcePixel.xy * float2(-1, 1));
    Color += ReadScene(Input.Uv + SourcePixel.xy * float2(1, 1));
    float2 Upper = float2(tex2D(AmountSampler, Input.Uv + SourcePixel.xy * float2(-1.5, -1.5)).r, tex2D(AmountSampler, Input.Uv + SourcePixel.xy * float2(0.5, -1.5)).r);
    float2 Lower = float2(tex2D(AmountSampler, Input.Uv + SourcePixel.xy * float2(-1.5, 0.5)).r, tex2D(AmountSampler, Input.Uv + SourcePixel.xy * float2(0.5, 0.5)).r);
    float2 Nearest = min(Upper, Lower);
    return float4(Color * 0.25, max(-min(Nearest.x, Nearest.y), 0));
}

static const float2 InnerPlaces[4] = { float2(-0.5, -1.5), float2(-1.5, 0.5), float2(0.5, 1.5), float2(1.5, -0.5) };
static const float2 OuterPlaces[8] =
{
    float2(-0.5, -3.5), float2(-3.5, 0.5), float2(0.5, 3.5), float2(3.5, -0.5),
    float2(-2.5, -1.5), float2(-1.5, 2.5), float2(2.5, 1.5), float2(1.5, -2.5),
};

// What is in front of the focus stays as blurred in its middle and spreads around it.
float4 FocusBlurPS(FinishPixel Input) : SV_TARGET0
{
    float4 Middle = tex2D(SourceSampler, Input.Uv);
    float4 Color = Middle * 0.5;
    for (int I = 0; I < 4; I++)
    {
        Color += tex2D(SourceSampler, Input.Uv + BlurStep.xy * InnerPlaces[I]) * 0.1;
    }

    for (int O = 0; O < 8; O++)
    {
        Color += tex2D(SourceSampler, Input.Uv + BlurStep.xy * OuterPlaces[O]) * 0.0125;
    }

    return float4(Color.rgb, max(Color.a, Middle.a) * 2 - Middle.a);
}

// The sharp picture gives way to a slightly softer one, then to the blurred one.
float3 ReadFocus(float2 Uv)
{
    float3 Sharp = ReadScene(Uv);
    float3 Soft = Sharp;
    for (int I = 0; I < 4; I++)
    {
        Soft += ReadScene(Uv + BlurStep.xy * InnerPlaces[I]);
    }

    float4 Blurred = tex2D(BlurredSampler, Uv);
    float Amount = max(Blurred.a, tex2D(AmountSampler, Uv).r);
    float BlurredShare = saturate(Amount / 0.7 - 0.3 / 0.7);
    float SoftShare = min(1 - BlurredShare, saturate(Amount / 0.3));
    return Sharp * saturate(1 - Amount / 0.3) + Soft * 0.2 * SoftShare + Blurred.rgb * BlurredShare;
}

float4 GetFinished(float3 Color, FinishPixel Input)
{
    float3 Glow = tex2D(Glow0Sampler, Input.Uv).rgb + tex2D(Glow1Sampler, Input.Uv).rgb + tex2D(Glow2Sampler, Input.Uv).rgb;
    Glow += tex2D(Glow3Sampler, Input.Uv).rgb + tex2D(Glow4Sampler, Input.Uv).rgb + tex2D(Glow5Sampler, Input.Uv).rgb;
    Glow = saturate(Glow * GlowSettings.z);
    Color = Color + Glow - Color * Glow;
    Color += (dot(Color, float3(0.299, 0.587, 0.114)) - Color) * PictureSettings.w;
    Color = saturate(Color * PictureSettings.y + PictureSettings.z);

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

float4 FinishPS(FinishPixel Input) : SV_TARGET0
{
    return GetFinished(ReadScene(Input.Uv), Input);
}

float4 FinishFocusPS(FinishPixel Input) : SV_TARGET0
{
    return GetFinished(ReadFocus(Input.Uv), Input);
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

technique FocusShrink
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 FocusShrinkPS();
    }
}

technique FocusBlur
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 FocusBlurPS();
    }
}

technique FinishFocus
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 FinishFocusPS();
    }
}
