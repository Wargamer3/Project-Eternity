// Turns the slope a corner of the light's noise has. The slopes keep turning with the time, so the patches change shape without sliding.
float2 LightSlope(float2 Corner, float Turning)
{
    float3 Mixed = frac(Corner.xyx * float3(0.1031, 0.1030, 0.0973));
    Mixed += dot(Mixed, Mixed.yzx + 33.33);
    float Angle = frac((Mixed.x + Mixed.y) * Mixed.z) * 6.28319 + Turning;
    return float2(cos(Angle), sin(Angle));
}

// Uneven noise between about -1 and 1, on a grid of triangles: crossed waves would weave a pattern that shows from afar.
float LightNoise(float2 Place, float Turning)
{
    float2 Corner = floor(Place + (Place.x + Place.y) * 0.3660254);
    float2 A = Place - Corner + (Corner.x + Corner.y) * 0.21132487;
    float Side = step(A.y, A.x);
    float2 Middle = float2(Side, 1.0 - Side);
    float2 B = A - Middle + 0.21132487;
    float2 C = A - 0.57735027;
    float3 Share = max(0.5 - float3(dot(A, A), dot(B, B), dot(C, C)), 0.0);
    Share *= Share;
    Share *= Share;
    float3 Rise = float3(dot(A, LightSlope(Corner, Turning)), dot(B, LightSlope(Corner + Middle, Turning)), dot(C, LightSlope(Corner + 1.0, Turning)));
    return dot(Share, Rise) * 99.2;
}

// The patches of brighter and darker water on a clear river, between -1 and 1. The near water and the far one read the same ones at the same place.
// Each size of patch goes out by itself where a pixel covers a whole one, so the water turns plain little by little, wherever one takes over from the other.
float BrokenLight(float2 Plane, float Time)
{
    float2 Bent = Plane + 18.0 * float2(LightNoise(Plane * 0.006, Time * 0.3), LightNoise(Plane * 0.006 + float2(31.7, 12.3), Time * -0.3));
    float Wide = LightNoise(Bent * 0.0075, Time * 0.4);
    float Middle = LightNoise(Bent * 0.0195 + float2(7.1, 3.7), Time * 0.7);
    float Fine = LightNoise(Bent * 0.047 + float2(1.9, 8.3), Time * 1.1);
    float Covered = sqrt(length(ddx(Plane)) * length(ddy(Plane)));
    float3 Kept = 1.0 - smoothstep(0.3, 0.9, Covered * float3(0.0075, 0.0195, 0.047));
    return clamp(Wide * 0.47 * Kept.x + Middle * 0.38 * Kept.y + Fine * 0.21 * Kept.z, -1.0, 1.0);
}
