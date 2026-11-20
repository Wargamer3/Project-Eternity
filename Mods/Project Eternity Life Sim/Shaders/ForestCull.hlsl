struct Cluster
{
    float3 Center;
    float Radius;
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

cbuffer Cull : register(b0)
{
    float4 Planes[6];
    float4 Sphere;
    uint ClusterCount;
    uint PartCount;
    uint Capacity;
    uint PadB;
    float4 EyeScale;
};

StructuredBuffer<Cluster> Clusters : register(t0);
StructuredBuffer<Instance> Source : register(t1);
StructuredBuffer<float> Radii : register(t2);
RWStructuredBuffer<Instance> Visible : register(u0);
RWByteAddressBuffer Args : register(u1);
RWStructuredBuffer<uint> Bins : register(u2);

bool Inside(float3 Center, float Radius)
{
    [unroll]
    for (int i = 0; i < 6; i++)
    {
        if (dot(Planes[i].xyz, Center) + Planes[i].w > Radius)
            return false;
    }

    if (Sphere.w > 0)
    {
        float2 Flat = Center.xz - Sphere.xy;
        float Reach = Sphere.z + Radius;
        if (dot(Flat, Flat) > Reach * Reach)
            return false;
    }

    return true;
}

void Keep(uint Index)
{
    float Radius = Radii[Index];
    float3 Center = Source[Index].Row3.xyz;
    float Dist = length(Center - EyeScale.xyz);
    float Pixels = Radius * EyeScale.w / max(Dist, 1.0);
    uint Bin = 3;
    if (EyeScale.w < 1.0 || Pixels >= 64.0)
        Bin = 0;
    else if (Pixels >= 14.0)
        Bin = 1;
    else if (Pixels >= 2.0)
        Bin = 2;
    if (Bin == 3)
        return;

    uint Slot;
    InterlockedAdd(Bins[Bin], 1, Slot);
    if (Slot < Capacity)
        Visible[Bin * Capacity + Slot] = Source[Index];
}

[numthreads(64, 1, 1)]
void Cull(uint Id : SV_DispatchThreadID)
{
    if (Id >= ClusterCount)
        return;

    Cluster Item = Clusters[Id];
    if (Item.Count == 0 || !Inside(Item.Center, Item.Radius))
        return;

    for (uint i = 0; i < Item.Count; i++)
        Keep(Item.Start + i);
}

[numthreads(1, 1, 1)]
void Publish(uint Id : SV_DispatchThreadID)
{
    [unroll]
    for (uint Lod = 0; Lod < 3; Lod++)
    {
        uint Count = Bins[Lod];
        for (uint Part = 0; Part < PartCount; Part++)
            Args.Store((Part * 3 + Lod) * 20 + 4, Count);
    }
}
