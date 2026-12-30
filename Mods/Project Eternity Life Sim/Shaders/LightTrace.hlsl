// The traced light bakes, Quality and Ultra: rays marched through a fine grid of cells built from the real models.
// Each kernel is compiled on its own:
// fxc /T cs_5_0 /E BuildGrid /D GRID /Fo LightTraceGrid.cso LightTrace.hlsl
// fxc /T cs_5_0 /E LightDirect /D DIRECT /Fo LightTraceDirect.cso LightTrace.hlsl
// fxc /T cs_5_0 /E LightBounce /D BOUNCE /Fo LightTraceBounce.cso LightTrace.hlsl
// fxc /T cs_5_0 /E GatherVolume /D GATHER /Fo LightTraceGather.cso LightTrace.hlsl
// Grid fills the cells from three stacks of slices drawn along X, Y, and Z. Direct lights each surface cell from the lamps, with soft
// shadows from points spread over each bulb, from the sky, and from the sun at four hours of the day. Bounce adds the light the other
// surfaces send back, once per pass. Gather fills the light volume the game reads: lamp light in rgb, the sky share in alpha, in Aim the
// strength-weighted direction toward the incoming light, in Sun the light the sun bounces in at each of the four hours, and in SkyReturned the share of the
// sky's light that comes back from the walls.
// Surface cells carry radiosity: albedo times the light reaching them, in rgb for lamps and alpha for the sky, and per hour for the sun.
// The sun's own direct light is not baked: the game draws it with its shadow maps.
// Cells and voxels are ordered (Y * DepthCount + Z) * WidthCount + X. Every dispatch handles Count items from Start.
// Lamps holds two float4 per lamp: its bulb with the reach in w, then its color times its intensity.

cbuffer Trace : register(b0)
{
    float3 GridOrigin;
    float CellSize;
    uint GridX;
    uint GridY;
    uint GridZ;
    uint Start;
    float3 VolumeOrigin;
    float VolumeStep;
    uint SizeX;
    uint SizeY;
    uint SizeZ;
    uint LampCount;
    uint ColumnsX;
    uint ColumnsY;
    uint ColumnsZ;
    uint Seed;
    float LampRadius;
    // What a ray leaving the grid brings back: the sky above the horizon, the ground below it. Both are 0 underground,
    // where the volume then keeps the full sky share, as the fast bake does, and the sun never reaches.
    float GroundShare;
    uint Count;
    float SkyShare;
    uint BulbSamples;
    uint SurfaceRays;
    uint GatherRays;
    // 1 when the volume also takes the light that comes straight from the lamps. Without it, the game draws that light itself, with its shadows.
    float StraightLight;
    // Toward the sun at each baked hour.
    float4 SunDirection[4];
};

static const float Pi = 3.14159265;
static const float FarAway = 1000000.0;

#if defined(GRID)
Texture2D<float4> SlicesX : register(t0);
Texture2D<float4> SlicesY : register(t1);
Texture2D<float4> SlicesZ : register(t2);
RWStructuredBuffer<float4> Cells : register(u0);
#else
StructuredBuffer<float4> Cells : register(t3);
StructuredBuffer<float4> Lamps : register(t4);
#endif

#if defined(DIRECT)
RWStructuredBuffer<float4> Direct : register(u0);
RWStructuredBuffer<float4> DirectSun : register(u1);
#endif

#if defined(BOUNCE)
StructuredBuffer<float4> Direct : register(t5);
StructuredBuffer<float4> Previous : register(t6);
StructuredBuffer<float4> DirectSun : register(t7);
StructuredBuffer<float4> PreviousSun : register(t8);
RWStructuredBuffer<float4> Next : register(u0);
RWStructuredBuffer<float4> NextSun : register(u1);
#endif

#if defined(GATHER)
StructuredBuffer<float4> Radiosity : register(t6);
StructuredBuffer<float4> SunRadiosity : register(t8);
RWStructuredBuffer<float4> Light : register(u0);
RWStructuredBuffer<float4> Aim : register(u1);
RWStructuredBuffer<float4> Sun : register(u2);
RWStructuredBuffer<float> SkyReturned : register(u3);
#endif

uint Hash(uint Value)
{
    Value ^= Value >> 16;
    Value *= 0x7feb352d;
    Value ^= Value >> 15;
    Value *= 0x846ca68b;
    Value ^= Value >> 16;
    return Value;
}

float Random(inout uint State)
{
    State = Hash(State);
    return (State & 0xFFFFFF) / 16777216.0;
}

float3 SphereDirection(float U, float V)
{
    float Y = 1.0 - 2.0 * U;
    float Spread = sqrt(max(0.0, 1.0 - Y * Y));
    float Turn = 2.0 * Pi * V;
    return float3(Spread * cos(Turn), Y, Spread * sin(Turn));
}

