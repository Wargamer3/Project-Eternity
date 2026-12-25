// The creatures, the soldiers and their machines: one shader whose settings say which channel of which picture does what.
#include "Stage Character Common.fxh"

cbuffer Material
{
    float4 BackChannel;
    float4 ColorScale;
    // How much the detail picture is added to the colour.
    float4 DetailAdded;
    // Which channels of the second detail picture multiply the colour.
    float4 DetailGain;
    float4 DetailNormalPower;
    // Which channels of the specular picture say where the second pictures are: the colour replaces the first one, the relief is added to it.
    float4 DetailPlace;
    // Which channel of the second detail picture says where the first one replaces the colour.
    float4 DetailShareChannel;
    // How much stronger the shine gets on the outline, where the third channel of the specular picture is dark.
    float4 OutlineShine;
    // Which channel of the specular picture gives small hairs that glow on the outline.
    float4 FuzzMask;
    // Which channel of the specular picture makes the colour brighter, and which one makes it glow by itself.
    float4 GainChannel;
    float4 GlowChannel;
    // 1 when the relief follows the second position in the pictures.
    float4 NormalUv;
    // The light the material has everywhere.
    float4 OwnAmbient;
    // Which channel of the mask says how sharp the shine is, then from this channel to the power of the shine: scale and lowest value.
    float4 PowerChannel;
    float4 ShineRange;
    // Which channels reflect and shine: the first three of the specular picture, then the third one of the relief.
    float4 ReflectionChannel;
    float4 ShineChannel;
    float4 ShineColor;
    // 1 when the third channel of the normal picture is something else than the normal.
    float4 RiseFromSlope;
    // How much the lights follow the tone picture, then what is left of it in a shadow.
    float4 ToneShare;
};

cbuffer LustreMaterial
{
    // Which channel of the specular picture burns the colour, which one leaves it as it is, and which one adds another burnt colour to it.
    float4 HotChannel;
    float4 HotScale;
    float4 PlainChannel;
    float4 WarmChannel;
    float4 WarmScale;
    // Which channel of the mask makes the colour glow by itself.
    float4 MaskGlowChannel;
    // How much of the reflection is there when the surface faces the camera.
    float4 FresnelBias;
};

// The light on a skin whose colour changes with the angle between the camera and each light.
float3 GetRainbowLight(LitSurface Surface)
{
    float3 Light = 0;
    [branch]
    if (LampColor.w > 0)
    {
        float LampAngle = 0.5 - 0.5 * dot(Surface.View, Surface.LampDirection);
        Light = saturate(tex2Dlod(ToneSampler, float4(LampAngle, 0.5, 0, 0)).rgb) * Surface.LampLight * saturate(dot(Surface.Normal, Surface.LampDirection)) * Surface.LampLitShare;
    }

    for (int L = 0; L < LightCount; L++)
    {
        float LitShare = saturate(dot(Surface.Normal, LightDirections[L].xyz));
        if (L == 0)
        {
            LitShare *= Surface.LitShare * Surface.LitShare;
        }

        float Angle = 0.5 - 0.5 * dot(Surface.View, LightDirections[L].xyz);
        Light += saturate(tex2Dlod(ToneSampler, float4(Angle, 0.5, 0, 0)).rgb) * LightColors[L].rgb * LitShare;
    }

    return Light;
}

