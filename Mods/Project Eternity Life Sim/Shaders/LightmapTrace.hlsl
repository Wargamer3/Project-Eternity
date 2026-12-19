// The Max light bake: a path tracer that fills the lightmap texels of a structure's models, walking a bounding volume hierarchy of
// their triangles. Each kernel is compiled on its own:
// fxc /T cs_5_0 /E TraceTexels /D TRACE /Fo LightmapTrace.cso LightmapTrace.hlsl
// fxc /T cs_5_0 /E DenoiseTexels /D DENOISE /Fo LightmapDenoise.cso LightmapTrace.hlsl
// fxc /T cs_5_0 /E DilateTexels /D DILATE /Fo LightmapDilate.cso LightmapTrace.hlsl
// Trace adds PathsPerTexel paths to Count texels of the texel list from Start. Each path starts with the lamps' light on the texel, with
// soft shadows from a point on each bulb, then bounces around the scene in cosine-weighted directions. Every bounce adds the lamps' light
// on the surface it hits, and the sun's light at the four baked hours; the sun's own light on the texel stays real time. A path that
// leaves the scene adds the sky. Light sums the lamp light in rgb and the sky share in alpha, Sun the sun's bounce at each hour, and
// Buried counts the paths whose first ray hit the back of a surface, which marks a texel hidden inside a model. The sky share and the
// sun's bounce are luminances; Tint sums the red and blue of the sky's light in xy and of the sun's bounce over the four hours in zw,
// so the surfaces a path met color the light it brings, and the green follows from the luminance.
// A triangle with a cover below 1, such as a leaf card, stops only that share of the rays that reach it; which rays pass is drawn from
// the ray's own key, so a ray decides the same way for a triangle each time it meets it. Such a triangle has no back.
// A fixture's triangle, from a candle or a lamp, lets the rays toward the lamps through, so a sconce or a shade never hides its own flame.
// It stops the other rays as any surface does.
// Denoise runs à-trous passes over the atlas that only blend texels of the same surface. Dilate fills the empty texels next to the
// charts, so filtering at a chart's edge never reads black.
// Lamps holds two float4 per lamp: its bulb with the reach in w, then its color times its intensity.

cbuffer Lightmap : register(b0)
{
    uint AtlasSize;
    uint Start;
    uint Count;
    uint Seed;
    uint LampCount;
    uint MaxBounces;
    float RayBias;
    float LampRadius;
    // What the first denoise pass multiplies the sums by, the inverse of the path count. 1 for the later passes.
    float SampleScale;
    uint Step;
    // The world size of a texel.
    float TexelWorld;
    uint PathsPerTexel;
    // The inverse of the path count, for Buried.
    float BuriedScale;
    float3 Pad0;
    // Toward the sun at each baked hour.
    float4 SunDirection[4];
};

static const float Pi = 3.14159265;
static const float FarAway = 1000000.0;
static const uint StackSize = 32;

struct Node
{
    float3 Min;
    uint First;
    float3 Max;
    uint Count;
};

struct Triangle
{
    float4 CornerAndAxis;
    float4 EdgeBAndScale;
    float4 EdgeCAndOffsetU;
    float4 OffsetV;
};

Texture2D<float4> TexelPosition : register(t0);
Texture2D<float4> TexelFace : register(t1);
Texture2D<float4> TexelNormal : register(t2);

#if defined(TRACE)
Texture2D<float4> TexelAlbedo : register(t3);
StructuredBuffer<Node> Nodes : register(t4);
StructuredBuffer<Triangle> Triangles : register(t5);
StructuredBuffer<float4> Lamps : register(t6);
StructuredBuffer<uint> Texels : register(t7);
RWStructuredBuffer<float4> Light : register(u0);
RWStructuredBuffer<float4> Sun : register(u1);
RWStructuredBuffer<float> Buried : register(u2);
RWStructuredBuffer<float4> Tint : register(u3);
#else
StructuredBuffer<float4> SourceLight : register(t8);
StructuredBuffer<float4> SourceSun : register(t9);
StructuredBuffer<float> Buried : register(t10);
StructuredBuffer<float4> SourceTint : register(t11);
RWStructuredBuffer<float4> Light : register(u0);
RWStructuredBuffer<float4> Sun : register(u1);
RWStructuredBuffer<float4> Tint : register(u2);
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

