// The clouds over a place, in a picture of the whole sky: how much of the sun they send down in red, how much of the sky in green, and how much they hide in
// blue, each as its square root. The sky puts their colors on when it draws them. The picture is a square: its middle is straight up, and its sides are the
// horizon. SkyClouds draws it one tile at a time.
#include "Cloud Layer.fxh"
#include "Cloud Volume.fxh"

// The eye's absolute place.
float3 CloudEye;
float3 LightDir;

static const int StepCount = 170;
static const int LightSteps = 5;
// How much a cloud hides over one unit.
static const float Hiding = 0.0016;
// How much of that turns the light of the sun away from its way: the rest only bounces on.
static const float Dimming = 0.0011;

struct VSOutput
{
    float4 Position : SV_Position;
    float2 Place : TEXCOORD0;
};

VSOutput VS(float3 Position : POSITION0)
{
    VSOutput output;
    output.Position = float4(Position.xy, 0, 1);
    output.Place = Position.xy;
    return output;
}

float3 SkyDirection(float2 Place)
{
    float2 Flat = float2(Place.x + Place.y, Place.x - Place.y) * 0.5;
    return normalize(float3(Flat.x, 1.0 - abs(Flat.x) - abs(Flat.y), Flat.y));
}

// How much of the sun is left at a place in the clouds. What scatters many times goes farther in.
float SunLeft(float3 World, float Far, float Level, float Jitter)
{
    float Depth = 0.0;
    float Step = 500.0;
    float3 Place = World + LightDir * Step * (Jitter - 0.5);
    [loop]
    for (int L = 0; L < LightSteps; L++)
    {
        Place += LightDir * Step;
        Depth += CloudAmount(Place, (Place.y - CloudBase) / CloudHeight, 2, Far, Level + 0.6, false) * Step;
        Step *= 1.8;
    }

    Depth *= Dimming;
    return exp(-Depth) * 0.66 + exp(-Depth * 0.25) * 0.24 + exp(-Depth * 0.06) * 0.1;
}

float4 PS(VSOutput input) : SV_Target0
{
    float3 Dir = SkyDirection(input.Place);
    if (Dir.y < 0.004)
    {
        return 0.0;
    }

    float First = max(CloudBase - CloudEye.y, 1.0) / Dir.y;
    float Span = min(CloudHeight / Dir.y, CloudHeight * 7.0);
    // Low in the sky the way through the layer is longer.
    float Step = Span / lerp(110.0, 70.0, saturate(Dir.y * 1.6));
    float Level = clamp(log2(max(First, 1.0) / 60000.0), 0.0, 4.0);
    float Far = smoothstep(80000.0, 260000.0, First);
    float Start = frac(52.9829189 * frac(dot(input.Position.xy, float2(0.06711056, 0.00583715))));
    float Along = Step * Start;
    float Clear = 1.0;
    float Sunny = 0.0;
    float Skylit = 0.0;
    int Empty = 0;
    float Sun = 0.0;
    int Held = 0;
    [loop]
    for (int S = 0; S < StepCount && Along < Span; S++)
    {
        float3 World = CloudEye + Dir * (First + Along);
        float Up = (World.y - CloudBase) / CloudHeight;
        float Amount = CloudAmount(World, Up, 3, Far, Level, true);
        if (Amount <= 0.002)
        {
            // Clear air is crossed with longer steps.
            Empty++;
            if (Empty > 2)
            {
                Along += Step * 1.8;
            }
            else
            {
                Along += Step;
            }
        }
        else if (Empty > 2)
        {
            // The last step was a long one: the cloud may have begun before this place.
            Empty = 0;
            Along -= Step * 0.8;
        }
        else
        {
            Empty = 0;
            // Thin parts are walked with shorter steps, which keeps their edges from tearing.
            float Walked = Step * lerp(0.4, 1.0, saturate(Amount * 2.5));
            float Hidden = 1.0 - exp(-Amount * Walked * Hiding);
            // Fresh edges have had less light bounced into them.
            float Powder = lerp(0.62, 1.0, saturate(Amount * 1.6));
            // Behind the first veils little is seen: the sun found there serves for a few steps.
            if (Clear > 0.45 || Held == 0)
            {
                Sun = SunLeft(World, Far, Level, frac(Start * 7.31 + S * 0.618));
                Held = 3;
            }

            Held--;
            Sunny += Clear * Hidden * Sun * Powder;
            Skylit += Clear * Hidden * lerp(0.42, 1.0, saturate(Up * 1.5)) * lerp(1.0, 0.7, Amount);
            Clear *= 1.0 - Hidden;
            if (Clear < 0.03)
            {
                break;
            }

            Along += Walked;
        }
    }

    return float4(sqrt(saturate(float3(Sunny, Skylit, 1.0 - Clear))), 1.0);
}

technique SkyClouds
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_0 PS();
    }
}
