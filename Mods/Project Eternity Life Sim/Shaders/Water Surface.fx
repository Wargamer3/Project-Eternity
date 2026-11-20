
texture ReflectionMap;
sampler ReflectionSampler = sampler_state
{
    Texture = (ReflectionMap); MinFilter = Linear; MagFilter = Linear; MipFilter = None;
    AddressU = Clamp; AddressV = Clamp;
};
float4x4 ReflectionTransform;
float ReflectionEnabled = 0;
float ReflectionLevel = 8;
float3 SceneReflection(float3 World, float3 Normal, float Level, float3 Sky)
{
    if (ReflectionEnabled < 0.5) return Sky;
    float4 Projected = mul(float4(World.x, ReflectionLevel, World.z, 1), ReflectionTransform);
    float2 Uv = Projected.xy / max(Projected.w, 0.001) * float2(0.5, -0.5) + 0.5;
    Uv += Normal.xz * 0.012;
    float Border = saturate(min(min(Uv.x, Uv.y), min(1 - Uv.x, 1 - Uv.y)) * 18);
    float PlaneMatch = 1 - smoothstep(1, 6, abs(Level - ReflectionLevel));
    float4 Scene = tex2D(ReflectionSampler, Uv);
    float Valid = Border * PlaneMatch * step(0.001, Projected.w) * Scene.a;
    return lerp(Sky, Scene.rgb, Valid);
}
float4x4 WorldViewProj;
float4x4 World;
float3 EyePosition;
float2 PatternOrigin;
float FogStart = 520;
float FogSpan = 24000;
float Time;
float Ghost;
int RingCount;
int WakeCount;
float4 Rings[8];
float4 Wakes[48];
float3 SunDir = float3(0.35, 0.86, 0.25);
float3 SunColor = float3(1.0, 0.93, 0.80);
float3 FogColor = float3(0.76, 0.81, 0.84);
float3 Zenith = float3(0.34, 0.50, 0.72);
float ShadowCast;
matrix ShadowViewProj;
float TreeCast;
matrix TreeViewProj;
float CascadeCast;
float4 CascadeSplit;
float4 CascadeTexel = float4(1.0 / 2048.0, 1.0 / 2048.0, 1.0 / 2048.0, 0.0);
matrix CameraView;
matrix CascadeView0;
matrix CascadeView1;
matrix CascadeView2;
float4 Lamps[64];
int LampCount;
float2 LampGrid = float2(1.0, 1.0);
float2 LampOrigin = float2(0.0, 0.0);
float3 LampColor = float3(1.0, 0.78, 0.42);
float Cloud = 0.22;
float CloudTime;

