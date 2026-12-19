// Draws models into voxel slices for the traced light bakes: each texel keeps the albedo of the surface inside the slice.
// The techniques and parameters mirror Character Shadow.fx, so GltfModel.DrawDepth can draw with this effect too.
// GltfModel's rigid parts send their color map and material tint, so their albedo follows the texture. Other pieces use Albedo.
float4x4 WorldViewProj;
float4x4 World;
float4x4 ViewProj;
float3 Albedo = float3(0.5, 0.5, 0.5);
float3 PartTint = float3(1, 1, 1);
float PartTextured = 0;
texture PartColorMap;
sampler PartColorSampler = sampler_state
{
    Texture = (PartColorMap);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

struct VSInput
{
    float3 Position : POSITION0;
};

struct RigidIn
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
    float4 Color : COLOR0;
};

struct VSOutput
{
    float4 Clip : SV_Position;
};

struct RigidOut
{
    float4 Clip : SV_Position;
    float2 Uv : TEXCOORD0;
};

VSOutput VS(VSInput input)
{
    VSOutput output;
    output.Clip = mul(float4(input.Position, 1), WorldViewProj);
    return output;
}

RigidOut RigidVS(RigidIn input)
{
    RigidOut output;
    float3 WorldPos = mul(float4(input.Position, 1), World).xyz;
    output.Clip = mul(float4(WorldPos, 1), ViewProj);
    output.Uv = input.Uv;
    return output;
}

// Texture colors are stored in sRGB; the bake bounces light in linear values.
float4 RigidPS(RigidOut input) : SV_Target0
{
    float3 Color = PartTint;
    if (PartTextured > 0.5)
    {
        Color *= tex2D(PartColorSampler, input.Uv).rgb;
    }

    return float4(pow(saturate(Color), 2.2), 1);
}

float4 PS(VSOutput input) : SV_Target0
{
    return float4(Albedo, 1);
}

technique Depth
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_0 PS();
    }
}

technique Rigid
{
    pass
    {
        VertexShader = compile vs_4_0 RigidVS();
        PixelShader = compile ps_4_0 RigidPS();
    }
}
