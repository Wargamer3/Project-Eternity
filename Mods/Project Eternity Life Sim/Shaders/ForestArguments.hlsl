// Writes the draw arguments of a forest pass once its sets are culled: each draw's index count, and the trees of its model's level.
// When CountTriangles is set, it also adds each draw's triangles to Totals, which the tree triangle setting reads back.
struct DrawCount
{
    uint IndexCount;
    // The model's counter of the draw's level.
    uint Counter;
};

cbuffer DrawPass : register(b0)
{
    uint DrawTotal;
    uint CountTriangles;
    uint Pad1;
    uint Pad2;
};

StructuredBuffer<DrawCount> Draws : register(t0);
RWByteAddressBuffer Args : register(u0);
// The cull's counters stay in the slot the cull bound them to: D3D11 drops a view bound to two slots at once.
RWByteAddressBuffer Counters : register(u2);
RWByteAddressBuffer Totals : register(u3);

[numthreads(64, 1, 1)]
void WriteArguments(uint Id : SV_DispatchThreadID)
{
    if (Id >= DrawTotal)
        return;

    DrawCount Item = Draws[Id];
    uint Address = Id * 20;
    uint Trees = Counters.Load(Item.Counter * 4);
    Args.Store4(Address, uint4(Item.IndexCount, Trees, 0, 0));
    Args.Store(Address + 16, 0);
    if (CountTriangles != 0)
    {
        uint Previous;
        Totals.InterlockedAdd(0, Item.IndexCount / 3 * Trees, Previous);
    }
}
