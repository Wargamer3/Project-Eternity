// The patches of brighter and darker water on a clear river, between -1 and 1. The near water and the far one read the same ones at the same place.
float BrokenLight(float2 Plane, float Time)
{
    float2 Bent = Plane + 14.0 * float2(sin(Plane.y * 0.021 + Time * 0.5), sin(Plane.x * 0.024 - Time * 0.4));
    float Wide = sin(dot(Bent, float2(0.036, 0.021)) + Time * 0.6) * sin(dot(Bent, float2(-0.019, 0.041)) - Time * 0.45);
    float Fine = sin(dot(Bent, float2(0.105, -0.062)) - Time * 1.1) * sin(dot(Bent, float2(0.057, 0.118)) + Time * 0.9);
    return Wide * 0.55 + Fine * 0.45;
}
