// Snow flakes and distant rain drawn on the GPU. Each particle keeps a fixed random seed; its place comes from the time, the wind
// and the eye, wrapped in a box that follows the eye so the particles never run out. Places are absolute world positions.
float4x4 ViewProjection;
float3 Eye;
float2 Anchor;
float3 CameraRight;
float3 CameraUp;
float Time;
float3 Velocity;
float Amount;
float PixelAngle;
float FogStart = 520;
float FogSpan = 24000;
float3 FogColor;
float3 SkyLight;
float3 SunLight;
float3 SunDir = float3(0.35, 0.86, 0.25);

// The depth of the pieces seen from above over the window around the eye: depth 0 lies at RoofTop, 1 at RoofTop - RoofRange,
// and a cleared texel holds 1 where nothing stands.
texture RoofMap;
sampler RoofSampler = sampler_state
{
    Texture = (RoofMap); MinFilter = Point; MagFilter = Point; MipFilter = None;
    AddressU = Clamp; AddressV = Clamp;
};
float RoofTop;
float RoofRange = 1;
// Per cell of the same window: the bottom and top of the thickest tree crown, and the share of the rain the crowns let through.
texture CrownMap;
sampler CrownSampler = sampler_state
{
    Texture = (CrownMap); MinFilter = Point; MagFilter = Point; MipFilter = None;
    AddressU = Clamp; AddressV = Clamp;
};
float2 ShelterOrigin;
float ShelterSpan = 1;

struct ParticleInput
{
    float4 Seed : TEXCOORD0;
    float2 Corner : TEXCOORD1;
};

struct ParticleOutput
{
    float4 Clip : SV_Position;
    float2 Corner : TEXCOORD0;
    float4 Color : COLOR0;
};

float ParticleHash(float n)
{
    return frac(sin(n) * 43758.5453);
}

float3 WrapAround(float3 Place, float3 Box)
{
    return Eye + (frac((Place - Eye) / Box + 0.5) - 0.5) * Box;
}

// 1 where the particle has come down onto a roof or anything else standing in the window, or into a tree crown that catches it.
float Sheltered(float3 Place, float Pick)
{
    float2 Uv = (Place.xz - ShelterOrigin) / ShelterSpan;
    float Inside = step(0.0, Uv.x) * step(0.0, Uv.y) * step(Uv.x, 1.0) * step(Uv.y, 1.0);
    float Depth = tex2Dlod(RoofSampler, float4(saturate(Uv), 0, 0)).r;
    float UnderRoof = step(Depth, 0.99999) * step(Place.y, RoofTop - Depth * RoofRange);
    float4 Crown = tex2Dlod(CrownSampler, float4(saturate(Uv), 0, 0));
    float Catch = lerp(Crown.x, Crown.y, ParticleHash(Pick * 53.0));
    float InCrown = step(Place.y, Catch) * step(Crown.z, ParticleHash(Pick * 61.0));
    return max(UnderRoof, InCrown) * Inside;
}

// Fades particles toward the walls of their box, where they wrap to the other side.
float BoxFade(float3 Offset, float3 Box)
{
    float Reach = max(max(abs(Offset.x), abs(Offset.z)) / Box.x, abs(Offset.y) / Box.y);
    return 1.0 - smoothstep(0.36, 0.5, Reach);
}

