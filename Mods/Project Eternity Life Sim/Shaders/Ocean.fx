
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
float MaximumWaveDepthFraction = 0.25;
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

// Lace for the shore foam: three octaves drifting at different speeds, so the froth churns and breaks into holes and threads.
float FoamLace(float2 Flat, float Time)
{
    float Coarse = OceanNoise(Flat * 0.24 + float2(Time * 0.31, -Time * 0.19));
    float Middle = OceanNoise(Flat * 0.83 + float2(-Time * 0.62, Time * 0.47));
    float Fine = OceanNoise(Flat * 2.1 + float2(Time * 1.3, Time * 0.9));
    return Coarse * 0.5 + Middle * 0.33 + Fine * 0.17;
}

float3 Tap(sampler Map, float2 Xz, float Size)
{
    float E = Size * (1.0 / 64.0);
    float2 Uv = Xz / Size;
    float4 Center = tex2D(Map, Uv);
    float Hx = tex2D(Map, Uv + float2(E, 0) / Size).y;
    float Hz = tex2D(Map, Uv + float2(0, E) / Size).y;
    return float3((Hx - Center.y) / E, (Hz - Center.y) / E, Center.w);
}

VSOut PlaceWater(float3 Position, float BedSlope)
{
    VSOut output;
    float3 World = Position + Origin;
    float Depth = CoastalMesh > 0.5 ? Origin.y - Position.y : 10000.0;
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
    float Limit = max(0.0, Depth) * MaximumWaveDepthFraction;
    World.xz += Moved.xz * saturate(Depth / 32.0);
    World.y += clamp(Moved.y, -Limit, Limit);
    output.BedDepth = Depth;
    output.Lift = clamp(Moved.y, -Limit, Limit);
    output.World = World;
    output.Flat = Point;
    output.Clip = mul(float4(World, 1), WorldViewProj);
    output.Clip.z += DepthBias * output.Clip.w;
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

// The share of the sun the water column scatters back up: a shadow on clear water shows only in what the water itself gives back.
static const float WaterScatter = 0.75;

// The water's depth under a pixel: the chunk mesh's own, or on the horizon mesh the far ground's, deep past the world's edge.
float BedDepthAt(VSOut input)
{
    if (CoastalMesh > 0.5 || FarBed < 0.5)
    {
        return input.BedDepth;
    }

    float2 Ground = input.World.xz + GroundShift;
    if (any(Ground < FarBounds.xy) || any(Ground > FarBounds.zw))
    {
        return input.BedDepth;
    }

    return Origin.y - tex2Dlod(FarHeightSampler, float4((Ground - FarSheet.xy) * FarSheet.zw, 0, 0)).r;
}

float4 PS(VSOut input) : SV_Target0
{
    float BedDepth = BedDepthAt(input);
    clip(BedDepth - 0.01);
    float Away = length(input.World - Eye);
    float Detail = saturate(1.0 - (Away - 80.0) / 270.0);
    float3 A = Tap(DispSampler0, input.Flat + Phase0, Sizes.x);
    float3 B = Tap(DispSampler1, input.Flat + Phase1, Sizes.y);
    float3 C = Tap(DispSampler2, input.Flat + Phase2, Sizes.z);
    float3 Slope = A * 1.4 + B * 2.2 + C * 1.6 * Detail;
    float2 Micro = 0;
    float NormalFade = 1 - smoothstep(512.0, 1536.0, Away);
    if (NormalFade > 0.001)
    {
        float2 Uv = (input.Flat + WaterNormalPhase) / 50.0;
        float2 Drift = float2(SurfaceTime * 0.0012, SurfaceTime * 0.0007);
        Micro = (tex2D(WaterNormalSampler, Uv + Drift).xy * 2 - 1) * 0.12 * NormalFade;
    }
    float Shore = saturate(BedDepth / 32.0);
    float3 View = normalize(Eye - input.World);
    // The pixel normals carry ripples the mesh does not: seen low, the crests in front would hide the faces turned away, which the
    // normals cannot. Steep slopes are pressed toward a tilt of about 25 degrees, and all of them flatten as the view grazes the sea.
    float2 Tilt = (-Slope + Micro) * sqrt(Shore);
    Tilt /= sqrt(1.0 + dot(Tilt, Tilt) / 0.25);
    Tilt *= lerp(0.35, 1.0, smoothstep(0.02, 0.4, View.y));
    float3 Normal = normalize(float3(Tilt.x, 1, Tilt.y));
    float3 Sun = normalize(SunDir);
    // The surface is level to the cascades, which do not see the waves.
    float Sunlit = SunShadow(input.World, float3(0, 1, 0), 1.0, 0.0);
    float Open = SkyOpen(input.World);
    float3 Lit = SkyLight * Open + SunLight * saturate(Sun.y) * Sunlit * WaterScatter;
    float Face = saturate(dot(Normal, Sun) * 0.55 + 0.45);
    // The body darkens with depth: turquoise over the sand near the shore, then blue, then the deep navy of open water. The scales
    // follow the generated sea, a few metres at the beach and about 36 units in the open sea.
    float Murk = 1.0 - exp(-BedDepth / (12.0 * SeaClarity));
    float Abyss = 1.0 - exp(-BedDepth / (32.0 * SeaClarity));
    float3 Body = lerp(lerp(SeaShallow, SeaMiddle, Murk), SeaDeep, Abyss);
    Body = lerp(Body, SeaShallow, Face * 0.12) * Lit;
    float Fresnel = 0.0204 + 0.9796 * pow(1.0 - saturate(dot(Normal, View)), 5.0);
    float3 Reflected = reflect(-View, Normal);
    float3 Sky = lerp(FogColor, Zenith, sqrt(saturate(Reflected.y))) * Open;
    // A ray turned below the horizon meets the next wave, which itself shows the body and the low sky in about equal parts.
    float Under = 1.0 - smoothstep(-0.12, 0.02, Reflected.y);
    Sky = lerp(Sky, lerp(Body, FogColor * Open, 0.5), Under);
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
    float Foam = saturate(C.z) * Detail * Shore;
    // Shore foam: froth hugging the sand, and lines of surf rolling in from a few metres out.
    float Lace = FoamLace(input.Flat, SurfaceTime);
    // How far the pixel lies from the shore, from its depth and how steeply the bed falls: by depth alone, a wide flat that the sea
    // barely covers would be froth from edge to edge and never move.
    float FromShore = BedDepth / max(input.BedSlope, 0.02);
    // The froth rides each wash up the sand and drains back, out of step along the beach.
    float Wash = 0.5 + 0.5 * sin(SurfaceTime * 0.75 + OceanNoise(input.Flat * 0.012) * 6.2832);
    float Reach = lerp(2.5, 16.0, Wash);
    float Froth = (1.0 - smoothstep(Reach - 1.5, Reach + 6.0, FromShore)) * smoothstep(lerp(0.36, 0.5, Wash), 0.7, Lace);
    float Roll = frac(SurfaceTime * 0.16 + FromShore / 40.0 + OceanNoise(input.Flat * 0.015) * 0.8);
    float Surf = smoothstep(0.84, 0.97, Roll) * (1.0 - smoothstep(0.97, 1.0, Roll)) * (1.0 - smoothstep(25.0, 80.0, FromShore));
    Surf *= smoothstep(0.45, 0.72, Lace);
    float WaterEdge = smoothstep(0.0, 0.25, BedDepth);
    Foam = max(Foam, saturate(Froth + Surf * 0.8) * WaterEdge * (1.0 - smoothstep(600.0, 1400.0, Away)));
    float3 FoamLight = SkyLight * Open + SunLight * saturate(Sun.y) * Sunlit;
    Color = lerp(Color, float3(0.62, 0.66, 0.68) * FoamLight, Foam);
    float Haze = saturate((Away - FogStart) / max(FogSpan, 1.0));
    Color = lerp(Color, FogColor, Haze * Haze);
    float Clear = 1.0 - exp(-BedDepth / 10.0);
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
