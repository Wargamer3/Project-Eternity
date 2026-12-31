
texture ReflectionMap;
sampler ReflectionSampler = sampler_state
{
    Texture = (ReflectionMap); MinFilter = Linear; MagFilter = Linear; MipFilter = None;
    AddressU = Clamp; AddressV = Clamp;
};
float4x4 ReflectionTransform;
float ReflectionEnabled = 0;
float ReflectionLevel = 8;
float3 SceneReflection(float3 World, float3 Normal, float Level, float3 Sky)
{
    if (ReflectionEnabled < 0.5) return Sky;
    float4 Projected = mul(float4(World.x, ReflectionLevel, World.z, 1), ReflectionTransform);
    float2 Uv = Projected.xy / max(Projected.w, 0.001) * float2(0.5, -0.5) + 0.5;
    Uv += Normal.xz * 0.012;
    float Border = saturate(min(min(Uv.x, Uv.y), min(1 - Uv.x, 1 - Uv.y)) * 18);
    float PlaneMatch = 1 - smoothstep(1, 6, abs(Level - ReflectionLevel));
    float4 Scene = tex2D(ReflectionSampler, Uv);
    float Valid = Border * PlaneMatch * step(0.001, Projected.w) * Scene.a;
    return lerp(Sky, Scene.rgb, Valid);
}
float4x4 WorldViewProj;
float3 Origin;
float3 Eye;
float3 Sizes = float3(1024, 256, 48);
float3 SunDir = float3(0.35, 0.86, 0.25);
float3 SunColor = float3(1, 0.95, 0.8);
float3 MoonDir = float3(-0.35, 0.86, -0.25);
// The moon's light the water mirrors, zero by day.
float3 MoonShine = float3(0, 0, 0);
float3 FogColor = float3(0.76, 0.81, 0.84);
float3 Zenith = float3(0.34, 0.50, 0.72);
// The world's sea look: the water's color over shallow sand, a few dozen units down, and in the open sea.
float3 SeaShallow = float3(0.09, 0.40, 0.39);
float3 SeaMiddle = float3(0.03, 0.21, 0.29);
float3 SeaDeep = float3(0.02, 0.09, 0.20);
// How far down the look's water stays clear: 1 for the Northern sea, more for clear tropical water.
float SeaClarity = 1;
// The regions with a sea of their own, each over those before it: the middle and half the size of its outline, then how wide its edge is and 1 in y for a
// round one. Their colors are those of the world's sea, with the clarity beside the shallow one.
int SeaRegionCount = 0;
float4 SeaRegionOutline[8];
float4 SeaRegionEdge[8];
float4 SeaRegionShallow[8];
float4 SeaRegionMiddle[8];
float4 SeaRegionDeep[8];
// The light the sky and the sun give the ground, from SkyDraw, so the sea is lit like the beach.
float3 SkyLight = 0.38;
float3 SunLight = float3(0.62, 0.58, 0.50);
float2 Phase0;
float2 Phase1;
float2 Phase2;
float MeshStep = 8;
float HorizonStep = 40;
float DepthBias;
float CoastalMesh;
// Whether the sea of the horizon is already drawn behind the chunks' own.
float HorizonBehind;
float MaximumWaveDepthFraction = 0.25;
// How tall the wind's waves stand before the depth limits them.
float WaveSpread;
// The heights, before that limit, between which a crest breaks into foam.
float2 CrestFoam;
float FogStart = 700.0;
float FogSpan = 1800.0;

// The far ground's heights, for the sea past the loaded chunks: the horizon mesh has no bed of its own. FarBed is 0 before the far
// ground holds its samples, and the sea there is then deep. GroundShift turns a drawn position into the sheet's absolute frame.
texture FarHeight;
sampler FarHeightSampler = sampler_state
{
    Texture = (FarHeight);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};
// The level of the water over the far ground, which a river holds over the sea's where it still runs.
texture FarWater;
sampler FarWaterSampler = sampler_state
{
    Texture = (FarWater);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};
float4 FarSheet;
float4 FarBounds;
float2 GroundShift;
float FarBed;

