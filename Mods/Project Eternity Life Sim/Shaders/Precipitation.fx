// Snow flakes, rain, the drops it leaves on the lens and the water that runs down the walls, drawn on the GPU. Each particle keeps a fixed random seed; its place comes from the time, the wind
// and the eye, wrapped in a box that follows the eye so the particles never run out. Places are absolute world positions.
float4x4 ViewProjection;
float3 Eye;
float2 Anchor;
float3 CameraRight;
float3 CameraUp;
float3 CameraAhead;
float Aspect = 1;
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

// The rain near the eye, the one behind it and the one far away: how many seconds a trail lives, how long it is, how wide, then how bright.
static const float4 TrailLook[3] = { float4(0.17, 46.0, 0.16, 0.5), float4(0.23, 42.0, 0.34, 0.95), float4(0.3, 74.0, 0.8, 0.72) };
// How large the box is that each of them fills, where it begins and where it ends ahead of the eye.
static const float3 TrailBox[3] = { float3(310.0, 26.0, 256.0), float3(740.0, 96.0, 620.0), float3(2900.0, 430.0, 2500.0) };
// How many dashes a trail is made of: a piece of one near the eye, several in the distance.
static const float TrailDashes[3] = { 1.3, 6.0, 9.0 };
// How much a trail leans on each side of the way the rain falls.
static const float MostLean = 0.035;
// A trail that ends comes back elsewhere: these numbers never bring it back to the same place.
static const float3 NextPlace = float3(0.7548777, 0.5698403, 0.3247180);

struct TrailOutput
{
    float4 Clip : SV_Position;
    // Across the trail from -1 to 1, along it in dashes, then a number of its own.
    float3 Trail : TEXCOORD0;
    // How high the point is over the roof below it.
    float OverRoof : TEXCOORD1;
    float4 Color : COLOR0;
};

// The height of what covers a place, or far below everything where nothing does.
float RoofHeight(float2 Ground)
{
    float2 Uv = (Ground - ShelterOrigin) / ShelterSpan;
    float Inside = step(0.0, Uv.x) * step(0.0, Uv.y) * step(Uv.x, 1.0) * step(Uv.y, 1.0);
    float Depth = tex2Dlod(RoofSampler, float4(saturate(Uv), 0, 0)).r;
    return lerp(-100000.0, RoofTop - Depth * RoofRange, Inside * step(Depth, 0.99999));
}

// The rain is not made of drops people follow with their eyes, but of trails that show for a moment, each at its own place in the world.
TrailOutput RainVS(ParticleInput input)
{
    TrailOutput output;
    float4 Seed = input.Seed;
    int Layer = (int)(step(0.12, Seed.w) + step(0.76, Seed.w));
    float4 Look = TrailLook[Layer];
    float3 Reach = TrailBox[Layer];
    float Pick = ParticleHash(Seed.x * 71.3 + Seed.y * 13.1 + Seed.z * 5.7);
    float Lives = Time / Look.x + Pick;
    float Age = frac(Lives);
    // Another place in each life. The numbers stay small, so that the places stay precise after hours of rain.
    float3 Place = (Seed.xyz + frac(fmod(floor(Lives), 4096.0) * NextPlace)) * Reach.x;
    float3 Middle = Eye + CameraAhead * Reach.x * 0.36;
    Place = Middle + (frac((Place - Middle) / Reach.x + 0.5) - 0.5) * Reach.x;
    float2 Lean = float2(ParticleHash(Pick * 17.0), ParticleHash(Pick * 23.0)) * 2.0 - 1.0;
    float3 Down = normalize(normalize(Velocity) + float3(Lean.x, 0.0, Lean.y) * MostLean);
    // It falls a little while it shows.
    Place += Down * length(Velocity) * (Age - 0.5) * Look.x;
    float3 Offset = Place - Eye;
    float Distance = length(Offset);
    float Ahead = dot(Offset, CameraAhead);
    float Caught = Sheltered(Place - Down * Look.y * 0.5, Pick);
    float Shown = step(ParticleHash(Pick * 31.0), Amount) * saturate(Age * 3.0) * saturate((1.0 - Age) * 2.5) * (1.0 - Caught);
    Shown *= saturate((Ahead - Reach.y) / (Reach.y * 0.5)) * saturate((Reach.z - Ahead) / (Reach.z * 0.25));
    // A trail thinner than a pixel is drawn one pixel wide and fainter.
    float Drawn = max(Look.z * 0.5, Distance * PixelAngle * 0.55);
    float3 Side = normalize(cross(Down, Offset)) * Drawn;
    float Fog = saturate((Distance - FogStart) / FogSpan);
    // Rain between the eye and the sun lights up as it scatters it forward.
    float Glint = pow(saturate(dot(Offset / max(Distance, 0.001), normalize(SunDir))), 6.0);
    float3 Light = SkyLight * 0.72 + SunLight * (0.2 + Glint * 2.5);
    Light = lerp(Light, FogColor * 0.9, Fog * 0.6);
    float Alpha = Shown * Look.w * sqrt(Look.z * 0.5 / Drawn) * (1.0 + Glint * 0.6) * (1.0 - Fog * 0.6);
    float3 World = Place + Side * input.Corner.x + Down * Look.y * 0.5 * input.Corner.y;
    output.OverRoof = World.y - RoofHeight(Place.xz);
    output.Clip = mul(float4(World - float3(Anchor.x, 0.0, Anchor.y), 1), ViewProjection);
    // A trail that is not seen has no size.
    output.Clip = lerp(float4(0, 0, 0, 1), output.Clip, step(0.002, Alpha));
    output.Trail = float3(input.Corner.x, (input.Corner.y * 0.5 + 0.5) * TrailDashes[Layer] + Pick * 57.0, floor(Pick * 911.0));
    output.Color = float4(Light, Alpha);
    return output;
}