// Cosine-weighted around Normal, so each ray counts the same toward the light a surface receives.
float3 CosineDirection(float3 Normal, float U, float V)
{
    float Spread = sqrt(U);
    float Turn = 2.0 * Pi * V;
    float3 Side = abs(Normal.y) < 0.99 ? normalize(cross(float3(0, 1, 0), Normal)) : float3(1, 0, 0);
    float3 Other = cross(Normal, Side);
    return normalize(Side * Spread * cos(Turn) + Other * Spread * sin(Turn) + Normal * sqrt(max(0.0, 1.0 - U)));
}

float Luminance(float3 Color)
{
    return dot(Color, float3(0.299, 0.587, 0.114));
}

bool InGrid(int3 Cell)
{
    return all(Cell >= 0) && Cell.x < (int)GridX && Cell.y < (int)GridY && Cell.z < (int)GridZ;
}

uint CellIndex(int3 Cell)
{
    return (Cell.y * GridZ + Cell.z) * GridX + Cell.x;
}

int3 CellAt(float3 Position)
{
    return (int3)floor((Position - GridOrigin) / CellSize);
}

int3 CellOfIndex(uint Index)
{
    return int3(Index % GridX, Index / (GridX * GridZ), (Index / GridX) % GridZ);
}

#if !defined(GRID)
bool IsFilled(int3 Cell)
{
    return InGrid(Cell) && Cells[CellIndex(Cell)].a > 0.5;
}

// 0 when the ray runs its length, 1 when it meets a filled cell, 2 when it leaves the grid.
uint March(float3 From, float3 Direction, float Length, out int3 Hit)
{
    Hit = int3(0, 0, 0);
    float Advance = CellSize * 0.5;
    [loop]
    for (float Along = Advance; Along < Length; Along += Advance)
    {
        int3 Cell = CellAt(From + Direction * Along);
        if (!InGrid(Cell))
        {
            return 2;
        }

        if (Cells[CellIndex(Cell)].a > 0.5)
        {
            Hit = Cell;
            return 1;
        }
    }

    return 0;
}

// How many open cells follow along Step, up to OpenReach.
static const int OpenReach = 4;

float OpenRun(int3 Cell, int3 Step)
{
    float Run = 0;
    [unroll]
    for (int R = 1; R <= OpenReach; R++)
    {
        if (IsFilled(Cell + Step * R))
        {
            return Run;
        }

        Run += 1.0;
    }

    return Run;
}

// Points from a filled cell toward the air. The slices only mark the faces of a model, so a thick wall is a shell with a narrow gap
// inside; the side whose open run reaches farther is the air. Zero for a cell buried inside a solid.
float3 OpenSide(int3 Cell)
{
    float3 Side = 0;
    Side.x = OpenRun(Cell, int3(1, 0, 0)) - OpenRun(Cell, int3(-1, 0, 0));
    Side.y = OpenRun(Cell, int3(0, 1, 0)) - OpenRun(Cell, int3(0, -1, 0));
    Side.z = OpenRun(Cell, int3(0, 0, 1)) - OpenRun(Cell, int3(0, 0, -1));
    if (dot(Side, Side) > 0.5)
    {
        return Side;
    }

    // Air as far as the run reaches on both sides of one axis: a thin wall between two rooms. Its first open side gets the light.
    if (!IsFilled(Cell + int3(1, 0, 0)))
    {
        return float3(1, 0, 0);
    }

    if (!IsFilled(Cell + int3(0, 1, 0)))
    {
        return float3(0, 1, 0);
    }

    if (!IsFilled(Cell + int3(0, 0, 1)))
    {
        return float3(0, 0, 1);
    }

    return 0;
}

// The light a point receives from every lamp, with each bulb seen as a small sphere for soft shadows.
// Facing is the surface normal, or zero for a point in the air that takes light from all sides.
float3 LampLight(float3 From, float3 Facing, inout uint State, inout float4 Toward)
{
    float3 Gathered = 0;
    [loop]
    for (uint L = 0; L < LampCount; L++)
    {
        float4 Lamp = Lamps[L * 2];
        float3 LampColor = Lamps[L * 2 + 1].rgb;
        float3 ToLamp = Lamp.xyz - From;
        float Distance2 = dot(ToLamp, ToLamp);
        float Fall = saturate(1.0 - Distance2 / (Lamp.w * Lamp.w));
        if (Fall <= 0.0)
        {
            continue;
        }

        Fall *= Fall;
        float3 Center = ToLamp * rsqrt(max(Distance2, 0.0001));
        float Facing2 = dot(Facing, Facing);
        float Seen = 0;
        [loop]
        for (uint S = 0; S < BulbSamples; S++)
        {
            float3 Point = Lamp.xyz + SphereDirection(Random(State), Random(State)) * LampRadius;
            float3 ToPoint = Point - From;
            float Length = length(ToPoint);
            float3 Direction = ToPoint / max(Length, 0.0001);
            float Cosine = 1.0;
            if (Facing2 > 0.0)
            {
                Cosine = dot(Facing, Direction);
            }

            int3 Hit;
            if (Cosine > 0.0 && March(From, Direction, Length - LampRadius, Hit) != 1)
            {
                Seen += Cosine;
            }
        }

        Seen /= BulbSamples;
        Gathered += LampColor * Fall * Seen;
        Toward += float4(Center, 1.0) * Luminance(LampColor) * Fall * Seen;
    }

    return Gathered;
}
#endif

