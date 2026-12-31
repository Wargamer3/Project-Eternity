// The clouds seen from above, far under a floor in the open sky: a layer with gaps between its billows. A ray goes down through the layer step by step.
float4x4 WorldViewProj;
float3 Eye;
// What an absolute place in the world is, for a place of the picture.
float2 CloudAnchor;
float2 CloudDrift;
// The height of the highest billows and that of the flat underside, in world units.
float CloudTop;
float CloudBottom;
// From 0 for a clear sky to 1 for an unbroken layer.
float CloudCover;
float3 SunDir;
float3 SunLight;
float3 SkyLight;
float3 FogColor;
float FogStart;
float FogSpan;
float Flash;

// How high the billows stand, from 0 to 1, over a square that repeats.
Texture2D CloudBillows;
sampler2D BillowSampler = sampler_state
{
    Texture = <CloudBillows>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

static const float WideScale = 1.0 / 30000.0;
static const float NearScale = 1.0 / 6300.0;
static const int StepCount = 14;

#include "Screen Light.fxh"

struct VSInput
{
    float3 Position : POSITION0;
};

struct VSOutput
{
    float4 Position : SV_Position;
    float3 World : TEXCOORD0;
};

VSOutput VS(VSInput input)
{
    VSOutput output;
    output.World = input.Position;
    output.Position = mul(float4(input.Position, 1), WorldViewProj);
    return output;
}

// How high the clouds stand over a place, from under 0 in a gap to 1.
float CloudHeight(float2 Place, float Level)
{
    float2 p = Place + CloudAnchor - CloudDrift;
    float Wide = tex2Dlod(BillowSampler, float4(p * WideScale, 0, max(0.0, Level - 2.3))).r;
    float Near = tex2Dlod(BillowSampler, float4(float2(p.y, -p.x) * NearScale + 0.37, 0, Level)).r;
    return (Wide - lerp(0.72, 0.16, CloudCover)) * 2.1 + (Near - 0.5) * 0.62;
}

float4 PS(VSOutput input) : COLOR0
{
    float3 Ray = input.World - Eye;
    float Away = length(Ray);
    Ray /= Away;
    float Thickness = CloudTop - CloudBottom;
    // A low ray crosses no more of the layer than this.
    float Length = min(Thickness / max(-Ray.y, 0.02), Thickness * 5.0);
    float Step = Length / StepCount;
    float Level = clamp(log2(max(Away, 1.0) / 9000.0), 0.0, 5.0);
    float3 Sun = normalize(SunDir + float3(0, 0.0001, 0));
    float Clear = 1.0;
    float3 Color = 0;
    float Reached = 0.0;
    // Neighbours start at other depths, so the steps leave no rings.
    float Start = frac(52.9829189 * frac(dot(input.Position.xy, float2(0.06711056, 0.00583715))));
    [loop]
    for (int S = 0; S < StepCount; S++)
    {
        float3 Point = input.World + Ray * Step * (S + Start);
        float Share = (Point.y - CloudBottom) / Thickness;
        float Height = CloudHeight(Point.xz, Level);
        float Inside = saturate((Height - Share) * 5.0) * saturate(Share * 7.0 + 0.4);
        if (Inside > 0.001)
        {
            // What stands between the place and the sun, from the height of the clouds toward it.
            float Ahead = CloudHeight(Point.xz + Sun.xz * Thickness * 0.55, Level) - Share - Sun.y * 0.55;
            float Lit = exp(-max(Ahead + 0.12, 0.0) * 4.2) * saturate(0.3 + Share * 0.95);
            float3 Light = SkyLight * lerp(0.36, 0.8, saturate(Share + 0.1)) + SunLight * Lit * 0.36 * saturate(Sun.y * 4.0 + 0.2);
            float Hidden = 1.0 - exp(-Inside * Step / Thickness * 9.0);
            Color += Clear * Hidden * LightToScreen(Light) * float3(0.96, 0.975, 1.0);
            Reached += Clear * Hidden * (Away + Step * S);
            Clear *= 1.0 - Hidden;
            if (Clear < 0.02)
            {
                break;
            }
        }
    }

    float Cover = 1.0 - Clear;
    clip(Cover - 0.004);
    Color /= Cover;
    float Haze = saturate((Reached / Cover - FogStart) / max(FogSpan * 1.6, 1.0));
    Color = lerp(Color * Flash, FogColor, Haze * Haze);
    // The layer goes into the haze before its edge.
    return float4(Color, Cover * saturate((60000.0 - Away) / 9000.0));
}

technique CloudSea
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_0 PS();
    }
}
