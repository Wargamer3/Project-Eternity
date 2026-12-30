// Unfolds the six views around a lamp into the square LampShadowMaps keeps for it: how far the lamp sees in each direction, as a share of its reach.
// LifeSimModel.fx reads the square back with the same folding.
// Nearest and Farthest then keep the nearest and the farthest of each block of the square, so that a surface wholly lit or wholly in the shade knows it at
// once. TileCorner is where each one goes in the target.

static const float TileSize = 512.0;
static const float TileBorder = 4.0;
static const int FaceSize = 512;

float4x4 FaceViews[6];
// A face holds the depth of what it sees. LampDepth.y / (depth + LampDepth.x) turns it back into a distance along the face.
float2 LampDepth;
float2 TileCorner;
float LampReach = 1;
Texture2D<float> FaceMaps;
Texture2D<float> Square;
// The texels of a square along a block, and how far around it a shadow's soft edge reads.
static const int BlockSize = 4;
static const int BlockReach = 4;

float4 UnfoldVS(float3 Position : POSITION0) : SV_Position
{
    return float4(Position, 1);
}

// The direction at a place of the square. The border around the square goes on past its edges, where the directions continue on the same edge, mirrored.
float3 WayAt(float2 Place)
{
    if (Place.x < 0.0 || Place.x > 1.0)
    {
        Place = float2(Place.x < 0.0 ? -Place.x : 2.0 - Place.x, 1.0 - Place.y);
    }

    if (Place.y < 0.0 || Place.y > 1.0)
    {
        Place = float2(1.0 - Place.x, Place.y < 0.0 ? -Place.y : 2.0 - Place.y);
    }

    float2 Spread = Place * 2.0 - 1.0;
    float Up = 1.0 - abs(Spread.x) - abs(Spread.y);
    if (Up < 0.0)
    {
        Spread = (1.0 - abs(Spread.yx)) * float2(Spread.x >= 0.0 ? 1.0 : -1.0, Spread.y >= 0.0 ? 1.0 : -1.0);
    }

    return normalize(float3(Spread.x, Up, Spread.y));
}

int FaceOf(float3 Way)
{
    float3 Size = abs(Way);
    if (Size.x >= Size.y && Size.x >= Size.z)
    {
        return Way.x >= 0.0 ? 0 : 1;
    }

    if (Size.y >= Size.z)
    {
        return Way.y >= 0.0 ? 2 : 3;
    }

    return Way.z >= 0.0 ? 4 : 5;
}

float4 UnfoldPS(float4 Position : SV_Position) : SV_Target0
{
    float3 Way = WayAt((Position.xy - TileBorder) / (TileSize - TileBorder * 2.0));
    int Face = FaceOf(Way);
    float4 Clip = mul(float4(Way, 1), FaceViews[Face]);
    int2 Texel = clamp(int2((Clip.xy / Clip.w * float2(0.5, -0.5) + 0.5) * FaceSize), 0, FaceSize - 1);
    float Stored = FaceMaps.Load(int3(Texel + int2(Face % 3, Face / 3) * FaceSize, 0));
    float3 Size = abs(Way);
    float Distance = LampDepth.y / (Stored + LampDepth.x) / max(Size.x, max(Size.y, Size.z));
    return saturate(Distance / LampReach);
}

// The square goes to its place among the maps as it is.
float4 KeepPS(float4 Position : SV_Position) : SV_Target0
{
    return Square.Load(int3(Position.xy - TileCorner, 0));
}

// The nearest in x and the farthest in y of a block of the square and of what is around it.
float2 RangeAt(float2 Position)
{
    int2 Block = int2(Position - TileCorner) * BlockSize;
    float2 Range = float2(1, 0);
    [loop]
    for (int Y = -BlockReach; Y < BlockSize + BlockReach; Y++)
    {
        [loop]
        for (int X = -BlockReach; X < BlockSize + BlockReach; X++)
        {
            float Held = Square.Load(int3(clamp(Block + int2(X, Y), 0, (int)TileSize - 1), 0));
            Range = float2(min(Range.x, Held), max(Range.y, Held));
        }
    }

    return Range;
}

float4 NearestPS(float4 Position : SV_Position) : SV_Target0
{
    return RangeAt(Position.xy).x;
}

float4 FarthestPS(float4 Position : SV_Position) : SV_Target0
{
    return RangeAt(Position.xy).y;
}

technique Unfold
{
    pass
    {
        VertexShader = compile vs_4_0 UnfoldVS();
        PixelShader = compile ps_4_0 UnfoldPS();
    }
}

technique Keep
{
    pass
    {
        VertexShader = compile vs_4_0 UnfoldVS();
        PixelShader = compile ps_4_0 KeepPS();
    }
}

technique Nearest
{
    pass
    {
        VertexShader = compile vs_4_0 UnfoldVS();
        PixelShader = compile ps_4_0 NearestPS();
    }
}

technique Farthest
{
    pass
    {
        VertexShader = compile vs_4_0 UnfoldVS();
        PixelShader = compile ps_4_0 FarthestPS();
    }
}