texture ShadowMap;
sampler ShadowSampler = sampler_state
{
    Texture = (ShadowMap);
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture TreeMap;
sampler TreeSampler = sampler_state
{
    Texture = (TreeMap);
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture Cascade0;
sampler CascadeSampler0 = sampler_state
{
    Texture = (Cascade0);
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture Cascade1;
sampler CascadeSampler1 = sampler_state
{
    Texture = (Cascade1);
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture Cascade2;
sampler CascadeSampler2 = sampler_state
{
    Texture = (Cascade2);
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture LampTiles;
sampler LampTileSampler = sampler_state
{
    Texture = (LampTiles);
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture WaterNormal;
sampler WaterNormalSampler = sampler_state
{
    Texture = (WaterNormal);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

texture CausticMap;
sampler CausticSampler = sampler_state
{
    Texture = (CausticMap);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = None;
    AddressU = Wrap;
    AddressV = Wrap;
};

// Authored tangent-space normals, rather than RGB water-color frames.
float3 FlowNormal(float2 Uv)
{
    float3 N = tex2D(WaterNormalSampler, Uv).xyz * 2 - 1;
    return normalize(float3(N.xy, max(N.z, 0.05)));
}
float CausticFrame(float2 Uv, float Index)
{
    float2 Cell = float2(fmod(Index, 4), floor(Index / 4));
    float2 Inside = frac(Uv) * (255.0 / 256.0) + 0.5 / 256.0;
    return tex2D(CausticSampler, (Cell + Inside) * 0.25).r;
}
float AnimatedCaustic(float2 Uv)
{
    float Frame = fmod(Time * 12, 16);
    float Index = floor(Frame);
    return lerp(CausticFrame(Uv, Index), CausticFrame(Uv, fmod(Index + 1, 16)), frac(Frame));
}

float Hash12(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
}

float FadeNoise(float2 p)
{
    float2 cell = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = Hash12(cell);
    float b = Hash12(cell + float2(1, 0));
    float c = Hash12(cell + float2(0, 1));
    float d = Hash12(cell + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float CloudShade(float2 Ground)
{
    float Cover = saturate((Cloud - 0.28) * 1.5);
    float2 Uv = Ground * 0.0015 + float2(CloudTime, CloudTime * 0.37) * 0.02;
    float Soft = FadeNoise(Uv);
    float Puff = FadeNoise(Uv * 2.15 + 13.7);
    float Mask = smoothstep(0.40, 0.74, Soft * 0.62 + Puff * 0.38);
    return lerp(1.0, lerp(0.86, 0.52, Cover), Mask * Cover);
}

float2 Spin(float2 p)
{
    return float2(p.x * 0.8910065 - p.y * 0.4539905, p.x * 0.4539905 + p.y * 0.8910065);
}



struct WaterInput
{
    float3 Position : POSITION0;
    float2 WorldXZ : TEXCOORD0;
    float2 Flow : TEXCOORD1;
    float4 Shallow : TEXCOORD2;
    float4 Deep : TEXCOORD3;
    float4 Strengths : TEXCOORD4;
};

struct WaterOutput
{
    float4 Clip : SV_POSITION;
    float2 WorldXZ : TEXCOORD0;
    float2 Flow : TEXCOORD1;
    float4 Shallow : TEXCOORD2;
    float4 Deep : TEXCOORD3;
    float4 Strengths : TEXCOORD4;
    float3 World : TEXCOORD5;
    float2 Plane : TEXCOORD6;
};

float2 RippleGrad(float2 Uv)
{
    float2 K = float2(1.3, 0.9);
    float2 L = float2(0.6, -1.1);
    return 0.22 * cos(dot(Uv, K)) * K + 0.12 * cos(dot(Uv, L) + 1.7) * L;
}

float3 Gerstner(float2 Plane, float2 Direction, float Wavelength, float Amplitude, float Steep, float When, out float2 Grad)
{
    float Len = length(Direction);
    Direction = Len > 0.001 ? Direction / Len : float2(1, 0);
    float K = 6.2831853 / Wavelength;
    float Phase = K * (dot(Direction, Plane) - sqrt(9.8 / K) * When);
    float S = sin(Phase);
    float C = cos(Phase);
    Grad = Direction * (Amplitude * K * C);
    return float3(Direction.x * Steep * Amplitude * C, Amplitude * S, Direction.y * Steep * Amplitude * C);
}

float3 Swell(float2 Plane, float2 Flow, out float2 Grad)
{
    float Speed = length(Flow);
    float2 Drift = Speed > 0.2 ? Flow / Speed : float2(0.82, 0.18);
    float2 G0;
    float3 A = Gerstner(Plane, Drift, 48.0, 0.025, 0.12, Time, G0);
    Grad = G0;
    return A;
}

float2 FlowGrad(float2 Plane, float2 Flow)
{
    float Speed = length(Flow);
    float2 Direction = Speed > 0.2 ? Flow / Speed : normalize(float2(0.65, 0.4));
    float Pace = max(Speed, 1.4) * 0.08;
    float2 FlowDir = Direction * Pace;
    float Interval = Time / 6.0;
    float2 Phase = frac(float2(Interval, Interval + 0.5));
    float2 Uv = Plane * 0.11;
    float2 A = Uv - FlowDir * 0.5 + Phase.x * FlowDir;
    float2 B = Uv - FlowDir * 0.5 + Phase.y * FlowDir + float2(0.37, 0.19);
    float Blend = abs(frac(Interval) * 2.0 - 1.0);
    return lerp(RippleGrad(A), RippleGrad(B), Blend) * lerp(0.02, 0.04, saturate(Speed / 12.0));
}

void WakeWave(float2 Local, out float Height, out float2 Grad, out float Foam)
{
    Height = 0;
    Grad = 0;
    Foam = 0;
    [loop]
    for (int i = 0; i < 48; i++)
    {
        if (i >= WakeCount)
        {
            break;
        }

        float Age = Time - Wakes[i].z;
        if (Age < 0.05 || Age > 8.0)
        {
            continue;
        }

        float2 Offset = Local - Wakes[i].xy;
        float Radius = length(Offset);
        Radius = max(Radius, 0.001);
        float Packet = Radius - 12.0 * Age;
        float Bell = exp(-(Packet * Packet) / (36.0 * 36.0));
        float Fade = saturate(1.0 - Age / 8.0);
        float Amp = 0.45 * Fade;
        float S = sin(0.157 * Packet);
        float C = cos(0.157 * Packet);
        Height += Amp * Bell * S;
        float Slope = Amp * Bell * ((-2.0 * Packet) / (36.0 * 36.0) * S + 0.157 * C);
        Grad += (Offset / Radius) * Slope;
    }

    Foam = saturate(Height * 0.22);
}

float2 Disturb(float2 Local, out float Foam)
{
    Foam = 0;
    float2 Grad = 0;
    float WaveHeight;
    float2 WaveGrad;
    float WaveFoam;
    WakeWave(Local, WaveHeight, WaveGrad, WaveFoam);
    Grad += WaveGrad;
    Foam = max(Foam, WaveFoam);
    [unroll]
    for (int Ring = 0; Ring < 8; Ring++)
    {
        if (Ring >= RingCount)
        {
            break;
        }

        float2 Offset = Local - Rings[Ring].xy;
        float Radius = length(Offset);
        float Band = Radius - max(Rings[Ring].z, 0.001);
        float Sigma = 3.2;
        float Bell = exp(-Band * Band / (Sigma * Sigma));
        float Slope = Rings[Ring].w * Bell * (-2.0 * Band / (Sigma * Sigma));
        float2 Radial = Radius > 0.05 ? Offset / Radius : float2(0, 1);
        Grad += Radial * Slope * 0.35;
        Foam += Bell * saturate(Rings[Ring].w) * 0.35;
    }

    return Grad;
}

WaterOutput WaterVertex(WaterInput Input)
{
    WaterOutput Output;
    float4 Spun = mul(float4(Input.Position, 1), World);
    float2 Plane = Input.Position.xz + PatternOrigin;
    float2 SwellGrad;
    float3 Wave = Swell(Plane, Input.Flow, SwellGrad);
    float Moved;
    float2 MovedGrad;
    float MovedFoam;
    WakeWave(Input.WorldXZ, Moved, MovedGrad, MovedFoam);
    float ShoreFade = saturate((Input.Shallow.w - 0.15) / 0.70);
    float3 Position = Input.Position + Wave * ShoreFade;
    Position.y += Moved * ShoreFade;
    float4 WorldPosition = mul(float4(Position, 1), World);
    Output.Clip = mul(float4(Position, 1), WorldViewProj);
    Output.WorldXZ = Input.WorldXZ;
    Output.Flow = Input.Flow;
    Output.Shallow = Input.Shallow;
    Output.Deep = Input.Deep;
    Output.Strengths = Input.Strengths;
    Output.World = WorldPosition.xyz;
    Output.Plane = Plane;
    return Output;
}

float Grid(sampler Map, float2 Uv, float Here, float Bias, float TexelSize)
{
    float2 Texel = float2(TexelSize, TexelSize);
    float Lit = 0.0;
    [unroll]
    for (int Y = -1; Y <= 1; Y++)
    {
        [unroll]
        for (int X = -1; X <= 1; X++)
        {
            Lit += Here <= tex2D(Map, Uv + Texel * float2(X, Y)).r + Bias ? 1.0 : 0.0;
        }
    }

    return Lit / 9.0;
}

float WaterLit(sampler Map, float4x4 ViewProjShadow, float3 World, float TexelSize)
{
    float4 Clip = mul(float4(World, 1), ViewProjShadow);
    float2 Uv = Clip.xy / Clip.w * float2(0.5, -0.5) + 0.5;
    if (Uv.x < 0.0 || Uv.y < 0.0 || Uv.x > 1.0 || Uv.y > 1.0)
    {
        return 1.0;
    }

    float Here = Clip.z / Clip.w;
    if (Here < 0.0 || Here > 1.0)
    {
        return 1.0;
    }

    return Grid(Map, Uv, Here, 0.00015, TexelSize);
}

float WaterCascade(float3 World)
{
    float Depth = -mul(float4(World, 1), CameraView).z;
    if (Depth >= CascadeSplit.z) return 1.0;
    float Blend = max(CascadeSplit.w, 0.5);
    if (Depth < CascadeSplit.x)
    {
        float Near = WaterLit(CascadeSampler0, CascadeView0, World, CascadeTexel.x);
        if (Depth < CascadeSplit.x - Blend)
        {
            return Near;
        }

        return lerp(WaterLit(CascadeSampler1, CascadeView1, World, CascadeTexel.y), Near, saturate((CascadeSplit.x - Depth) / Blend));
    }

    if (Depth < CascadeSplit.y)
    {
        float Mid = WaterLit(CascadeSampler1, CascadeView1, World, CascadeTexel.y);
        if (Depth < CascadeSplit.y - Blend)
        {
            return Mid;
        }

        return lerp(WaterLit(CascadeSampler2, CascadeView2, World, CascadeTexel.z), Mid, saturate((CascadeSplit.y - Depth) / Blend));
    }

    float Distant = WaterLit(CascadeSampler2, CascadeView2, World, CascadeTexel.z);
    return lerp(Distant, 1.0, saturate((Depth - CascadeSplit.z + Blend) / Blend));
}

float3 LampOnWater(float3 World, float3 Normal, float3 Albedo, float Lift, float2 Screen)
{
    float3 Add = 0;
    float Night = lerp(1.0, 0.12, Lift);
    float2 Tile = floor((Screen - LampOrigin) / 16.0);
    [loop]
    for (int Packet = 0; Packet < 4; Packet++)
    {
        float2 Uv = (Tile * float2(4.0, 1.0) + float2(Packet + 0.5, 0.5)) / max(LampGrid * float2(4.0, 1.0), float2(4.0, 1.0));
        float4 Ids = tex2Dlod(LampTileSampler, float4(Uv, 0.0, 0.0));
        if (all(Ids < 0.5 / 255.0)) break;
        [unroll]
        for (int i = 0; i < 4; i++)
        {
            float Packed = i == 0 ? Ids.r : (i == 1 ? Ids.g : (i == 2 ? Ids.b : Ids.a));
            int Index = (int)round(Packed * 255.0) - 1;
            if (Index < 0 || Index >= LampCount) continue;
            float3 To = Lamps[Index].xyz - World;
            float Dist = length(To);
            float Fall = saturate(1.0 - Dist / max(Lamps[Index].w, 0.01));
            Fall *= Fall;
            float Nd = saturate(dot(Normal, To / max(Dist, 0.001)));
            Add += Albedo * LampColor * Fall * (0.4 + 0.6 * Nd);
        }
    }

    return Add * Night;
}

float4 WaterPixel(WaterOutput Input) : SV_Target0
{
    float2 SwellGrad;
    Swell(Input.Plane, Input.Flow, SwellGrad);
    float Foam;
    float2 Chop = RippleGrad(Input.Plane * 0.045 + float2(Time * 0.012, Time * 0.007)) * 0.025
        + RippleGrad(Input.Plane * float2(0.09, 0.16) + float2(3.1, 8.4)) * 0.012;
    float2 Detail = FlowGrad(Input.Plane, Input.Flow) + Chop + Disturb(Input.WorldXZ, Foam);
    float2 Drift = float2(Time * 0.0012, Time * 0.0007);
    float2 Broad = Input.Plane * 0.02 + Drift;
    float3 Near = FlowNormal(Broad);
    float3 Far = FlowNormal(Spin(Input.Plane) * 0.034 - Drift.yx + 6.0);
    float Mix = lerp(0.32, 0.68, FadeNoise(Input.Plane * 0.007));
    float NormalFade = 1 - smoothstep(512.0, 1536.0, length(EyePosition - Input.World));
    float2 Mapped = lerp(Near.xy, Far.xy, Mix) * 0.18 * NormalFade;
    float3 Smooth = normalize(float3(-(SwellGrad.x + Detail.x) + Mapped.x, 1.0, -(SwellGrad.y + Detail.y) + Mapped.y));

    float3 Eye = normalize(EyePosition - Input.World);
    float Facing = saturate(dot(Eye, Smooth));
    float Fresnel = 0.0204 + 0.9796 * pow(1.0 - Facing, 5.0);
    float Edge = saturate((0.7 - Input.Shallow.w) / 0.55);

    float lift = saturate(SunDir.y * 1.6 + 0.05);
    float3 LightDir = normalize(lerp(float3(0.2, 1.0, 0.15), SunDir, lift));
    float clouds = CloudShade(Input.World.xz);
    float3 Reflected = reflect(-Eye, Smooth);
    float3 Sky = lerp(FogColor, Zenith, pow(saturate(Reflected.y), 0.55));
    float3 Shore = float3(0.46, 0.38, 0.26);
    float Bank = saturate(0.85 - Reflected.y * 1.35);
    float3 Mirror = lerp(Sky, Shore, saturate(Bank * 0.7 + Edge));
    Mirror = SceneReflection(Input.World, Smooth, Input.World.y, Mirror);
    Mirror += SunColor * pow(saturate(dot(Reflected, LightDir)), 140.0) * lift * 0.12 * clouds;

    float3 Body = lerp(Input.Deep.rgb, Input.Shallow.rgb, lerp(0.22, 0.72, Facing));
    float Shade = saturate(dot(Smooth, LightDir)) * clouds;
    Body = Body * lerp(0.45, 0.62, lift) * lerp(0.92, 1.0, clouds) + Body * Shade * lerp(0.12, 0.28, lift);
    float Ripple = saturate(0.5 + lerp(Near.x, Far.y, Mix));
    Body *= lerp(lerp(0.94, 1.05, Ripple), 1.0, Fresnel);
    float Spark = AnimatedCaustic(Broad) * 0.75 * lift * NormalFade * (1 - saturate(Input.Shallow.w));
    Body += saturate(Spark) * float3(0.08, 0.10, 0.09) * (1.0 - Fresnel);
    Body = lerp(Body, Shore * 0.85, Edge * 0.55);
    float3 Color = lerp(Body, Mirror, saturate(Fresnel + Edge * 0.35));

    float3 HalfVector = normalize(Eye + LightDir);
    float Specular = pow(saturate(dot(Smooth, HalfVector)), 64.0);
    Color += Specular * SunColor * Input.Deep.w * 0.1 * lift * clouds;
    Color = lerp(Color, float3(0.70, 0.74, 0.76), saturate(Foam) * 0.35);
    if (CascadeCast > 0.5)
    {
        Color *= lerp(0.28, 1.0, WaterCascade(Input.World));
    }

    Color += LampOnWater(Input.World, Smooth, Body, lift, Input.Clip.xy) * (1.0 - Fresnel);

    float Away = length(Input.World - EyePosition);
    float Haze = saturate((Away - FogStart) / max(FogSpan, 1.0));
    Color = lerp(Color, FogColor, Haze * Haze);

    float Alpha = lerp(0.42, 0.94, saturate((Input.Shallow.w - 0.1) / 0.75));
    return float4(Color, Alpha * Ghost);
}

technique WaterSurface
{
    pass Pass1
    {
        VertexShader = compile vs_4_0 WaterVertex();
        PixelShader = compile ps_4_0 WaterPixel();
    }
}