float Luminance(float3 Color)
{
    return dot(Color, float3(0.299, 0.587, 0.114));
}

// A texel with a surface that is not hidden inside a model.
bool IsSurface(int2 Cell)
{
    if (any(Cell < 0) || any(Cell >= (int)AtlasSize))
    {
        return false;
    }

    if (TexelPosition.Load(int3(Cell, 0)).w < 0.5)
    {
        return false;
    }

    return Buried[Cell.y * AtlasSize + Cell.x] * BuriedScale < 0.5;
}

#if defined(TRACE)
float3 SphereDirection(float U, float V)
{
    float Y = 1.0 - 2.0 * U;
    float Spread = sqrt(max(0.0, 1.0 - Y * Y));
    float Turn = 2.0 * Pi * V;
    return float3(Spread * cos(Turn), Y, Spread * sin(Turn));
}

float3 CosineDirection(float3 Normal, float U, float V)
{
    float Spread = sqrt(U);
    float Turn = 2.0 * Pi * V;
    float3 Side = abs(Normal.y) < 0.99 ? normalize(cross(float3(0, 1, 0), Normal)) : float3(1, 0, 0);
    float3 Other = cross(Normal, Side);
    return normalize(Side * Spread * cos(Turn) + Other * Spread * sin(Turn) + Normal * sqrt(max(0.0, 1.0 - U)));
}

// The distance at which the ray enters the box, or more than Limit when it misses the box before Limit.
float BoxDistance(float3 Low, float3 High, float3 From, float3 Inverse, float Limit)
{
    float3 Entry = (Low - From) * Inverse;
    float3 Exit = (High - From) * Inverse;
    float3 Near = min(Entry, Exit);
    float3 Far = max(Entry, Exit);
    float Enter = max(max(Near.x, Near.y), max(Near.z, 0.0));
    float Leave = min(min(Far.x, Far.y), min(Far.z, Limit));
    if (Enter > Leave)
    {
        return Limit + 1.0;
    }

    return Enter;
}

// Möller–Trumbore. A negative distance for a miss.
float TriangleDistance(Triangle Tri, float3 From, float3 Direction)
{
    float3 EdgeB = Tri.EdgeBAndScale.xyz;
    float3 EdgeC = Tri.EdgeCAndOffsetU.xyz;
    float3 Across = cross(Direction, EdgeC);
    float Determinant = dot(EdgeB, Across);
    if (Determinant == 0.0)
    {
        return -1.0;
    }

    float Inverse = 1.0 / Determinant;
    float3 Offset = From - Tri.CornerAndAxis.xyz;
    float U = dot(Offset, Across) * Inverse;
    if (U < 0.0 || U > 1.0)
    {
        return -1.0;
    }

    float3 Up = cross(Offset, EdgeB);
    float V = dot(Direction, Up) * Inverse;
    if (V < 0.0 || U + V > 1.0)
    {
        return -1.0;
    }

    return dot(EdgeC, Up) * Inverse;
}

// Whether the triangle stops the ray with this key. LampRay marks a ray toward a lamp, which fixtures let through.
bool Stops(Triangle Tri, uint T, uint RayKey, bool LampRay)
{
    if (LampRay && Tri.OffsetV.z > 0.5)
    {
        return false;
    }

    float Cover = Tri.OffsetV.y;
    if (Cover >= 1.0)
    {
        return true;
    }

    return (Hash(T * 0x9E3779B9 ^ RayKey) & 0xFFFF) < (uint)(Cover * 65536.0);
}

