// Fills a light volume from depth maps of the models around it: a house, or a dungeon floor. Compiled to LightVolume.cso with:
// fxc /T cs_5_0 /E Bake /Fo LightVolume.cso LightVolume.hlsl
// Without sky maps, as in the dungeon, every voxel keeps the full sky share. With Accumulate set, the lamps add to what earlier batches gathered.
// Views holds the sky maps first, then six cube faces per lamp: +X, -X, +Y, -Y, +Z, -Z.
// Voxels are ordered (Y * SizeZ + Z) * SizeX + X, the layout of the light texture.
// Lamps holds two float4 per lamp: its bulb with the reach in w, then its color times its intensity.
#pragma pack_matrix(row_major)

cbuffer Frame : register(b0)
{
    float3 Origin;
    float Step;
    uint SizeX;
    uint SizeY;
    uint SizeZ;
    uint SkyCount;
    uint LampCount;
    uint SkyColumns;
    uint LampColumns;
    uint TileSize;
    // Depth slack for the sky maps, in their depth range.
    float SkyBias;
    // Converts a lamp face's stored depth back to distance along the face: distance = LampDepthB / (depth + LampDepthA).
    float LampDepthA;
    float LampDepthB;
    // Distance slack for the lamp faces, in world units.
    float LampBias;
    uint Accumulate;
    // Rounds the cbuffer to whole registers, as the C# frame must be.
    float3 Pad0;
};

// The pragma above does not reach structured buffer elements, so the layout is spelled out.
struct ViewMatrix
{
    row_major float4x4 Value;
};

StructuredBuffer<ViewMatrix> Views : register(t0);
StructuredBuffer<float4> Lamps : register(t1);
Texture2D<float> SkyMaps : register(t2);
Texture2D<float> LampMaps : register(t3);
RWStructuredBuffer<float4> Light : register(u0);
RWStructuredBuffer<float4> Aim : register(u1);

int2 TexelOf(uint Tile, uint Columns, float2 Ndc)
{
    float2 Uv = Ndc * float2(0.5, -0.5) + 0.5;
    int2 Inside = min(int2(Uv * TileSize), int2(TileSize - 1, TileSize - 1));
    return int2(Tile % Columns, Tile / Columns) * (int)TileSize + Inside;
}

// Nothing drawn outside a map's frame, so a point there is lit.
bool SeesSky(uint Tile, float3 Position)
{
    float4 Clip = mul(float4(Position, 1), Views[Tile].Value);
    float3 Ndc = Clip.xyz / Clip.w;
    if (any(abs(Ndc.xy) >= 1.0) || Ndc.z <= 0.0 || Ndc.z >= 1.0)
    {
        return true;
    }

    return Ndc.z <= SkyMaps.Load(int3(TexelOf(Tile, SkyColumns, Ndc.xy), 0)) + SkyBias;
}

bool SeesLamp(uint Tile, float3 Position)
{
    float4 Clip = mul(float4(Position, 1), Views[SkyCount + Tile].Value);
    float3 Ndc = Clip.xyz / Clip.w;
    if (Ndc.z <= 0.0)
    {
        return true;
    }

    // The face was picked by the point's direction, so the point is in it. Along an edge between faces it lands on the border.
    Ndc.xy = clamp(Ndc.xy, -1.0, 1.0);

    float Stored = LampMaps.Load(int3(TexelOf(Tile, LampColumns, Ndc.xy), 0));
    return Clip.w <= LampDepthB / (Stored + LampDepthA) + LampBias;
}

uint FaceOf(float3 FromLamp)
{
    float3 Size = abs(FromLamp);
    if (Size.x >= Size.y && Size.x >= Size.z)
    {
        return FromLamp.x >= 0.0 ? 0 : 1;
    }

    if (Size.y >= Size.z)
    {
        return FromLamp.y >= 0.0 ? 2 : 3;
    }

    return FromLamp.z >= 0.0 ? 4 : 5;
}

[numthreads(64, 1, 1)]
void Bake(uint Id : SV_DispatchThreadID)
{
    if (Id >= SizeX * SizeY * SizeZ)
    {
        return;
    }

    uint X = Id % SizeX;
    uint Z = (Id / SizeX) % SizeZ;
    uint Y = Id / (SizeX * SizeZ);
    float3 Position = Origin + (float3(X, Y, Z) + 0.5) * Step;
    uint Seen = 0;
    for (uint S = 0; S < SkyCount; S++)
    {
        if (SeesSky(S, Position))
        {
            Seen++;
        }
    }

    float3 Gathered = 0;
    float4 Toward = 0;
    for (uint L = 0; L < LampCount; L++)
    {
        float4 Lamp = Lamps[L * 2];
        float3 LampColor = Lamps[L * 2 + 1].rgb;
        float3 FromLamp = Position - Lamp.xyz;
        float Distance2 = dot(FromLamp, FromLamp);
        float Fall = saturate(1.0 - Distance2 / (Lamp.w * Lamp.w));
        if (Fall <= 0.0 || !SeesLamp(L * 6 + FaceOf(FromLamp), Position))
        {
            continue;
        }

        // Same falloff as the real-time lamps in LifeSimModel.fx.
        Fall *= Fall;
        Gathered += LampColor * Fall;
        Toward += float4(-FromLamp * rsqrt(max(Distance2, 0.0001)) * Fall, Fall);
    }

    if (Accumulate != 0)
    {
        Light[Id] += float4(Gathered, 0.0);
        Aim[Id] += Toward;
        return;
    }

    float Sky = 1.0;
    if (SkyCount > 0)
    {
        Sky = Seen / (float)SkyCount;
    }

    Light[Id] = float4(Gathered, Sky);
    Aim[Id] = Toward;
}
