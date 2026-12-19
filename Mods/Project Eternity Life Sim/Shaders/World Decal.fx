// Decals projected on whatever the scene drew: the box is drawn from its inner faces, and each pixel it covers reads the scene's
// depth, rebuilds the surface point and keeps it when that point lies inside the box. The decal's texture is laid along the box's
// local Y, so a flat box marks the ground and a box turned on its side marks a wall.
float4x4 World;
float4x4 InverseWorld;
float4x4 ViewProjection;
float4x4 InverseViewProjection;
// The horizon draws the far ground and may draw the near one with its own projection, then the scene clears that depth; a pixel
// the scene left empty reads the horizon's copy instead.
float4x4 InverseSheetViewProjection;
float UseSheet = 0;
float2 ScreenSize;
float3 Eye;
float3 DecalUp = float3(0, 1, 0);
float4 Tint = float4(1, 1, 1, 1);
float FogStart = 520;
float FogSpan = 24000;

texture DepthMap;
sampler DepthSampler = sampler_state
{
    Texture = (DepthMap); MinFilter = Point; MagFilter = Point; MipFilter = None;
    AddressU = Clamp; AddressV = Clamp;
};

texture SheetDepthMap;
sampler SheetDepthSampler = sampler_state
{
    Texture = (SheetDepthMap); MinFilter = Point; MagFilter = Point; MipFilter = None;
    AddressU = Clamp; AddressV = Clamp;
};

texture DecalMap;
sampler DecalSampler = sampler_state
{
    Texture = (DecalMap); MinFilter = Linear; MagFilter = Linear; MipFilter = Linear;
    AddressU = Clamp; AddressV = Clamp;
};

struct BoxInput
{
    float3 Position : POSITION0;
};

struct BoxOutput
{
    float4 Clip : SV_Position;
};

BoxOutput BoxVS(BoxInput input)
{
    BoxOutput output;
    float4 Placed = mul(float4(input.Position, 1.0), World);
    output.Clip = mul(Placed, ViewProjection);
    return output;
}

// The decal's colour and coverage at this pixel; Coverage is 0 where the surface lies outside the box.
void Mark(float4 Clip, out float3 Color, out float Coverage)
{
    float2 UV = Clip.xy / ScreenSize;
    float Depth = tex2D(DepthSampler, UV).r;
    float4 Device = float4(UV.x * 2.0 - 1.0, 1.0 - UV.y * 2.0, Depth, 1.0);
    float4 Surface = mul(Device, InverseViewProjection);
    if (Depth >= 1.0 && UseSheet > 0.5)
    {
        Device.z = tex2D(SheetDepthSampler, UV).r;
        Surface = mul(Device, InverseSheetViewProjection);
    }
    Surface.xyz /= Surface.w;
    float3 Local = mul(float4(Surface.xyz, 1.0), InverseWorld).xyz;
    float3 Outside = abs(Local);
    clip(0.5 - max(Outside.x, max(Outside.y, Outside.z)));

    // Surfaces that face across the projection stretch the texture into streaks, so they fade out.
    float3 Normal = normalize(cross(ddy(Surface.xyz), ddx(Surface.xyz)));
    float Facing = smoothstep(0.25, 0.55, abs(dot(Normal, normalize(DecalUp))));
    // The ends of the box fade too, so a mark on a slope does not end in a hard line.
    float Ends = 1.0 - smoothstep(0.3, 0.5, Outside.y);
    float Fog = saturate((distance(Surface.xyz, Eye) - FogStart) / FogSpan);
    float4 Texel = tex2D(DecalSampler, float2(Local.x + 0.5, 0.5 - Local.z));
    Color = Texel.rgb * Tint.rgb;
    Coverage = Texel.a * Tint.a * Facing * Ends * (1.0 - Fog);
}

// Drawn with the blend Destination * Source: the scene keeps its own lighting and the mark darkens or stains it.
float4 MultiplyPS(BoxOutput input) : COLOR0
{
    float3 Color;
    float Coverage;
    Mark(input.Clip, Color, Coverage);
    return float4(lerp(float3(1.0, 1.0, 1.0), Color, Coverage), 1.0);
}

// Drawn added to the scene, for marks that give their own light.
float4 GlowPS(BoxOutput input) : COLOR0
{
    float3 Color;
    float Coverage;
    Mark(input.Clip, Color, Coverage);
    return float4(Color * Coverage, 0.0);
}

technique Multiply
{
    pass
    {
        VertexShader = compile vs_4_0 BoxVS();
        PixelShader = compile ps_4_0 MultiplyPS();
    }
}

technique Glow
{
    pass
    {
        VertexShader = compile vs_4_0 BoxVS();
        PixelShader = compile ps_4_0 GlowPS();
    }
}
