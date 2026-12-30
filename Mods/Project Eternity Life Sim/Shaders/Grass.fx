float3 SceneEye;
float3 FogColor = float3(0.76, 0.81, 0.84);
float FogStart = 520;
float FogSpan = 24000;
float3 Atmosphere(float3 Color, float3 Position)
{
    float Haze = saturate((length(Position - SceneEye) - FogStart) / max(FogSpan, 1.0));
    return lerp(Color, FogColor, Haze * Haze);
}

float4x4 ViewProj;
float3 ChunkOffset;
float2 WorldCorner;
float WindTime;
float2 WindDir = float2(1, 0.2);
float WindStrength = 8;
float3 SunDir = float3(0.35, 0.86, 0.25);
float3 SunColor = float3(1.0, 0.93, 0.80);
float3 Ambient = float3(0.32, 0.34, 0.38);
float3 Eye;
float2 HeightFade;
float FadeStart = 860;
float FadeEnd = 1250;
int StepCount;
float4 Steps[8];
float4 StepMove[8];

texture Clump;
sampler ClumpSampler = sampler_state
{
    Texture = (Clump);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

struct VSIn
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
    float3 Bend : TEXCOORD1;
    float4 GroundColor : COLOR0;
};

struct VSOut
{
    float4 Clip : SV_Position;
    float3 Normal : TEXCOORD0;
    float2 Uv : TEXCOORD1;
    float Bend : TEXCOORD2;
    float Fade : TEXCOORD3;
    float3 World : TEXCOORD4;
    // The share of the sky the blade's root sees, read once per corner.
    float Sky : TEXCOORD5;
    // How much of its own color the leaf keeps, in a.
    float4 GroundColor : COLOR0;
};

// Where the meadow has a color of its own, the leaf takes more of it from the ground: ground.a is the share of its own it may keep.
float3 GrassAlbedo(float3 leaf, float4 ground, float height)
{
    float value = dot(leaf, float3(0.27, 0.62, 0.11));
    return lerp(leaf, ground.rgb * (0.35 + 1.45 * value), max(lerp(0.88, 0.36, saturate(height)), 1.0 - ground.a));
}

// The most a blade leans from upright, in radians, however hard the wind blows and whatever steps on it.
static const float MostLean = 1.35;
// How far the tip of a blade leans for each unit of wind strength.
static const float LeanPerWind = 0.07;

// Turns a corner of a blade around its root, toward Lean and by its length in radians. The blade keeps its length: Height is how high the corner stands on it upright.
void LeanBlade(inout float3 Place, float2 Lean, float Height)
{
    float Angle = length(Lean);
    if (Angle > 0.001)
    {
        float2 Direction = Lean / Angle;
        Angle = min(Angle, MostLean);
        Place.xz += Direction * sin(Angle) * Height;
        Place.y -= (1 - cos(Angle)) * Height;
    }
}

// How the feet and the weapons on the ground lay a blade down.
float2 GetPressedLean(float3 Root)
{
    float2 Lean = 0;
    if (StepCount > 0)
    {
    [loop]
    for (int i = 0; i < 8; i++)
    {
        if (i >= StepCount)
        {
            break;
        }
        float3 Foot = Steps[i].xyz;
        float Weight = Steps[i].w;
        float2 Delta = Root.xz - Foot.xz;
        float Dist = length(Delta);
        float Reach = max(StepMove[i].z, 1);
        float Near = saturate(1 - Dist / Reach);
        if (abs(Root.y - Foot.y) > 42)
        {
            Near = 0;
        }

        Near = Near * Near * Weight;
        float2 Outward = Dist > 0.35 ? Delta / Dist : float2(0, 1);
        float2 Travel = StepMove[i].xy;
        float Speed = length(Travel);
        float2 Trail = Speed > 2 ? Travel / Speed : Outward;
        Lean += (Outward * 0.7 + Trail * saturate(Speed / 14.0) * 1.2) * Near;
    }
    }

    return Lean * MostLean;
}

#include "Sky Occlusion.fxh"
#include "Screen Light.fxh"
#include "Shade Light.fxh"

// How much of the light a blade gets at its root comes from the turf around rather than from the sky.
static const float TurfShare = 0.5;