float3 GetCreatureColor(PixelInput Input, bool IsBehind, uniform bool IsRainbow)
{
    float4 Specular = tex2D(SpecularSampler, Input.FirstUv.xy);
    float4 Bump = tex2D(NormalSampler, lerp(Input.FirstUv.xy, Input.FirstUv.zw, NormalUv.x));
    float4 Detail = tex2D(DetailSpecularSampler, Input.FirstUv.zw);
    float3 DetailColor = tex2D(DetailColorSampler, Input.FirstUv.zw).rgb;
    float2 Slope = Bump.xy - 0.5;
    float Rise = lerp(Bump.z - 0.5, sqrt(max(0.25 - dot(Slope, Slope), 0.0001)), RiseFromSlope.x);
    float PlaceShare = dot(Specular, DetailPlace);
    float3 DetailBump = ReadBump(tex2D(DetailNormalSampler, Input.FirstUv.zw).xy, DetailNormalPower.x + PlaceShare);
    float3 Normal = TurnBump(Input, AddBump(normalize(float3(Slope * NormalPower.x, Rise)), DetailBump), GetSide(IsBehind));
    LitSurface Surface = ReadSurface(Input, Normal);

    float Glow = dot(Specular, GlowChannel);
    float4 Reflection = ReadReflection(Surface);
    float3 Color = tex2D(ColorSampler, Input.FirstUv.xy).rgb * (ColorScale.rgb + dot(Specular, GainChannel));
    Color *= dot(float4(Detail.xyz, 1), DetailGain);
    Color = lerp(Color, DetailColor, dot(Detail, DetailShareChannel) + PlaceShare) + (DetailColor - 0.5) * DetailAdded.x;
    Color += (Reflection.rgb - 0.5) * Reflection.a * dot(float4(Specular.xyz, Bump.z), ReflectionChannel);

    float3 MainLight;
    if (IsRainbow)
    {
        MainLight = GetRainbowLight(Surface);
    }
    else
    {
        [branch]
        if (ToneShare.x > 0)
        {
            MainLight = GetTonedLight(Surface, ToneShare.x, ToneShare.y);
        }
        else
        {
            MainLight = GetPlainLight(Surface);
        }
    }

    float Power = dot(tex2D(MaskSampler, Input.FirstUv.xy), PowerChannel) * ShineRange.x + ShineRange.y;
    float3 Ambient = Surface.Ambient + OwnAmbient.rgb * (1 - Surface.SurroundingsShare);
    float Strength = dot(float4(Specular.xyz, Bump.z), ShineChannel);
    [branch]
    if (OutlineShine.x > 0)
    {
        Power = lerp(Specular.z * 64 + 3, Power, Surface.FacingView);
        Strength *= 1 + (1 - Surface.FacingView) * OutlineShine.x * (1 - Specular.z);
    }

    float3 Light = Color * (MainLight + Ambient) + GetSpecular(Surface, Power) * Strength * ShineColor.rgb;
    Light += ReadFuzz(Surface) * dot(Specular, FuzzMask);
    if (IsBehind)
    {
        Light *= dot(float4(Specular.xyz, 1), BackChannel);
    }

    return lerp(Light, Color, Glow) * Input.Light.rgb;
}

float4 CreaturePS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    float Alpha = ReadAlpha(Input.FirstUv.xy) * Input.Light.a;
    KeepAlpha(Alpha);
    return FinishPixel(GetCreatureColor(Input, IsBehind, false), Alpha, Input.WorldPosition.xyz);
}

float4 RainbowPS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    float Alpha = ReadAlpha(Input.FirstUv.xy) * Input.Light.a;
    KeepAlpha(Alpha);
    return FinishPixel(GetCreatureColor(Input, IsBehind, true), Alpha, Input.WorldPosition.xyz);
}

// The hair of a creature fills the samples of a pixel like the other hair.
float4 SoftCreaturePS(PixelInput Input, bool IsBehind : SV_IsFrontFace, out uint Samples : SV_Coverage) : SV_TARGET0
{
    float Alpha = ReadAlpha(Input.FirstUv.xy) * Input.Light.a;
    KeepAlpha(Alpha);
    Samples = 15;
    [branch]
    if (AlphaRange.z > 0)
    {
        return 0;
    }

    Samples = FilledSamples[uint(saturate(Alpha) * 4 + 0.5)];
    return FinishPixel(GetCreatureColor(Input, IsBehind, false), 1, Input.WorldPosition.xyz);
}

// How bright a light looks, for the ambient light to leave it its place.
static const float3 LightShare = float3(0.1047, 0.20548, 0.039916);