#if defined(GRID)
[numthreads(64, 1, 1)]
void BuildGrid(uint Thread : SV_DispatchThreadID)
{
    uint Id = Start + Thread;
    if (Thread >= Count)
    {
        return;
    }

    int3 Cell = CellOfIndex(Id);
    float4 AlongX = SlicesX.Load(int3((Cell.x % ColumnsX) * GridZ + Cell.z, (Cell.x / ColumnsX) * GridY + Cell.y, 0));
    float4 AlongY = SlicesY.Load(int3((Cell.y % ColumnsY) * GridX + Cell.x, (Cell.y / ColumnsY) * GridZ + Cell.z, 0));
    float4 AlongZ = SlicesZ.Load(int3((Cell.z % ColumnsZ) * GridX + Cell.x, (Cell.z / ColumnsZ) * GridY + Cell.y, 0));
    float Covered = step(0.5, AlongX.a) + step(0.5, AlongY.a) + step(0.5, AlongZ.a);
    if (Covered < 0.5)
    {
        Cells[Id] = 0;
        return;
    }

    float3 Albedo = AlongX.rgb * step(0.5, AlongX.a) + AlongY.rgb * step(0.5, AlongY.a) + AlongZ.rgb * step(0.5, AlongZ.a);
    Cells[Id] = float4(Albedo / Covered, 1.0);
}
#endif

#if defined(DIRECT)
[numthreads(64, 1, 1)]
void LightDirect(uint Thread : SV_DispatchThreadID)
{
    uint Id = Start + Thread;
    if (Thread >= Count)
    {
        return;
    }

    float4 Here = Cells[Id];
    int3 Cell = CellOfIndex(Id);
    float3 Side = OpenSide(Cell);
    if (Here.a < 0.5 || dot(Side, Side) < 0.5)
    {
        Direct[Id] = 0;
        DirectSun[Id] = 0;
        return;
    }

    float3 Normal = normalize(Side);
    float3 From = GridOrigin + (Cell + 0.5) * CellSize + Normal * CellSize * 0.75;
    uint State = Hash(Id ^ Seed);
    float4 Toward = 0;
    float3 Lamp = LampLight(From, Normal, State, Toward);
    float Sky = 0;
    [loop]
    for (uint R = 0; R < SurfaceRays; R++)
    {
        float3 Direction = CosineDirection(Normal, Random(State), Random(State));
        int3 Hit;
        if (March(From, Direction, FarAway, Hit) == 2)
        {
            Sky += Direction.y > 0.0 ? SkyShare : GroundShare;
        }
    }

    float4 SunLit = 0;
    [unroll]
    for (uint K = 0; K < 4; K++)
    {
        float3 SunToward = SunDirection[K].xyz;
        float Cosine = dot(Normal, SunToward);
        int3 Hit;
        if (SkyShare > 0.0 && Cosine > 0.0 && March(From, SunToward, FarAway, Hit) == 2)
        {
            SunLit[K] = Cosine;
        }
    }

    float Reflect = Luminance(Here.rgb);
    Direct[Id] = float4(Here.rgb * Lamp, Reflect * Sky / SurfaceRays);
    DirectSun[Id] = SunLit * Reflect;
}
#endif

