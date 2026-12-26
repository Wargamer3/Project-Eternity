// The scenery. Its light is stored in its vertices; the techniques differ by how a reflection goes over the colour.
#include "Stage Scenery Common.fxh"

StagePicture(Color, Wrap);
StagePicture(Normal, Wrap);
StagePicture(DetailNormal, Wrap);
StagePicture(ReflectionMask, Wrap);
StagePicture(DirtMask, Wrap);
StagePicture(StandingShadow, Wrap);
StagePicture(Dots, Wrap);

#define PlaceLampCount 2

// The lamps of the scene that light the scenery only, pixel by pixel.
cbuffer PlaceLamps
{
    // Where they are, then how fast they fade.
    float4 PlaceLampPlaces[PlaceLampCount];
    // Their colour, then how far they reach.
    float4 PlaceLampColors[PlaceLampCount];
    // Toward where they come from, then the edge of their beam and one over its softness.
    float4 PlaceLampWays[PlaceLampCount];
    float4 PlaceLampEdges[PlaceLampCount];
    float4 PlaceLampNumber;
};

cbuffer Material
{
    float4 BaseColor;
    // The colour gets deeper where its picture is dark: how much for its green, then the least.
    float4 ColorDepth;
    float4 ColorOffset;
    float4 ColorScale;
    float4 DetailNormalPower;
    // 1 when the second waves of the sea have a picture of their own, on the last position in the pictures.
    float4 DetailWave;
    float4 DirtChannel;
    float4 DirtColor;
    // Scale and lowest value of the amount of dirt.
    float4 DirtRange;
    float4 DirtUv;
    // 0 mixes the dirt colour, 1 multiplies by it, 2 multiplies the grey of the picture by its own colour.
    float4 DirtWay;
    float4 DotsColor;
    float4 FlatColor;
    float4 FresnelBias;
    float4 FresnelPower;
    float4 HeightFogBottom;
    float4 HeightFogRange;
    float4 HeightFogTop;
    // 1 for what the lamps of the scene light.
    float4 LampShare;
    float4 NormalPower;
    // 1 when the fog of the place doesn't reach the material.
    float4 OwnFog;
    float4 PictureUv;
    float4 Reflectivity;
    float4 ReflectionColor;
    float4 ReflectionDimmed;
    float4 ReflectionInfluence;
    float4 ReflectionMaskChannel;
    // 1 when each colour of the reflection has its own mask.
    float4 ReflectionMaskColored;
    float4 ReflectionMaskRange;
    float4 ReflectionMaskUv;
    float4 ReflectionRestrain;
    float4 StandingShadowChannel;
    float4 StandingShadowColor;
    // Added to what the picture says, before what is under zero is left out.
    float4 StandingShadowShift;
    float4 StandingShadowUv;
    float4 WaterScale;
    float4 Wear;
};

// The reflection, with how much of it shows in a.
float4 ReadReflection(PixelInput Input)
{
    float4 Reflection = ReadReflectionAt(reflect(GetView(Input), normalize(Input.Normal)));
    float4 MaskPicture = tex2D(ReflectionMaskSampler, ReadUv(Input, ReflectionMaskUv.x));
    float Mask = dot(MaskPicture, ReflectionMaskChannel);
    float Alpha = Reflection.a + ReflectionRestrain.x * (1 - Reflection.a);
    Reflection.rgb *= ReflectionColor.rgb * lerp(1, Reflection.a, ReflectionDimmed.x);
    Reflection.rgb *= lerp(1, MaskPicture.rgb * ReflectionMaskRange.x + ReflectionMaskRange.y, ReflectionMaskColored.x);
    Reflection.a = lerp(Alpha, 1, ReflectionDimmed.x) * lerp(Mask * ReflectionMaskRange.x + ReflectionMaskRange.y, 1, ReflectionMaskColored.x);
    return Reflection;
}

float ReadStandingShadow(PixelInput Input)
{
    return max(dot(tex2D(StandingShadowSampler, ReadUv(Input, StandingShadowUv.x)), StandingShadowChannel) + StandingShadowShift.x, 0);
}

