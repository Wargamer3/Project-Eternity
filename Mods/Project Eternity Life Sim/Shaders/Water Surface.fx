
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
float4x4 World;
float3 EyePosition;
float2 PatternOrigin;
float FogStart = 520;
float FogSpan = 24000;
float Time;
float Ghost;
int RingCount;
float4 Rings[8];
float3 SunDir = float3(0.35, 0.86, 0.25);
// Where the light comes from at night: the moon while it is up, else straight above.
float3 NightKey = float3(0.2, 1.0, 0.15);
float3 SunColor = float3(1.0, 0.93, 0.80);
float3 FogColor = float3(0.76, 0.81, 0.84);
float3 Zenith = float3(0.34, 0.50, 0.72);
// The light the sky and the sun give the ground, from SkyDraw, so the water is lit like its banks.
float3 SkyLight = 0.38;
float3 SunLight = float3(0.62, 0.58, 0.50);
#include "Lamp Cells.fxh"

// The sea's two finer wave cascades, which ripple the lakes. RippleShare brings the sea's heights down to a lake's.
texture RippleMid;
sampler RippleMidSampler = sampler_state
{
    Texture = (RippleMid);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

texture RippleNear;
sampler RippleNearSampler = sampler_state
{
    Texture = (RippleNear);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};
float3 Sizes = float3(1024, 256, 48);
float RippleShare;

#include "Wave Cascades.fxh"
#include "Water Wakes.fxh"
#include "Caustics.fxh"
#include "Broken Light.fxh"
#include "Stream.fxh"

// The layers of the water of each stream: its veil in red, its white veins in green and its mist in blue. It runs down the picture.
Texture2DArray StreamCurrents;
sampler StreamCurrentSampler = sampler_state
{
    Texture = (StreamCurrents);
    MinFilter = Anisotropic;
    MagFilter = Linear;
    MipFilter = Linear;
    MaxAnisotropy = 4;
    AddressU = Wrap;
    AddressV = Wrap;
};


// The water of a stream at a place along it, in units, and across it, from -1 at its right bank to 1 at its left one: the color of its layers together, and in
// w how much of what lies under them they hide. Run is how long its layers have been running, in seconds of a brook.
float4 StreamWater(float2 Place, float Picture, float Run)
{
    float Along = Place.x / 320.0;
    float From = saturate(abs(Place.y));
    float LeftShare = saturate(Place.y * 0.75 + 0.5);
    float3 White = 1.0;
    float3 Pale = float3(0.64, 0.73, 0.76);
    float3 Color = 0.0;
    float Through = 1.0;

    // The white veins, thickest halfway to the banks. They bow downstream.
    float Vein = StreamCurrents.Sample(StreamCurrentSampler, float3(Place.y * 0.5 + 0.5, Along * 2.13 + 0.34 * (1.0 - From) - Run * 0.624, Picture)).g;
    float VeinShare = Vein * lerp(0.5 * saturate(From / 0.65), 0.0, saturate((From - 0.65) / 0.35));
    Color = lerp(Color, lerp(Pale, White, LeftShare), VeinShare);
    Through *= 1.0 - VeinShare;

    // The dark blue veil, drawn out along the current.
    float Veil = StreamCurrents.Sample(StreamCurrentSampler, float3(Place.y * 1.56, Along * 0.70 - Run * 0.075, Picture)).r;
    float VeilShare = Veil * lerp(0.9, lerp(0.8, 0.55, LeftShare), saturate(From / 0.65)) * saturate((1.0 - From) / 0.35);
    float3 VeilColor = max(Veil * 0.80 - 0.094, 0.0) * float3(0.83, 1.07, 1.10) * AcrossStream(From, float3(0.30, 0.48, 0.69), float3(0.30, 0.44, 0.51), White);
    Color = lerp(Color, VeilColor, VeilShare);
    Through *= 1.0 - VeilShare;

    // A thin mist over them.
    float Mist = StreamCurrents.Sample(StreamCurrentSampler, float3(0.5 - Place.y * 0.33, Along * 2.47 - Run * 0.332, Picture)).b;
    float MistShare = Mist * lerp(lerp(0.14, 0.36, saturate(From / 0.65)), 0.0, saturate((From - 0.65) / 0.35));
    Color = lerp(Color, (Mist * 0.707 + 0.079) * float3(0.95, 1.03, 1.02) * lerp(Pale, White, LeftShare), MistShare);
    Through *= 1.0 - MistShare;

    return float4(Color / max(1.0 - Through, 0.02), 1.0 - Through);
}

// The color of the layers of each look, and in w their picture. Then how fast they run.
float4 CurrentTint[8];
float CurrentSpeed[8];

struct WaterInput
{
    float3 Position : POSITION0;
    float2 WorldXZ : TEXCOORD0;
    float2 Flow : TEXCOORD1;
    float4 Shallow : TEXCOORD2;
    float4 Deep : TEXCOORD3;
    float4 Strengths : TEXCOORD4;
    // The share of the sky the rock over the water hides, 0 in the open.
    float UnderRock : TEXCOORD5;
    // Where the place lies along its stream, in units, and across it, from one bank to the other, then how much of the stream's own water is there in w.
    float4 Current : TEXCOORD6;
    // The place of its look in WorldWater.ListLook.
    float Look : TEXCOORD7;
};

struct WaterOutput
{
    float4 Clip : SV_POSITION;
    float2 WorldXZ : TEXCOORD0;
    float2 Flow : TEXCOORD1;
    float4 Shallow : TEXCOORD2;
    float4 Deep : TEXCOORD3;
    float4 Strengths : TEXCOORD4;
    float3 World : TEXCOORD5;
    float2 Plane : TEXCOORD6;
    float UnderRock : TEXCOORD7;
    float4 Current : TEXCOORD8;
    nointerpolation float Look : TEXCOORD9;
};

float2 RippleGrad(float2 Uv)
{
    float2 K = float2(1.3, 0.9);
    float2 L = float2(0.6, -1.1);
    return 0.22 * cos(dot(Uv, K)) * K + 0.12 * cos(dot(Uv, L) + 1.7) * L;
}

float3 Gerstner(float2 Plane, float2 Direction, float Wavelength, float Amplitude, float Steep, float When, out float2 Grad)
{
    float Len = length(Direction);
    Direction = Len > 0.001 ? Direction / Len : float2(1, 0);
    float K = 6.2831853 / Wavelength;
    float Phase = K * (dot(Direction, Plane) - sqrt(9.8 / K) * When);
    float S = sin(Phase);
    float C = cos(Phase);
    Grad = Direction * (Amplitude * K * C);
    return float3(Direction.x * Steep * Amplitude * C, Amplitude * S, Direction.y * Steep * Amplitude * C);
}

float3 Swell(float2 Plane, float2 Flow, out float2 Grad)
{
    float Speed = length(Flow);
    float2 Drift = Speed > 0.2 ? Flow / Speed : float2(0.82, 0.18);
    float2 G0;
    float3 A = Gerstner(Plane, Drift, 48.0, 0.025, 0.12, Time, G0);
    Grad = G0;
    return A;
}

float2 FlowGrad(float2 Plane, float2 Flow)
{
    float Speed = length(Flow);
    float2 Direction = Speed > 0.2 ? Flow / Speed : normalize(float2(0.65, 0.4));
    float Pace = max(Speed, 1.4) * 0.08;
    float2 FlowDir = Direction * Pace;
    float Interval = Time / 6.0;
    float2 Phase = frac(float2(Interval, Interval + 0.5));
    float2 Uv = Plane * 0.11;
    float2 A = Uv - FlowDir * 0.5 + Phase.x * FlowDir;
    float2 B = Uv - FlowDir * 0.5 + Phase.y * FlowDir + float2(0.37, 0.19);
    float Blend = abs(frac(Interval) * 2.0 - 1.0);
    return lerp(RippleGrad(A), RippleGrad(B), Blend) * lerp(0.02, 0.04, saturate(Speed / 12.0));
}

// A lake's wakes stand half as tall as the sea's.
static const float LakeWakeShare = 0.5;

float2 Disturb(float2 Local, out float Foam)
{
    float WakeHeight;
    float2 WakeSlope;
    ReadWake(Local, WakeLevel(Local, WakeTexels, max(WakeSpan, 1.0)), WakeHeight, WakeSlope);
    float2 Grad = WakeSlope * LakeWakeShare;
    Foam = saturate(WakeHeight * LakeWakeShare * 0.22);
    [unroll]
    for (int Ring = 0; Ring < 8; Ring++)
    {
        if (Ring >= RingCount)
        {
            break;
        }

        float2 Offset = Local - Rings[Ring].xy;
        float Radius = length(Offset);
        float Band = Radius - max(Rings[Ring].z, 0.001);
        float Sigma = 3.2;
        float Bell = exp(-Band * Band / (Sigma * Sigma));
        float Slope = Rings[Ring].w * Bell * (-2.0 * Band / (Sigma * Sigma));
        float2 Radial = Radius > 0.05 ? Offset / Radius : float2(0, 1);
        Grad += Radial * Slope * 0.35;
        Foam += Bell * saturate(Rings[Ring].w) * 0.35;
    }

    return Grad;
}

WaterOutput WaterVertex(WaterInput Input)
{
    WaterOutput Output;
    float4 Spun = mul(float4(Input.Position, 1), World);
    float2 Plane = Input.Position.xz + PatternOrigin;
    float2 SwellGrad;
    float3 Wave = Swell(Plane, Input.Flow, SwellGrad);
    float Moved;
    float2 MovedGrad;
    ReadWake(Input.WorldXZ, 1.0, Moved, MovedGrad);
    float ShoreFade = saturate((Input.Shallow.w - 0.15) / 0.70);
    float3 Position = Input.Position + Wave * ShoreFade;
    Position.y += Moved * LakeWakeShare * ShoreFade;
    float4 WorldPosition = mul(float4(Position, 1), World);
    Output.Clip = mul(float4(Position, 1), WorldViewProj);
    Output.WorldXZ = Input.WorldXZ;
    Output.Flow = Input.Flow;
    Output.Shallow = Input.Shallow;
    Output.Deep = Input.Deep;
    Output.Strengths = Input.Strengths;
    Output.World = WorldPosition.xyz;
    Output.Plane = Plane;
    Output.UnderRock = Input.UnderRock;
    Output.Current = Input.Current;
    Output.Look = Input.Look;
    return Output;
}

#include "Sun Shadows.fxh"
#include "Sky Occlusion.fxh"
#include "Screen Light.fxh"

// The share of the sun that reaches the water at World, the clouds' shadows included. The surface is flat to the cascades, which do not
// see the waves.
float WaterCascade(float3 World)
{
    return SunShadow(World, float3(0, 1, 0), 1.0, 0.0);
}

// The faint light a cave keeps with no lamp, as Height Triplanar.fx keeps for the dug ground and LifeSimModelLighting for models.
static const float CaveGloom = 0.001;

// How deep the water stands to hide its bed, as in Water Mesh.cs, and how deep it starts to show over its shore.
static const float OpaqueDepth = 24.0;
static const float ThinDepth = 2.0;

// The share of the sun the water column scatters back up: a shadow on clear water shows only in what the water itself gives back.
static const float WaterScatter = 0.75;

float3 LampOnWater(float3 World, float3 Normal, float3 Albedo, float Lift)
{
    float3 Add = 0;
    float Night = lerp(1.0, 0.12, Lift);
    float4 Cell = GetLampCell(World);
    [loop]
    for (int Place = 0; Place < LampsPerCell; Place++)
    {
        float Number = GetLampNumber(Cell, Place);
        if (Number < 0.5)
        {
            break;
        }

        float4 Lamp = GetLampPlace(Number);
        float3 To = Lamp.xyz - World;
        float Dist = length(To);
        if (Dist < Lamp.w)
        {
            float Fall = saturate(1.0 - Dist / max(Lamp.w, 0.01));
            Fall *= Fall;
            float Nd = saturate(dot(Normal, To / max(Dist, 0.001)));
            Add += Albedo * GetLampColor(Number).rgb * Fall * (0.4 + 0.6 * Nd);
        }
    }

    return Add * Night;
}

float4 WaterPixel(WaterOutput Input) : SV_Target0
{
    float2 SwellGrad;
    Swell(Input.Plane, Input.Flow, SwellGrad);
    float Foam;
    float2 Chop = RippleGrad(Input.Plane * 0.045 + float2(Time * 0.012, Time * 0.007)) * 0.025
        + RippleGrad(Input.Plane * float2(0.09, 0.16) + float2(3.1, 8.4)) * 0.012;
    float2 Detail = FlowGrad(Input.Plane, Input.Flow) + Chop + Disturb(Input.WorldXZ, Foam);
    float2 Drift = float2(Time * 0.0012, Time * 0.0007);
    float2 Broad = Input.Plane * 0.02 + Drift;
    float NormalFade = 1 - smoothstep(512.0, 1536.0, length(EyePosition - Input.World));
    // The wind does not reach the water under rock.
    float3 AlongX = 0;
    float3 AlongZ = 0;
    float RippleHeight = 0;
    AddWave(RippleMidSampler, Input.Plane, Sizes.y, 1.0, AlongX, AlongZ, RippleHeight);
    AddWave(RippleNearSampler, Input.Plane, Sizes.z, 1.0, AlongX, AlongZ, RippleHeight);
    float2 Windy = float2(AlongX.y, AlongZ.y) * RippleShare * NormalFade * (1.0 - Input.UnderRock);
    float3 Smooth = normalize(float3(-(SwellGrad.x + Detail.x + Windy.x), 1.0, -(SwellGrad.y + Detail.y + Windy.y)));

    float3 Eye = normalize(EyePosition - Input.World);
    float Facing = saturate(dot(Eye, Smooth));
    float Fresnel = 0.0204 + 0.9796 * pow(1.0 - Facing, 5.0);
    // Shallow.w follows the water's depth, from 0.15 at a dry shore to 0.85 where the bed no longer shows. Only the thin rim near the shore takes the
    // bank's tint; deeper water darkens toward its deep color.
    float Edge = saturate((0.4 - Input.Shallow.w) / 0.25);
    float DepthShare = saturate((Input.Shallow.w - 0.15) / 0.7);
    // Through the clear water of a stream, the bank itself shows.
    Edge *= 1.0 - Input.Current.w;

    float lift = saturate(SunDir.y * 1.6 + 0.05);
    float3 LightDir = normalize(lerp(NightKey, SunDir, lift));
    // Shadow, from the cascades and the clouds, takes the sun's light, its glint, and the caustics away; the sky the water reflects and
    // scatters stays.
    // Rock over water in a cave keeps the sky and the sun off it, as it does off the dug ground, down to the same faint gloom.
    float Rock = max(1.0 - Input.UnderRock, CaveGloom);
    float Sunlit = WaterCascade(Input.World) * Rock;
    // Cover overhead hides part of the sky the water mirrors and is lit by.
    float Open = SkyOpen(Input.World) * Rock;
    // The light on the banks and on foam: the sky the ground sees and the sun on a level surface.
    float3 BankLight = LightToScreen(SkyLight * Open + SunLight * saturate(SunDir.y) * Sunlit);
    float3 Reflected = reflect(-Eye, Smooth);
    float3 Sky = lerp(FogColor, Zenith, pow(saturate(Reflected.y), 0.55)) * Open;
    float3 Shore = float3(0.46, 0.38, 0.26) * BankLight * 0.8;
    float Bank = saturate(0.85 - Reflected.y * 1.35);
    float3 Mirror = lerp(Sky, Shore, saturate(Bank * 0.7 + Edge));
    Mirror = SceneReflection(Input.World, Smooth, Input.World.y, Mirror);
    Mirror += SunColor * pow(saturate(dot(Reflected, LightDir)), 140.0) * lift * 0.12 * Sunlit;

    float3 Body = lerp(Input.Deep.rgb, Input.Shallow.rgb, lerp(0.22, 0.72, Facing) * lerp(1.0, 0.5, DepthShare));
    float Shade = saturate(dot(Smooth, LightDir)) * Sunlit;
    Body *= LightToScreen(SkyLight * Open + SunLight * Shade * WaterScatter);
    float Ripple = saturate(0.5 + Windy.x * 5.0);
    Body *= lerp(lerp(0.94, 1.05, Ripple), 1.0, Fresnel);
    Body *= 1.0 + BrokenLight(Input.Plane, Time) * Input.Strengths.y * (1.0 - Fresnel);
    float Spark = AnimatedCaustic(Broad, CausticLevel(Broad), Time * 12) * 0.75 * lift * NormalFade * (1 - saturate(Input.Shallow.w)) * Sunlit;
    Body += saturate(Spark) * float3(0.08, 0.10, 0.09) * (1.0 - Fresnel);
    Body = lerp(Body, Shore, Edge * 0.55);
    float3 Color = lerp(Body, Mirror, saturate(Fresnel + Edge * 0.35));

    float3 HalfVector = normalize(Eye + LightDir);
    float Specular = pow(saturate(dot(Smooth, HalfVector)), 64.0);
    Color += Specular * SunColor * Input.Deep.w * 0.1 * lift * Sunlit;
    Color = lerp(Color, float3(0.55, 0.58, 0.60) * BankLight, saturate(Foam) * 0.35);
    float Wash = ReadWakeFroth(Input.WorldXZ, WakeLevel(Input.WorldXZ, WakeTexels, max(WakeSpan, 1.0))).y;
    // A clear river froths where it meets its banks, and where it falls.
    Wash = max(Wash, max(Input.Strengths.x, Input.Strengths.w * Input.Strengths.z));
    float WashMip = WakeLevel(Input.Plane, WashTexels, WashWidth);
    [branch]
    if (Wash > 0.004)
    {
        Color = lerp(Color, float3(0.84, 0.89, 0.92) * BankLight, WashFoam(Input.Plane, Wash, WashMip, Time) * 0.95);
    }

    // Daylight drowns the lamps only where it reaches: under rock they keep their whole light.
    Color += LampOnWater(Input.World, Smooth, Body, lift * Rock) * (1.0 - Fresnel);

    // The bed shows through the shallows and fades out as the water deepens. At the shore itself, the water thins out to nothing.
    float Alpha = lerp(0.25, 0.94, DepthShare * DepthShare * (3.0 - 2.0 * DepthShare));
    Alpha *= saturate(DepthShare * OpaqueDepth / ThinDepth);
    float StreamShare = Input.Current.z * Input.Current.w;
    [branch]
    if (StreamShare > 0.004)
    {
        int Look = (int)(Input.Look + 0.5);
        float4 CurrentLook = CurrentTint[Look];
        float4 Stream = StreamWater(Input.Current.xy, CurrentLook.w, Time * CurrentSpeed[Look]);
        float StreamMirror = saturate(Fresnel * 0.8);
        float3 StreamColor = lerp(Stream.rgb * CurrentLook.rgb * BankLight, Mirror, StreamMirror) + Specular * SunColor * Input.Deep.w * 0.06 * lift * Sunlit;
        Color = lerp(Color, StreamColor, StreamShare);
        Alpha = lerp(Alpha, max(Stream.a, StreamMirror * smoothstep(1.0, 0.8, abs(Input.Current.y))), StreamShare);
    }

    float Away = length(Input.World - EyePosition);
    float Haze = saturate((Away - FogStart) / max(FogSpan, 1.0));
    Color = lerp(Color, FogColor, Haze * Haze);
    return float4(Color, Alpha * Ghost);
}

technique WaterSurface
{
    pass Pass1
    {
        VertexShader = compile vs_4_0 WaterVertex();
        PixelShader = compile ps_4_1 WaterPixel();
    }
}
