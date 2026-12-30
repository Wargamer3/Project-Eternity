// What a body is made of. Its material map holds, as the files do, the roughness in green and the metal in blue; red is 1 everywhere but on the skin, where it is 0.
// Alpha is the share of the sky that the body itself leaves open, less in its hollows and under its hair.
texture MaterialMap;
sampler MaterialSampler = sampler_state
{
    Texture = (MaterialMap);
    Filter = Anisotropic;
    MaxAnisotropy = 8;
    AddressU = Wrap;
    AddressV = Wrap;
};
bool HasMaterialMap = false;
// For a surface without a map: 0 for wood, cloth or skin, 1 for bare metal.
float SurfaceMetalness = 0;

// The sky as Sky Sphere.fx draws it, without its sun and its clouds, and the light that the ground sends back under it.
float3 SkyZenith;
float3 SkyHorizon;
float3 SkyGround;
// How high the sun is, from 0 at night to 1, as Height Triplanar.fx counts it. An eye that sees the day hardly sees a lamp.
float Daylight = 0;
static const float DayLampShare = 0.12;

// What a surface shows of what is around it, the less sharp the rougher it is.
float3 GetSkyAround(float3 Toward, float Roughness)
{
    float3 Up = LightFromScreen(lerp(SkyZenith, SkyHorizon, pow(1.0 - saturate(Toward.y), 3.2)));
    float Soft = 0.06 + 0.7 * Roughness;
    return lerp(SkyGround, Up, smoothstep(-Soft, Soft, Toward.y));
}

struct BodyMaterial
{
    float Skin;
    float Roughness;
    float Metal;
    float Open;
};

BodyMaterial ReadBodyMaterial(float2 Uv)
{
    BodyMaterial Made;
    Made.Skin = 0;
    Made.Roughness = SurfaceRoughness;
    Made.Metal = SurfaceMetalness;
    Made.Open = 1;
    [branch]
    if (HasMaterialMap)
    {
        float4 Map = tex2D(MaterialSampler, Uv);
        Made.Skin = 1.0 - Map.r;
        Made.Roughness = Map.g;
        Made.Metal = Map.b;
        Made.Open = Map.a;
    }

    return Made;
}

// SunHighlight for any material: Mirror is what it sends back when it is seen from the front, the color of the metal or a pale gray.
float3 GetHighlight(float3 Normal, float3 Toward, float3 ToEye, float Roughness, float3 Mirror)
{
    float3 Half = normalize(Toward + ToEye);
    float NormalLight = saturate(dot(Normal, Toward));
    float NormalEye = saturate(dot(Normal, ToEye));
    float NormalHalf = saturate(dot(Normal, Half));
    float Alpha = Roughness * Roughness;
    float AlphaSquared = Alpha * Alpha;
    float Spread = NormalHalf * NormalHalf * (AlphaSquared - 1.0) + 1.0;
    float K = Alpha * 0.5;
    float Visibility = 0.25 / ((NormalLight * (1.0 - K) + K) * (NormalEye * (1.0 - K) + K));
    float3 Fresnel = Mirror + (1.0 - Mirror) * pow(1.0 - saturate(dot(Half, ToEye)), 5.0);
    return AlphaSquared / (Spread * Spread) * Visibility * NormalLight * Fresnel;
}

// What the lamps send back, found as LightFromLamps finds them.
float3 ShineFromLamps(float3 World, float3 Normal, float3 ToEye, float Roughness, float3 Mirror)
{
    float3 Shine = 0;
    if (LampCount < 1)
    {
        return Shine;
    }

    float4 Cell = GetLampCell(World);
    [loop]
    for (int Place = 0; Place < LampsPerCell; Place++)
    {
        float Number = GetLampNumber(Cell, Place);
        if (Number < 0.5)
        {
            break;
        }

        float4 Lamp = GetLampPlace(Number);
        float3 To = Lamp.xyz - World;
        float Fall = saturate(1.0 - dot(To, To) / (max(Lamp.w, 1.0) * max(Lamp.w, 1.0)));
        Shine += LightFromScreen(GetLampColor(Number).rgb * Fall * Fall) * GetHighlight(Normal, normalize(To), ToEye, Roughness, Mirror);
    }

    return Shine;
}
