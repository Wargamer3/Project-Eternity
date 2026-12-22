// The wakes of swimmers, boats and floating things, read from the maps Wake Map.fx draws of them each frame.
texture WakeHeights;
sampler WakeHeightSampler = sampler_state
{
    Texture = (WakeHeights); MinFilter = Linear; MagFilter = Linear; MipFilter = Linear;
    AddressU = Clamp; AddressV = Clamp;
};

texture WakeFroths;
sampler WakeFrothSampler = sampler_state
{
    Texture = (WakeFroths); MinFilter = Linear; MagFilter = Linear; MipFilter = Linear;
    AddressU = Clamp; AddressV = Clamp;
};

// The froth a hull churns up: threads and patches, whose alpha tells how thick they are.
texture WashMap;
sampler WashSampler = sampler_state
{
    Texture = (WashMap); MinFilter = Linear; MagFilter = Linear; MipFilter = Linear;
    AddressU = Wrap; AddressV = Wrap;
};

// The ground the maps cover: its corner, and how far it spans, 0 without wakes.
float2 WakeCorner;
float WakeSpan;

static const float WakeTexels = 1024.0;
static const float WashTexels = 512.0;
// How many units the froth spans before it repeats. Both divide the 256 units its place wraps at.
static const float WashWidth = 128.0;
static const float WashThreadWidth = 51.2;

// The mip of a map Texels wide over Width units that fits a pixel. Taken outside any branch.
float WakeLevel(float2 Local, float Texels, float Width)
{
    return max(0.0, log2(max(length(ddx(Local)), length(ddy(Local))) * Texels / Width));
}

// How much of a wake shows at a place on the maps: none past their edges, where they would end in a line.
float WakeShown(float2 Uv)
{
    float2 Inside = saturate((0.5 - abs(Uv - 0.5)) * 12.0);
    return Inside.x * Inside.y;
}

void ReadWake(float2 Local, float Level, out float Height, out float2 Slope)
{
    Height = 0;
    Slope = 0;
    [branch]
    if (WakeSpan > 0.0)
    {
        float2 Uv = (Local - WakeCorner) / WakeSpan;
        float3 Wake = tex2Dlod(WakeHeightSampler, float4(Uv, 0, Level)).xyz * WakeShown(Uv);
        Height = Wake.x;
        Slope = Wake.yz;
    }
}

// How much froth a trail left at a place: a swimmer's in x and a hull's in y.
float2 ReadWakeFroth(float2 Local, float Level)
{
    float2 Froth = 0;
    [branch]
    if (WakeSpan > 0.0)
    {
        float2 Uv = (Local - WakeCorner) / WakeSpan;
        Froth = tex2Dlod(WakeFrothSampler, float4(Uv, 0, Level)).xy * WakeShown(Uv);
    }

    return Froth;
}

// How white the wash of a hull is at Place: solid where it is thick, then opening into patches and threads as it thins out.
float WashFoam(float2 Place, float Wash, float Level, float Time)
{
    float2 Drift = float2(sin(Time * 0.21), cos(Time * 0.17)) * 0.012;
    float Patches = tex2Dlod(WashSampler, float4(Place / WashWidth + Drift, 0, Level)).a;
    float Threads = tex2Dlod(WashSampler, float4(Place.yx / WashThreadWidth - Drift * 2.0, 0, Level + 1.3)).a;
    // The froth's own thickness lies between 0.55 and 0.9.
    float Thick = saturate((Patches * 0.62 + Threads * 0.38 - 0.55) / 0.35);
    float Opening = 0.85 - Wash * 0.85;
    return smoothstep(Opening, Opening + 0.3 + Wash * 0.5, Thick) * saturate(Wash * 3.0);
}