ParticleOutput SnowVS(ParticleInput input)
{
    ParticleOutput output;
    float4 Seed = input.Seed;
    // Three nested boxes: many flakes close to the eye, fewer spread far out.
    float Layer = step(0.5, Seed.w) + step(0.8, Seed.w);
    float Span = lerp(lerp(420.0, 1300.0, saturate(Layer)), 3400.0, saturate(Layer - 1.0));
    float3 Box = float3(Span, Span * 0.55, Span);
    float Pick = ParticleHash(Seed.x * 71.3 + Seed.y * 13.1 + Seed.z * 5.7);
    float Fall = lerp(26.0, 48.0, ParticleHash(Pick * 17.0));
    float Sway = ParticleHash(Pick * 29.0) * 6.2832;
    float3 Place = Seed.xyz * Box + float3(Velocity.x, 0.0, Velocity.z) * Time * lerp(0.85, 1.15, Pick) - float3(0.0, Fall * Time, 0.0);
    Place.x += sin(Time * lerp(0.9, 1.8, Pick) + Sway) * 7.0;
    Place.z += cos(Time * lerp(0.7, 1.5, Pick) + Sway * 1.3) * 7.0;
    Place = WrapAround(Place, Box);
    float3 Offset = Place - Eye;
    float Distance = length(Offset);
    float Shown = step(Pick, Amount) * BoxFade(Offset, Box) * smoothstep(3.0, 14.0, Distance) * (1.0 - Sheltered(Place, Pick));
    // A flake smaller than a pixel is drawn one pixel wide and fainter, so far snow keeps its brightness without flickering.
    float Radius = lerp(0.5, 1.2, ParticleHash(Pick * 41.0));
    float Drawn = max(Radius, Distance * PixelAngle * 0.75);
    float Fog = saturate((Distance - FogStart) / FogSpan);
    float Alpha = Shown * (Radius / Drawn) * (1.0 - Fog * 0.75) * 0.9;
    float3 Light = lerp(SkyLight + SunLight * 0.55, FogColor, Fog * 0.7);
    float3 Render = Place - float3(Anchor.x, 0.0, Anchor.y) + (CameraRight * input.Corner.x + CameraUp * input.Corner.y) * Drawn * step(0.001, Shown);
    output.Clip = mul(float4(Render, 1), ViewProjection);
    output.Corner = input.Corner;
    output.Color = float4(Light, Alpha);
    return output;
}

float4 SnowPS(ParticleOutput input) : SV_Target0
{
    float Round = saturate(1.0 - dot(input.Corner, input.Corner));
    float Alpha = Round * Round * input.Color.a;
    return float4(input.Color.rgb * Alpha, Alpha);
}

ParticleOutput RainVS(ParticleInput input)
{
    ParticleOutput output;
    float4 Seed = input.Seed;
    // Two boxes past the drops simulated near the eye, so the rain keeps falling into the distance.
    float Layer = step(0.55, Seed.w);
    float Span = lerp(1000.0, 2800.0, Layer);
    float3 Box = float3(Span, Span * 0.5, Span);
    float Pick = ParticleHash(Seed.x * 71.3 + Seed.y * 13.1 + Seed.z * 5.7);
    float3 Moving = Velocity * lerp(0.85, 1.15, ParticleHash(Pick * 17.0));
    float3 Place = WrapAround(Seed.xyz * Box + Moving * Time, Box);
    float3 Offset = Place - Eye;
    float Distance = length(Offset);
    float Shown = step(Pick, Amount) * BoxFade(Offset, Box) * smoothstep(150.0, 320.0, Distance) * (1.0 - Sheltered(Place, Pick));
    float3 Along = normalize(Moving) * 16.0;
    float Width = 0.16;
    float Drawn = max(Width, Distance * PixelAngle * 0.7);
    float3 Side = normalize(cross(Along, Offset)) * Drawn;
    float Fog = saturate((Distance - FogStart) / FogSpan);
    // Drops between the eye and the sun light up as they scatter it forward.
    float Glint = pow(saturate(dot(Offset / max(Distance, 0.001), normalize(SunDir))), 6.0);
    float3 Light = SkyLight * 0.9 + SunLight * (0.3 + Glint * 2.5);
    Light = lerp(Light, FogColor, Fog * 0.6);
    float Alpha = Shown * (Width / Drawn) * (0.6 + Glint * 0.4) * (1.0 - Fog * 0.6);
    float3 Render = Place - float3(Anchor.x, 0.0, Anchor.y) + (Side * input.Corner.x + Along * input.Corner.y) * step(0.001, Shown);
    output.Clip = mul(float4(Render, 1), ViewProjection);
    output.Corner = input.Corner;
    output.Color = float4(Light, Alpha);
    return output;
}

float4 RainPS(ParticleOutput input) : SV_Target0
{
    float Across = saturate(1.0 - input.Corner.x * input.Corner.x);
    float Ends = saturate(1.0 - input.Corner.y * input.Corner.y);
    float Alpha = Across * Ends * input.Color.a;
    return float4(input.Color.rgb * Alpha, Alpha);
}

technique Snow
{
    pass
    {
        VertexShader = compile vs_4_0 SnowVS();
        PixelShader = compile ps_4_0 SnowPS();
    }
}

technique Rain
{
    pass
    {
        VertexShader = compile vs_4_0 RainVS();
        PixelShader = compile ps_4_0 RainPS();
    }
}
