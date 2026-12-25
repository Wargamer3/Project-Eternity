struct Cluster
{
    float3 Center;
    float Radius;
    // The cluster's first tree in Source.
    uint Start;
    uint Count;
    uint Pad0;
    uint Pad1;
};

struct Instance
{
    float4 Row0;
    float4 Row1;
    float4 Row2;
    float4 Row3;
};

// One tree set of the pass. The sets of a model follow one another.
struct SetEntry
{
    // Where the set's rows start in the pass's space, in xyz.
    float4 Offset;
    float4 ModelBounds;
    // The set's first cluster in Clusters.
    uint FirstCluster;
    uint ClusterCount;
    // The set's model in Models.
    uint Model;
    // How many of ExcludedChunks apply to this set.
    uint ExcludedCount;
    // The pixels of radius from which a tree draws a mesh rather than its far level.
    float MeshRadiusPixels;
    // The pixels of radius from which a tree draws its full mesh, level 0, rather than its first lighter level.
    float DetailPixels;
    // The pixels of radius from which a tree draws its first lighter level, level 1, rather than its second, level 2.
    float MiddlePixels;
    // The pixels of radius up to which a tree that draws a mesh still draws its far level over it, fading: 0 for a sudden change.
    float FadePixels;
};

// One tree model of the pass: its trees' first place in Visible, its trees across all its sets, so each level's trees follow at
// VisibleStart + Level * Capacity, and its sets in Sets.
struct ModelEntry
{
    uint VisibleStart;
    uint Capacity;
    uint FirstSet;
    uint SetCount;
};

cbuffer Cull : register(b0)
{
    float4 Planes[6];
    float2 LimitCenter;
    float LimitRadius;
    float WindReach;
    float4 EyeScale;
    // 1 for a perspective eye. 0 for an orthographic shadow camera, whose EyeScale.w is already texels per world unit at any distance.
    float Perspective;
    uint ModelCount;
    // The forest effect's wind for this frame, for the terms each visible tree's wind shares.
    float2 WindDir;
    float WindTime;
    uint Pad0;
    uint Pad1;
    uint Pad2;
};

StructuredBuffer<Cluster> Clusters : register(t0);
StructuredBuffer<Instance> Source : register(t1);
StructuredBuffer<float> Radii : register(t2);
StructuredBuffer<SetEntry> Sets : register(t3);
// The chunks that draw their own trees in place of the canopy's saved trees, as rectangles across the ground in the pass's space: the
// lowest corner in xy and the highest in zw.
StructuredBuffer<float4> ExcludedChunks : register(t4);
StructuredBuffer<ModelEntry> Models : register(t5);
// 80 bytes per tree, read by the forest vertex shaders: its transform, then its TreeWindAt terms.
RWByteAddressBuffer Visible : register(u0);
// Four words per set, one per level: CountLevels writes the set's trees in each level, and StartLevels turns them into where the
// set's trees start among its model's trees of that level.
RWByteAddressBuffer SetLevels : register(u1);
// Four words per model, one per level: its trees in that level, which the draw arguments read.
RWByteAddressBuffer Counters : register(u2);

bool Inside(float3 Center, float Radius)
{
    [unroll]
    for (int i = 0; i < 6; i++)
    {
        if (dot(Planes[i].xyz, Center) + Planes[i].w > Radius)
            return false;
    }

    if (LimitRadius > 0)
    {
        float2 Flat = Center.xz - LimitCenter;
        float Reach = LimitRadius + Radius;
        if (dot(Flat, Flat) > Reach * Reach)
            return false;
    }

    return true;
}

// The tree's pixels of radius, or 0 when it is out of sight or in a chunk that draws its own trees.
float TreePixels(SetEntry Set, uint Index)
{
    float Radius = Radii[Index];
    Instance Tree = Source[Index];
    float3 Center = Tree.Row3.xyz + Set.Offset.xyz;
    bool InView = true;
    if (Set.ModelBounds.w > 0)
    {
        float3 Crown = Center + Set.ModelBounds.x * Tree.Row0.xyz + Set.ModelBounds.y * Tree.Row1.xyz + Set.ModelBounds.z * Tree.Row2.xyz;
        float BoundsRadius = Set.ModelBounds.w * length(Tree.Row0.xyz) + WindReach;
        InView = Inside(Crown, BoundsRadius);
    }
    for (uint E = 0; E < Set.ExcludedCount; E++)
    {
        float4 Rect = ExcludedChunks[E];
        if (Center.x >= Rect.x && Center.z >= Rect.y && Center.x < Rect.z && Center.z < Rect.w)
            return 0;
    }
    if (!InView)
        return 0;
    float Dist = length(Center - EyeScale.xyz);
    float Pixels = Radius * EyeScale.w;
    if (Perspective > 0)
        Pixels /= max(Dist, 1.0);
    return Pixels;
}

