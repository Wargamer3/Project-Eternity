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

void ApplyFootsteps(inout float3 Place, float3 Root, float Above)
{
    float Press = 0;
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
        float2 Dir = Outward * 0.7 + Trail * saturate(Speed / 14.0) * 1.2;
        Place.xz += Dir * Near * Above * 14;
        Press = max(Press, Near);
    }
    }

    Place.y -= Press * Above * 2.4;
}

#include "Sky Occlusion.fxh"

VSOut VS(VSIn input)
{
    VSOut output;
    float3 Place = input.Position + ChunkOffset;
    float Far = distance(Place.xz, Eye.xz);
    float Growth = saturate(Far * HeightFade.x + HeightFade.y);
    Growth = Growth * (2 - Growth);
    Place.y -= (input.Bend.z + 0.8) * (1 - Growth);
    float Above = saturate(input.Bend.x);
    Above = Above * Above * Growth;
    float Phase = dot(input.Position.xz + WorldCorner, float2(0.012, 0.009)) + input.Bend.y;
    float Gust = sin(WindTime * 1.25 + Phase) * 0.65 + sin(WindTime * 2.6 + Phase * 1.8) * 0.35;
    float3 Push = float3(WindDir.x, 0, WindDir.y);
    float Flutter = sin(WindTime * 4.8 + Phase * 7.0);
    Place += Push * Gust * Above * WindStrength;
    Place.xz += float2(-Push.z, Push.x) * Flutter * Above * WindStrength * 0.32;
    ApplyFootsteps(Place, input.Position + ChunkOffset, Above);
    output.Clip = mul(float4(Place, 1), ViewProj);
    output.Normal = input.Normal;
    output.Uv = input.Uv;
    output.Bend = input.Bend.x;
    output.GroundColor = input.GroundColor;
    output.World = Place;
    output.Sky = SkyOpen(Place);
    float FarBent = distance(Place.xz, Eye.xz);
    output.Fade = saturate((FadeEnd - FarBent) / max(FadeEnd - FadeStart, 1));
    if (output.Fade < 0.5)
    {
        output.Clip = 0;
    }
    output.Fade *= saturate(Growth * 12);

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
    float3 Light = Ambient * input.Sky + SunColor * Wrap * Cover;
    return float4(Atmosphere(GrassAlbedo(Tex.rgb, input.GroundColor, input.Bend) * Light * Tip, input.World), 1);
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
    // The turf lit by the sky, and the sunlight it adds where the sun reaches it.
    float3 Tint : COLOR0;
    float3 SunTint : COLOR1;
    float3 World : TEXCOORD0;
};

MeadowOut MeadowVS(MeadowIn input)
{
    MeadowOut output;
    float2 Basis = input.BasisSlope.xy;
    float2 Offset = float2(dot(input.Local.xz, Basis), dot(input.Local.xz, float2(-Basis.y, Basis.x)));
    float3 Place = ChunkOffset + input.RootHeight.xyz + float3(Offset.x, dot(Offset, input.BasisSlope.zw), Offset.y);
    float Far = distance(Place.xz - Offset, Eye.xz);
    float End = (FadeStart + FadeEnd) * 0.5;
    float Growth = saturate((End - Far) / max(End - FadeStart, 1));
    float Above = input.Bend.x * input.Bend.x * Growth;
    float Wave = dot(input.RootHeight.xz + Offset + WorldCorner, float2(0.011, 0.008));
    float Gust = sin(WindTime * 1.45 + Wave) * 0.72 + sin(WindTime * 2.2 + Wave * 1.7) * 0.28;
    Place.y += input.Local.y * input.RootHeight.w * Growth - (1 - Growth) * 2;
    float3 Rest = Place;
    Place.xz += WindDir * Above * WindStrength * (0.75 + Gust);
    ApplyFootsteps(Place, Rest, Above);
    output.Clip = mul(float4(Place, 1), ViewProj);
    if (Growth <= 0)
    {
        output.Clip = float4(2, 2, 2, 1);
    }
    float3 TurfNormal = normalize(float3(-input.BasisSlope.z, 1, -input.BasisSlope.w));
    float Sunlight = 0.60 + 0.40 * saturate(dot(TurfNormal, SunDir));
    float3 Albedo = GrassAlbedo(input.Color.rgb, input.GroundColor, input.Bend.x) * (0.89 + 0.11 * sin(Wave * 1.3) + Gust * Above * 0.05);
    output.Tint = Albedo * Ambient * SkyOpen(Place);
    output.SunTint = Albedo * SunColor * Sunlight;
    output.World = Place;
    return output;
}

float4 MeadowPS(MeadowOut input) : SV_Target0
{
    float Shadow = CascadeCover(input.World);
    return float4(Atmosphere(input.Tint + input.SunTint * Shadow, input.World), 1);
}

// The blades' depth as the sun sees them, for the nearest cascade: ViewProj is the cascade's, and the blades bend and fade as in the view.
float4 GrassDepthPS(VSOut input) : SV_Target0
{
    clip(tex2D(ClumpSampler, input.Uv).a * input.Fade - 0.5);
    return input.Clip.z;
}

float4 MeadowDepthPS(MeadowOut input) : SV_Target0
{
    return input.Clip.z;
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
        VertexShader = compile vs_4_0 MeadowVS();
        PixelShader = compile ps_4_1 MeadowDepthPS();
    }
}

technique GrassDepth
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_1 GrassDepthPS();
    }
}
