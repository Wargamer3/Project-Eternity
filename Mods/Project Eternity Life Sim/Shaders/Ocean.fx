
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
float3 Origin;
float3 Eye;
float3 Sizes = float3(1024, 256, 48);
float3 SunDir = float3(0.35, 0.86, 0.25);
float3 SunColor = float3(1, 0.95, 0.8);
float3 FogColor = float3(0.76, 0.81, 0.84);
float3 Zenith = float3(0.34, 0.50, 0.72);
float2 Phase0;
float2 Phase1;
float2 Phase2;
float MeshStep = 8;
float HorizonStep = 40;
float DepthBias;
float FogStart = 700.0;
float FogSpan = 1800.0;

texture WaterNormal;
sampler WaterNormalSampler = sampler_state
{
    Texture = (WaterNormal); MinFilter = Linear; MagFilter = Linear; MipFilter = Linear;
    AddressU = Wrap; AddressV = Wrap;
};
float2 WaterNormalPhase;
float SurfaceTime;

texture Disp0;
sampler DispSampler0 = sampler_state
{
    Texture = (Disp0);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

texture Disp1;
sampler DispSampler1 = sampler_state
{
    Texture = (Disp1);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

texture Disp2;
sampler DispSampler2 = sampler_state
{
    Texture = (Disp2);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

struct VSIn
{
    float3 Position : POSITION0;
};

struct VSOut
{
    float4 Clip : SV_Position;
    float3 World : TEXCOORD0;
    float2 Flat : TEXCOORD1;
};

float3 Tap(sampler Map, float2 Xz, float Size)
{
    float E = Size * (1.0 / 64.0);
    float2 Uv = Xz / Size;
    float4 Center = tex2D(Map, Uv);
    float Hx = tex2D(Map, Uv + float2(E, 0) / Size).y;
    float Hz = tex2D(Map, Uv + float2(0, E) / Size).y;
    return float3((Hx - Center.y) / E, (Hz - Center.y) / E, Center.w);
}

VSOut VS(VSIn input)
{
    VSOut output;
    float3 World = input.Position + Origin;
    float2 Point = World.xz;
    // Filter displacement to the geometry spacing. Fine ripples remain in
    // pixel normals instead of aliasing into waves on the coarse horizon mesh.
    float2 FromEye = abs(World.xz - Eye.xz);
    float Span = max(FromEye.x, FromEye.y);
    float Step = max(MeshStep, lerp(8.0, 40.0, smoothstep(360.0, 480.0, Span)));
    Step = max(Step, lerp(40.0, HorizonStep, smoothstep(2240.0, 3000.0, Span)));
    float3 Lod = max(log2(max(Step, 0.01) * 64.0 / Sizes), 0.0);
    float3 Moved = tex2Dlod(DispSampler0, float4((Point + Phase0) / Sizes.x, 0, Lod.x)).xyz;
    Moved += tex2Dlod(DispSampler1, float4((Point + Phase1) / Sizes.y, 0, Lod.y)).xyz;
    Moved += tex2Dlod(DispSampler2, float4((Point + Phase2) / Sizes.z, 0, Lod.z)).xyz;
    World.xz += Moved.xz;
    World.y += Moved.y;
    output.World = World;
    output.Flat = Point;
    output.Clip = mul(float4(World, 1), WorldViewProj);
    output.Clip.z += DepthBias * output.Clip.w;
    return output;
}

float4 PS(VSOut input) : SV_Target0
{
    float Away = length(input.World - Eye);
    float Detail = saturate(1.0 - (Away - 80.0) / 270.0);
    float3 A = Tap(DispSampler0, input.Flat + Phase0, Sizes.x);
    float3 B = Tap(DispSampler1, input.Flat + Phase1, Sizes.y);
    float3 C = Tap(DispSampler2, input.Flat + Phase2, Sizes.z);
    float3 Slope = A * 1.4 + B * 2.2 + C * 1.6 * Detail;
    float2 Micro = 0;
    float NormalFade = 1 - smoothstep(512.0, 1536.0, Away);
    if (NormalFade > 0.001)
    {
        float2 Uv = (input.Flat + WaterNormalPhase) / 50.0;
        float2 Drift = float2(SurfaceTime * 0.0012, SurfaceTime * 0.0007);
        Micro = (tex2D(WaterNormalSampler, Uv + Drift).xy * 2 - 1) * 0.12 * NormalFade;
    }
    float3 Normal = normalize(float3(-Slope.x + Micro.x, 1, -Slope.y + Micro.y));
    float3 View = normalize(Eye - input.World);
    float3 Sun = normalize(SunDir);
    float Day = saturate(Sun.y * 1.5 + 0.06);
    float Face = saturate(dot(Normal, Sun) * 0.55 + 0.45);
    float3 Deep = float3(0.02, 0.09, 0.20);
    float3 Shallow = float3(0.04, 0.20, 0.28);
    float3 Body = lerp(Deep, Shallow, Face * 0.35) * Day;
    float Fresnel = 0.0204 + 0.9796 * pow(1.0 - saturate(dot(Normal, View)), 5.0);
    float3 Reflected = reflect(-View, Normal);
    float3 Sky = lerp(FogColor, Zenith, sqrt(saturate(Reflected.y)));
    Sky = SceneReflection(input.World, Normal, Origin.y, Sky);
    float3 Color = lerp(Body, Sky, Fresnel);
    float3 Half = normalize(Sun + View);
    float Align = saturate(dot(Normal, Half));
    float Glint = pow(Align, 80.0);
    Color += SunColor * Glint * 0.55 * saturate(Sun.y * 3.0);
    float Foam = saturate(C.z) * Detail;
    Color = lerp(Color, lerp(FogColor * 0.25, float3(0.86, 0.91, 0.93), Day), Foam);
    float Haze = saturate((Away - FogStart) / max(FogSpan, 1.0));
    Color = lerp(Color, FogColor, Haze * Haze);
    return float4(Color, 1);
}

technique Ocean
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_0 PS();
    }
}