// The level a tree takes by its pixels of radius and the set's thresholds: 4 for none. Arriving is how far the tree is on its way from
// its far level to its mesh, from 0 to 1, or 0 when it draws only its level.
uint Level(SetEntry Set, uint Index, out float Arriving)
{
    float Pixels = TreePixels(Set, Index);
    uint Bin = 4;
    if (Pixels >= Set.DetailPixels)
        Bin = 0;
    else if (Pixels >= Set.MiddlePixels)
        Bin = 1;
    else if (Pixels >= Set.MeshRadiusPixels)
        Bin = 2;
    else if (Pixels >= 2.0)
        Bin = 3;
    Arriving = 0;
    if (Bin < 3 && Pixels < Set.FadePixels)
        Arriving = max((Pixels - Set.MeshRadiusPixels) / (Set.FadePixels - Set.MeshRadiusPixels), 0.001);
    return Bin;
}

// Foliage.fx's CellNoise, GustAt and TreeWindAt, so each visible tree's shared wind terms are computed once here rather than by every
// vertex of the tree. The tree's root is the translation of its visible transform, as the vertex shaders read it.
float CellNoise(float2 Place)
{
    float2 Cell = floor(Place);
    float2 Inside = Place - Cell;
    Inside = Inside * Inside * (3.0 - 2.0 * Inside);
    float A = frac(sin(dot(Cell, float2(127.1, 311.7))) * 43758.5453);
    float B = frac(sin(dot(Cell + float2(1, 0), float2(127.1, 311.7))) * 43758.5453);
    float C = frac(sin(dot(Cell + float2(0, 1), float2(127.1, 311.7))) * 43758.5453);
    float D = frac(sin(dot(Cell + float2(1, 1), float2(127.1, 311.7))) * 43758.5453);
    return lerp(lerp(A, B, Inside.x), lerp(C, D, Inside.x), Inside.y);
}

float GustAt(float2 Place)
{
    float2 Drift = Place * 0.0016 - WindDir * WindTime * 0.07;
    return CellNoise(Drift) * 0.65 + CellNoise(Drift * 2.7 + 19.3) * 0.35;
}

float4 TreeWindAt(float3 Root)
{
    float Gust = GustAt(Root.xz);
    float TreePhase = dot(Root.xz, float2(0.012, 0.009));
    float Lean = Gust * 0.7 + (0.3 + Gust * 0.4) * sin(WindTime * 0.9 + TreePhase) + 0.12 * sin(WindTime * 1.7 + TreePhase * 1.3);
    float Sway = sin(WindTime * 0.7 + TreePhase * 2.1) * (0.3 + Gust);
    return float4(Gust, Lean, Sway, TreePhase);
}

// Arriving goes with the far level of a tree that also draws its mesh.
void Publish(uint Slot, uint Index, float3 Offset, float Arriving)
{
    Instance Tree = Source[Index];
    uint Address = Slot * 80;
    float3 Root = Tree.Row3.xyz + Offset;
    Visible.Store4(Address, asuint(float4(Tree.Row0.xyz, Arriving)));
    Visible.Store4(Address + 16, asuint(Tree.Row1));
    Visible.Store4(Address + 32, asuint(Tree.Row2));
    Visible.Store4(Address + 48, asuint(float4(Root, Tree.Row3.w)));
    Visible.Store4(Address + 64, asuint(TreeWindAt(Root)));
}

// Each tree's count in every level, then the running sum of those counts up to the tree. Levels 0 and 1 share x, in its low and high 16
// bits, and levels 2 and 3 share y. Two copies take turns as the source and the result of each step of the sum.
groupshared uint2 LevelScan[2][1024];