// Uneven dashes one after the other: each has its own place, length and brightness.
float4 RainPS(TrailOutput input) : SV_Target0
{
    clip(input.OverRoof);
    float Cell = floor(input.Trail.y);
    float Number = Cell + input.Trail.z * 0.37;
    float Half = lerp(0.12, 0.5, ParticleHash(Number * 3.7 + 1.3));
    float Center = lerp(Half, 1.0 - Half, ParticleHash(Number * 5.1 + 2.9));
    float Along = saturate(1.0 - abs(frac(input.Trail.y) - Center) / Half);
    float Strength = ParticleHash(Number * 7.9 + 4.1);
    float Across = exp(-input.Trail.x * input.Trail.x * 3.5);
    float Alpha = saturate(input.Color.a * smoothstep(0.0, 0.6, Along) * lerp(0.18, 1.0, Strength * Strength) * Across);
    return float4(input.Color.rgb * Alpha, Alpha);
}

struct LensOutput
{
    float4 Clip : SV_Position;
    float2 Corner : TEXCOORD0;
    float4 Color : COLOR0;
};

// Each drop stays a moment on the lens, slides a little and goes away. Another one comes elsewhere.
LensOutput LensVS(ParticleInput input)
{
    LensOutput output;
    float4 Seed = input.Seed;
    float Life = lerp(0.9, 2.6, Seed.w);
    float Lives = Time / Life + Seed.x;
    float Age = frac(Lives);
    float Number = fmod(floor(Lives), 512.0) + Seed.y * 97.0;
    float2 Place = float2(ParticleHash(Number * 1.7), ParticleHash(Number * 2.9)) * 2.0 - 1.0;
    float Large = ParticleHash(Number * 4.3);
    float Size = lerp(0.005, 0.026, Large * Large * Large);
    Place.y -= Age * Age * 0.14 * Large;
    float2 Shape = float2(lerp(0.72, 0.95, ParticleHash(Number * 6.1)) / Aspect, 1.0) * Size;
    output.Clip = float4(Place + input.Corner * Shape, 0.0, 1.0);
    output.Corner = input.Corner;
    output.Color = float4(SkyLight + SunLight * 0.35, Amount * saturate(Age * 12.0) * saturate((1.0 - Age) * 3.0));
    return output;
}

