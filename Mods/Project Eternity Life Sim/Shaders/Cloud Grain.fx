// One slice of the cube of grain the clouds of the sky are shaped with, which repeats on every side: billows in red, puffs in green and soft swells in blue,
// each from 0 to 1.
static const float CubeSize = 128.0;

// Which slice of the cube this is, from 0 to 1.
float Slice;

struct VSOutput
{
    float4 Position : SV_Position;
};

VSOutput VS(float3 Position : POSITION0)
{
    VSOutput output;
    output.Position = float4(Position.xy, 0, 1);
    return output;
}

// A random value from 0 to 1 that is always the same for a cell.
float GetHash(int3 Cell, int Seed)
{
    int Mixed = Cell.x * 374761393 + Cell.y * 668265263 + Cell.z * 1440662683 + Seed * 982451653;
    Mixed = (Mixed ^ (Mixed >> 13)) * 1274126177;
    return ((Mixed ^ (Mixed >> 16)) & 0xFFFFFF) / 16777215.0;
}

int3 WrapCell(int3 Cell, int CellCount)
{
    return Cell - (int3)floor((float3)Cell / CellCount) * CellCount;
}

// Round lumps: 1 at the middle of each one, down to 0 between them.
float GetLumps(float3 Place, int CellCount, int Seed)
{
    Place *= CellCount;
    int3 Middle = (int3)floor(Place);
    float Nearest = 9.0;
    [loop]
    for (int C = 0; C < 27; C++)
    {
        int3 Cell = Middle + int3(C % 3, (C / 3) % 3, C / 9) - 1;
        int3 Wrapped = WrapCell(Cell, CellCount);
        float3 Offset = Cell + float3(GetHash(Wrapped, Seed), GetHash(Wrapped, Seed + 1), GetHash(Wrapped, Seed + 2)) - Place;
        Nearest = min(Nearest, dot(Offset, Offset));
    }

    return 1.0 - min(1.0, sqrt(Nearest));
}

float GetSwell(float3 Place, int CellCount, int Seed)
{
    Place *= CellCount;
    int3 Cell = (int3)floor(Place);
    float3 Part = Place - Cell;
    Part = Part * Part * (3.0 - 2.0 * Part);
    float Swell = 0.0;
    [loop]
    for (int C = 0; C < 8; C++)
    {
        int3 Corner = int3(C & 1, (C >> 1) & 1, C >> 2);
        float3 Share = lerp(1.0 - Part, Part, (float3)Corner);
        Swell += GetHash(WrapCell(Cell + Corner, CellCount), Seed) * Share.x * Share.y * Share.z;
    }

    return Swell;
}

float4 PS(VSOutput input) : SV_Target0
{
    float3 Place = float3(input.Position.xy / CubeSize, Slice);
    float Swell = GetSwell(Place, 4, 51) * 0.5 + GetSwell(Place, 8, 53) * 0.3 + GetSwell(Place, 16, 57) * 0.2;
    float Billow = GetLumps(Place, 4, 11) * 0.625 + GetLumps(Place, 8, 23) * 0.25 + GetLumps(Place, 16, 37) * 0.125;
    float Puff = GetLumps(Place, 5, 71) * 0.55 + GetLumps(Place, 11, 83) * 0.3 + GetLumps(Place, 22, 97) * 0.15;
    // Each one spans from 0 to 1 over the cube.
    return float4((Billow * 0.62 + Swell * 0.38 - 0.184) / 0.647, (Puff - 0.078) / 0.826, (Swell - 0.133) / 0.765, 1.0);
}

technique CloudGrain
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_0 PS();
    }
}
