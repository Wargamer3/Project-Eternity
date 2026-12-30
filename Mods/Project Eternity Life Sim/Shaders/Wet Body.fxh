// The water on a body. X is how high it came above the feet, in world units, and Y how much is left of it: 1 is soaked, 0 dry. Z and W are the same for
// what is left of an earlier bath or of the rain, which wets all of the body.
float4 Wetness = 0;
// The drops are too small to be seen past this distance.
static const float DropReach = 480;
// Wet cloth and skin are not mirrors.
static const float WaterRoughness = 0.42;

// A number from 0 to 1 that only depends on the cell.
float GetCellSpot(int3 Cell)
{
    uint Mixed = asuint(Cell.x) * 1597334677u ^ asuint(Cell.y) * 3812015801u ^ asuint(Cell.z) * 2798796415u;
    Mixed = (Mixed ^ (Mixed >> 15)) * 2246822519u;
    Mixed ^= Mixed >> 13;
    return (Mixed & 65535u) / 65535.0;
}

// Smooth spots from 0 to 1, one unit wide.
float GetSpots(float3 Place)
{
    float3 Corner = floor(Place);
    float3 Share = Place - Corner;
    Share = Share * Share * (3.0 - 2.0 * Share);
    int3 Cell = (int3)Corner;
    float4 Low = float4(GetCellSpot(Cell), GetCellSpot(Cell + int3(1, 0, 0)), GetCellSpot(Cell + int3(0, 0, 1)), GetCellSpot(Cell + int3(1, 0, 1)));
    float4 High = float4(GetCellSpot(Cell + int3(0, 1, 0)), GetCellSpot(Cell + int3(1, 1, 0)), GetCellSpot(Cell + int3(0, 1, 1)), GetCellSpot(Cell + int3(1, 1, 1)));
    float4 Level = lerp(Low, High, Share.y);
    float2 Side = lerp(Level.xz, Level.yw, Share.x);
    return lerp(Side.x, Side.y, Share.z);
}

// How wet the body is there. The edge of the water is uneven, and it dries in spots, the highest ones first.
float GetWet(float3 Rest)
{
    float Wide = GetSpots(Rest * 0.3);
    float Fine = GetSpots(Rest * 1.2);
    float Height = Rest.y - (Wide - 0.5) * 5.0 - (Fine - 0.5) * 1.5;
    float Soaked = saturate((Wetness.x - Height) / 1.5) * saturate(Wetness.y * 2.2 - saturate(Rest.y / max(Wetness.x, 1.0)) * 0.7 - (Wide * 0.7 + Fine * 0.3) * 0.5);
    float Damp = saturate((Wetness.z - Height) / 1.5) * saturate(Wetness.w * 1.9 - (Wide * 0.35 + Fine * 0.65) * 0.9);
    return max(Soaked, Damp);
}

// The small drops tilt what the light sees, without any picture: the slope of the spots comes from the pixels beside.
float3 AddDrops(float3 Normal, float3 World, float Drops, float Strength)
{
    float3 PlaceX = ddx(World);
    float3 PlaceY = ddy(World);
    float3 AcrossX = cross(PlaceY, Normal);
    float3 AcrossY = cross(Normal, PlaceX);
    float Turn = dot(PlaceX, AcrossX);
    float3 Slope = sign(Turn) * (ddx(Drops) * AcrossX + ddy(Drops) * AcrossY);
    return normalize(abs(Turn) * Normal - Slope * Strength);
}