// The nearest hit closer than Limit, as its distance, or Limit when nothing is hit. With Any set, the first hit found ends the walk.
float Cast(float3 From, float3 Direction, float Limit, bool Any, bool LampRay, uint RayKey, out uint Hit)
{
    float3 Safe = Direction;
    Safe.x = abs(Safe.x) < 1e-8 ? 1e-8 : Safe.x;
    Safe.y = abs(Safe.y) < 1e-8 ? 1e-8 : Safe.y;
    Safe.z = abs(Safe.z) < 1e-8 ? 1e-8 : Safe.z;
    float3 Inverse = 1.0 / Safe;
    uint Stack[StackSize];
    uint Depth = 1;
    Stack[0] = 0;
    float Nearest = Limit;
    Hit = 0xFFFFFFFF;
    [loop]
    while (Depth > 0)
    {
        Depth--;
        Node Current = Nodes[Stack[Depth]];
        if (BoxDistance(Current.Min, Current.Max, From, Inverse, Nearest) > Nearest)
        {
            continue;
        }

        if (Current.Count > 0)
        {
            [loop]
            for (uint T = Current.First; T < Current.First + Current.Count; T++)
            {
                Triangle Tri = Triangles[T];
                float Distance = TriangleDistance(Tri, From, Direction);
                if (Distance > 0.0 && Distance < Nearest && Stops(Tri, T, RayKey, LampRay))
                {
                    Nearest = Distance;
                    Hit = T;
                    if (Any)
                    {
                        return Nearest;
                    }
                }
            }

            continue;
        }

        Node Left = Nodes[Current.First];
        Node Right = Nodes[Current.First + 1];
        float LeftDistance = BoxDistance(Left.Min, Left.Max, From, Inverse, Nearest);
        float RightDistance = BoxDistance(Right.Min, Right.Max, From, Inverse, Nearest);
        uint Near = Current.First;
        uint Far = Current.First + 1;
        float NearDistance = LeftDistance;
        float FarDistance = RightDistance;
        if (RightDistance < LeftDistance)
        {
            Near = Current.First + 1;
            Far = Current.First;
            NearDistance = RightDistance;
            FarDistance = LeftDistance;
        }

        // The nearer child goes on top, so it is walked first.
        if (FarDistance <= Nearest && Depth < StackSize)
        {
            Stack[Depth] = Far;
            Depth++;
        }

        if (NearDistance <= Nearest && Depth < StackSize)
        {
            Stack[Depth] = Near;
            Depth++;
        }
    }

    return Nearest;
}

bool IsBlocked(float3 From, float3 Direction, float Length, bool LampRay, inout uint State)
{
    uint Hit;
    State = Hash(State);
    return Cast(From, Direction, Length, true, LampRay, State, Hit) < Length;
}

float3 FaceNormal(Triangle Tri)
{
    return normalize(cross(Tri.EdgeBAndScale.xyz, Tri.EdgeCAndOffsetU.xyz));
}

// The albedo of the texel a point of a triangle falls on. A texel the rasterization missed counts as mid gray.
// A blocker, a triangle without a lightmap, has an axis of -1 and carries its own albedo where the chart would be.
float3 AlbedoAt(Triangle Tri, float3 Position)
{
    float Axis = Tri.CornerAndAxis.w;
    if (Axis < -0.5)
    {
        return float3(Tri.EdgeBAndScale.w, Tri.EdgeCAndOffsetU.w, Tri.OffsetV.x);
    }

    float2 Flat = Position.xy;
    if (Axis < 1.5)
    {
        Flat = Position.zy;
    }
    else if (Axis < 3.5)
    {
        Flat = Position.xz;
    }

    float2 Texel = Flat * Tri.EdgeBAndScale.w + float2(Tri.EdgeCAndOffsetU.w, Tri.OffsetV.x);
    int2 Cell = clamp((int2)floor(Texel), 0, (int)AtlasSize - 1);
    float4 Albedo = TexelAlbedo.Load(int3(Cell, 0));
    if (Albedo.a < 0.5)
    {
        return 0.5;
    }

    return Albedo.rgb;
}

// The lamps' light on a point, with one point on each bulb for its shadow. Many paths average the soft edge.
float3 LampLight(float3 From, float3 Normal, inout uint State)
{
    float3 Gathered = 0;
    [loop]
    for (uint L = 0; L < LampCount; L++)
    {
        float4 Lamp = Lamps[L * 2];
        float3 LampColor = Lamps[L * 2 + 1].rgb;
        float3 ToLamp = Lamp.xyz - From;
        float Fall = saturate(1.0 - dot(ToLamp, ToLamp) / (Lamp.w * Lamp.w));
        if (Fall <= 0.0)
        {
            continue;
        }

        float3 Point = Lamp.xyz + SphereDirection(Random(State), Random(State)) * LampRadius;
        float3 ToPoint = Point - From;
        float Length = length(ToPoint);
        float3 Direction = ToPoint / max(Length, 0.0001);
        float Cosine = dot(Normal, Direction);
        if (Cosine > 0.0 && !IsBlocked(From, Direction, max(Length - LampRadius, 0.0), true, State))
        {
            Gathered += LampColor * Fall * Fall * Cosine;
        }
    }

    return Gathered;
}