// Water shows the view upside down: a drop is dark at its top and bright at its bottom, with a thin edge and a spot of light.
float4 LensPS(LensOutput input) : SV_Target0
{
    float2 Spot = input.Corner;
    Spot.x /= 1.0 - Spot.y * 0.22;
    float Reach = length(Spot);
    float Body = 1.0 - smoothstep(0.8, 0.98, Reach);
    float Edge = smoothstep(0.55, 0.85, Reach) * Body;
    float Low = saturate(0.5 - Spot.y * 0.6);
    float2 Away = Spot - float2(-0.28, 0.4);
    float Bright = Body * (0.1 + 0.3 * Low * Low) + Edge * lerp(0.12, 0.6, Low) + exp(-dot(Away, Away) * 30.0) * 0.55;
    float Dark = Body * 0.32 * (1.0 - Low) + Edge * 0.2;
    float Alpha = saturate(Bright + Dark) * input.Color.a;
    return float4(input.Color.rgb * 1.3 * Bright * input.Color.a, Alpha);
}

struct WallInput
{
    float4 Place : POSITION0;
    // How much the face shows, in the alpha.
    float4 Color : COLOR0;
    // Along the wall, then down it, in units.
    float2 Uv : TEXCOORD0;
};

struct WallOutput
{
    float4 Clip : SV_Position;
    float Shown : TEXCOORD0;
    float2 Wall : TEXCOORD1;
};

float SoftNoise(float2 Place)
{
    float2 Cell = floor(Place);
    float2 Inside = Place - Cell;
    Inside *= Inside * (3.0 - 2.0 * Inside);
    // Whole numbers: each corner then has the same hash in all the cells around it.
    float First = Cell.x + Cell.y * 157.0;
    return lerp(lerp(ParticleHash(First), ParticleHash(First + 1.0), Inside.x), lerp(ParticleHash(First + 157.0), ParticleHash(First + 158.0), Inside.x), Inside.y);
}

WallOutput WallVS(WallInput input)
{
    WallOutput output;
    output.Clip = mul(input.Place, ViewProjection);
    output.Shown = input.Color.a;
    output.Wall = input.Uv;
    return output;
}

// The water darkens the wall in long uneven marks, and thin runs of it come down, each behind its own bead.
float4 WallPS(WallOutput input) : SV_Target0
{
    float2 Wall = input.Wall;
    float Pixel = fwidth(Wall.x);
    float Soaked = SoftNoise(float2(Wall.x * 0.21, Wall.y * 0.017)) * 0.6 + SoftNoise(float2(Wall.x * 0.73, Wall.y * 0.045) + 57.0) * 0.4;
    float Dark = lerp(0.1, 0.36, smoothstep(0.3, 0.75, Soaked));
    float Runs = 0;
    [unroll]
    for (int R = 0; R < 2; R++)
    {
        float Wide = 10.0 - R * 5.3;
        float Column = floor(Wall.x / Wide);
        float Own = ParticleHash(Column * 3.1 + R * 41.0);
        float Bend = (SoftNoise(float2(Column * 7.7, Wall.y * 0.13)) - 0.5) * Wide * 0.4 + (Own - 0.5) * Wide * 0.4;
        float Away = abs(Wall.x - (Column + 0.5) * Wide - Bend);
        float Fall = lerp(13.0, 34.0, ParticleHash(Column * 5.3 + R));
        float Apart = lerp(60.0, 150.0, ParticleHash(Column * 9.1 + R));
        float Behind = frac((Time * Fall - Wall.y) / Apart + Own) * Apart;
        float Bead = exp(-Behind * 0.9);
        float Thick = lerp(0.09, 0.17, Own) * (1.0 + Bead * 1.3);
        float Drawn = max(Thick, Pixel * 0.6);
        float Line = saturate(1.0 - (Away - Drawn * 0.5) / Drawn) * Thick / Drawn;
        Runs += Line * (exp(-Behind * 0.055) * 0.55 + Bead * 0.6) * step(ParticleHash(Column * 13.7 + R * 5.0), 0.3 + Amount * 0.4);
    }

    Runs = saturate(Runs) * input.Shown;
    return float4((SkyLight + SunLight * 0.3) * Runs * 0.5, saturate(Dark * lerp(0.6, 1.0, Amount) * input.Shown + Runs * 0.3));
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

technique Lens
{
    pass
    {
        VertexShader = compile vs_4_0 LensVS();
        PixelShader = compile ps_4_0 LensPS();
    }
}

technique Wall
{
    pass
    {
        VertexShader = compile vs_4_0 WallVS();
        PixelShader = compile ps_4_0 WallPS();
    }
}
