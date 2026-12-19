// Leaf exposure for one tree: the share of directions around each leaf vertex that reach open air.
// Compiled to FoliageExposure.cso with:
// fxc /T cs_5_0 /E Expose /Fo FoliageExposure.cso FoliageExposure.hlsl
// Maps holds one orthographic depth map per direction, drawn from the whole tree with leaf alpha cut out.
#pragma pack_matrix(row_major)

cbuffer Frame : register(b0)
{
    uint ViewCount;
    uint Columns;
    uint TileSize;
    uint PositionCount;
    // Depth slack, in the maps' depth range, so a vertex on a drawn leaf still sees past its own card.
    float Bias;
    float3 Pad0;
};

// The pragma above does not reach structured buffer elements, so the layout is spelled out.
struct ViewMatrix
{
    row_major float4x4 Value;
};

StructuredBuffer<ViewMatrix> Views : register(t0);
StructuredBuffer<float4> Positions : register(t1);
Texture2D<float> Maps : register(t2);
RWStructuredBuffer<float> Exposure : register(u0);

[numthreads(64, 1, 1)]
void Expose(uint Id : SV_DispatchThreadID)
{
    if (Id >= PositionCount)
    {
        return;
    }

    float3 Position = Positions[Id].xyz;
    uint Open = 0;
    for (uint V = 0; V < ViewCount; V++)
    {
        float4 Clip = mul(float4(Position, 1), Views[V].Value);
        float3 Ndc = Clip.xyz / Clip.w;
        float2 Uv = Ndc.xy * float2(0.5, -0.5) + 0.5;
        int2 Inside = clamp(int2(Uv * TileSize), int2(0, 0), int2(TileSize - 1, TileSize - 1));
        int2 Texel = int2(V % Columns, V / Columns) * (int)TileSize + Inside;
        if (Ndc.z <= Maps.Load(int3(Texel, 0)) + Bias)
        {
            Open++;
        }
    }

    // Keeps indirect bounce and leaf transmission, even inside dense clusters.
    Exposure[Id] = 0.45 + 0.55 * Open / (float)ViewCount;
}