// The colour of the material before its light and its reflection.
float3 ReadColor(PixelInput Input, float StandingShadow)
{
    float3 Picture = tex2D(ColorSampler, Input.FirstUv.xy).rgb + ColorOffset.x;
    float3 Color = Picture;
    if (DirtWay.x > 1.5)
    {
        Color = Picture.rrr;
    }

    Color *= ColorScale.rgb + (1 - StandingShadow) * Wear.x;
    Color *= Picture.g * ColorDepth.x + ColorDepth.y;
    Color = lerp(Color, BaseColor.rgb, FlatColor.x);

    float DirtShare = (dot(tex2D(DirtMaskSampler, ReadUv(Input, DirtUv.x)), DirtChannel) * DirtRange.x + DirtRange.y) * Input.LastUv.z;
    float3 Dirt = DirtColor.rgb;
    if (DirtWay.x > 1.5)
    {
        Dirt = Color * Picture;
    }
    else if (DirtWay.x > 0.5)
    {
        Dirt = Color * DirtColor.rgb;
    }

    return lerp(Color, Dirt, DirtShare);
}

// The colour in the light painted in the vertices, that the lamps make brighter. They shine where the mask of the reflection lets them.
float3 GetLitColor(PixelInput Input, float StandingShadow)
{
    float3 Color = ReadColor(Input, StandingShadow);
    float3 Light = 1;
    float3 Shine = 0;
    [branch]
    if (PlaceLampNumber.x * LampShare.x > 0)
    {
        float3 Facing = normalize(Input.Normal);
        float3 Reflected = reflect(GetView(Input), Facing);
        for (int L = 0; L < PlaceLampCount; L++)
        {
            float3 Way = PlaceLampPlaces[L].xyz - Input.WorldPosition.xyz;
            float Distance = max(length(Way), 0.001);
            Way /= Distance;
            float Reach = max(PlaceLampColors[L].w, 0.001);
            float Strength = max(Reach - Distance, 0) / (Reach * pow(Distance, PlaceLampPlaces[L].w));
            Strength *= saturate((dot(PlaceLampWays[L].xyz, Way) - PlaceLampEdges[L].x) * PlaceLampEdges[L].y);
            Light += PlaceLampColors[L].rgb * Strength * saturate(dot(Facing, Way));
            Shine += PlaceLampColors[L].rgb * Strength * pow(max(dot(Reflected, Way), 0.0001), max(LampShine.w, 0.001));
        }

        float Mask = dot(tex2D(ReflectionMaskSampler, ReadUv(Input, ReflectionMaskUv.x)), ReflectionMaskChannel);
        Shine *= LampShine.rgb * max(Mask * ReflectionMaskRange.x + ReflectionMaskRange.y, 0);
    }

    return (Color * Light + Shine) * Input.Light.rgb;
}

float4 FinishScenery(PixelInput Input, float3 Light, float StandingShadow)
{
    float Alpha = ReadAlpha(Input.FirstUv.xy);
    Light *= 1 + StandingShadow * (StandingShadowColor.rgb - 1);
    float LitShare = ReadLitShare(Input.WorldPosition.xyz, normalize(Input.Normal));
    float FacingShare = saturate(dot(normalize(Input.Normal), ShadowLight.xyz) * 4);
    Light *= 1 - (1 - LitShare) * FacingShare * ShadowDarkness.y;

    float HeightShare = saturate((Input.WorldPosition.w - HeightFogRange.x) / (HeightFogRange.y - HeightFogRange.x));
    float4 HeightFog = lerp(HeightFogTop, HeightFogBottom, HeightShare);
    Light = lerp(Light, HeightFog.rgb, HeightFog.a);
    return FinishPixelInFog(max(Light, 0), Alpha * Input.Light.a, Input.WorldPosition.xyz, 1 - OwnFog.x, 1);
}

float4 SceneryPS(PixelInput Input) : SV_TARGET0
{
    KeepAlpha(ReadAlpha(Input.FirstUv.xy) * Input.Light.a);
    float StandingShadow = ReadStandingShadow(Input);
    return FinishScenery(Input, GetLitColor(Input, StandingShadow), StandingShadow);
}

