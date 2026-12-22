// Draws the wakes from above, into the maps Water Wakes.fxh reads. The first map takes how high a wake raises the water in x, and the slope of
// that height along x and z in y and z. The second takes the froth of a swimmer in x and the one of a hull in y.
float Span;
// Where the places of the part being drawn start from on the maps.
float2 Corner;

static const float WakeLife = 8.0;

struct WakeInput
{
    float2 Position : POSITION0;
    float4 First : TEXCOORD0;
    float4 Second : TEXCOORD1;
};

struct WakeOutput
{
    float4 Clip : SV_Position;
    float4 First : TEXCOORD0;
    float4 Second : TEXCOORD1;
};

struct WakePixel
{
    float4 Raised : SV_Target0;
    float4 Froth : SV_Target1;
};

WakeOutput PlaceWake(WakeInput input)
{
    WakeOutput output;
    float2 Uv = (Corner + input.Position) / Span;
    output.Clip = float4(Uv.x * 2.0 - 1.0, 1.0 - Uv.y * 2.0, 0, 1);
    output.First = input.First;
    output.Second = input.Second;
    return output;
}

// A ring that spreads from where a swimmer was. First.xy is the place from its middle, Second its height and its radius.
WakePixel RipplePS(WakeOutput input)
{
    WakePixel output;
    float Radius = max(length(input.First.xy), 0.001);
    float Packet = Radius - input.Second.y;
    float Bell = input.Second.x * exp(-(Packet * Packet) / (36.0 * 36.0));
    float S = sin(0.157 * Packet);
    float C = cos(0.157 * Packet);
    float Slope = Bell * ((-2.0 * Packet) / (36.0 * 36.0) * S + 0.157 * C);
    output.Raised = float4(Bell * S, input.First.xy / Radius * Slope, 0);
    output.Froth = 0;
    return output;
}

// The froth along a step of a trail. First holds the place from the step's start and the step itself, Second how long ago the owner passed its two
// ends, half the owner's width, and how much of a boat's wake it leaves.
WakePixel FrothPS(WakeOutput input)
{
    WakePixel output;
    float2 Path = input.First.zw;
    float Share = saturate(dot(input.First.xy, Path) / dot(Path, Path));
    float Age = lerp(input.Second.x, input.Second.y, Share);
    float Fade = saturate(1.0 - Age / WakeLife);
    float Distance = length(input.First.xy - Path * Share);
    // A swimmer's froth: thick behind the swimmer, then wider and thinner as it ages.
    float Width = input.Second.z * lerp(2.75, 0.875, Fade);
    float Swimmer = (1.0 - smoothstep(Width * 0.3, Width, Distance)) * Fade * Fade * 0.7;
    // A hull's: the whole width of the hull, churned white for a while before it breaks up.
    Width = input.Second.z * (1.05 + 0.32 * sqrt(max(Age, 0.0)));
    float Hull = (1.0 - smoothstep(Width * 0.55, Width, Distance)) * pow(Fade, 1.4);
    output.Raised = 0;
    output.Froth = float4(Swimmer * (1.0 - input.Second.w), Hull * input.Second.w, 0, 0);
    return output;
}

// A band across a wave. First holds the distance from its crest, the same from -1 to 1 at the band's edges, and the way the wave runs; Second its
// height, how fast the smaller waves behind the crest follow each other, how fast the second value of First grows, and the froth on the crest.
WakePixel WavePS(WakeOutput input)
{
    WakePixel output;
    float Phase = input.First.x * input.Second.y;
    float Inside = saturate(1.0 - input.First.y * input.First.y);
    float Window = Inside * Inside;
    float WindowSlope = -4.0 * input.First.y * Inside * input.Second.z;
    float S;
    float C;
    sincos(Phase, S, C);
    float Height = input.Second.x * C * Window;
    float Slope = input.Second.x * (C * WindowSlope - S * input.Second.y * Window);
    output.Raised = float4(Height, normalize(input.First.zw) * Slope, 0);
    float Behind = Phase + 0.35;
    output.Froth = float4(0, input.Second.w * exp(-Behind * Behind / 0.7) * step(0.0001, input.Second.y), 0, 0);
    return output;
}

technique Ripples
{
    pass
    {
        VertexShader = compile vs_4_0 PlaceWake();
        PixelShader = compile ps_4_0 RipplePS();
    }
}

technique Froth
{
    pass
    {
        VertexShader = compile vs_4_0 PlaceWake();
        PixelShader = compile ps_4_0 FrothPS();
    }
}

technique Waves
{
    pass
    {
        VertexShader = compile vs_4_0 PlaceWake();
        PixelShader = compile ps_4_0 WavePS();
    }
}
