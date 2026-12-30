// The light of the lamps on a building or a character, near the eye or far from it.
float3 LightFromLamps(float3 World, float3 Normal, bool TwoSided)
{
    float3 Light = 0;
    if (LampCount < 1)
    {
        return Light;
    }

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
        float Square = dot(To, To);
        float Reach = max(Lamp.w, 1.0);
        if (Square < Reach * Reach)
        {
            float Fall = 1.0 - Square / (Reach * Reach);
            float Facing = dot(Normal, To * rsqrt(max(Square, 0.0001)));
            if (TwoSided)
            {
                Facing = abs(Facing);
            }

            Light += GetLampColor(Number).rgb * Fall * Fall * (0.2 + 0.8 * saturate(Facing));
        }
    }

    return Light;
}