// The reflection takes the place of the colour.
float4 SceneryLerpPS(PixelInput Input) : SV_TARGET0
{
    KeepAlpha(ReadAlpha(Input.FirstUv.xy) * Input.Light.a);
    float StandingShadow = ReadStandingShadow(Input);
    float4 Reflection = ReadReflection(Input);
    float3 Color = lerp(ReadColor(Input, StandingShadow), Reflection.rgb, Reflection.a * Reflectivity.rgb);
    return FinishScenery(Input, Color * Input.Light.rgb, StandingShadow);
}

// The reflection brightens the colour, less where it is bright already.
float4 SceneryScreenPS(PixelInput Input) : SV_TARGET0
{
    KeepAlpha(ReadAlpha(Input.FirstUv.xy) * Input.Light.a);
    float StandingShadow = ReadStandingShadow(Input);
    float4 Reflection = ReadReflection(Input);
    float3 Shine = Reflection.rgb * Reflection.a;
    float3 Color = GetLitColor(Input, StandingShadow);
    return FinishScenery(Input, Color + Shine - Color * saturate(Shine), StandingShadow);
}

// The reflection shows where the lit colour is dark.
float4 SceneryBrightPS(PixelInput Input) : SV_TARGET0
{
    KeepAlpha(ReadAlpha(Input.FirstUv.xy) * Input.Light.a);
    float StandingShadow = ReadStandingShadow(Input);
    float4 Reflection = ReadReflection(Input);
    float3 Color = GetLitColor(Input, StandingShadow);
    float3 Shine = Reflection.rgb * Reflection.a * Reflectivity.rgb;
    return FinishScenery(Input, Color + Shine * (1 - saturate(length(Color) * ReflectionInfluence.x)), StandingShadow);
}

// Only the reflection is seen, in the colour of the material.
float4 SceneryOnlyPS(PixelInput Input) : SV_TARGET0
{
    KeepAlpha(ReadAlpha(Input.FirstUv.xy) * Input.Light.a);
    float StandingShadow = ReadStandingShadow(Input);
    float4 Reflection = ReadReflection(Input);
    float3 Color = ReadColor(Input, StandingShadow) * Input.Light.rgb;
    return FinishScenery(Input, Color * Reflection.rgb * Reflection.a * Reflectivity.rgb, StandingShadow);
}

// The reflection makes the colour lighter or darker.
float4 SceneryShiftPS(PixelInput Input) : SV_TARGET0
{
    float StandingShadow = ReadStandingShadow(Input);
    float4 Reflection = ReadReflection(Input);
    float3 Color = ReadColor(Input, StandingShadow) + (Reflection.rgb - 0.5) * Reflection.a;
    return FinishScenery(Input, Color * Input.Light.rgb, StandingShadow);
}

float4 PlainPS(PixelInput Input) : SV_TARGET0
{
    return FinishScenery(Input, BaseColor.rgb * Input.Light.rgb, 0);
}

// Running water: its picture gives how much of it shows, and the second one its foam.
float4 WaterPS(PixelInput Input) : SV_TARGET0
{
    float Alpha = tex2D(ColorSampler, Input.FirstUv.xy).y * BaseColor.a * Input.Light.a * WaterScale.x;
    float Foam = tex2D(ColorSampler, Input.FirstUv.zw).y * WaterScale.y;
    float3 Color = BaseColor.rgb + (DirtColor.rgb - 0.5) * Foam;
    return FinishPixel(Color * Input.Light.rgb, saturate(Alpha), Input.WorldPosition.xyz);
}

