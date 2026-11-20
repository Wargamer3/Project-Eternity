#pragma pack_matrix(row_major)

struct Emitter
{
    float4 Place;
    float4 Color;
};

cbuffer Frame : register(b0)
{
    float4x4 InverseView;
    float3 Origin;
    float Voxel;
    float3 SkyColor;
    float Strength;
    uint EmitterCount;
    uint Width;
    uint Height;
    uint Resolution;
    float2 DepthSize;
    float Tan;
    float Aspect;
    float Near;
    float Far;
    float HasScene;
    float Pad0;
    float2 SceneSize;
    float2 Pad1;
};

#if defined(CLEAR) || defined(SPLAT)
RWByteAddressBuffer Grid : register(u0);
#endif

#if defined(SPLAT)
StructuredBuffer<Emitter> Emitters : register(t0);
#endif

#if defined(GATHER)
Texture2D<float4> DepthMap : register(t0);
ByteAddressBuffer Grid : register(t1);
Texture2D<float4> SceneMap : register(t2);
RWTexture2D<float4> Light : register(u0);
#endif

uint CellOf(int3 Cell)
{
    return (uint)(Cell.x + (int)Resolution * (Cell.y + (int)Resolution * Cell.z));
}

#if defined(CLEAR)
[numthreads(64, 1, 1)]
void Clear(uint Id : SV_DispatchThreadID)
{
    uint Voxels = 64u * 64u * 64u;
    if (Id >= Voxels)
        return;

    uint Base = Id * 16;
    Grid.Store(Base, 0);
    Grid.Store(Base + 4, 0);
    Grid.Store(Base + 8, 0);
    Grid.Store(Base + 12, 0);
}
#endif

#if defined(SPLAT)
[numthreads(64, 1, 1)]
void Splat(uint Id : SV_DispatchThreadID)
{
    if (Id >= EmitterCount)
        return;

    Emitter Item = Emitters[Id];
    int Reach = (int)clamp(round(Item.Place.w / max(Voxel, 0.001)), 1, 3);
    int3 Center = (int3)floor((Item.Place.xyz - Origin) / Voxel);
    for (int Z = -Reach; Z <= Reach; Z++)
    {
        for (int Y = -Reach; Y <= Reach; Y++)
        {
            for (int X = -Reach; X <= Reach; X++)
            {
                int3 Cell = Center + int3(X, Y, Z);
                if (any(Cell < 0) || any(Cell >= (int)Resolution))
                    continue;

                float Fall = 1.0 - length(float3(X, Y, Z)) / (Reach + 0.35);
                if (Fall <= 0.0)
                    continue;

                uint Base = CellOf(Cell) * 16;
                uint Red = (uint)(saturate(Item.Color.r) * Fall * 64.0);
                uint Green = (uint)(saturate(Item.Color.g) * Fall * 64.0);
                uint Blue = (uint)(saturate(Item.Color.b) * Fall * 64.0);
                uint Cover = (uint)max(Fall * 64.0, 1.0);
                if (Red > 0)
                    Grid.InterlockedAdd(Base, Red);
                if (Green > 0)
                    Grid.InterlockedAdd(Base + 4, Green);
                if (Blue > 0)
                    Grid.InterlockedAdd(Base + 8, Blue);
                Grid.InterlockedAdd(Base + 12, Cover);
            }
        }
    }
}
#endif

#if defined(GATHER)
float3 WorldAt(float2 Uv, float DeviceZ)
{
    float Eye = (Near * Far) / max(Far - DeviceZ * (Far - Near), 0.001);
    float2 Ndc = float2(Uv.x * 2.0 - 1.0, 1.0 - Uv.y * 2.0);
    float3 ViewPos = float3(Ndc.x * Eye * Tan * Aspect, Ndc.y * Eye * Tan, -Eye);
    return mul(float4(ViewPos, 1), InverseView).xyz;
}