[numthreads(64, 1, 1)]
void TraceTexels(uint Thread : SV_DispatchThreadID)
{
    if (Thread >= Count)
    {
        return;
    }

    uint Texel = Texels[Start + Thread];
    int2 Cell = int2(Texel % AtlasSize, Texel / AtlasSize);
    float3 Position = TexelPosition.Load(int3(Cell, 0)).xyz;
    float3 Face = normalize(TexelFace.Load(int3(Cell, 0)).xyz);
    float3 Smooth = TexelNormal.Load(int3(Cell, 0)).xyz;
    float3 Shading = Face;
    if (dot(Smooth, Smooth) > 0.25 && dot(Smooth, Face) > 0.2)
    {
        Shading = normalize(Smooth);
    }

    uint State = Hash(Texel * 9781 ^ Hash(Seed + 0x632be5ab));
    float4 LightSum = 0;
    float4 SunSum = 0;
    float4 TintSum = 0;
    float BuriedSum = 0;
    [loop]
    for (uint P = 0; P < PathsPerTexel; P++)
    {
        float3 From = Position + Face * RayBias;
        float3 Normal = Shading;
        float3 Through = 1.0;
        LightSum.rgb += LampLight(From, Normal, State);
        [loop]
        for (uint Bounce = 0; Bounce < MaxBounces; Bounce++)
        {
            float3 Direction = CosineDirection(Normal, Random(State), Random(State));
            uint Hit;
            State = Hash(State);
            float Distance = Cast(From, Direction, FarAway, false, false, State, Hit);
            if (Hit == 0xFFFFFFFF)
            {
                LightSum.a += Luminance(Through);
                TintSum.xy += Through.rb;
                break;
            }

            Triangle Tri = Triangles[Hit];
            float3 HitNormal = FaceNormal(Tri);
            if (dot(HitNormal, Direction) > 0.0)
            {
                if (Bounce == 0 && Tri.OffsetV.y >= 1.0)
                {
                    BuriedSum += 1.0;
                }

                HitNormal = -HitNormal;
            }

            float3 HitPosition = From + Direction * Distance;
            Through *= AlbedoAt(Tri, HitPosition);
            From = HitPosition + HitNormal * RayBias;
            Normal = HitNormal;
            LightSum.rgb += Through * LampLight(From, Normal, State);
            float Reflect = Luminance(Through);
            [unroll]
            for (uint K = 0; K < 4; K++)
            {
                float3 SunToward = SunDirection[K].xyz;
                float Cosine = dot(Normal, SunToward);
                if (Cosine > 0.0 && SunToward.y > 0.0 && !IsBlocked(From, SunToward, FarAway, false, State))
                {
                    SunSum[K] += Reflect * Cosine;
                    TintSum.zw += Through.rb * Cosine;
                }
            }

            // Russian roulette past the second bounce keeps the long paths without tracing every one of them.
            if (Bounce >= 1)
            {
                float Keep = clamp(max(Through.r, max(Through.g, Through.b)), 0.05, 0.95);
                if (Random(State) > Keep)
                {
                    break;
                }

                Through /= Keep;
            }
        }
    }

    Light[Texel] += LightSum;
    Sun[Texel] += SunSum;
    Tint[Texel] += TintSum;
    Buried[Texel] += BuriedSum;
}
#endif