// Where the wind and the feet leave a corner of a blade, and how much of the blade still shows so far from the eye.
void PlaceBlade(VSIn input, out float3 Place, out float4 Clip, out float Fade)
{
    Place = input.Position + ChunkOffset;
    float Far = distance(Place.xz, Eye.xz);
    float Growth = saturate(Far * HeightFade.x + HeightFade.y);
    Growth = Growth * (2 - Growth);
    Place.y -= (input.Bend.z + 0.8) * (1 - Growth);
    float Phase = dot(input.Position.xz + WorldCorner, float2(0.012, 0.009)) + input.Bend.y;
    float Gust = sin(WindTime * 1.25 + Phase) * 0.65 + sin(WindTime * 2.6 + Phase * 1.8) * 0.35;
    float Flutter = sin(WindTime * 4.8 + Phase * 7.0);
    float2 WindLean = (WindDir * Gust + float2(-WindDir.y, WindDir.x) * Flutter * 0.32) * WindStrength * LeanPerWind * saturate(input.Bend.x);
    LeanBlade(Place, WindLean + GetPressedLean(input.Position + ChunkOffset), input.Bend.z * Growth);
    Clip = mul(float4(Place, 1), ViewProj);
    float FarBent = distance(Place.xz, Eye.xz);
    Fade = saturate((FadeEnd - FarBent) / max(FadeEnd - FadeStart, 1));
    if (Fade < 0.5)
    {
        Clip = 0;
    }
    Fade *= saturate(Growth * 12);
}

VSOut VS(VSIn input)
{
    VSOut output;
    float3 Place;
    PlaceBlade(input, Place, output.Clip, output.Fade);
    output.Normal = input.Normal;
    output.Uv = input.Uv;
    output.Bend = input.Bend.x;
    output.GroundColor = input.GroundColor;
    output.World = Place;
    output.Sky = SkyOpen(Place);
    return output;
}

#include "Sun Shadows.fxh"

// The share of the sun that reaches a blade at World: tested a few texels toward the sun, so the blade never shades itself.
float CascadeCover(float3 World)
{
    return SunShadow(World, float3(0, 1, 0), 0.0, 3.0);
}

float4 PS(VSOut input) : SV_Target0
{
    float4 Tex = tex2D(ClumpSampler, input.Uv);
    clip(Tex.a * input.Fade - 0.5);
    float3 N = normalize(input.Normal);
    float3 Sun = normalize(SunDir);
    float Cover = CascadeCover(input.World);
    float Wrap = abs(dot(N, Sun)) * 0.55 + 0.45;
    float Tip = lerp(0.72, 1.08, saturate(input.Bend));
    float3 Light = Ambient * ShadeColor(lerp(1.0 - TurfShare, 1.0, input.Bend), input.Sky) * input.Sky + SunColor * Wrap * Cover;
    return float4(Atmosphere(GrassAlbedo(Tex.rgb, input.GroundColor, input.Bend) * LightToScreen(Light) * Tip, input.World), 1);
}

struct MeadowIn
{
    float3 Local : POSITION0;
    float4 Color : COLOR0;
    float2 Bend : TEXCOORD0;
    float4 RootHeight : TEXCOORD1;
    float4 BasisSlope : TEXCOORD2;
    float4 GroundColor : COLOR1;
};

struct MeadowOut
{
    float4 Clip : SV_Position;
    float3 Albedo : COLOR0;
    // The light of the sky on the turf, and the one the sun adds where it reaches it.
    float3 SkyLight : COLOR1;
    float3 SunLight : COLOR2;
    float3 World : TEXCOORD0;
};