#if defined(BOUNCE)
[numthreads(64, 1, 1)]
void LightBounce(uint Thread : SV_DispatchThreadID)
{
    uint Id = Start + Thread;
    if (Thread >= Count)
    {
        return;
    }

    float4 Here = Cells[Id];
    int3 Cell = CellOfIndex(Id);
    float3 Side = OpenSide(Cell);
    if (Here.a < 0.5 || dot(Side, Side) < 0.5)
    {
        Next[Id] = 0;
        NextSun[Id] = 0;
        return;
    }

    float3 Normal = normalize(Side);
    float3 From = GridOrigin + (Cell + 0.5) * CellSize + Normal * CellSize * 0.75;
    uint State = Hash(Id ^ Seed ^ 0x9e3779b9);
    float4 Returned = 0;
    float4 ReturnedSun = 0;
    [loop]
    for (uint R = 0; R < SurfaceRays; R++)
    {
        float3 Direction = CosineDirection(Normal, Random(State), Random(State));
        int3 Hit;
        if (March(From, Direction, FarAway, Hit) == 1)
        {
            uint HitIndex = CellIndex(Hit);
            Returned += Previous[HitIndex];
            ReturnedSun += PreviousSun[HitIndex];
        }
    }

    float Reflect = Luminance(Here.rgb);
    Next[Id] = Direct[Id] + float4(Here.rgb * Returned.rgb, Reflect * Returned.a) / SurfaceRays;
    NextSun[Id] = DirectSun[Id] + Reflect * ReturnedSun / SurfaceRays;
}
#endif

#if defined(GATHER)
[numthreads(64, 1, 1)]
void GatherVolume(uint Thread : SV_DispatchThreadID)
{
    uint Id = Start + Thread;
    if (Thread >= Count)
    {
        return;
    }

    uint X = Id % SizeX;
    uint Z = (Id / SizeX) % SizeZ;
    uint Y = Id / (SizeX * SizeZ);
    float3 Position = VolumeOrigin + (float3(X, Y, Z) + 0.5) * VolumeStep;
    // A voxel buried in a solid, like the relief of a floor tile or the face of a wall, takes the light where it leaves the solid
    // by the shortest way, upward first among equal ways, up to one voxel away. Filtering next to a surface then never blends in a
    // dark voxel, and a voxel at the inner face of a thin wall stays in the room instead of crossing the wall to the outside.
    if (IsFilled(CellAt(Position)))
    {
        float3 ArrayOut[6] = { float3(0, 1, 0), float3(1, 0, 0), float3(-1, 0, 0), float3(0, 0, 1), float3(0, 0, -1), float3(0, -1, 0) };
        float ShortestExit = VolumeStep * 2.0;
        float3 ExitPosition = Position;
        [unroll]
        for (uint O = 0; O < 6; O++)
        {
            [loop]
            for (float Along = CellSize * 0.5; Along <= VolumeStep && Along < ShortestExit; Along += CellSize * 0.5)
            {
                if (!IsFilled(CellAt(Position + ArrayOut[O] * Along)))
                {
                    ShortestExit = Along;
                    ExitPosition = Position + ArrayOut[O] * Along;
                }
            }
        }

        bool Freed = ShortestExit <= VolumeStep;
        Position = ExitPosition;
        if (!Freed)
        {
            Light[Id] = 0;
            Aim[Id] = 0;
            Sun[Id] = 0;
            SkyReturned[Id] = 0;
            return;
        }
    }

    uint State = Hash(Id * 7919 ^ Seed);
    float4 Toward = 0;
    float3 Gathered = 0;
    if (StraightLight > 0.5)
    {
        Gathered = LampLight(Position, float3(0, 0, 0), State, Toward);
    }

    float3 Returned = 0;
    float4 ReturnedSun = 0;
    float SkyLight = 0;
    float SkyWeight = 0;
    float SkyFromWalls = 0;
    [loop]
    for (uint R = 0; R < GatherRays; R++)
    {
        float3 Direction = SphereDirection(Random(State), Random(State));
        int3 Hit;
        uint Ending = March(Position, Direction, FarAway, Hit);
        float4 Arriving = 0;
        if (Ending == 1)
        {
            uint HitIndex = CellIndex(Hit);
            Arriving = Radiosity[HitIndex];
            ReturnedSun += SunRadiosity[HitIndex];
        }
        else if (Direction.y > 0.0)
        {
            Arriving.a = SkyShare;
        }

        Returned += Arriving.rgb;
        Toward += float4(Direction, 1.0) * Luminance(Arriving.rgb) / GatherRays;
        if (Direction.y > 0.0)
        {
            SkyLight += Arriving.a * Direction.y;
            SkyWeight += Direction.y;
            if (Ending == 1)
            {
                SkyFromWalls += Arriving.a * Direction.y;
            }
        }
    }

    float Sky = 1.0;
    if (SkyWeight > 0.0 && SkyShare > 0.0)
    {
        Sky = SkyLight / SkyWeight;
    }

    Light[Id] = float4(Gathered + Returned / GatherRays, Sky);
    Aim[Id] = Toward;
    Sun[Id] = ReturnedSun / GatherRays;
    SkyReturned[Id] = SkyLight > 0.0 ? SkyFromWalls / SkyLight : 0.0;
}
#endif
