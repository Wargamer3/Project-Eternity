float3 SceneEye;
float3 FogColor = float3(0.76, 0.81, 0.84);
float FogStart = 520;
float FogSpan = 24000;
float3 Atmosphere(float3 Color, float3 Position)
{
    float Haze = saturate((length(Position - SceneEye) - FogStart) / max(FogSpan, 1.0));
    return lerp(Color, FogColor, Haze * Haze);
}

float4x4 ViewProj;
float WindTime;
float2 WindDir = float2(1, 0.2);
float WindStrength = 8;
float3 SunDir = float3(0.35, 0.86, 0.25);
float3 SunColor = float3(1.0, 0.93, 0.80);
float3 Ambient = float3(0.32, 0.34, 0.38);
float3 Eye;
float FadeStart = 860;
float FadeEnd = 1250;
float CascadeCast = 0;
float4 CascadeSplit = float4(160, 640, 2560, 24);
float4 CascadeTexel = float4(1.0 / 1024.0, 1.0 / 512.0, 1.0 / 256.0, 0.0);
float4x4 CameraView;
float4x4 CascadeView0;
float4x4 CascadeView1;
float4x4 CascadeView2;
int StepCount;
float4 Steps[8];
float4 StepMove[8];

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

texture Clump;
sampler ClumpSampler = sampler_state
{
    Texture = (Clump);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

struct VSIn
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
    float2 Bend : TEXCOORD1;
};

struct VSOut
{
    float4 Clip : SV_Position;
    float3 Normal : TEXCOORD0;
    float2 Uv : TEXCOORD1;
    float Bend : TEXCOORD2;
    float Fade : TEXCOORD3;
    float3 World : TEXCOORD4;
};

VSOut VS(VSIn input)
{
    VSOut output;
    float3 Place = input.Position;
    float Above = saturate(input.Bend.x);
    Above = Above * Above;
    float Phase = dot(Place.xz, float2(0.012, 0.009)) + input.Bend.y;
    float Gust = sin(WindTime * 1.25 + Phase) * 0.65 + sin(WindTime * 2.6 + Phase * 1.8) * 0.35;
    float3 Push = float3(WindDir.x, 0, WindDir.y);
    float Flutter = sin(WindTime * 4.8 + Phase * 7.0);
    Place += Push * Gust * Above * WindStrength;
    Place.xz += float2(-Push.z, Push.x) * Flutter * Above * WindStrength * 0.32;
    float Press = 0;
    if (StepCount > 0)
    {
    [loop]
    for (int i = 0; i < 8; i++)
    {
        if (i >= StepCount)
        {
            break;
        }
        float3 Foot = Steps[i].xyz;
        float Weight = Steps[i].w;
        float2 Delta = input.Position.xz - Foot.xz;
        float Dist = length(Delta);
        float Reach = max(StepMove[i].z, 1);
        float Near = saturate(1 - Dist / Reach);
        if (abs(input.Position.y - Foot.y) > 42)
        {
            Near = 0;
        }

        Near = Near * Near * Weight;
        float2 Outward = Dist > 0.35 ? Delta / Dist : float2(0, 1);
        float2 Travel = StepMove[i].xy;
        float Speed = length(Travel);
        float2 Trail = Speed > 2 ? Travel / Speed : Outward;
        float2 Dir = Outward * 0.7 + Trail * saturate(Speed / 14.0) * 1.2;
        Place.xz += Dir * Near * Above * 14;
        Press = max(Press, Near);
    }
    }

    Place.y -= Press * Above * 2.4;
    output.Clip = mul(float4(Place, 1), ViewProj);
    output.Normal = input.Normal;
    output.Uv = input.Uv;
    output.Bend = input.Bend.x;
    output.World = Place;
    float Far = distance(Place.xz, Eye.xz);
    output.Fade = saturate((FadeEnd - Far) / max(FadeEnd - FadeStart, 1));
    if (output.Fade < 0.5)
    {
        output.Clip = 0;
    }

    return output;
}

float Tap(sampler Map, float2 Uv, float Here, float Bias)
{
    return Here <= tex2D(Map, Uv).r + Bias ? 1.0 : 0.0;
}

float Grid(sampler Map, float2 Uv, float Here, float Bias, float TexelSize)
{
    float2 T = float2(TexelSize, TexelSize);
    float Lit = Tap(Map, Uv, Here, Bias) * 4.0;
    Lit += Tap(Map, Uv + T * float2(-1, 0), Here, Bias) * 2.0;
    Lit += Tap(Map, Uv + T * float2(1, 0), Here, Bias) * 2.0;
    Lit += Tap(Map, Uv + T * float2(0, -1), Here, Bias) * 2.0;
    Lit += Tap(Map, Uv + T * float2(0, 1), Here, Bias) * 2.0;
    Lit += Tap(Map, Uv + T * float2(-1, -1), Here, Bias);
    Lit += Tap(Map, Uv + T * float2(1, -1), Here, Bias);
    Lit += Tap(Map, Uv + T * float2(-1, 1), Here, Bias);
    Lit += Tap(Map, Uv + T * float2(1, 1), Here, Bias);
    return Lit * (1.0 / 16.0);
}

float Blocked(sampler Map, float4x4 ViewProjShadow, float3 World, float TexelSize)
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

    return Grid(Map, Uv, Here, 0.0004, TexelSize);
}

float CascadeCover(float3 World)
{
    if (CascadeCast < 0.5)
    {
        return 1.0;
    }

    float Depth = -mul(float4(World, 1), CameraView).z;
    if (Depth >= CascadeSplit.z) return 1.0;
    float Blend = max(CascadeSplit.w, 0.5);
    if (Depth < CascadeSplit.x)
    {
        float Near = Blocked(CascadeSampler0, CascadeView0, World, CascadeTexel.x);
        if (Depth < CascadeSplit.x - Blend)
        {
            return Near;
        }

        return lerp(Blocked(CascadeSampler1, CascadeView1, World, CascadeTexel.y), Near, saturate((CascadeSplit.x - Depth) / Blend));
    }

    if (Depth < CascadeSplit.y)
    {
        float Mid = Blocked(CascadeSampler1, CascadeView1, World, CascadeTexel.y);
        if (Depth < CascadeSplit.y - Blend)
        {
            return Mid;
        }

        return lerp(Blocked(CascadeSampler2, CascadeView2, World, CascadeTexel.z), Mid, saturate((CascadeSplit.y - Depth) / Blend));
    }

    float Distant = Blocked(CascadeSampler2, CascadeView2, World, CascadeTexel.z);
    return lerp(Distant, 1.0, saturate((Depth - CascadeSplit.z + Blend) / Blend));
}

float4 PS(VSOut input) : SV_Target0
{
    float4 Tex = tex2D(ClumpSampler, input.Uv);
    clip(Tex.a * input.Fade - 0.5);
    float3 N = normalize(input.Normal);
    float3 Sun = normalize(SunDir);
    float Cover = CascadeCover(input.World + Sun * 1.5);
    float Wrap = abs(dot(N, Sun)) * 0.55 + 0.45;
    float Tip = lerp(0.72, 1.08, saturate(input.Bend));
    float3 Light = Ambient + SunColor * Wrap * lerp(0.28, 1.0, Cover);
    return float4(Atmosphere(Tex.rgb * Light * Tip, input.World), 1);
}

technique Grass
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_0 PS();
    }
}
