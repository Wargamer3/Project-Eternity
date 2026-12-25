// How much of the sky a surface sees, from SkyMap, which CharacterShadow fills: the depth of everything around the eye seen straight
// down from above it, ground, houses, trees and people. Looking out from a surface in eight directions, the highest cover within each
// one's reach hides the sky up to its height, and a surface multiplies only its sky light by what is left.

// 1 once SkyMap holds this frame's view from above.
float SkyCast;
// The world to the view from above: x and y from -1 to 1 across the map, z from 0 at its top to 1 at its bottom.
float4x4 SkyView;
// The world height between depth 0 and depth 1.
float SkyDepthRange = 8192.0;
// The world distance from the map's center to its edge.
float SkyRadius = 3072.0;

Texture2D<float> SkyMap;
// Bound by CharacterShadow: a linear read of the map's mipmaps, whose texels average the depths under them, so leaves and their gaps
// count as part cover.
SamplerState SkyLinear : register(s14);

// How far each direction looks for cover, in world units: one, three, seven and fifteen meters.
static const float4 SkyReach = float4(32.0, 96.0, 224.0, 480.0);
// The mipmap each reach reads, whose texels are about as wide as the reach, so the patches the eight directions read at one reach
// meet and a cover's outline does not show once per direction.
static const float4 SkyMip = float4(3.5, 5.0, 6.2, 7.3);
// The share of the hidden sky that cover takes away: crowns and the gaps between houses let the rest through, and so does the light that
// tall walls send back.
float SkyBlock = 0.8;
// The height a surface's own relief may rise around it without hiding the sky, in world units.
static const float SkyRelief = 8.0;

// The share of the sky World sees, and the share of that answer the map gives: 1 within it, falling to 0 over the last fifth of its
// reach. Open is 1 where the map does not reach.
void SkyOpenAt(float3 World, out float Open, out float Coverage)
{
    Open = 1.0;
    Coverage = 0.0;
    if (SkyCast < 0.5)
    {
        return;
    }

    float3 Seen = mul(float4(World, 1), SkyView).xyz;
    float Edge = max(abs(Seen.x), abs(Seen.y));
    Coverage = saturate((1.0 - Edge) / 0.2);
    if (Coverage <= 0.0)
    {
        return;
    }

    float2 Uv = Seen.xy * float2(0.5, -0.5) + 0.5;
    float Seeing = 0.0;
    [unroll]
    for (int D = 0; D < 8; D++)
    {
        float Angle = D * 0.7853982 + 0.3926991;
        float2 Way = float2(cos(Angle), sin(Angle)) / (2.0 * SkyRadius);
        float Steepest = 0.0;
        [unroll]
        for (int R = 0; R < 4; R++)
        {
            float Cover = SkyMap.SampleLevel(SkyLinear, Uv + Way * SkyReach[R], SkyMip[R]);
            float Rise = (Seen.z - Cover) * SkyDepthRange - SkyRelief;
            Steepest = max(Steepest, Rise / SkyReach[R]);
        }

        Seeing += 1.0 / (1.0 + Steepest * Steepest);
    }

    Open = lerp(1.0, 1.0 - SkyBlock * (1.0 - Seeing / 8.0), Coverage);
}

// The share of the sky World sees, 1 past the map.
float SkyOpen(float3 World)
{
    float Open;
    float Coverage;
    SkyOpenAt(World, Open, Coverage);
    return Open;
}

// The share of the sky World sees: the map's where it reaches, the stand-in Fallback past it.
float SkyOpenOr(float Fallback, float3 World)
{
    float Open;
    float Coverage;
    SkyOpenAt(World, Open, Coverage);
    return lerp(saturate(Fallback), 1.0, Coverage) * Open;
}