#if defined(DENOISE)
// One à-trous pass with a B3 spline, Step texels apart. Texels of another surface, by plane or by normal, and texels much brighter
// or darker than this one count less, so shadow edges and corners stay sharp.
[numthreads(8, 8, 1)]
void DenoiseTexels(uint2 Id : SV_DispatchThreadID)
{
    if (Id.x >= AtlasSize || Id.y >= AtlasSize)
    {
        return;
    }

    int2 Cell = int2(Id);
    uint Index = Id.y * AtlasSize + Id.x;
    if (!IsSurface(Cell))
    {
        Light[Index] = SourceLight[Index] * SampleScale;
        Sun[Index] = SourceSun[Index] * SampleScale;
        Tint[Index] = SourceTint[Index] * SampleScale;
        return;
    }

    float3 Position = TexelPosition.Load(int3(Cell, 0)).xyz;
    float3 Face = normalize(TexelFace.Load(int3(Cell, 0)).xyz);
    float4 CenterLight = SourceLight[Index] * SampleScale;
    float4 CenterSun = SourceSun[Index] * SampleScale;
    float CenterBright = Luminance(CenterLight.rgb) + CenterLight.a + dot(CenterSun, 0.25);
    float ArrayKernel[5] = { 1.0 / 16.0, 1.0 / 4.0, 3.0 / 8.0, 1.0 / 4.0, 1.0 / 16.0 };
    float4 LightSum = 0;
    float4 SunSum = 0;
    float4 TintSum = 0;
    float WeightSum = 0;
    [unroll]
    for (int Y = -2; Y <= 2; Y++)
    {
        [unroll]
        for (int X = -2; X <= 2; X++)
        {
            int2 Other = Cell + int2(X, Y) * (int)Step;
            if (!IsSurface(Other))
            {
                continue;
            }

            uint OtherIndex = Other.y * AtlasSize + Other.x;
            float3 OtherFace = normalize(TexelFace.Load(int3(Other, 0)).xyz);
            float Plane = abs(dot(TexelPosition.Load(int3(Other, 0)).xyz - Position, Face)) / TexelWorld;
            float4 OtherLight = SourceLight[OtherIndex] * SampleScale;
            float4 OtherSun = SourceSun[OtherIndex] * SampleScale;
            float OtherBright = Luminance(OtherLight.rgb) + OtherLight.a + dot(OtherSun, 0.25);
            float Weight = ArrayKernel[X + 2] * ArrayKernel[Y + 2];
            Weight *= exp(-Plane * Plane);
            Weight *= pow(saturate(dot(Face, OtherFace)), 16.0);
            Weight *= exp(-abs(OtherBright - CenterBright) / (0.35 * max(OtherBright, CenterBright) + 0.04));
            LightSum += OtherLight * Weight;
            SunSum += OtherSun * Weight;
            TintSum += SourceTint[OtherIndex] * SampleScale * Weight;
            WeightSum += Weight;
        }
    }

    Light[Index] = LightSum / max(WeightSum, 1e-6);
    Sun[Index] = SunSum / max(WeightSum, 1e-6);
    Tint[Index] = TintSum / max(WeightSum, 1e-6);
}
#endif

#if defined(DILATE)
// An empty texel takes the mean of the surface texels around it, from the nearest ring that has any, up to two texels away.
[numthreads(8, 8, 1)]
void DilateTexels(uint2 Id : SV_DispatchThreadID)
{
    if (Id.x >= AtlasSize || Id.y >= AtlasSize)
    {
        return;
    }

    int2 Cell = int2(Id);
    uint Index = Id.y * AtlasSize + Id.x;
    Light[Index] = SourceLight[Index];
    Sun[Index] = SourceSun[Index];
    Tint[Index] = SourceTint[Index];
    if (IsSurface(Cell))
    {
        return;
    }

    [loop]
    for (int Ring = 1; Ring <= 2; Ring++)
    {
        float4 LightSum = 0;
        float4 SunSum = 0;
        float4 TintSum = 0;
        float Found = 0;
        [loop]
        for (int Y = -Ring; Y <= Ring; Y++)
        {
            [loop]
            for (int X = -Ring; X <= Ring; X++)
            {
                int2 Other = Cell + int2(X, Y);
                if (max(abs(X), abs(Y)) != Ring || !IsSurface(Other))
                {
                    continue;
                }

                uint OtherIndex = Other.y * AtlasSize + Other.x;
                LightSum += SourceLight[OtherIndex];
                SunSum += SourceSun[OtherIndex];
                TintSum += SourceTint[OtherIndex];
                Found += 1.0;
            }
        }

        if (Found > 0.0)
        {
            Light[Index] = LightSum / Found;
            Sun[Index] = SunSum / Found;
            Tint[Index] = TintSum / Found;
            return;
        }
    }
}
#endif