float4 SeaPS(PixelInput Input) : SV_TARGET0
{
    float3 FirstWave = tex2D(NormalSampler, Input.FirstUv.xy).xyz - 0.5;
    float3 SecondWave = tex2D(NormalSampler, Input.FirstUv.zw).xyz - 0.5;
    if (DetailWave.x > 0)
    {
        FirstWave = tex2D(NormalSampler, Input.FirstUv.zw).xyz - 0.5;
        SecondWave = tex2D(DetailNormalSampler, Input.LastUv.xy).xyz - 0.5;
    }

    FirstWave = normalize(float3(FirstWave.xy * NormalPower.x, FirstWave.z));
    SecondWave = normalize(float3(SecondWave.xy * DetailNormalPower.x, SecondWave.z));
    float3 Wave = normalize(FirstWave * SecondWave.z + float3(SecondWave.xy, 0));
    float3 Normal = normalize(Input.Normal);
    float3 Tangent = normalize(Input.Tangent.xyz);
    Normal = normalize(Tangent * Wave.x + cross(Normal, Tangent) * sign(Input.Tangent.w) * Wave.y + Normal * Wave.z);

    float3 View = GetView(Input);
    float4 Reflection = ReadReflectionAt(reflect(View, Normal));
    float Fresnel = saturate(lerp(FresnelBias.x, 1, pow(max(1 - saturate(abs(dot(View, Normal))), 0.0001), FresnelPower.x)));
    float Alpha = Reflection.a + ReflectionRestrain.x * (1 - Reflection.a);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb * ColorScale.rgb;
    Color = lerp(Color, Reflection.rgb, Alpha * Fresnel * Reflectivity.rgb);
    return FinishScenery(Input, Color * Input.Light.rgb, 0);
}

// A picture made of light, with moving dots on some. It is mixed with what is behind it here, because its colour can be brighter than white.
float4 HologramPS(PixelInput Input) : SV_TARGET0
{
    float4 Color = tex2D(ColorSampler, ReadUv(Input, PictureUv.x)) * BaseColor;
    float4 Dots = tex2D(DotsSampler, Input.FirstUv.xy) * DotsColor;
    Color.rgb = min(lerp(Color.rgb, Dots.rgb, Dots.a) * Input.Light.rgb, BrightestColor);
    float Alpha = saturate(Color.a * Input.Light.a) * Opacity.x;
    return float4(Color.rgb * Alpha * DrawnLight.x, Alpha);
}

texture DistancePicture;
sampler DistanceSampler = sampler_state
{
    Texture = <DistancePicture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

float4 ScreenPixel;
// How a mist thins out near what is behind it: how suddenly, then how much for each metre.
float4 SoftEdge;
// How far the wisps push the clouds of a mist, the size of the wisps and how fast they move beside the clouds.
float4 Bend;

// A sheet of mist: clouds that slide, pushed around by wisps. It can't be seen from its side, nor where it touches something. The fog is not on it.
float4 MistPS(PixelInput Input) : SV_TARGET0
{
    float2 Uv = Input.FirstUv.xy - UvOffset.xy;
    float Wisp = tex2D(DotsSampler, Uv * Bend.yz + float2(0, UvOffset.y * Bend.w)).a;
    float4 Clouds = tex2D(ColorSampler, Input.FirstUv.xy + Wisp * Bend.x) * BaseColor * Input.Light;
    float FacingShare = abs(dot(normalize(Input.Normal), GetView(Input)));
    float Depth = mul(float4(Input.WorldPosition.xyz, 1), ViewProjection).w;
    float FreeDepth = tex2Dlod(DistanceSampler, float4(Input.Position.xy * ScreenPixel.xy, 0, 0)).x - Depth;
    float FreeShare = pow(max(saturate(FreeDepth * SoftEdge.y), 0.0001), SoftEdge.x);
    return float4(min(Clouds.rgb, BrightestColor) * DrawnLight.x, Clouds.a * FacingShare * FreeShare * Opacity.x);
}

technique Scenery
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 SceneryPS();
    }
}

technique SceneryLerp
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 SceneryLerpPS();
    }
}

technique SceneryScreen
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 SceneryScreenPS();
    }
}

technique SceneryBright
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 SceneryBrightPS();
    }
}

technique SceneryOnly
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 SceneryOnlyPS();
    }
}

technique Mist
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 MistPS();
    }
}

technique SceneryShift
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 SceneryShiftPS();
    }
}

technique Plain
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 PlainPS();
    }
}

technique Hologram
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 HologramPS();
    }
}

technique Water
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 WaterPS();
    }
}

technique Sea
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 SeaPS();
    }
}
