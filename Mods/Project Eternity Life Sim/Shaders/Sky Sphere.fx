matrix WorldViewProj;
float3 Zenith;
float3 Horizon;
float3 SunDir;
float3 SunColor;
float3 MoonDir;
// The lit part of the moon's face, from 0 when new to 1 when full.
float MoonFullness;
// The eye's absolute world position, for finding where a view ray meets the cloud layer.
float3 CloudEye;

struct VSInput
{
    float3 Position : POSITION0;
};

struct VSOutput
{
    float4 Clip : SV_Position;
    float3 Dir : TEXCOORD0;
};

VSOutput VS(VSInput input)
{
    VSOutput output;
    output.Clip = mul(float4(input.Position, 1), WorldViewProj);
    output.Dir = input.Position;
    return output;
}

#include "Cloud Layer.fxh"

float Hash12(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
}

float FadeNoise(float2 p)
{
    float2 cell = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = Hash12(cell);
    float b = Hash12(cell + float2(1, 0));
    float c = Hash12(cell + float2(0, 1));
    float d = Hash12(cell + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

// The moon's apparent radius, a little smaller than the sun's.
static const float MoonRadius = 0.034;

float4 PS(VSOutput input) : SV_Target0
{
    float3 Dir = normalize(input.Dir);
    float Up = max(Dir.y, 0.0);
    float Band = pow(saturate(1.0 - Up), 3.2);
    float3 Color = lerp(Zenith, Horizon, Band);

    float3 Sun = normalize(SunDir);
    float Facing = saturate(dot(Dir, Sun));
    float Disc = smoothstep(0.9986, 0.9994, Facing);
    float Glow = pow(Facing, 6.0) * 0.45;
    float SunUp = saturate(Sun.y * 4.0 + 0.15);
    Color += SunColor * (Disc * 1.6 + Glow * (1.0 - Cloud * 0.6)) * SunUp;

    // The moon is a ball lit by the sun: each point of its face is lit by how much it turns toward the sun, which gives its phase.
    // Its unlit part keeps a faint earthshine at night and hides the stars behind it; by day it shows only as a pale lit part.
    float Night = saturate(-Sun.y * 4.0);
    float3 Moon = normalize(MoonDir);
    float MoonFacing = dot(Dir, Moon);
    float3 MoonOffset = (Dir - Moon * MoonFacing) / MoonRadius;
    float MoonReach = length(MoonOffset);
    float MoonEdge = max(fwidth(MoonReach) * 1.5, 0.002);
    float MoonDisc = (1.0 - smoothstep(1.0 - MoonEdge, 1.0, MoonReach)) * step(0.0, MoonFacing);
    float MoonUp = saturate(Moon.y * 6.0 + 0.2);
    if (MoonDisc > 0.0)
    {
        float3 MoonNormal = MoonOffset - Moon * sqrt(saturate(1.0 - MoonReach * MoonReach));
        float MoonLit = smoothstep(-0.04, 0.12, dot(MoonNormal, Sun));
        float3 MoonRight = normalize(cross(Moon, float3(0.0, 1.0, 0.0)));
        float2 MoonPlace = float2(dot(MoonOffset, MoonRight), dot(MoonOffset, cross(MoonRight, Moon)));
        float Maria = FadeNoise(MoonPlace * 2.2 + 4.1) * 0.65 + FadeNoise(MoonPlace * 7.0 + 1.7) * 0.35;
        float3 MoonFace = float3(0.96, 0.96, 0.98) * lerp(0.74, 1.0, smoothstep(0.3, 0.7, Maria));
        // At night the disc hides the sky behind it; by day its lit part only whitens the blue.
        float3 NightMoon = MoonFace * (MoonLit * 1.1 + 0.035);
        Color = lerp(Color, NightMoon, MoonDisc * MoonUp * Night);
        Color += MoonFace * MoonLit * 0.38 * MoonDisc * MoonUp * (1.0 - Night);
    }
    // A halo around a moon well lit and high in a clear night.
    float MoonHalo = pow(saturate(MoonFacing), 900.0) * 0.10 + pow(saturate(MoonFacing), 60.0) * 0.035;
    Color += float3(0.70, 0.78, 0.92) * MoonHalo * MoonFullness * Night * MoonUp * (1.0 - MoonDisc) * (1.0 - Cloud * 0.5);

    float Cover = 0.0;
    if (Dir.y > 0.004)
    {
        float Reach = max(CloudBase - CloudEye.y, 1.0) / Dir.y;
        float2 Place = CloudEye.xz + Dir.xz * Reach;
        float Detail = saturate(1.0 - Reach / 180000.0);
        float Density = CloudDensity(Place, 5, Detail);
        // Far away the clouds crowd into a few pixels, so they merge into an even haze of the same overall cover.
        float Far = smoothstep(90000.0, 420000.0, Reach);
        Density = lerp(Density, saturate(Cloud * 1.1 - 0.05) * 0.7, Far);
        if (Density > 0.0)
        {
            // Seen from below, a cloud's thick core is its shaded underside and its thin edges carry the sunlight.
            float2 Toward = normalize(Sun.xz + float2(0.0001, 0.0)) * 1600.0;
            float Ahead = CloudDensity(Place + Toward, 3, 0.0);
            float Thick = smoothstep(0.15, 2.2, Density);
            float3 Ambient = Zenith * 0.55 + Horizon * 0.45;
            // The side facing the sun, where the cloud thins toward it, catches the light.
            float SunSide = saturate((Density - Ahead) * 1.4 + 0.45);
            // A low sun reaches the clouds through a long stretch of air, which warms their lit side.
            float3 Warmth = lerp(float3(1.0, 1.0, 1.0), float3(1.2, 0.78, 0.55), saturate(1.0 - Sun.y * 5.0) * SunUp);
            float3 Edge = lerp(Ambient * 0.95, SunColor * Warmth * 1.1 * SunUp + Ambient * 0.55, SunSide);
            float3 CloudColor = lerp(Edge, Ambient * 0.72, Thick * 0.85);
            // Thin parts in front of the sun glow with the light scattered forward through them.
            float Forward = pow(Facing, 5.0) * 1.2 + pow(Facing, 40.0) * 2.0;
            CloudColor += SunColor * Forward * SunUp * (1.0 - Thick);
            CloudColor *= lerp(1.0, 0.68, saturate((Cloud - 0.6) * 2.8));
            // Without the sun the clouds keep only the faint light of the night sky.
            CloudColor *= lerp(0.55, 1.0, saturate(Sun.y * 5.0 + 0.4));
            // At night the thin parts of the clouds near the moon glow with its light.
            CloudColor += float3(0.62, 0.68, 0.80) * (pow(saturate(MoonFacing), 30.0) * 0.35 + 0.04) * MoonFullness * MoonUp * Night * (1.0 - Thick * 0.7);
            float Haze = 1.0 - exp(-Reach / 170000.0);
            CloudColor = lerp(CloudColor, Horizon, Haze * 0.85);
            Cover = smoothstep(0.0, 0.45, Density) * saturate(Dir.y * 14.0);
            Color = lerp(Color, CloudColor, Cover);
        }
    }

    // Stars: at most one per cell of the sky seen from below, a dot about a pixel wide placed inside its cell, many faint and a few
    // bright, slightly blue or warm. They come out as the sun sets and fade toward the horizon haze.
    float2 StarPlace = Dir.xz / (1.0 + Up) * 420.0;
    float PixelSpan = max(max(fwidth(StarPlace.x), fwidth(StarPlace.y)), 0.0001);
    [branch]
    if (Night > 0.0)
    {
        float2 StarCell = floor(StarPlace);
        float2 StarSpot = float2(Hash12(StarCell + 3.7), Hash12(StarCell + 9.1)) * 0.7 + 0.15;
        float StarDistance = length(frac(StarPlace) - StarSpot) / PixelSpan;
        float StarShown = step(0.93, Hash12(StarCell));
        float StarBrightness = lerp(0.12, 1.0, pow(Hash12(StarCell + 5.3), 5.0));
        float3 StarTint = lerp(float3(0.78, 0.86, 1.0), float3(1.0, 0.9, 0.78), Hash12(StarCell + 1.9));
        float StarLight = StarShown * StarBrightness * exp(-StarDistance * StarDistance * 1.4);
        Color += StarTint * StarLight * Night * (1.0 - Cover) * saturate(Up * 4.0) * 0.9 * (1.0 - MoonDisc * MoonUp);
    }

    return float4(Color, 1);
}

technique Sky
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_0 PS();
    }
}
