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
FinishPicture(Air);
FinishPicture(Rays);

cbuffer Finish
{
    // Size of a pixel of the picture that is read.
    float4 SourcePixel;
    // From a pixel to the next one of a blur, and how much light it keeps.
    float4 BlurStep;
    // Brightness that glows fully, how much light is left out of the glow, and the strength of the glow.
    float4 GlowSettings;
    // The curve of what is near, one over how much less the one of what is far is, then how much brighter than the threshold the nearest colours must be to glow.
    float4 GlowRise;
    // Where the edges begin, their curve and how dark they get.
    float4 EdgeSettings;
    // How much brighter the picture is before its glow, then what the picture is multiplied by after it, what is added, and how much of its colours goes away.
    float4 PictureSettings;
    // How many steps of each colour the cube of the place has, then what the picture is multiplied by before its contrast and it.
    float4 CubeSettings;
    // What the air does to the colours of what is far: how much of them stays, the blue and the red it adds to them, and how much of the light stays.
    float4 AirSettings;
    // Where the sun is in the picture, how wide the picture is beside its height, then the size of the disc of the sun.
    float4 SunCenter;
    // The colour of the sun in its middle.
    float4 SunDiscColor;
    // Its colour around the disc, then the distance where the sky starts.
    float4 SunSkyColor;
    // How much of the first step of the rays a pixel takes, how much of that each step keeps, how far the rays are turned, then how much of them is seen.
    float4 SunStrength;
    // How much the blue and the red of the air follow the light of the picture: 0 when they are the same everywhere, 1 when what is dark takes less of them.
    float4 AirTint;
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
    float Threshold = GlowSettings.x + GlowRise.z * (1 - saturate((GlowRise.x - Curve) * GlowRise.y));
    return float4(saturate(pow(max(Color * 0.25 / Threshold, 0.0001), Curve) - GlowSettings.y) * BrightestColor, 1);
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

// The light of the sun over what is as far as the sky; the source says how far each point is.
float4 SunDiscPS(FinishPixel Input) : SV_TARGET0
{
    float FromSun = length((Input.Uv - SunCenter.xy) * float2(SunCenter.z, 1));
    float SkyShare = saturate(tex2D(SourceSampler, Input.Uv).r - SunSkyColor.w);
    return float4(lerp(SunDiscColor.rgb, SunSkyColor.rgb, saturate(FromSun / SunCenter.w)) * SkyShare, 1);
}

static const int RayStepCount = 8;

// Each pixel takes some of the light that is between it and the sun, less and less of it.
float4 SunStretchPS(FinishPixel Input) : SV_TARGET0
{
    float2 Step = (SunCenter.xy - Input.Uv) / RayStepCount;
    float3 Color = tex2D(SourceSampler, Input.Uv).rgb;
    float Share = SunStrength.x;
    for (int S = 1; S <= RayStepCount; S++)
    {
        Color = lerp(Color, tex2D(SourceSampler, Input.Uv + Step * S).rgb, Share);
        Share *= SunStrength.y;
    }

    return float4(Color, 1);
}

float4 SunSoftenPS(FinishPixel Input) : SV_TARGET0
{
    float2 ToSun = SunCenter.xy - Input.Uv;
    float2 Step = ToSun / max(length(ToSun), 0.0001) * 0.01;
    float3 Color = tex2D(SourceSampler, Input.Uv).rgb / 3;
    Color += (tex2D(SourceSampler, Input.Uv + Step).rgb + tex2D(SourceSampler, Input.Uv - Step).rgb) * 0.23333;
    Color += (tex2D(SourceSampler, Input.Uv + Step * 2).rgb + tex2D(SourceSampler, Input.Uv - Step * 2).rgb) * 0.1;
    return float4(Color, 1);
}

// The rays go over the picture without passing white, turned around the sun.
float3 PutBehindRays(float3 Color, float2 Uv)
{
    float Turned;
    float Kept;
    sincos(SunStrength.z, Turned, Kept);
    float2 FromSun = (Uv - SunCenter.xy) * float2(SunCenter.z, 1);
    FromSun = float2(FromSun.x * Kept + FromSun.y * Turned, FromSun.y * Kept - FromSun.x * Turned);
    float3 Rays = tex2D(RaysSampler, SunCenter.xy + FromSun / float2(max(SunCenter.z, 0.0001), 1)).rgb;
    return lerp(Color, saturate(Color + Rays - Color * Rays), SunStrength.w);
}

// The place can have one colour for each mix of red, green and blue: a cube, whose squares of red and green are side by side, from no blue to all of it.
float3 ReadCube(float3 Color)
{
    float Steps = CubeSettings.x;
    float3 Place = Color * (Steps - 1);
    float Square = min(floor(Place.b), Steps - 2);
    float2 Uv = (Place.rg + 0.5) / float2(Steps * Steps, Steps);
    float3 LessBlue = tex2D(ColorsSampler, Uv + float2(Square / Steps, 0)).rgb;
    float3 MoreBlue = tex2D(ColorsSampler, Uv + float2((Square + 1) / Steps, 0)).rgb;
    return lerp(LessBlue, MoreBlue, Place.b - Square);
}

// The air changes the light of a colour, its blue and its red apart, on the scale of television (YUV).
float3 PutBehindAir(float3 Color, float AirShare)
{
    float Light = dot(Color, float3(0.299, 0.587, 0.114));
    float2 BlueRed = (Color.br - Light) * float2(0.492, 0.877);
    Light *= lerp(1, AirSettings.w, AirShare);
    BlueRed = lerp(BlueRed, BlueRed * AirSettings.x + AirSettings.yz * lerp(1, Light, AirTint.x), AirShare);
    return max(Light + float3(1.14025 * BlueRed.y, -0.39473 * BlueRed.x - 0.58081 * BlueRed.y, 2.03252 * BlueRed.x), 0);
}

// The air alone, for a place whose effects shine over it. It keeps the light the stage is drawn with.
float4 AirPS(FinishPixel Input) : SV_TARGET0
{
    return float4(PutBehindAir(ReadScene(Input.Uv), tex2D(AirSampler, Input.Uv).r) / PictureSettings.x, 1);
}

float4 GetFinished(float3 Color, FinishPixel Input, uniform bool HasCube)
{
    float3 Glow = tex2D(Glow0Sampler, Input.Uv).rgb + tex2D(Glow1Sampler, Input.Uv).rgb + tex2D(Glow2Sampler, Input.Uv).rgb;
    Glow += tex2D(Glow3Sampler, Input.Uv).rgb + tex2D(Glow4Sampler, Input.Uv).rgb + tex2D(Glow5Sampler, Input.Uv).rgb;
    Glow = saturate(Glow * GlowSettings.z);
    Color = Color + Glow - Color * Glow;
    if (HasCube)
    {
        Color = PutBehindAir(PutBehindRays(Color, Input.Uv), tex2D(AirSampler, Input.Uv).r);
    }

    Color += (dot(Color, float3(0.299, 0.587, 0.114)) - Color) * PictureSettings.w;
    if (HasCube)
    {
        Color *= CubeSettings.y;
    }

    Color = saturate(Color * PictureSettings.y + PictureSettings.z);

    if (HasCube)
    {
        Color = ReadCube(Color);
    }
    else
    {
        // The picture of the colours has one pixel for each of the 256 values of a channel.
        float3 Place = (Color * 255 + 0.5) / 256;
        Color.r = tex2D(ColorsSampler, float2(Place.r, 0.5)).r;
        Color.g = tex2D(ColorsSampler, float2(Place.g, 0.5)).g;
        Color.b = tex2D(ColorsSampler, float2(Place.b, 0.5)).b;
    }

    float2 FromCenter = Input.Uv * 2 - 1;
    float Edge = saturate(saturate(dot(FromCenter, FromCenter) + EdgeSettings.x - 1) * 2);
    float Light = pow(max(1 - Edge * EdgeSettings.z, 0.0001), EdgeSettings.y);
    // The brightest parts keep their light.
    return float4(Color * lerp(Color * Color, 1, Light), 1);
}

float4 FinishPS(FinishPixel Input) : SV_TARGET0
{
    return GetFinished(ReadScene(Input.Uv), Input, false);
}

float4 FinishCubePS(FinishPixel Input) : SV_TARGET0
{
    return GetFinished(ReadScene(Input.Uv), Input, true);
}

float4 FinishFocusPS(FinishPixel Input) : SV_TARGET0
{
    return GetFinished(ReadFocus(Input.Uv), Input, false);
}

float4 FinishFocusCubePS(FinishPixel Input) : SV_TARGET0
{
    return GetFinished(ReadFocus(Input.Uv), Input, true);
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

technique Air
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 AirPS();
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

technique SunDisc
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 SunDiscPS();
    }
}

technique SunStretch
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 SunStretchPS();
    }
}

technique SunSoften
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 SunSoftenPS();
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

technique FinishCube
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 FinishCubePS();
    }
}

technique FinishFocusCube
{
    pass P0
    {
        VertexShader = compile vs_4_0 FinishVS();
        PixelShader = compile ps_4_0 FinishFocusCubePS();
    }
}
