// The light that spells, flames and shots throw on what the scene drew. Each pixel reads the scene's depth, rebuilds the point of its surface and the way it faces, and adds
// up the light of each source there. It is drawn with a blend that brightens the picture: a surface keeps its own colours under it.
float4x4 InverseViewProjection;
float2 ScreenSize;
float3 Eye;
// The place of each light and how far it reaches, then its colour times its strength.
float4 LightPlace[16];
float3 LightColor[16];
// From this stored depth on, there is only the sky behind the scene.
static const float SkyDepth = 0.99999;
// The most a surface is brightened by one pass, in shares of its own color.
static const float MostLight = 0.5;

texture DepthMap;
sampler DepthSampler = sampler_state
{
    Texture = (DepthMap); MinFilter = Point; MagFilter = Point; MipFilter = None;
    AddressU = Clamp; AddressV = Clamp;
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

float3 SurfaceAt(float2 Uv)
{
    float4 Surface = mul(float4(Uv.x * 2.0 - 1.0, 1.0 - Uv.y * 2.0, tex2Dlod(DepthSampler, float4(Uv, 0, 0)).r, 1.0), InverseViewProjection);
    return Surface.xyz / Surface.w;
}

float3 LightOn(float2 Uv)
{
    float Depth = tex2Dlod(DepthSampler, float4(Uv, 0, 0)).r;
    clip(SkyDepth - Depth);
    float3 Surface = SurfaceAt(Uv);
    float2 Pixel = 1.0 / ScreenSize;
    // On each axis, the neighbour with the smaller step is on the same surface.
    float3 Right = SurfaceAt(Uv + float2(Pixel.x, 0)) - Surface;
    float3 Left = Surface - SurfaceAt(Uv - float2(Pixel.x, 0));
    float3 Below = SurfaceAt(Uv + float2(0, Pixel.y)) - Surface;
    float3 Above = Surface - SurfaceAt(Uv - float2(0, Pixel.y));
    float3 AcrossX = dot(Right, Right) < dot(Left, Left) ? Right : Left;
    float3 AcrossY = dot(Below, Below) < dot(Above, Above) ? Below : Above;
    float3 Normal = normalize(cross(AcrossX, AcrossY));
    Normal *= dot(Normal, Eye - Surface) < 0 ? -1.0 : 1.0;
    float3 Light = 0;
    for (int L = 0; L < 16; L++)
    {
        float3 Toward = LightPlace[L].xyz - Surface;
        float Distance = length(Toward);
        float Share = saturate(1.0 - Distance / max(LightPlace[L].w, 0.001));
        // The light wraps around a round shape, so a face turned a little away still has some.
        float Facing = saturate((dot(Normal, Toward / max(Distance, 0.001)) + 0.25) / 1.25);
        Light += LightColor[L] * (Share * Share * Facing);
    }

    // Close to its source it stops growing, so that the surface keeps its details.
    return MostLight * (1.0 - exp(-Light / MostLight));
}

// Drawn with the blend Destination * Source + Destination.
float4 BrightenPS(QuadOut input) : SV_Target0
{
    return float4(LightOn(input.Uv), 1.0);
}

// Drawn added to the scene: it lifts what was too dark for its colours to show.
float4 LiftPS(QuadOut input) : SV_Target0
{
    return float4(LightOn(input.Uv) * 0.09, 0.0);
}

technique Brighten
{
    pass
    {
        VertexShader = compile vs_4_0 QuadVS();
        PixelShader = compile ps_4_0 BrightenPS();
    }
}

technique Lift
{
    pass
    {
        VertexShader = compile vs_4_0 QuadVS();
        PixelShader = compile ps_4_0 LiftPS();
    }
}