// Sorts the thread's tree of the set into its level, and sums the levels of the trees before it. Returns the level, 4 for none. A tree
// whose Arriving is above 0 counts in its far level too.
uint SortTree(SetEntry Set, uint Id, out uint Tree, out float Arriving, out uint2 Before, out uint2 Totals)
{
    uint ClusterIndex = Id / 16;
    Tree = 0;
    Arriving = 0;
    uint Bin = 4;
    if (ClusterIndex < Set.ClusterCount)
    {
        Cluster Item = Clusters[Set.FirstCluster + ClusterIndex];
        if (Id % 16 < Item.Count && Inside(Item.Center + Set.Offset.xyz, Item.Radius + WindReach))
        {
            Tree = Item.Start + Id % 16;
            Bin = Level(Set, Tree, Arriving);
        }
    }

    uint2 Own = uint2((Bin == 0) | ((Bin == 1) << 16), (Bin == 2) | ((Bin == 3 || Arriving > 0) << 16));
    LevelScan[0][Id] = Own;
    GroupMemoryBarrierWithGroupSync();
    uint Read = 0;
    [unroll]
    for (uint Step = 1; Step < 1024; Step *= 2)
    {
        uint2 Sum = LevelScan[Read][Id];
        if (Id >= Step)
            Sum += LevelScan[Read][Id - Step];
        LevelScan[1 - Read][Id] = Sum;
        Read = 1 - Read;
        GroupMemoryBarrierWithGroupSync();
    }

    Before = LevelScan[Read][Id] - Own;
    Totals = LevelScan[Read][1023];
    return Bin;
}

// One group per tree set counts the set's trees in each level: a set holds at most 1024 trees in clusters of 16.
[numthreads(1024, 1, 1)]
void CountLevels(uint Id : SV_GroupIndex, uint3 Group : SV_GroupID)
{
    SetEntry Set = Sets[Group.x];
    uint Tree;
    float Arriving;
    uint2 Before;
    uint2 Totals;
    SortTree(Set, Id, Tree, Arriving, Before, Totals);
    if (Id == 0)
        SetLevels.Store4(Group.x * 16, uint4(Totals.x & 0xFFFF, Totals.x >> 16, Totals.y & 0xFFFF, Totals.y >> 16));
}

// One thread per model and level sums the trees of the model's sets in that level, in the sets' order, so each set knows where its trees
// start and the model knows its trees.
[numthreads(64, 1, 1)]
void StartLevels(uint Id : SV_DispatchThreadID)
{
    if (Id >= ModelCount * 4)
        return;

    ModelEntry Model = Models[Id / 4];
    uint DrawLevel = Id % 4;
    uint Placed = 0;
    for (uint S = 0; S < Model.SetCount; S++)
    {
        uint Address = ((Model.FirstSet + S) * 4 + DrawLevel) * 4;
        uint SetTrees = SetLevels.Load(Address);
        SetLevels.Store(Address, Placed);
        Placed += SetTrees;
    }

    Counters.Store(Id * 4, Placed);
}

// One group per tree set sorts the set's trees again and writes each visible tree to its place in its model's level. Every level keeps
// the planted order and the sets' order, so a frame draws the same trees in the same order as the frame before.
[numthreads(1024, 1, 1)]
void PublishLevels(uint Id : SV_GroupIndex, uint3 Group : SV_GroupID)
{
    SetEntry Set = Sets[Group.x];
    uint Tree;
    float Arriving;
    uint2 Before;
    uint2 Totals;
    uint Bin = SortTree(Set, Id, Tree, Arriving, Before, Totals);
    if (Bin == 4)
        return;

    ModelEntry Model = Models[Set.Model];
    uint4 SetStart = SetLevels.Load4(Group.x * 16);
    uint4 BeforeLevels = uint4(Before.x & 0xFFFF, Before.x >> 16, Before.y & 0xFFFF, Before.y >> 16);
    Publish(Model.VisibleStart + Model.Capacity * Bin + SetStart[Bin] + BeforeLevels[Bin], Tree, Set.Offset.xyz, 0);
    if (Arriving > 0)
        Publish(Model.VisibleStart + Model.Capacity * 3 + SetStart[3] + BeforeLevels[3], Tree, Set.Offset.xyz, Arriving);
}