// Where the wind and the feet leave a corner of the turf. Wave is its place in the wind, Gust the wind there, and Above how much of it the wind takes.
void PlaceTurf(MeadowIn input, out float3 Place, out float4 Clip, out float Wave, out float Gust, out float Above)
{
    float2 Basis = input.BasisSlope.xy;
    float2 Offset = float2(dot(input.Local.xz, Basis), dot(input.Local.xz, float2(-Basis.y, Basis.x)));
    Place = ChunkOffset + input.RootHeight.xyz + float3(Offset.x, dot(Offset, input.BasisSlope.zw), Offset.y);
    float Far = distance(Place.xz - Offset, Eye.xz);
    float End = (FadeStart + FadeEnd) * 0.5;
    float Growth = saturate((End - Far) / max(End - FadeStart, 1));
    Above = input.Bend.x * input.Bend.x * Growth;
    Wave = dot(input.RootHeight.xz + Offset + WorldCorner, float2(0.011, 0.008));
    Gust = sin(WindTime * 1.45 + Wave) * 0.72 + sin(WindTime * 2.2 + Wave * 1.7) * 0.28;
    float Height = input.Local.y * input.RootHeight.w * Growth;
    Place.y += Height - (1 - Growth) * 2;
    float2 WindLean = WindDir * (0.75 + Gust) * WindStrength * LeanPerWind * input.Bend.x;
    LeanBlade(Place, WindLean + GetPressedLean(Place), Height);
    Clip = mul(float4(Place, 1), ViewProj);
    if (Growth <= 0)
    {
        Clip = float4(2, 2, 2, 1);
    }
}

MeadowOut MeadowVS(MeadowIn input)
{
    MeadowOut output;
    float3 Place;
    float Wave;
    float Gust;
    float Above;
    PlaceTurf(input, Place, output.Clip, Wave, Gust, Above);
    float3 TurfNormal = normalize(float3(-input.BasisSlope.z, 1, -input.BasisSlope.w));
    float Sunlight = 0.60 + 0.40 * saturate(dot(TurfNormal, SunDir));
    float3 Albedo = GrassAlbedo(input.Color.rgb, input.GroundColor, input.Bend.x) * (0.89 + 0.11 * sin(Wave * 1.3) + Gust * Above * 0.05);
    output.Albedo = Albedo;
    float Open = SkyOpen(Place);
    output.SkyLight = Ambient * ShadeColor(lerp(1.0 - TurfShare, 1.0, input.Bend.x), Open) * Open;
    output.SunLight = SunColor * Sunlight;
    output.World = Place;
    return output;
}

float4 MeadowPS(MeadowOut input) : SV_Target0
{
    float Shadow = CascadeCover(input.World);
    return float4(Atmosphere(input.Albedo * LightToScreen(input.SkyLight + input.SunLight * Shadow), input.World), 1);
}

// The blades' depth as the sun sees them, for the nearest cascade: ViewProj is the cascade's, and the blades bend and fade as in the view. The corners
// only find their place: what lights them is of no use here, and the sky alone takes 32 reads for each.
struct GrassDepthOut
{
    float4 Clip : SV_Position;
    float2 Uv : TEXCOORD0;
    float Fade : TEXCOORD1;
};

GrassDepthOut GrassDepthVS(VSIn input)
{
    GrassDepthOut output;
    float3 Place;
    PlaceBlade(input, Place, output.Clip, output.Fade);
    output.Uv = input.Uv;
    return output;
}

float4 GrassDepthPS(GrassDepthOut input) : SV_Target0
{
    clip(tex2D(ClumpSampler, input.Uv).a * input.Fade - 0.5);
    return input.Clip.z;
}

float4 MeadowDepthVS(MeadowIn input) : SV_Position
{
    float3 Place;
    float4 Clip;
    float Wave;
    float Gust;
    float Above;
    PlaceTurf(input, Place, Clip, Wave, Gust, Above);
    return Clip;
}

float4 MeadowDepthPS(float4 Clip : SV_Position) : SV_Target0
{
    return Clip.z;
}

technique Meadow
{
    pass
    {
        VertexShader = compile vs_4_0 MeadowVS();
        PixelShader = compile ps_4_1 MeadowPS();
    }
}

technique Grass
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_1 PS();
    }
}

technique MeadowDepth
{
    pass
    {
        VertexShader = compile vs_4_0 MeadowDepthVS();
        PixelShader = compile ps_4_1 MeadowDepthPS();
    }
}

technique GrassDepth
{
    pass
    {
        VertexShader = compile vs_4_0 GrassDepthVS();
        PixelShader = compile ps_4_1 GrassDepthPS();
    }
}