float4 SampleGrid(float3 World)
{
    int3 Cell = (int3)floor((World - Origin) / Voxel);
    if (any(Cell < 0) || any(Cell >= (int)Resolution))
        return 0;

    uint Base = CellOf(Cell) * 16;
    float Cover = Grid.Load(Base + 12);
    if (Cover < 1.0)
        return 0;

    float3 Sum = float3(Grid.Load(Base), Grid.Load(Base + 4), Grid.Load(Base + 8));
    return float4(Sum / Cover, saturate(Cover / 160.0));
}

float3 Bounce(float3 World, float3 Normal)
{
    float3 Up = abs(Normal.y) < 0.85 ? float3(0, 1, 0) : float3(1, 0, 0);
    float3 Tangent = normalize(cross(Up, Normal));
    float3 Bitangent = cross(Normal, Tangent);
    float3 Dirs[5] = {
        Normal,
        normalize(Normal + Tangent),
        normalize(Normal - Tangent),
        normalize(Normal + Bitangent),
        normalize(Normal - Bitangent)
    };

    float3 Acc = 0;
    [unroll]
    for (int Cone = 0; Cone < 5; Cone++)
    {
        float Transmit = 1.0;
        float Dist = Voxel * 1.35;
        [unroll]
        for (int Step = 0; Step < 6; Step++)
        {
            float4 Tap = SampleGrid(World + Normal * (Voxel * 0.75) + Dirs[Cone] * Dist);
            float Take = Tap.a * Transmit;
            Acc += Tap.rgb * Take;
            Transmit *= 1.0 - Tap.a;
            Dist += Voxel * (1.15 + Step * 0.45);
        }
    }

    return min(Acc * 0.08, 0.05);
}

[numthreads(8, 8, 1)]
void Gather(uint3 Id : SV_DispatchThreadID)
{
    if (Id.x >= Width || Id.y >= Height)
        return;

    int2 Pixel = int2(Id.xy);
    float DeviceZ = DepthMap.Load(int3(Pixel, 0)).x;
    if (!(DeviceZ >= 0.01))
    {
        Light[Pixel] = 0;
        return;
    }

    float2 Uv = (float2(Pixel) + 0.5) / float2(Width, Height);
    float3 World = WorldAt(Uv, DeviceZ);
    int2 StepX = int2(min(Pixel.x + 1, (int)Width - 1), Pixel.y);
    int2 StepY = int2(Pixel.x, min(Pixel.y + 1, (int)Height - 1));
    float2 Texel = 1.0 / float2(Width, Height);
    float NeighDepthX = DepthMap.Load(int3(StepX, 0)).x;
    float NeighDepthY = DepthMap.Load(int3(StepY, 0)).x;
    float Edge = max(abs(NeighDepthX - DeviceZ), abs(NeighDepthY - DeviceZ));
    if (!(Edge <= max(0.004, DeviceZ * 0.08)))
    {
        Light[Pixel] = 0;
        return;
    }

    float3 NeighX = WorldAt(Uv + float2(Texel.x, 0), NeighDepthX);
    float3 NeighY = WorldAt(Uv + float2(0, Texel.y), NeighDepthY);
    float3 Normal = cross(NeighX - World, NeighY - World);
    float Span = dot(Normal, Normal);
    if (!(Span > 0.0))
    {
        Light[Pixel] = 0;
        return;
    }

    Normal *= rsqrt(Span);
    float3 Eye = mul(float4(0, 0, 0, 1), InverseView).xyz;
    if (dot(Normal, Eye - World) < 0)
        Normal = -Normal;

    float3 Indirect = Bounce(World, Normal) * Strength;
    if (any(Indirect != Indirect))
    {
        Indirect = 0;
    }

    float Dark = 1.0;
    if (HasScene > 0.5)
    {
        int2 ScenePixel = int2(saturate(Uv) * SceneSize);
        float3 Scene = SceneMap.Load(int3(ScenePixel, 0)).rgb;
        Dark = saturate(1.05 - dot(Scene, float3(0.25, 0.5, 0.25)));
        Indirect *= Dark;
    }

    Light[Pixel] = float4(Indirect, 1);
}
#endif
