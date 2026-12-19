// Rasterizes a structure's triangles into its lightmap atlas for the Max bake: each texel gets the point of the surface it covers,
// the triangle's face normal, the smooth normal, and the linear albedo. LightmapTrace.hlsl starts its paths from these texels.
// Jitter shifts the triangles by part of a texel, so a pass per shift catches thin triangles that miss every texel center.
float AtlasSize = 1024;
float2 Jitter = float2(0, 0);
float Textured = 0;
texture ColorMap;
sampler ColorSampler = sampler_state
{
    Texture = (ColorMap);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

struct TexelIn
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
    float2 Texel : TEXCOORD1;
    float3 Face : TEXCOORD2;
    float4 Color : COLOR0;
};

struct TexelOut
{
    float4 Clip : SV_Position;
    float3 Position : TEXCOORD0;
    float3 Normal : TEXCOORD1;
    float2 Uv : TEXCOORD2;
    float3 Face : TEXCOORD3;
    float4 Color : COLOR0;
};

struct TexelTargets
{
    float4 Position : SV_Target0;
    float4 Face : SV_Target1;
    float4 Normal : SV_Target2;
    float4 Albedo : SV_Target3;
};

TexelOut TexelVS(TexelIn Input)
{
    TexelOut Output;
    float2 Place = (Input.Texel + Jitter) / AtlasSize;
    Output.Clip = float4(Place.x * 2.0 - 1.0, 1.0 - Place.y * 2.0, 0.5, 1.0);
    Output.Position = Input.Position;
    Output.Normal = Input.Normal;
    Output.Uv = Input.Uv;
    Output.Face = Input.Face;
    Output.Color = Input.Color;
    return Output;
}

// Texture colors are stored in sRGB; the bake bounces light in linear values.
TexelTargets TexelPS(TexelOut Input)
{
    float3 Color = Input.Color.rgb;
    if (Textured > 0.5)
    {
        Color *= tex2D(ColorSampler, Input.Uv).rgb;
    }

    TexelTargets Output;
    Output.Position = float4(Input.Position, 1);
    Output.Face = float4(Input.Face, 1);
    Output.Normal = float4(normalize(Input.Normal), 1);
    Output.Albedo = float4(pow(saturate(Color), 2.2), 1);
    return Output;
}

technique Texels
{
    pass
    {
        VertexShader = compile vs_4_0 TexelVS();
        PixelShader = compile ps_4_0 TexelPS();
    }
}
