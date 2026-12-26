float Near = 1;
float Far = 10000;
// How far around a point the occlusion looks for what hides the sky, in units of the world.
float Radius = 130;
// How much of its light a closed corner loses.
float Strength = 0.82;
// How much more light an open place in the shade receives, so that the shade shows its shapes without the whole picture getting darker.
float OpenShadeLight = 0;
// Where the fog starts and how much of it each unit adds.
float2 Fog = float2(0, 0);
float2 UvPerUnit = float2(1, 1);
// Half the width and height that the picture shows at one unit from the eye.
float2 EyePerUv = float2(1, 1);
float2 Pixel = float2(0.001, 0.001);
float2 Direction = float2(1, 0);
float2 SunUv = float2(0.5, 0.2);
float3 SunColor = float3(1, 0.9, 0.7);
float Shaft = 0.2;
float Aspect = 1.6;
// From this stored depth on, there is only the sky and the horizon behind the scene.
static const float SkyDepth = 0.99999;

texture DepthMap;
sampler DepthSampler = sampler_state
{
    Texture = (DepthMap);
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture SceneMap;
sampler SceneSampler = sampler_state
{
    Texture = (SceneMap);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture AoMap;
sampler AoSampler = sampler_state
{
    Texture = (AoMap);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture ShaftMap;
sampler ShaftSampler = sampler_state
{
    Texture = (ShaftMap);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};

struct QuadIn
{
    float4 Position : POSITION0;
    float2 Uv : TEXCOORD0;
};

struct QuadOut
{
    float4 Clip : SV_Position;
    float2 Uv : TEXCOORD0;
};

QuadOut QuadVS(QuadIn input)
{
    QuadOut output;
    output.Clip = float4(input.Position.xy, 0, 1);
    output.Uv = input.Uv;
    return output;
}

float EyeFrom(float Stored)
{
    return (Near * Far) / max(Far - Stored * (Far - Near), 0.001);
}

// The place in front of the eye of what the picture shows at Uv, in units of the world.
float3 PlaceAt(float2 Uv, float Eye)
{
    return float3((Uv * 2.0 - 1.0) * EyePerUv * Eye, Eye);
}

float EyeOf(float2 Uv)
{
    return EyeFrom(tex2Dlod(DepthSampler, float4(Uv, 0, 0)).r);
}

float3 PlaceOf(float2 Uv)
{
    return PlaceAt(Uv, EyeOf(Uv));
}

// How open to the sky each point of the picture is, from what stands around it in front of its surface. The reach is a length of the
// world, so a corner is as dark from near as from far.
float4 OccludePS(QuadOut input) : SV_Target0
{
    float Stored = tex2D(DepthSampler, input.Uv).r;
    if (Stored >= SkyDepth)
    {
        return 1;
    }

    float Eye = EyeFrom(Stored);
    float3 Place = PlaceAt(input.Uv, Eye);
    // On each axis, the neighbour with the smaller step in depth is on the same surface.
    float3 Right = PlaceOf(input.Uv + float2(Pixel.x, 0)) - Place;
    float3 Left = Place - PlaceOf(input.Uv - float2(Pixel.x, 0));
    float3 Below = PlaceOf(input.Uv + float2(0, Pixel.y)) - Place;
    float3 Above = Place - PlaceOf(input.Uv - float2(0, Pixel.y));
    float3 AcrossX = abs(Right.z) < abs(Left.z) ? Right : Left;
    float3 AcrossY = abs(Below.z) < abs(Above.z) ? Below : Above;
    float3 Normal = normalize(cross(AcrossX, AcrossY));
    Normal *= Normal.z > 0 ? -1.0 : 1.0;

    float2 Span = min(UvPerUnit * (Radius / Eye), float2(0.16, 0.16 * Aspect));
    float Turn = 6.28318 * frac(52.9829189 * frac(dot(input.Clip.xy, float2(0.06711056, 0.00583715))));
    // The depth is coarser far away, and a flat surface must not hide itself.
    float Bias = 0.6 + Eye * 0.0035;
    float Sum = 0.0;
    float Seen = 0.001;
    for (int i = 0; i < 18; i++)
    {
        float Along = (i + 0.5) / 18.0;
        float Angle = Turn + i * 2.39996;
        float2 SampleUv = input.Uv + float2(cos(Angle), sin(Angle)) * Along * Span;
        float SampleStored = tex2Dlod(DepthSampler, float4(SampleUv, 0, 0)).r;
        // Nothing is known outside the picture.
        float Inside = all(SampleUv == saturate(SampleUv));
        float3 Toward = PlaceAt(SampleUv, EyeFrom(SampleStored)) - Place;
        float Distance2 = dot(Toward, Toward);
        float Rise = dot(Toward, Normal) - Bias;
        float Closeness = saturate(1.0 - Distance2 / (Radius * Radius));
        Sum += Closeness * saturate(Rise / sqrt(Distance2 + 1.0)) * (SampleStored < SkyDepth) * Inside;
        Seen += Inside;
    }

    // Light still bounces into the most closed corner, so nothing falls to black.
    float Open = 0.25 + 0.75 * exp(-8.0 * Sum / Seen);
    // Far away the reach is under a pixel or two and only noise is left. What the fog covers is not darkened.
    Open = lerp(Open, 1.0, smoothstep(2500.0, 7000.0, Eye));
    return lerp(Open, 1.0, saturate((Eye - Fog.x) * Fog.y));
}

// Smooths the occlusion along each surface and stops at its edges.
float4 BlurPS(QuadOut input) : SV_Target0
{
    float Center = EyeOf(input.Uv);
    float Gate = 1.5 + Center * 0.012;
    // The depth changes along a slanted surface; what is left after its own slope is an edge.
    float Slope = clamp((EyeOf(input.Uv + Direction * Pixel) - EyeOf(input.Uv - Direction * Pixel)) * 0.5, -Gate, Gate);
    float Sum = 0.0;
    float Weight = 0.0;
    for (int i = -4; i <= 4; i++)
    {
        float2 Uv = input.Uv + Direction * Pixel * i;
        float Keep = saturate(1.0 - abs(EyeOf(Uv) - Center - Slope * i) / Gate) * (5.0 - abs(i)) + 0.0001;
        Sum += tex2Dlod(AoSampler, float4(Uv, 0, 0)).r * Keep;
        Weight += Keep;
    }

    return Sum / Weight;
}

float4 PresentPS(QuadOut input) : SV_Target0
{
    float3 Color = tex2D(SceneSampler, input.Uv).rgb;
    float Center = EyeOf(input.Uv);
    // The occlusion is at half size. Of the four values around the pixel, those of its own surface count.
    float2 Spot = input.Uv / Pixel - 0.5;
    float2 Corner = floor(Spot);
    float2 Between = Spot - Corner;
    float Sum = 0.0;
    float Weight = 0.0;
    for (uint i = 0; i < 4; i++)
    {
        float2 Step = float2(i % 2, i / 2);
        float2 Uv = (Corner + Step + 0.5) * Pixel;
        float2 Share = lerp(1.0 - Between, Between, Step);
        float Keep = (Share.x * Share.y + 0.01) / (0.2 + abs(EyeOf(Uv) - Center));
        Sum += tex2Dlod(AoSampler, float4(Uv, 0, 0)).r * Keep;
        Weight += Keep;
    }

    float Open = saturate(Sum / Weight);
    // The sun still reaches a corner that the sky doesn't, so what it lights keeps more of its colour.
    float Lit = saturate(dot(Color, float3(0.3, 0.59, 0.11)) * 1.5);
    Color *= lerp(1.0, Open, Strength * lerp(1.0, 0.65, Lit));
    // A wide view keeps its own contrast.
    Color *= 1.0 + OpenShadeLight * (1.0 - Lit) * Open * (1.0 - smoothstep(800.0, 3500.0, Center));
    Color += SunColor * tex2D(ShaftSampler, input.Uv).r * Shaft;
    return float4(Color, 1);
}

struct DepthOut
{
    float4 Color : SV_Target0;
    float Depth : SV_Depth;
};

// The depth the scene was drawn with, for the target it was presented on.
DepthOut PresentDepthPS(QuadOut input)
{
    DepthOut output;
    output.Color = 0;
    output.Depth = tex2D(DepthSampler, input.Uv).r;
    return output;
}

// Walks from the pixel toward the sun and keeps how much of the way is open sky. Pixels on one line through the sun share most of
// their walk, so the light falls in lines from it. Each pixel starts its walk at its own fraction of a step, so the steps blend
// into a smooth line once the blur below runs along the same lines.
float4 ShaftPS(QuadOut input) : SV_Target0
{
    float2 Step = (SunUv - input.Uv) / 48.0;
    float Start = frac(52.9829189 * frac(dot(input.Clip.xy, float2(0.06711056, 0.00583715))));
    float Acc = 0.0;
    float Weight = 0.0;
    float Fade = 1.0;
    for (int i = 0; i < 48; i++)
    {
        float2 Walk = input.Uv + Step * (i + Start);
        float Inside = all(Walk == saturate(Walk));
        float Sky = tex2Dlod(DepthSampler, float4(Walk, 0, 0)).r >= SkyDepth;
        Acc += Sky * Fade * Inside;
        Weight += Fade * Inside;
        Fade *= 0.975;
    }

    float Glow = Acc / max(Weight, 0.001);
    float2 FromSun = (input.Uv - SunUv) * float2(1.0, Aspect);
    float Falloff = saturate(1.0 - length(FromSun) * 0.35);
    return Glow * Falloff;
}

// Blurs the shafts along the lines through the sun only, so the steps of the walk melt into the lines without widening them.
float4 ShaftBlurPS(QuadOut input) : SV_Target0
{
    float2 Step = (SunUv - input.Uv) * 0.006;
    float Sum = 0.0;
    for (int i = -4; i <= 4; i++)
    {
        Sum += tex2Dlod(ShaftSampler, float4(input.Uv + Step * i, 0, 0)).r;
    }

    return Sum / 9.0;
}

technique Occlude
{
    pass
    {
        VertexShader = compile vs_4_0 QuadVS();
        PixelShader = compile ps_4_0 OccludePS();
    }
}

technique Blur
{
    pass
    {
        VertexShader = compile vs_4_0 QuadVS();
        PixelShader = compile ps_4_0 BlurPS();
    }
}

technique Shafts
{
    pass
    {
        VertexShader = compile vs_4_0 QuadVS();
        PixelShader = compile ps_4_0 ShaftPS();
    }
}

technique ShaftBlur
{
    pass
    {
        VertexShader = compile vs_4_0 QuadVS();
        PixelShader = compile ps_4_0 ShaftBlurPS();
    }
}

technique Present
{
    pass
    {
        VertexShader = compile vs_4_0 QuadVS();
        PixelShader = compile ps_4_0 PresentPS();
    }
}

technique PresentDepth
{
    pass
    {
        VertexShader = compile vs_4_0 QuadVS();
        PixelShader = compile ps_4_0 PresentDepthPS();
    }
}
