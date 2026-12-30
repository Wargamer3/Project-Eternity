// The canopy roof past the trees' impostors. It reads the models' impostor views and lights them as the impostors light theirs, so
// the roof keeps the trees' colors where it takes over from them.
float4x4 ViewProjection;
float3 Eye;
float3 Origin;
float3 SunDir;
float3 SunColor;
float3 Ambient;
float3 FillColor;
float3 FogTint;
float2 FogRange;
float2 Transition;
float MinimumDepth;
float3 Forward;
float Reach;
// The front, side and top views of every model, a column per model: unlit color and the normals and exposure, both weighted by
// coverage.
texture CrownColor;
sampler CrownColorSampler = sampler_state
{
    Texture = (CrownColor);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};
texture CrownNormal;
sampler CrownNormalSampler = sampler_state
{
    Texture = (CrownNormal);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};
struct Input
{
    float3 Position : POSITION0;
    float4 NormalRim : COLOR0;
    float2 Shade : TEXCOORD0;
};
struct Output
{
    float4 Clip : SV_Position;
    float3 World : TEXCOORD0;
    float2 Uv : TEXCOORD1;
    float Rim : TEXCOORD2;
};
Output VS(Input v)
{
    Output o;
    o.Clip = mul(float4(v.Position + Origin, 1), ViewProjection);
    o.World = v.Position;
    o.Uv = v.Shade;
    o.Rim = v.NormalRim.a;
    return o;
}
// The foliage shader's LeafTransmission and LitLeaves for a crown in full sun, under open sky, past the ground's light.
// 1 makes the light through the leaves follow the view: less leaves their shaded face, and more scatters forward toward an eye that
// looks at the sun through them. Off, the shaded face glows evenly. Off by default: the game's high camera rarely looks at the sun
// through a crown, and the forward part cost 0.1 to 0.3 ms on the leaves.
float ForwardScatter = 0;

#include "Screen Light.fxh"
#include "Shade Light.fxh"

float3 LeafTransmission(float3 Normal, float3 ToEye, float Exposure)
{
    float3 Sun = normalize(SunDir);
    float Shaded = saturate(-dot(Normal, Sun));
    if (ForwardScatter <= 0)
    {
        return float3(0.38, 0.58, 0.25) * Shaded;
    }

    float Diffuse = Shaded * 0.6;
    float Scattered = pow(saturate(dot(ToEye, -normalize(Sun + Normal * 0.3))), 6.0) * 1.4;
    return float3(0.38, 0.58, 0.25) * (Diffuse + Scattered) * lerp(0.3, 1.0, Exposure);
}
float3 LitCrown(float3 Albedo, float3 Normal, float Exposure, float3 ToEye)
{
    float Facing = dot(Normal, SunDir);
    float Skylight = saturate(Normal.y * 0.5 + 0.5);
    float Key = saturate(0.22 + 0.78 * Facing);
    float3 Transmission = LeafTransmission(Normal, ToEye, Exposure);
    float3 Indirect = (Ambient * ShadeShare(Normal, 1.0) + FillColor * Skylight) * Exposure * lerp(0.70, 1.35, Skylight);
    float3 Direct = SunColor * (Key * 1.45 + Transmission);
    return Albedo * LightToScreen(Indirect + Direct) * float3(1.06, 1.19, 1.02);
}
float4 PS(Output i) : SV_Target
{
    float distanceToEye = length(i.World - Eye);
    float blend = saturate((distanceToEye - Transition.x) / (Transition.y - Transition.x));
    // The impostors dissolve from blend 0.58 and the shortest are gone by 0.72, the tallest by 1. The roof comes in over the same
    // span, so it never lies as a film over trees that are still whole.
    float fade = smoothstep(0.55, 0.85, blend);
    fade *= 1 - smoothstep(Reach * 0.82, Reach, distanceToEye);
    clip(fade - 0.005);
    clip(dot(i.World - Eye, Forward) - MinimumDepth);
    float4 leaves = tex2D(CrownColorSampler, i.Uv);
    clip(leaves.a - 0.12);
    float4 packed = tex2D(CrownNormalSampler, i.Uv);
    float3 albedo = leaves.rgb / leaves.a;
    float3 normal = normalize(packed.rgb / leaves.a * 2 - 1);
    float exposure = saturate(packed.a / leaves.a);
    float3 crown = LitCrown(albedo, normal, exposure, (Eye - i.World) / distanceToEye) * (1 - i.Rim * 0.22);
    float haze = saturate((distanceToEye - FogRange.x) / FogRange.y);
    return float4(lerp(crown, FogTint, haze * haze), fade * saturate(leaves.a * 1.8));
}
technique Canopy
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_0 PS();
    }
}
