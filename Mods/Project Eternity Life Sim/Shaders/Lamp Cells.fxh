// The lamps around the eye, and which of them reach over each cell of the land. See Lamp Cells.cs.
int LampCount;
// Where the cells start, how wide each one is, and how many there are on each side. Without any side, the first one holds the lamps of the whole picture.
float2 LampCorner;
float LampCellSize = 256.0;
float LampSideCells;
float2 LampTableSize = float2(256.0, 2.0);

static const int LampsPerCell = 12;

// In the first row, where each lamp is and its reach. In the second one, its color times its intensity, with 1 in w when the ground maps bake it. Then the
// cells, one after the other: each value holds the numbers of three lamps, which count from 1. No lamp follows a 0.
texture LampTable;
sampler LampTableSampler = sampler_state
{
    Texture = (LampTable);
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

float4 ReadLampTable(float Column, float Row)
{
    return tex2Dlod(LampTableSampler, float4((float2(Column, Row) + 0.5) / LampTableSize, 0.0, 0.0));
}

float4 GetLampCell(float3 World)
{
    if (LampSideCells < 0.5)
    {
        return ReadLampTable(0.0, 2.0);
    }

    float2 Place = floor((World.xz - LampCorner) / LampCellSize);
    if (any(Place < 0.0) || any(Place >= LampSideCells))
    {
        return 0.0;
    }

    float Cell = Place.y * LampSideCells + Place.x;
    float Row = floor((Cell + 0.5) / LampTableSize.x);
    return ReadLampTable(Cell - Row * LampTableSize.x, Row + 2.0);
}

float GetLampNumber(float4 Cell, int Place)
{
    uint Packed = (uint)round(Cell[Place / 3]);
    return (Packed >> (8 * (Place % 3))) & 255;
}

float4 GetLampPlace(float Number)
{
    return ReadLampTable(Number - 1.0, 0.0);
}

float4 GetLampColor(float Number)
{
    return ReadLampTable(Number - 1.0, 1.0);
}