texture WaterNormal;
sampler WaterNormalSampler = sampler_state
{
    Texture = (WaterNormal); MinFilter = Linear; MagFilter = Linear; MipFilter = Linear;
    AddressU = Wrap; AddressV = Wrap;
};
float2 WaterNormalPhase;
float SurfaceTime;

// The depth of the scene the sea is drawn over, for the froth around what stands in the water. SceneDepthOn is 0 without it.
texture SceneDepth;
sampler SceneDepthSampler = sampler_state
{
    Texture = (SceneDepth); MinFilter = Point; MagFilter = Point; MipFilter = None;
    AddressU = Clamp; AddressV = Clamp;
};
float SceneDepthOn;
float2 ScreenSize = float2(1, 1);
float4x4 InverseViewProjection;

texture Disp0;
sampler DispSampler0 = sampler_state
{
    Texture = (Disp0);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

texture Disp1;
sampler DispSampler1 = sampler_state
{
    Texture = (Disp1);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

texture Disp2;
sampler DispSampler2 = sampler_state
{
    Texture = (Disp2);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

struct VSIn
{
    float3 Position : POSITION0;
};

// The chunk's ground mesh under the coastal sea, whose normals give how steeply the bed falls away from the shore.
struct CoastIn
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
};

struct VSOut
{
    float4 Clip : SV_Position;
    float3 World : TEXCOORD0;
    float2 Flat : TEXCOORD1;
    float BedDepth : TEXCOORD2;
    float Lift : TEXCOORD3;
    // How much the bed deepens for each unit away from the shore, so the foam can follow the shore by distance instead of depth.
    float BedSlope : TEXCOORD4;
};

float OceanHash(float2 P)
{
    float3 Q = frac(float3(P.xyx) * 0.1031);
    Q += dot(Q, Q.yzx + 33.33);
    return frac((Q.x + Q.y) * Q.z);
}

float OceanNoise(float2 P)
{
    float2 Cell = floor(P);
    float2 F = frac(P);
    F = F * F * (3.0 - 2.0 * F);
    float A = OceanHash(Cell);
    float B = OceanHash(Cell + float2(1, 0));
    float C = OceanHash(Cell + float2(0, 1));
    float D = OceanHash(Cell + float2(1, 1));
    return lerp(lerp(A, B, F.x), lerp(C, D, F.x), F.y);
}

#include "Caustics.fxh"

static const float NetWidth = 21.0;

// Lace for the foam: a net of threads slowly opening and closing, over three octaves drifting at different speeds, so the froth churns and
// breaks into holes and threads.
float FoamLace(float2 Flat, float NetLevel, float Time)
{
    float Coarse = OceanNoise(Flat * 0.24 + float2(Time * 0.31, -Time * 0.19));
    float Middle = OceanNoise(Flat * 0.83 + float2(-Time * 0.62, Time * 0.47));
    float Fine = OceanNoise(Flat * 2.1 + float2(Time * 1.3, Time * 0.9));
    float Net = sqrt(AnimatedCaustic(Flat / NetWidth + float2(Time * 0.01, Coarse * 0.08), NetLevel, Time * 2.5));
    return Coarse * 0.28 + Middle * 0.16 + Fine * 0.11 + Net * 0.55;
}

#include "Wave Cascades.fxh"
#include "Water Wakes.fxh"

// How far over the sea a river still runs on its own water, as in Ocean Reach.cs.
static const float MouthRise = 0.3;

// The far ground's depth under the sea at a drawn point, or OpenDepth past the world's edge and before the far ground is ready.
float FarBedDepth(float2 Drawn, float OpenDepth)
{
    float2 Ground = Drawn + GroundShift;
    if (FarBed < 0.5 || any(Ground < FarBounds.xy) || any(Ground > FarBounds.zw))
    {
        return OpenDepth;
    }

    float4 Place = float4((Ground - FarSheet.xy) * FarSheet.zw, 0, 0);
    float Bed = tex2Dlod(FarHeightSampler, Place).r;
    float Inland = tex2Dlod(FarWaterSampler, Place).r;
    // The bed of a river can lie lower than the sea a long way inland. The water over it is the river's, as in Ocean Reach.cs.
    if (Inland > Origin.y + MouthRise && Inland > Bed)
    {
        return -1.0;
    }

    return Origin.y - Bed;
}

// The share of a wave that stands over the given depth, as OceanField.GetWaveShare: tall waves round off as they near the limit.
float WaveShare(float Wave, float Limit)
{
    return Limit / sqrt(Limit * Limit + WaveSpread * WaveSpread + Wave * Wave);
}

// The share of a wake that stands on a wave of the given height: together they stay within the depth's limit.
float WakeShare(float WakeHeight, float Wave, float Limit)
{
    float Risen = Wave / Limit;
    float Room = Limit * max(0.0, 1.0 - sqrt(Risen * Risen + 0.04));
    return Room / sqrt(Room * Room + WakeHeight * WakeHeight + 0.0001);
}

VSOut PlaceWater(float3 Position, float BedSlope)
{
    VSOut output;
    float3 World = Position + Origin;
    float Depth = CoastalMesh > 0.5 ? Origin.y - Position.y : FarBedDepth(World.xz, 10000.0);
    World.y = Origin.y;
    float2 Point = World.xz;
    // Filter displacement to the geometry spacing. Fine ripples remain in
    // pixel normals instead of aliasing into waves on the coarse horizon mesh.
    float2 FromEye = abs(World.xz - Eye.xz);
    float Span = max(FromEye.x, FromEye.y);
    float Step = max(MeshStep, lerp(8.0, 40.0, smoothstep(360.0, 480.0, Span)));
    Step = max(Step, lerp(40.0, HorizonStep, smoothstep(2240.0, 3000.0, Span)));
    float3 Lod = max(log2(max(Step, 0.01) * 64.0 / Sizes), 0.0);
    float3 Moved = tex2Dlod(DispSampler0, float4((Point + Phase0) / Sizes.x, 0, Lod.x)).xyz;
    Moved += tex2Dlod(DispSampler1, float4((Point + Phase1) / Sizes.y, 0, Lod.y)).xyz;
    Moved += tex2Dlod(DispSampler2, float4((Point + Phase2) / Sizes.z, 0, Lod.z)).xyz;
    float Limit = max(0.01, Depth * MaximumWaveDepthFraction);
    Moved *= WaveShare(Moved.y, Limit);
    float WakeHeight;
    float2 WakeSlope;
    ReadWake(Point, 1.0, WakeHeight, WakeSlope);
    Moved.y += WakeHeight * WakeShare(WakeHeight, Moved.y, Limit);
    World += Moved;
    output.BedDepth = Depth;
    output.Lift = Moved.y;
    output.World = World;
    output.Flat = Point;
    output.Clip = mul(float4(World, 1), WorldViewProj);
    // Without the distance in it, it moves the sea back by the same share of its distance everywhere. A share that grew with the distance
    // would put a wide world's far sea behind its own bed.
    output.Clip.z += DepthBias;
    output.BedSlope = BedSlope;
    return output;
}

// The horizon mesh, whose far bed has no normals: it takes a usual beach's slope.
VSOut VS(VSIn input)
{
    return PlaceWater(input.Position, 0.1);
}

VSOut VSCoast(CoastIn input)
{
    float3 Normal = normalize(input.Normal);
    return PlaceWater(input.Position, sqrt(saturate(1.0 - Normal.y * Normal.y)) / max(Normal.y, 0.05));
}

#include "Sun Shadows.fxh"
#include "Sky Occlusion.fxh"
#include "Screen Light.fxh"

// The share of the sun the water column scatters back up: a shadow on clear water shows only in what the water itself gives back.
static const float WaterScatter = 0.75;

// The water's depth under a pixel: the chunk mesh's own, or on the horizon mesh the far ground's, deep past the world's edge.
float BedDepthAt(VSOut input)
{
    if (CoastalMesh > 0.5)
    {
        return input.BedDepth;
    }

    return FarBedDepth(input.World.xz, input.BedDepth);
}

// Points spread evenly over a disc one unit wide.
static const float2 AroundPixel[12] =
{
    float2(0.204, 0.000), float2(-0.261, 0.239), float2(0.040, -0.455), float2(0.329, 0.429),
    float2(-0.603, -0.107), float2(0.571, -0.363), float2(-0.191, 0.711), float2(-0.364, -0.702),
    float2(0.791, 0.289), float2(-0.822, 0.339), float2(0.396, -0.847), float2(0.293, 0.934)
};

// The widest the froth around a thing grows.
static const float ContactReach = 5.0;

// The froth that clings to what stands or floats in the sea: a thin line along its waterline that swells and shrinks as the water laps.
// UnitPixels is how many pixels one unit spans there.
float ObjectFroth(float4 Clip, float3 World, float2 Flat, float BedDepth, float UnitPixels, float Time)
{
    float Nearest = 100.0;
    float Covered = 0;
    float Fine = OceanNoise(Flat * 3.1 - float2(Time * 0.5, Time * 0.4));
    // The points turn with the bubbles: held still, they would cross the side of a thing one after the other and draw stripes along it.
    float2 Turn;
    sincos(Fine * 6.2832, Turn.x, Turn.y);
    float Bed = Origin.y - BedDepth;
    [unroll]
    for (int A = 0; A < 12; A++)
    {
        float2 Offset = float2(dot(AroundPixel[A], Turn.yx * float2(1, -1)), dot(AroundPixel[A], Turn));
        float2 Uv = (Clip.xy + Offset * ContactReach * UnitPixels) / ScreenSize;
        float Depth = tex2Dlod(SceneDepthSampler, float4(Uv, 0, 0)).r;
        float4 Behind = mul(float4(Uv.x * 2.0 - 1.0, 1.0 - Uv.y * 2.0, Depth, 1), InverseViewProjection);
        Behind.xyz /= Behind.w;
        // Only what comes up to the surface counts, and not the bed itself.
        float Reaches = (1.0 - smoothstep(1.0, 5.0, World.y - Behind.y)) * smoothstep(3.0, 7.0, Behind.y - Bed);
        float Distance = length(Behind.xz - World.xz) + (1.0 - Reaches) * 100.0;
        Nearest = min(Nearest, Distance);
        Covered += step(Distance, ContactReach) / 12.0;
    }

    float Lap = OceanNoise(Flat * 0.3 + float2(Time * 0.45, -Time * 0.3));
    float Width = lerp(0.5, ContactReach, smoothstep(0.15, 0.9, Lap));
    float Line = saturate(1.0 - Nearest / Width);
    Line *= smoothstep(0.1, 0.5, Lap);
    float Bubbles = OceanNoise(Flat * 1.3 + float2(Time * 0.4, Time * 0.3)) * 0.65 + Fine * 0.35;
    // Water that lies over the top of a thing has it on every side, and stays clear.
    return Line * lerp(0.35, 1.0, smoothstep(0.2, 0.8, Bubbles)) * (1.0 - smoothstep(0.7, 0.95, Covered)) * smoothstep(3.0, 9.0, BedDepth);
}

float4 PS(VSOut input) : SV_Target0
{
    float BedDepth = BedDepthAt(input);
    clip(BedDepth - 0.01);
    float Away = length(input.World - Eye);
    float Detail = saturate(1.0 - (Away - 80.0) / 270.0);
    float3 AlongX = 0;
    float3 AlongZ = 0;
    float Height = 0;
    AddWave(DispSampler0, input.Flat + Phase0, Sizes.x, 1.0, AlongX, AlongZ, Height);
    AddWave(DispSampler1, input.Flat + Phase1, Sizes.y, 1.0, AlongX, AlongZ, Height);
    // The finest cascade repeats every 48 units, which would show as a pattern far away.
    AddWave(DispSampler2, input.Flat + Phase2, Sizes.z, 1.0 - smoothstep(300.0, 1200.0, Away), AlongX, AlongZ, Height);
    // The slopes of the surface the mesh draws: the same waves, limited by the same depth, and crowded toward their crests.
    float Limit = max(0.01, BedDepth * MaximumWaveDepthFraction);
    float Stand = Limit * Limit + WaveSpread * WaveSpread;
    float Share = WaveShare(Height, Limit);
    float Rise = Height * Share / Limit;
    AlongX *= Share;
    AlongZ *= Share;
    float2 Steep = float2(AlongX.y, AlongZ.y) * Stand / (Stand + Height * Height);
    float3 Facing = cross(float3(AlongZ.x, Steep.y, 1.0 + AlongZ.z), float3(1.0 + AlongX.x, Steep.x, AlongX.z));
    float2 Tilt = Facing.xz / max(Facing.y, 0.35);
    float WakeHeight;
    float2 WakeSlope;
    float WakeMip = WakeLevel(input.Flat, WakeTexels, max(WakeSpan, 1.0));
    ReadWake(input.Flat, WakeMip, WakeHeight, WakeSlope);
    float WakeStand = WakeShare(WakeHeight, Rise * Limit, Limit);
    WakeSlope *= WakeStand * WakeStand * WakeStand;
    Rise += WakeHeight * WakeStand / Limit;
    float2 Micro = 0;
    float NormalFade = 1 - smoothstep(512.0, 1536.0, Away);
    if (NormalFade > 0.001)
    {
        // Two layers of the finest ripples slide past each other. Both tiles divide the 50 units their phase wraps at.
        float2 Uv = (input.Flat + WaterNormalPhase) / 50.0;
        float2 Drift = float2(SurfaceTime * 0.012, SurfaceTime * 0.007);
        Micro = (tex2D(WaterNormalSampler, Uv * 2.0 + Drift).xy * 2 - 1) * 0.14;
        Micro += (tex2D(WaterNormalSampler, Uv.yx * 7.0 - Drift * 3.0).xy * 2 - 1) * 0.24;
        Micro *= NormalFade;
    }
    float Shore = saturate(BedDepth / 32.0);
    float3 View = normalize(Eye - input.World);
    // The pixel normals carry ripples the mesh does not: seen low, the crests in front would hide the faces turned away, which the
    // normals cannot. They flatten as the view grazes the sea, and the faces still turned away ease back until they are seen edge on.
    Tilt = (Tilt - WakeSlope + Micro) * saturate(BedDepth / 6.0) * lerp(0.5, 1.0, smoothstep(0.02, 0.4, View.y));
    float3 Normal = normalize(float3(Tilt.x, 1, Tilt.y));
    float Seen = dot(Normal, View);
    Normal = normalize(Normal + View * (0.5 * (sqrt(Seen * Seen + 0.03) - Seen)));
    float3 Sun = normalize(SunDir);
    // The surface is level to the cascades, which do not see the waves.
    float Sunlit = SunShadow(input.World, float3(0, 1, 0), 1.0, 0.0);
    float Open = SkyOpen(input.World);
    float3 Lit = LightToScreen(SkyLight * Open + SunLight * lerp(saturate(Sun.y), saturate(dot(Normal, Sun)), 0.5) * Sunlit * WaterScatter);
    // The body darkens with depth: turquoise over the sand near the shore, then blue, then the deep navy of open water. The scales
    // follow the generated sea, a few metres at the beach and about 36 units in the open sea.
    float3 Shallow = SeaShallow;
    float3 Middle = SeaMiddle;
    float3 Deep = SeaDeep;
    float Clarity = SeaClarity;
    [loop]
    for (int r = 0; r < SeaRegionCount; r++)
    {
        float2 FromMiddle = abs(input.World.xz - SeaRegionOutline[r].xy);
        float2 Within = SeaRegionOutline[r].zw - FromMiddle;
        float Inside = lerp(min(Within.x, Within.y), SeaRegionOutline[r].z - length(FromMiddle), SeaRegionEdge[r].y);
        float RegionShare = smoothstep(0.0, max(SeaRegionEdge[r].x, 0.01), Inside);
        Shallow = lerp(Shallow, SeaRegionShallow[r].rgb, RegionShare);
        Middle = lerp(Middle, SeaRegionMiddle[r].rgb, RegionShare);
        Deep = lerp(Deep, SeaRegionDeep[r].rgb, RegionShare);
        Clarity = lerp(Clarity, SeaRegionShallow[r].w, RegionShare);
    }

    float Murk = 1.0 - exp(-BedDepth / (12.0 * Clarity));
    float Abyss = 1.0 - exp(-BedDepth / (32.0 * Clarity));
    float3 Body = lerp(lerp(Shallow, Middle, Murk), Deep, Abyss);
    // More light comes back through the raised water of a wave than through its trough, and most through water full of bubbles.
    float Breaking = smoothstep(CrestFoam.x, CrestFoam.y, Height) * Shore;
    float2 WakeChurn = ReadWakeFroth(input.Flat, WakeMip);
    float Churn = WakeChurn.x;
    float Wash = WakeChurn.y;
    Body = lerp(Body, Middle, smoothstep(-0.7, 0.9, Rise) * 0.55);
    Body = lerp(Body, Shallow, max(max(Breaking * 0.6, Churn * Churn), saturate(Wash * 1.4) * 0.8)) * Lit;
    // A rough sea mirrors less than a flat one seen as low. Far away the waves are finer than a pixel, and their slopes count as roughness.
    float Rough = lerp(0.04, 0.12, smoothstep(200.0, 2000.0, Away));
    float Fresnel = 0.0204 + 0.9796 * pow(1.0 - saturate(dot(Normal, View)), 5.0 * exp(-2.69 * Rough)) / (1.0 + 22.7 * pow(Rough, 1.5));
    float3 Reflected = reflect(-View, Normal);
    float3 Sky = lerp(FogColor, Zenith, sqrt(saturate(Reflected.y))) * Open;
    // The lower a reflected ray leaves, the more often it meets another wave instead of the sky.
    Sky = lerp(Body, Sky, 0.45 + 0.55 * smoothstep(-0.1, 0.3, Reflected.y));
    Sky = SceneReflection(input.World, Normal, Origin.y, Sky);
    // Sunlight passing through the thin top of a crest seen against the sun.
    float Crest = saturate(input.Lift / 8.0 + 0.25);
    float Through = pow(saturate(dot(View, -normalize(Sun + Normal * 0.45))), 4.0);
    Body += float3(0.05, 0.30, 0.25) * SunColor * Through * Crest * Sunlit * (1.0 - Fresnel);
    float3 Color = lerp(Body, Sky, Fresnel);
    float3 Half = normalize(Sun + View);
    float Align = saturate(dot(Normal, Half));
    float SunUp = saturate(Sun.y * 3.0) * Sunlit;
    float Glint = pow(Align, 80.0) * 0.45 + pow(Align, 900.0) * 2.4;
    // Sparkles: the finest ripples catch the sun for an instant here and there.
    float Sparkle = step(0.86, OceanNoise(input.Flat * 1.7 + float2(SurfaceTime * 0.9, -SurfaceTime * 0.6))) * pow(Align, 220.0) * 3.0 * Detail;
    Color += SunColor * (Glint + Sparkle) * SunUp * lerp(0.4, 1.0, saturate(Fresnel + 0.6));
    // The moon's path: a band of glints on the ripples that turn toward it, in line between the eye and the moon, and far out, where
    // the ripples are too fine to see, a narrow column of their light.
    float3 Moon = normalize(MoonDir);
    float MoonAlign = saturate(dot(Normal, normalize(Moon + View)));
    float Lateral = saturate(dot(normalize(Moon.xz + 0.0001), normalize(-View.xz + 0.0001)));
    float MoonGlitter = step(0.78, OceanNoise(input.Flat * 1.3 + float2(-SurfaceTime * 0.7, SurfaceTime * 0.5))) * pow(MoonAlign, 120.0) * 1.4 * Detail;
    float MoonColumn = pow(Lateral, 2000.0) * 0.25 * (1.0 - Detail);
    float MoonGlint = (pow(MoonAlign, 400.0) * 0.4 + pow(MoonAlign, 2000.0) * 2.0 + MoonGlitter) * pow(Lateral, 80.0) + MoonColumn;
    Color += MoonShine * MoonGlint * saturate(Moon.y * 6.0) * lerp(0.4, 1.0, saturate(Fresnel + 0.6));
    // How far the pixel lies from the shore, from its depth and how steeply the bed falls: by depth alone, a wide flat that the sea
    // barely covers would be froth from edge to edge and never move.
    float FromShore = BedDepth / max(input.BedSlope, 0.02);
    // Most of the sea, and nearly all of it far away, is clear of foam and goes without the lace.
    float NetLevel = CausticLevel(input.Flat / NetWidth);
    float Lace = 0;
    [branch]
    if (Churn > 0.0 || (Away < 1500.0 && (Breaking > 0.0 || FromShore < 80.0)))
    {
        Lace = FoamLace(input.Flat, NetLevel, SurfaceTime);
    }

    // The highest crests break into foam, and the lace opens as it thins out. Far away, where the lace is finer than a pixel, the foam
    // keeps its average.
    float Holes = lerp(smoothstep(0.75 - Breaking * 0.4, 0.95 - Breaking * 0.35, Lace), 0.4, smoothstep(500.0, 1500.0, Away));
    float Foam = Breaking * Holes * 0.85;
    Foam = max(Foam, smoothstep(0.9 - Churn * 0.7, 1.1 - Churn * 0.6, Lace) * saturate(Churn * 2.0) * 0.85);
    float WashMip = WakeLevel(input.Flat, WashTexels, WashWidth);
    [branch]
    if (Wash > 0.004)
    {
        Foam = max(Foam, WashFoam(input.Flat + Phase1, Wash, WashMip, SurfaceTime) * 0.95);
    }

    float UnitPixels = 1.0 / max(length(ddx(input.World)), 0.01);
    [branch]
    if (SceneDepthOn > 0.5)
    {
        Foam = max(Foam, ObjectFroth(input.Clip, input.World, input.Flat, BedDepth, UnitPixels, SurfaceTime) * 0.8);
    }

    // Shore foam: froth hugging the sand, and lines of surf rolling in from a few metres out.
    // The froth rides each wash up the sand and drains back, out of step along the beach.
    float Lapping = 0.5 + 0.5 * sin(SurfaceTime * 0.75 + OceanNoise(input.Flat * 0.012) * 6.2832);
    float Reach = lerp(2.5, 16.0, Lapping);
    float Froth = (1.0 - smoothstep(Reach - 1.5, Reach + 6.0, FromShore)) * smoothstep(lerp(0.36, 0.5, Lapping), 0.7, Lace);
    float Roll = frac(SurfaceTime * 0.16 + FromShore / 40.0 + OceanNoise(input.Flat * 0.015) * 0.8);
    float Surf = smoothstep(0.84, 0.97, Roll) * (1.0 - smoothstep(0.97, 1.0, Roll)) * (1.0 - smoothstep(25.0, 80.0, FromShore));
    Surf *= smoothstep(0.45, 0.72, Lace);
    float WaterEdge = smoothstep(0.0, 0.25, BedDepth);
    Foam = max(Foam, saturate(Froth + Surf * 0.8) * WaterEdge * (1.0 - smoothstep(600.0, 1400.0, Away)));
    float3 FoamLight = LightToScreen(SkyLight * Open + SunLight * saturate(Sun.y) * Sunlit);
    Color = lerp(Color, float3(0.84, 0.89, 0.92) * FoamLight, Foam);
    float Haze = saturate((Away - FogStart) / max(FogSpan, 1.0));
    Color = lerp(Color, FogColor, Haze * Haze);
    float Clear = 1.0 - exp(-BedDepth / 10.0);
    // Along the edge of the loaded chunks, the look goes under the water past the chunk's own bed, to where the horizon already drew this same
    // water over its bed. A second layer of it would show as a darker ribbon: only the froth is added.
    if (HorizonBehind > 0.5 && CoastalMesh > 0.5 && tex2Dlod(SceneDepthSampler, float4(input.Clip.xy / ScreenSize, 0, 0)).r >= 0.99999)
    {
        Clear = 0.0;
    }

    return float4(Color, saturate(max(Clear, Foam * 0.9)));
}

technique Ocean
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_1 PS();
    }
}

technique Coast
{
    pass
    {
        VertexShader = compile vs_4_0 VSCoast();
        PixelShader = compile ps_4_1 PS();
    }
}