// FF13-2 adds the lights as the eye does: their squares, then the root of the sum.
float3 GetSquaredLight(LitSurface Surface)
{
    float3 Light = Surface.LampLight * Surface.LampLight * saturate(dot(Surface.Normal, Surface.LampDirection)) * Surface.LampLitShare;
    for (int L = 0; L < LightCount; L++)
    {
        float LitShare = saturate(dot(Surface.Normal, LightDirections[L].xyz));
        if (L == 0)
        {
            LitShare *= Surface.LitShare;
        }

        Light += LightColors[L].rgb * LightColors[L].rgb * LitShare;
    }

    return sqrt(Light + Surface.Ambient * Surface.Ambient * saturate(1 - dot(Light, LightShare)));
}

float3 GetSquaredSpecular(LitSurface Surface, float Power)
{
    float3 Specular = 0;
    for (int L = 0; L < LightCount; L++)
    {
        float Shine = pow(max(saturate(dot(Surface.Reflected, LightDirections[L].xyz)), 0.0001), Power);
        if (L == 0)
        {
            Shine *= Surface.LitShare;
        }

        Specular += LightColors[L].rgb * LightColors[L].rgb * Shine;
    }

    return sqrt(Specular);
}

// The metals and the crystals of FF13-2: they reflect more on their outline, and some of their parts burn from the inside. The channels are the first three of the
// specular picture, then the third one of the relief.
float4 LustrePS(PixelInput Input, bool IsBehind : SV_IsFrontFace) : SV_TARGET0
{
    float3 Bump = tex2D(NormalSampler, Input.FirstUv.xy).xyz;
    float4 Specular = float4(tex2D(SpecularSampler, Input.FirstUv.xy).xyz, Bump.z);
    float4 Detail = tex2D(DetailSpecularSampler, Input.FirstUv.xy);
    float3 DetailBump = ReadBump(tex2D(DetailNormalSampler, Input.LastUv.xy).xy, max(dot(Detail, DetailNormalPower), 0.0001));
    LitSurface Surface = ReadSurface(Input, TurnBump(Input, AddBump(ReadBump(Bump.xy, NormalPower.x), DetailBump), GetSide(IsBehind)));

    float3 Picture = tex2D(ColorSampler, Input.FirstUv.xy).rgb;
    float3 DetailColor = tex2D(DetailColorSampler, Input.FirstUv.zw).rgb;
    float3 Color = lerp(Picture * (ColorScale.rgb + dot(Specular, GainChannel)), DetailColor, dot(Specular, DetailShareChannel));
    Color = lerp(Color, Picture * HotScale.rgb, dot(Specular, HotChannel));
    Color = lerp(Color, Picture, dot(Specular, PlainChannel));
    Color = lerp(Color, DetailColor, dot(Detail, DetailPlace));
    Color += (Picture * WarmScale.rgb - 0.5) * dot(Specular, WarmChannel);

    float Fresnel = saturate((1 - FresnelBias.x) * pow(1 - Surface.FacingView, 5) + FresnelBias.x);
    float4 Reflection = ReadReflection(Surface);
    Color = Color * saturate(1.5 - Fresnel) + Reflection.rgb * Reflection.a * Fresnel * dot(Specular, ReflectionChannel);

    float3 Light = Color * GetSquaredLight(Surface) + GetSquaredSpecular(Surface, Specular.x * ShineRange.x + ShineRange.y) * dot(Specular, ShineChannel);
    float Glow = dot(Specular, GlowChannel) + dot(tex2D(MaskSampler, Input.FirstUv.xy), MaskGlowChannel);
    return FinishPixel(lerp(Light, Color, Glow) * Input.Light.rgb, Input.Light.a, Input.WorldPosition.xyz);
}

technique Lustre
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 LustrePS();
    }
}

technique Creature
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 CreaturePS();
    }
}

technique Rainbow
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_4_0 RainbowPS();
    }
}

technique SoftCreature
{
    pass P0
    {
        VertexShader = compile vs_4_0 StageVS();
        PixelShader = compile ps_5_0 SoftCreaturePS();
    }
}
