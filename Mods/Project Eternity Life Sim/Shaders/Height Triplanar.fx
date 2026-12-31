float SnowSeason;
float SnowOceanLevel;
matrix WorldViewProj;
float ShoreScale = 1;
float3 ChunkOrigin;
float2 MaterialAnchor;
float MeadowEnabled;
float3 MeadowWind;
texture Noise;
sampler MeadowNoise = sampler_state
{
    Texture = (Noise);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = None;
    AddressU = Wrap;
    AddressV = Wrap;
};
float3 Eye;
float3 SunDir = float3(0.35, 0.86, 0.25);
// Where the light comes from at night: the moon while it is up, else straight above.
float3 NightKey = float3(0.2, 1.0, 0.15);
float3 FogColor = float3(0.76, 0.81, 0.84);
float FogStart = 520.0;
float FogSpan = 1400.0;
#include "Lamp Cells.fxh"
float4 Contacts[24];
int ContactCount;
// How hard it rains right now, from 0 to 1, for the rings on standing water.
float RainFall = 0;
// How much the rain has soaked the far ground, as the near one has it in its vertices.
float RainWet = 0;
// The lightning's brightening of the far water, which takes no sky or sun light.
float Flash = 1;
// The sky's light, from every side the ground is open to, and the sun's at full strength: SkyDraw's SkyAmbient with its fill, and its
// KeyColor, which carry the hour, the weather and the lightning.
float3 SkyLight = float3(0.38, 0.38, 0.38);
float3 SunLight = float3(0.62, 0.58, 0.50);
float3 SheetTint = float3(1, 1, 1);
// The far ground's samples: heights in r, and the ground paint, one texel per sample. A sample sits at the centre of its texel.
texture FarHeight;
sampler FarHeightSampler = sampler_state
{
    Texture = (FarHeight);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};
texture FarPaint;
sampler FarPaintSampler = sampler_state
{
    Texture = (FarPaint);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};
// The level of the water over the far samples, one texel per sample. A dry sample's level sits under its ground.
texture FarWater;
sampler FarWaterSampler = sampler_state
{
    Texture = (FarWater);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};
// The look of the water over the far samples, a place in WorldWater.ListLook in each, and the colors of every look, with its froth along the banks and
// its broken light in FarWaterShallow.w and FarWaterDeep.w.
texture FarWaterLook;
sampler FarWaterLookSampler = sampler_state
{
    Texture = (FarWaterLook);
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = None;
    AddressU = Clamp;
    AddressV = Clamp;
};
float4 FarWaterShallow[8];
float4 FarWaterDeep[8];
// The color of each look where it is a clear stream, with its bed, and in w how much of it is.
float4 FarWaterStream[8];
float FarWaterTime;
// The sky overhead, which the far water mirrors where the eye looks down on it.
float3 FarZenith;
// How much the trees shade the ground, one texel per cell of the canopy's shade grid.
texture CanopyShade;
sampler CanopyShadeSampler = sampler_state
{
    Texture = (CanopyShade);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = None;
    AddressU = Clamp;
    AddressV = Clamp;
};
// The looks of the ground over the world, in rows over one another: the tint of the grass at half strength in rgb and the share of earth in a, then the
// shares of the layers of the world, four to a row. The last share says how much of the snow is missing.
texture MeadowLook;
sampler MeadowLookSampler = sampler_state
{
    Texture = (MeadowLook);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = None;
    AddressU = Clamp;
    AddressV = Clamp;
};
// A ground position maps to a texture coordinate as (position - xy) * zw, for the far samples, the canopy's shade and the meadow zones.
float4 FarSheet;
float4 CanopyShadeFrame;
float4 MeadowLookFrame;
// The same looks in finer cells around the eye, for what is too narrow for the cells of the whole world.
texture MeadowLookNear;
sampler MeadowLookNearSampler = sampler_state
{
    Texture = (MeadowLookNear);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = None;
    AddressU = Clamp;
    AddressV = Clamp;
};
float4 MeadowLookNearFrame;
// How many rows of shares follow the looks in each of the two textures, 0 or 2, and half a row of texels of each, as a share of the texture.
float2 MeadowShareRows;
float2 MeadowHalfRow;
// The first and last sample of the sheet across the ground, in xy and zw. The patches stop at them.
float4 FarBounds;
// How many cells cross a patch's side, and the sides of a level 0 patch across the ground. Each level doubles them.
float FarGridCells;
float2 FarLeaf;
// For each patch level, the distance at which its vertices start to slide onto the next coarser grid, and one over the distance
// over which they slide.
float2 FarMorph[16];

// The chunk's baked ground map, seen from above, as GroundMapTextures binds it. A point of the chunk's frame has its map coordinates
// at xz * GroundMapScale.x + GroundMapScale.y. The light map holds the lamps' light in rgb and the share of sky in alpha; the sun map
// the sun's bounce at BakedSun's hours, which GroundMapSunWeights blends for the hour shown; the tint map the red and blue of the sky's
// light in xy and of the sun's bounce over the baked hours in zw.
float GroundMapEnabled = 0;
float2 GroundMapScale = float2(1, 0);
float4 GroundMapSunWeights = float4(0, 0, 0, 0);
float GroundMapLamps = 0;
texture GroundMapLight;
sampler GroundMapLightSampler = sampler_state
{
    Texture = (GroundMapLight);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture GroundMapSun;
sampler GroundMapSunSampler = sampler_state
{
    Texture = (GroundMapSun);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture GroundMapTint;
sampler GroundMapTintSampler = sampler_state
{
    Texture = (GroundMapTint);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

// A baked light's color from its luminance and its red and blue: the green is what the luminance leaves.
float3 BakedColor(float Luminance, float2 RedBlue)
{
    float Green = (Luminance - 0.299 * RedBlue.x - 0.114 * RedBlue.y) / 0.587;
    return max(float3(RedBlue.x, Green, RedBlue.y), 0.0);
}

// The pictures of the grounds, one to a layer of the arrays: their color, their relief, then how rough they are in r, what glows in b and how high they are in a.
Texture2DArray GroundColors;
// The grounds laid over the common ones are read with SampleGrad, so that their stains and stones stay sharp seen low from far away. A texture takes one sampler.
sampler GroundColorSampler = sampler_state
{
    Texture = (GroundColors);
    Filter = Anisotropic;
    MaxAnisotropy = 8;
    AddressU = Wrap;
    AddressV = Wrap;
};
Texture2DArray GroundNormals;
sampler GroundNormalSampler = sampler_state
{
    Texture = (GroundNormals);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};
Texture2DArray GroundSurfaces;
sampler GroundSurfaceSampler = sampler_state
{
    Texture = (GroundSurfaces);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

// The grounds of the world, as GroundPictures.Apply lays them out: those every world has, its layers, the beds and the gravels of its waters, then its roads.
static const int GrassGround = 0;
static const int EarthGround = 1;
static const int MountainGround = 2;
static const int SandGround = 3;
static const int BeachGround = 4;
static const int DampGround = 5;
static const int RockGround = 6;
static const int SnowGround = 7;
static const int FirstLayerGround = 8;
static const int MostLayers = 7;
static const int FirstBedGround = 16;
static const int FirstGravelGround = 24;
static const int FirstRoadGround = 32;
static const int GroundCount = 40;
cbuffer WorldGroundTable
{
    // For each ground, how often its picture repeats across and down, in units, its layer in the arrays, and how much it glows.
    float4 GroundRepeat[GroundCount];
    // Its color, and for a layer, 0 when it covers the ground, 1 when it stains the grass and 2 when it grows in its place, with the color painted there. For a bed, how much of the stones shows. For a road, how much grass its
    // middle keeps.
    float4 GroundTint[GroundCount];
    // For a road, how high the earth stands between its stones, 0 for one without earth.
    float4 RoadEarth[GroundCount - FirstRoadGround];
    int LayerCount;
};

// How high the dirt stands between the stones of the road being drawn. At 2 it covers them all, as everywhere but on a street.
static float StoneSoil = 2.0;
static int StoneGround = EarthGround;
// The picture bare earth takes: that of the world, or that of the road being drawn.
static int BareGround = EarthGround;
// A road lies over the layers of the ground.
static bool HidesLayers = false;
// The color old moss gives the earth under it.
static float3 StainedEarth = 1.0;
struct VSInput
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float4 Blend : TEXCOORD0;
    float Wet : TEXCOORD1;
    float Shade : TEXCOORD2;
    float Open : TEXCOORD3;
    // How much of the sky the rock over a dug place hides: 0 on open ground.
    float UnderRock : TEXCOORD4;
    // How deep the water stands over it, in samples of the ground, under 0 on dry ground: HeightVertex.WaterDepth.
    float WaterDepth : TEXCOORD5;
    // How far inside the gravel along a river it lies, in units, under 0 past it: HeightVertex.Gravel.
    float Gravel : TEXCOORD6;
    // The look of the water it lies under or beside, a number of WorldWater: HeightVertex.WaterLook.
    float WaterLook : TEXCOORD7;
};

struct VSOutput
{
    float4 Position : SV_Position;
    float3 World : TEXCOORD0;
    float3 Normal : TEXCOORD1;
    float4 Blend : TEXCOORD2;
    float Wet : TEXCOORD3;
    float Shade : TEXCOORD4;
    float Open : TEXCOORD5;
    float2 GroundXZ : TEXCOORD6;
    float UnderRock : TEXCOORD7;
    float WaterDepth : TEXCOORD8;
    float Gravel : TEXCOORD9;
    nointerpolation float WaterLook : TEXCOORD10;
};

// One row of a texture of looks. Row 0 holds the looks, the others the shares of the layers.
float4 MeadowRow(sampler2D Looks, float2 Uv, float Rows, float HalfRow, float Row)
{
    float Height = 1.0 / (Rows + 1.0);
    return tex2Dlod(Looks, float4(Uv.x, clamp(Uv.y * Height, HalfRow, Height - HalfRow) + Row * Height, 0, 0));
}

// How much of the season's snow lies at a place: the last share of the looks is what is missing.
float SeasonSnow(float2 Ground, float Up, float Height)
{
    float Snow = SnowSeason * saturate((Up - 0.45) / 0.45) * step(SnowOceanLevel + 0.15, Height);
    [branch]
    if (Snow > 0 && MeadowLookFrame.z > 0 && MeadowShareRows.x > 0)
    {
        Snow *= 1.0 - MeadowRow(MeadowLookSampler, (Ground - MeadowLookFrame.xy) * MeadowLookFrame.zw, MeadowShareRows.x, MeadowHalfRow.x, 2).a;
    }

    return Snow;
}

VSOutput VS(VSInput input)
{
    VSOutput output;
    float3 world = input.Position + ChunkOrigin;
    output.Position = mul(float4(input.Position + ChunkOrigin, 1), WorldViewProj);
    output.World = world;
    output.GroundXZ = world.xz + MaterialAnchor;
    output.Normal = input.Normal;
    output.Blend = lerp(input.Blend, float4(0, 0, 0, 1), SeasonSnow(output.GroundXZ, input.Normal.y, input.Position.y));
    output.Wet = input.Wet;
    output.Shade = input.Shade;
    output.Open = input.Open;
    output.UnderRock = input.UnderRock;
    output.WaterDepth = input.WaterDepth;
    output.Gravel = input.Gravel;
    output.WaterLook = input.WaterLook;
    return output;
}

// How far a pixel goes across the ground, set at the start of each pixel: a picture is then read at the same size in every branch.
static float3 PlaceAcross;
static float3 PlaceDown;
static float2 OrganicAcross;
static float2 OrganicDown;

// The level of a picture for a pixel that goes this far over it, in repeats of the picture. The pictures are 1024 texels wide.
float GroundLod(float2 Across, float2 Down)
{
    float Footprint = max(dot(Across, Across), dot(Down, Down));
    return clamp(0.5 * log2(max(1.0, Footprint * (1024.0 * 1024.0))), 0.0, 10.0);
}

float3 GroundAddress(float2 Uv, int Ground)
{
    return float3(Uv, GroundRepeat[Ground].z);
}

float3 GroundColorAt(float2 Uv, int Ground, float Lod)
{
    return GroundColors.SampleLevel(GroundColorSampler, GroundAddress(Uv, Ground), Lod).rgb * GroundTint[Ground].rgb;
}

// The color of a ground laid over the common ones. Across and Down are how far a pixel goes over its picture.
float3 LaidColorAt(float2 Uv, int Ground, float2 Across, float2 Down)
{
    return GroundColors.SampleGrad(GroundColorSampler, GroundAddress(Uv, Ground), Across, Down).rgb * GroundTint[Ground].rgb;
}

// The color of any ground seen from above: Lod is for the common ones, Across and Down for those laid over them.
float3 TopColorAt(float2 Uv, int Ground, float Lod, float2 Across, float2 Down)
{
    float3 Color;
    [branch]
    if (Ground >= FirstLayerGround)
    {
        Color = LaidColorAt(Uv, Ground, Across, Down);
    }
    else
    {
        Color = GroundColorAt(Uv, Ground, Lod);
    }

    return Color;
}

float4 GroundSurfaceAt(float2 Uv, int Ground, float Lod)
{
    return GroundSurfaces.SampleLevel(GroundSurfaceSampler, GroundAddress(Uv, Ground), Lod);
}

// Bend the repeats continuously so adjoining chunks and the horizon share the pattern.
float2 MeadowCoordinates(float2 ground)
{
    float2 p = float2(0.91 * ground.x + 0.415 * ground.y, -0.415 * ground.x + 0.91 * ground.y);
    return p + 37.0 * sin(p.yx * float2(0.0061, 0.0043) + sin(p * 0.0017));
}

float2 CellOffset(float2 cell)
{
    float3 h = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
    h += dot(h, h.yzx + 33.33);
    return frac((h.xx + h.yz) * h.zy);
}

float MeadowVariation(float2 ground)
{
    float2 p = ground * 0.00083;
    float2 cell = floor(p);
    float2 f = frac(p);
    f *= f * (3.0 - 2.0 * f);
    float a = lerp(CellOffset(cell).x, CellOffset(cell + float2(1, 0)).x, f.x);
    float b = lerp(CellOffset(cell + float2(0, 1)).x, CellOffset(cell + 1.0).x, f.x);
    float2 width = fwidth(p);
    return lerp(lerp(a, b, f.y), 0.5, saturate(max(width.x, width.y)));
}

float MeadowCover(float height, float normalY)
{
    float elevation = 8.0 + (height - 8.0) / max(ShoreScale, 1.0);
    return MeadowEnabled * smoothstep(13.0, 17.0, elevation) * smoothstep(0.84, 0.96, normalY);
}

// Three offset copies meet continuously on a triangular grid. Use the unshifted
// texture footprint for every tap so changing a cell never introduces a mip seam.
void ScatteredSurface(float2 uv, float2 across, float2 down, int ground, float detail, out float3 color, out float3 tangent)
{
    color = 0;
    float lod = GroundLod(across, down);
    tangent = float3(0, 0, 1);
    if (lod >= 9.0)
    {
        color = GroundColorAt(uv, ground, lod);
        return;
    }
    float2 grid = float2(uv.x - 0.57735 * uv.y, 1.1547 * uv.y) * 0.82;
    float2 cell = floor(grid);
    float2 f = frac(grid);
    float upper = step(1.0, f.x + f.y);
    float3 w = float3(abs(1.0 - f.x - f.y), lerp(f.x, 1.0 - f.y, upper), lerp(f.y, 1.0 - f.x, upper));
    w *= w;
    // The copies of a ground laid over the common ones melt over a narrow band, so that its grain stays sharp.
    if (ground >= FirstLayerGround)
    {
        w *= w * w;
    }

    w /= max(dot(w, 1.0), 0.001);
    float2 a = uv + CellOffset(cell + upper);
    float2 b = uv + CellOffset(cell + float2(1, 0));
    float2 c = uv + CellOffset(cell + float2(0, 1));
    color = TopColorAt(a, ground, lod, across, down) * w.x + TopColorAt(b, ground, lod, across, down) * w.y + TopColorAt(c, ground, lod, across, down) * w.z;
    if (detail > 0.001)
    {
        float3 packed = GroundNormals.SampleLevel(GroundNormalSampler, GroundAddress(a, ground), lod).rgb * w.x
            + GroundNormals.SampleLevel(GroundNormalSampler, GroundAddress(b, ground), lod).rgb * w.y
            + GroundNormals.SampleLevel(GroundNormalSampler, GroundAddress(c, ground), lod).rgb * w.z;
        tangent = lerp(tangent, packed * 2.0 - 1.0, detail);
    }
}

float3 MeadowColor(float3 grass, float variation, float dry)
{
    float value = dot(grass, float3(0.27, 0.62, 0.11));
    float3 tint = lerp(float3(0.74, 0.85, 1.06), float3(0.98, 1.04, 1.18), variation);
    return lerp(grass, value, 0.16) * tint * lerp(1.0, float3(1.02, 0.99, 0.94), dry);
}

float MeadowWindShade(VSOutput input, float variation)
{
    // One wrapped noise tap stretches gusts across the meadow. Fade out when
    // a screen pixel covers a whole noise cell on a grazing-angle hillside.
    float2 uv = (input.GroundXZ - MeadowWind.xy) / float2(8192.0, 16384.0);
    float2 footprint = fwidth(uv) * 64.0;
    float visible = 1.0 - smoothstep(0.25, 1.0, max(footprint.x, footprint.y));
    float distant = smoothstep(280.0, 800.0, length(input.World - Eye));
    float noise = tex2Dlod(MeadowNoise, float4(uv + variation * float2(0.017, -0.012), 0, 0)).r;
    return 1.0 - MeadowEnabled * MeadowWind.z * visible * distant * smoothstep(0.67, 0.84, noise);
}

float Burley(float NdotL, float NdotV, float LdotH, float Rough)
{
    float Fd90 = 0.5 + 2.0 * Rough * LdotH * LdotH;
    float ScatterL = 1.0 + (Fd90 - 1.0) * pow(1.0 - NdotL, 5.0);
    float ScatterV = 1.0 + (Fd90 - 1.0) * pow(1.0 - NdotV, 5.0);
    return NdotL * ScatterL * ScatterV;
}

// Mapped leaves out the lamps the chunk's ground map already holds, so only the night lamps add their light there.
float3 LampGlow(float3 World, float3 Normal, float Rough, float Lift, bool Mapped)
{
    if (LampCount < 1)
    {
        return 0;
    }

    float3 Add = 0;
    float Night = lerp(1.0, 0.12, Lift);
    float3 View = normalize(Eye - World);
    float NdotV = saturate(dot(Normal, View));
    float R = saturate(Rough);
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
        float4 LampColor = GetLampColor(Number);
        float3 To = Lamp.xyz - World;
        float Dist = length(To);
        if (Dist < Lamp.w && !(Mapped && LampColor.w > 0.5))
        {
            float Fall = saturate(1.0 - Dist / max(Lamp.w, 0.01));
            Fall *= Fall;
            float3 Light = To / max(Dist, 0.001);
            float NdotL = saturate(dot(Normal, Light));
            float3 Half = normalize(Light + View + float3(0.0, 0.00001, 0.0));
            float Body = Burley(NdotL, NdotV, saturate(dot(Light, Half)), R);
            Add += LampColor.rgb * Fall * (0.4 + 0.6 * Body);
        }
    }

    return Add * Night;
}

// False where the chunk has no ground map: the ground keeps its vertex openness and LampGlow's lamps. Where it has one, Sky replaces
// the openness, colored by what the sky's light met on its way, SunBounce is the sun's bounce for a sun of unit strength, colored by
// the surfaces it came from, and Lamp the light of every lamp around that is on at every hour, baked. Night lamps stay real time.
bool GroundMapAt(float3 World, out float3 Sky, out float3 SunBounce, out float3 Lamp)
{
    Sky = 1.0;
    SunBounce = 0.0;
    Lamp = 0;
    if (GroundMapEnabled < 0.5)
    {
        return false;
    }

    float2 Uv = (World.xz - ChunkOrigin.xz) * GroundMapScale.x + GroundMapScale.y;
    float4 Light = tex2Dlod(GroundMapLightSampler, float4(Uv, 0, 0));
    float4 SunKeys = tex2Dlod(GroundMapSunSampler, float4(Uv, 0, 0));
    float4 Tint = tex2Dlod(GroundMapTintSampler, float4(Uv, 0, 0));
    float Total = dot(SunKeys, 1.0);
    Sky = saturate(BakedColor(Light.a, Tint.xy));
    SunBounce = BakedColor(Total, Tint.zw) * (dot(SunKeys, GroundMapSunWeights) / max(Total, 0.00001));
    Lamp = Light.rgb * GroundMapLamps;
    return true;
}

#include "Sun Shadows.fxh"
#include "Screen Light.fxh"
#include "Shade Light.fxh"
#include "Sky Occlusion.fxh"

// The faint light a cave keeps with no lamp, so its shapes do not vanish.
static const float CaveGloom = 0.001;

// The share of the sky light a dug place keeps past the rock over it.
float RockSky(float UnderRock)
{
    return max(1.0 - UnderRock, CaveGloom);
}

// The share of the sun that reaches the ground at World: the cascades where they reach, Shade past them. Shade is the vertex's canopy
// and hill shade, which stood in for the cascades and only covers the distance they do not.
float GroundSunlight(float Shade, float3 World, float3 Normal)
{
    return CascadeShadowOr(Shade, World, Normal, 1.0, 0.0);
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

// How wet the ground is: the water poured on it, patchy where it runs thin, and a band of sand just above the sea, dark and glossy,
// whose upper edge is ragged. The sea keeps the ground under it wet. Rock and snow keep less of it.
float GroundWetness(float Wet, float3 World, float4 Blend)
{
    float puddle = lerp(0.42, 1.0, FadeNoise(World.xz * 0.05));
    float poured = Wet > 0.985 ? 1.0 : Wet * puddle;
    float wet = saturate(poured) * (1 - Blend.z) * (1 - Blend.w * 0.65);
    float shoreTop = SnowOceanLevel + 0.55 + FadeNoise(World.xz * 0.06) * 0.5;
    float shoreWet = 1 - smoothstep(SnowOceanLevel + 0.15, shoreTop, World.y);
    return max(wet, shoreWet * 0.45 * (1 - Blend.z) * (1 - Blend.w));
}

// What soaked ground keeps of its color: less under a lake or river and on the shore than where rain fell.
float3 WetTint(float Wet)
{
    float Rained = saturate(Wet * 4.0) * step(Wet, 0.985);
    return lerp(float3(0.40, 0.44, 0.46), float3(0.60, 0.63, 0.66), Rained);
}

float ContactOpen(float3 World)
{
    float Dark = 1.0;
    [loop]
    for (int i = 0; i < 24; i++)
    {
        if (i >= ContactCount)
        {
            break;
        }

        float Rise = World.y - Contacts[i].y;
        if (Rise > 4.0 || Rise < -8.0)
        {
            continue;
        }

        float Dist = length(World.xz - Contacts[i].xz);
        float Radius = max(Contacts[i].w, 0.01);
        float Along = saturate(Dist / Radius);
        float Shade = lerp(0.52, 1.0, smoothstep(0.45, 1.0, Along));
        Dark = min(Dark, Shade);
    }

    return Dark;
}

float2 Spin(float2 p)
{
    return float2(p.x * 0.8910065 - p.y * 0.4539905, p.x * 0.4539905 + p.y * 0.8910065);
}

float3 UnpackNormal(float4 Sample)
{
    float3 Packed = Sample.rgb * 2.0 - 1.0;
    Packed.xy *= 1.45;
    return Packed;
}

float3 FlatNormal(float3 Tangent, float3 Geo)
{
    float3 Bent = float3(Tangent.xy + Geo.xz, abs(Tangent.z) * Geo.y);
    return Bent.xzy;
}

float3 SteepNormal(float3 TX, float3 TY, float3 TZ, float3 Geo, float3 Blend)
{
    float3 BentX = float3(TX.xy + Geo.zy, abs(TX.z) * Geo.x);
    float3 BentY = float3(TY.xy + Geo.xz, abs(TY.z) * Geo.y);
    float3 BentZ = float3(TZ.xy + Geo.xy, abs(TZ.z) * Geo.z);
    return BentX.zyx * Blend.x + BentY.xzy * Blend.y + BentZ.xyz * Blend.z;
}

// The height of a picture is in the alpha of its surface. One bounded parallax offset,
// shared by color/normal/roughness, supplies relief without a ray-march loop.
float2 ReliefUv(float2 Uv, int Ground, float Lod, float2 View, float Facing, float Detail)
{
    if (Detail < 0.001) return Uv;
    float Height = GroundSurfaceAt(Uv, Ground, Lod).a - 0.5;
    return Uv - clamp(View / max(abs(Facing), 0.3), -2.0, 2.0) * Height * 0.025 * Detail;
}
float4 SoilMix(float Height, float NormalY, float Wet)
{
    float H = 8.0 + (Height - 8.0) / max(ShoreScale, 1.0);
    float Slope = sqrt(max(0, 1 - NormalY * NormalY)) / max(NormalY, 0.001);
    float Sand = (1 - smoothstep(12.5, 16.0, H)) * (1 - smoothstep(0.1, 0.38, Slope));
    float Beach = 1 - smoothstep(8.3, 12.5, H);
    return float4(1 - Sand, Sand * (1 - Beach), Sand * Beach * (1 - saturate(Wet)), Sand * Beach * saturate(Wet));
}
// Where ReadSurface last read its picture from above, for what glows in it.
static float2 ReadUv;
static float ReadLod;

float3 GroundNormalAt(float2 Uv, int Ground, float Lod)
{
    return UnpackNormal(GroundNormals.SampleLevel(GroundNormalSampler, GroundAddress(Uv, Ground), Lod));
}

// Bends is true for the grounds laid along MeadowCoordinates.
void ReadSurface(int Ground, VSOutput Input, float3 Normal, float3 Weight, bool Bends, float Detail, out float3 Color, out float3 Bumped, out float Rough)
{
    float3 View = normalize(Eye - Input.World);
    float2 Scale = GroundRepeat[Ground].xy;
    float2 Laid = Input.GroundXZ;
    float2 YAcross = PlaceAcross.xz * Scale;
    float2 YDown = PlaceDown.xz * Scale;
    if (Bends)
    {
        Laid = MeadowCoordinates(Input.GroundXZ);
        YAcross = OrganicAcross * Scale;
        YDown = OrganicDown * Scale;
    }

    float YLod = GroundLod(YAcross, YDown);

    float2 YUv = ReliefUv(Laid * Scale, Ground, YLod, View.xz, View.y, Detail);
    ReadUv = YUv;
    ReadLod = YLod;
    if (Weight.y > 0.86)
    {
        Color = TopColorAt(YUv, Ground, YLod, YAcross, YDown);
        Bumped = Normal; Rough = 0.82;
        if (Detail > 0.001)
        {
            Bumped = FlatNormal(lerp(float3(0, 0, 1), GroundNormalAt(YUv, Ground, YLod), Detail), Normal);
            Rough = lerp(0.82, GroundSurfaceAt(YUv, Ground, YLod).r, Detail);
        }
    }
    else
    {
        float XLod = GroundLod(PlaceAcross.zy * Scale, PlaceDown.zy * Scale);
        float ZLod = GroundLod(PlaceAcross.xy * Scale, PlaceDown.xy * Scale);
        float2 XUv = ReliefUv(float2(Input.GroundXZ.y, Input.World.y) * Scale, Ground, XLod, View.zy, View.x, Detail);
        float2 ZUv = ReliefUv(float2(Input.GroundXZ.x, Input.World.y) * Scale, Ground, ZLod, View.xy, View.z, Detail);
        Color = GroundColorAt(XUv, Ground, XLod) * Weight.x + TopColorAt(YUv, Ground, YLod, YAcross, YDown) * Weight.y + GroundColorAt(ZUv, Ground, ZLod) * Weight.z;
        Bumped = Normal;
        Rough = 0.82;
        [branch]
        if (Detail > 0.001)
        {
            float3 DetailNormal = SteepNormal(GroundNormalAt(XUv, Ground, XLod), GroundNormalAt(YUv, Ground, YLod), GroundNormalAt(ZUv, Ground, ZLod), Normal, Weight);
            Bumped = lerp(Normal, DetailNormal, Detail);
            float DetailRough = GroundSurfaceAt(XUv, Ground, XLod).r * Weight.x + GroundSurfaceAt(YUv, Ground, YLod).r * Weight.y + GroundSurfaceAt(ZUv, Ground, ZLod).r * Weight.z;
            Rough = lerp(0.82, DetailRough, Detail);
        }
    }
}
#define ADD_SAND(Ground, Amount) \
    if (Amount > 0.002) { float3 C, N; float R; ReadScattered(Ground, input, normal, weight, detailFade, 0.88, C, N, R); albedo += C * Amount; bumped += N * Amount; rough += R * Amount; }

// The light and dark shapes of a mountain around their mean, which give its cliffs their variety from far. Near, the rock itself is seen.
float3 CliffShapes(float3 Shapes, float3 Place)
{
    float3 Mean = max(GroundColorAt(float2(0.5, 0.5), MountainGround, 10.0), 0.02);
    return lerp(1.0, Shapes / Mean, lerp(0.3, 1.0, smoothstep(600.0, 2600.0, length(Place - Eye))));
}

// The color of a ground picture laid from above and from the two sides, so that it never stretches along a cliff.
float3 ColorFromSides(int Ground, float2 GroundXZ, float Height, float3 Weight)
{
    float2 Scale = GroundRepeat[Ground].xy;
    float3 Color = GroundColorAt(GroundXZ * Scale, Ground, GroundLod(PlaceAcross.xz * Scale, PlaceDown.xz * Scale)) * Weight.y;
    Color += GroundColorAt(float2(GroundXZ.y, Height) * Scale, Ground, GroundLod(PlaceAcross.zy * Scale, PlaceDown.zy * Scale)) * Weight.x;
    return Color + GroundColorAt(float2(GroundXZ.x, Height) * Scale, Ground, GroundLod(PlaceAcross.xy * Scale, PlaceDown.xy * Scale)) * Weight.z;
}

void ReadCliff(VSOutput Input, float3 Normal, float3 Weight, float Detail, out float3 Color, out float3 Bumped, out float Rough)
{
    ReadSurface(RockGround, Input, Normal, Weight, false, Detail, Color, Bumped, Rough);
    Color *= CliffShapes(ColorFromSides(MountainGround, Input.GroundXZ, Input.World.y, Weight), Input.World);
}

// Standing water on flat ground soaked by rain, gathering first in the low spots of a slow noise. Ground under a lake or river
// is soaked by it rather than by rain, and keeps no pools.
float PoolAt(float Wet, float2 Ground, float Up, float4 Blend)
{
    float Soak = saturate((Wet - 0.45) / 0.45) * step(Wet, 0.985);
    if (Soak <= 0.0)
    {
        return 0.0;
    }

    float Hollow = FadeNoise(Ground * 0.018) * 0.65 + FadeNoise(Ground * 0.061 + 11.3) * 0.35;
    float Level = Soak * 0.34;
    float Flat = smoothstep(0.985, 0.997, Up);
    return (1.0 - smoothstep(Level - 0.03, Level + 0.03, Hollow)) * Flat * (1 - Blend.z) * (1 - Blend.w) * (1 - Blend.x * 0.6);
}

// The surface of standing water, rung by the drops falling into it.
float3 PoolNormal(float2 Ground)
{
    float2 Push = 0;
    [unroll]
    for (int L = 0; L < 2; L++)
    {
        float2 Spread = Ground / 22.0 + L * 0.37;
        float2 Cell = floor(Spread);
        float2 Inside = frac(Spread) - 0.5;
        float Seed = Hash12(Cell + L * 17.0);
        float2 Centre = (float2(Hash12(Cell + 3.1), Hash12(Cell + 7.3)) - 0.5) * 0.5;
        float Phase = frac(CloudTime * 1.1 + Seed);
        float2 Away = Inside - Centre;
        float Reach = length(Away);
        float Front = (Reach - Phase * 0.45) * 12.0;
        float Ring = sin(Front * 3.3) * exp(-Front * Front) * (1.0 - Phase) * step(Seed, RainFall);
        Push += Away / max(Reach, 0.001) * Ring;
    }

    return normalize(float3(Push.x * 0.35, 1.0, Push.y * 0.35));
}

// Standing water darkens the ground under it and mirrors the sky and the sun.
float3 PoolSurface(float3 Color, float3 World, float3 Normal, float Pool, float Lift, float Clouds)
{
    if (Pool <= 0.001)
    {
        return Color;
    }

    float3 View = normalize(Eye - World);
    float3 Mirror = reflect(-View, Normal);
    float Fresnel = 0.02 + 0.98 * pow(1.0 - saturate(dot(View, Normal)), 5.0);
    float3 Sky = lerp(FogColor, FogColor * float3(0.62, 0.72, 0.9), saturate(Mirror.y)) * lerp(0.35, 1.0, Lift);
    float Glint = pow(saturate(dot(Mirror, normalize(SunDir + float3(0, 0.00001, 0)))), 240.0) * 3.0 * Lift * Clouds;
    float3 Water = Color * 0.55 + Sky * Fresnel + Glint;
    return lerp(Color, Water, Pool);
}

// The ground under the crowns turns from grass to forest floor as the canopy's shade deepens, in uneven patches. The deepest shade is
// ForestCanopy.DeepestGroundShade. Returns 0 when no canopy shade is bound.
static const float DeepestGroundShade = 0.54;
static const float3 HumusTint = float3(0.78, 0.7, 0.54);
// The dirt's own color, dulled and darkened toward the brown of old leaves.
// Bare earth: scattered where the ground is nearly flat, so that its stones never line up.
void ReadEarth(VSOutput Input, float3 Normal, float3 Weight, float2 GroundUv, float Detail, out float3 Color, out float3 Bumped, out float Rough)
{
    if (Weight.y > 0.86)
    {
        float2 Scale = GroundRepeat[BareGround].xy;
        float3 Tangent;
        ScatteredSurface(GroundUv * Scale, OrganicAcross * Scale, OrganicDown * Scale, BareGround, Detail, Color, Tangent);
        // The slopes of the picture, turned the way MeadowCoordinates turns the picture.
        Tangent.xy = float2(0.91 * Tangent.x - 0.415 * Tangent.y, 0.415 * Tangent.x + 0.91 * Tangent.y);
        Bumped = FlatNormal(Tangent, Normal);
        Rough = 0.9;
    }
    else
    {
        ReadSurface(BareGround, Input, Normal, Weight, true, Detail, Color, Bumped, Rough);
    }

    Color *= StainedEarth;
}

// A ground scattered like the earth, such as sand: it is wide and even enough for the least repeat to show. FlatRough is how rough it is where it is flat.
void ReadScattered(int Ground, VSOutput Input, float3 Normal, float3 Weight, float Detail, float FlatRough, out float3 Color, out float3 Bumped, out float Rough)
{
    if (Weight.y > 0.86)
    {
        float2 Scale = GroundRepeat[Ground].xy;
        float3 Tangent;
        ScatteredSurface(Input.GroundXZ * Scale, PlaceAcross.xz * Scale, PlaceDown.xz * Scale, Ground, Detail, Color, Tangent);
        Bumped = FlatNormal(Tangent, Normal);
        Rough = FlatRough;
    }
    else
    {
        ReadSurface(Ground, Input, Normal, Weight, false, Detail, Color, Bumped, Rough);
    }
}

float3 HumusColor(float3 Dirt)
{
    float Value = dot(Dirt, float3(0.3, 0.59, 0.11));
    return lerp(Dirt, Value.xxx, 0.65) * HumusTint;
}

float ForestFloorShare(float2 Ground)
{
    if (CanopyShadeFrame.z <= 0)
    {
        return 0;
    }

    float Shade = tex2Dlod(CanopyShadeSampler, float4((Ground - CanopyShadeFrame.xy) * CanopyShadeFrame.zw, 0, 0)).r;
    float Cover = saturate((1.0 - Shade) / (1.0 - DeepestGroundShade));
    float Patches = lerp(0.35, 1.15, FadeNoise(Ground * 0.004)) * lerp(0.7, 1.1, FadeNoise(Ground * 0.019));
    return saturate(smoothstep(0.12, 0.9, Cover) * Patches) * 0.85;
}

// The shares of the layers at a place, by layer. The last one is the missing snow.
struct GroundShares
{
    float4 First;
    float4 Last;
};

float LayerShare(GroundShares Shares, int Layer)
{
    float4 Row = Layer < 4 ? Shares.First : Shares.Last;
    return Row[Layer % 4];
}

// The uneven patches in which a ground gives way to another.
float GroundPatches(float2 Ground)
{
    return (FadeNoise(Ground * 0.03) - 0.5) * 0.4 + (FadeNoise(Ground * 0.11) - 0.5) * 0.25 + (FadeNoise(Ground * 0.42) - 0.5) * 0.15;
}

// How much of a ground lies over another where it takes Share of the place: they melt into one another over the whole edge, unevenly.
float PatchyShare(float Share, float Patches)
{
    return smoothstep(0.05, 0.95, Share + Patches * 3.2 * Share * (1.0 - Share));
}

// The tint of the grass in rgb and how much of it gives way to earth in a. The common grass where nothing changes it.
float4 MeadowLookAt(float2 Ground, float Patches, out GroundShares Shares)
{
    Shares.First = 0;
    Shares.Last = 0;
    float4 Look = float4(128.0 / 255.0, 128.0 / 255.0, 128.0 / 255.0, 0);
    if (MeadowLookFrame.z > 0)
    {
        float2 Uv = (Ground - MeadowLookFrame.xy) * MeadowLookFrame.zw;
        Look = MeadowRow(MeadowLookSampler, Uv, MeadowShareRows.x, MeadowHalfRow.x, 0);
        [branch]
        if (MeadowShareRows.x > 0)
        {
            Shares.First = MeadowRow(MeadowLookSampler, Uv, MeadowShareRows.x, MeadowHalfRow.x, 1);
            Shares.Last = MeadowRow(MeadowLookSampler, Uv, MeadowShareRows.x, MeadowHalfRow.x, 2);
        }
    }

    float2 NearUv = (Ground - MeadowLookNearFrame.xy) * MeadowLookNearFrame.zw;
    float NearShare = MeadowLookNearFrame.z > 0 ? saturate(min(min(NearUv.x, NearUv.y), min(1.0 - NearUv.x, 1.0 - NearUv.y)) * 24.0) : 0.0;
    [branch]
    if (NearShare > 0)
    {
        Look = lerp(Look, MeadowRow(MeadowLookNearSampler, NearUv, MeadowShareRows.y, MeadowHalfRow.y, 0), NearShare);
        Shares.First = lerp(Shares.First, MeadowRow(MeadowLookNearSampler, NearUv, MeadowShareRows.y, MeadowHalfRow.y, 1), NearShare);
        Shares.Last = lerp(Shares.Last, MeadowRow(MeadowLookNearSampler, NearUv, MeadowShareRows.y, MeadowHalfRow.y, 2), NearShare);
    }

    return float4(Look.rgb * (255.0 / 128.0), PatchyShare(Look.a, Patches));
}

bool IsStain(int Layer)
{
    return abs(GroundTint[Layer].w - 1.0) < 0.5;
}

// The color painted over a layer: only one that grows in the place of the grass takes it.
float3 LayerTint(int Layer, float3 Painted)
{
    return GroundTint[Layer].w > 1.5 ? Painted : 1.0;
}

// The light and dark the layers that stain the grass give it, each laid twice across itself so that its repeats don't show. Sets the color of the earth under them.
float3 GrassStains(float2 Ground, GroundShares Shares)
{
    float3 Stains = 1.0;
    StainedEarth = 1.0;
    [loop]
    for (int L = 0; L < LayerCount; L++)
    {
        float Share = LayerShare(Shares, L);
        int Layer = FirstLayerGround + L;
        [branch]
        if (Share > 0.002 && IsStain(Layer))
        {
            float2 Scale = GroundRepeat[Layer].xy;
            float2 Uv = Ground * Scale;
            float2 PixelAcross = PlaceAcross.xz * Scale;
            float2 PixelDown = PlaceDown.xz * Scale;
            float3 Along = GroundColors.SampleGrad(GroundColorSampler, GroundAddress(Uv, Layer), PixelAcross, PixelDown).rgb;
            float3 Across = GroundColors.SampleGrad(GroundColorSampler, GroundAddress(Uv.yx * 0.83 + 0.37, Layer), PixelAcross.yx * 0.83, PixelDown.yx * 0.83).rgb;
            Stains *= lerp(1.0, lerp(Along, Across, smoothstep(0.38, 0.62, FadeNoise(Ground * 0.0043))) * 2.0, Share);
            StainedEarth *= lerp(1.0, GroundTint[Layer].rgb, Share);
        }
    }

    return Stains;
}

// Adds the layers that cover the ground, and what glows in them. Returns how much of the ground under them still shows. Open is the share of the ground they
// can cover: all but its rock and its snow. The last layer of the world lies over the others.
float AddLayers(VSOutput Input, GroundShares Shares, float3 Painted, float Patches, float3 Normal, float3 Weight, float Detail, float Open, inout float3 Albedo, inout float3 Bumped, inout float Rough, inout float3 Glow)
{
    float Uncovered = 1.0;
    if (HidesLayers)
    {
        return Uncovered;
    }

    [loop]
    for (int L = LayerCount - 1; L >= 0; L--)
    {
        int Layer = FirstLayerGround + L;
        float Share = PatchyShare(LayerShare(Shares, L), Patches) * Uncovered;
        [branch]
        if (Share > 0.002 && !IsStain(Layer))
        {
            float3 LayerColor, LayerBumped;
            float LayerRough;
            float Amount = Share * Open;
            [branch]
            if (GroundRepeat[Layer].w > 0.0)
            {
                // The three copies of a scattered picture would dull what glows in it.
                ReadSurface(Layer, Input, Normal, Weight, false, Detail, LayerColor, LayerBumped, LayerRough);
                Glow += LayerColor * GroundSurfaceAt(ReadUv, Layer, ReadLod).b * GroundRepeat[Layer].w * Amount;
            }
            else
            {
                ReadScattered(Layer, Input, Normal, Weight, Detail, 0.88, LayerColor, LayerBumped, LayerRough);
            }

            Albedo += LayerColor * LayerTint(Layer, Painted) * Amount;
            Bumped += LayerBumped * Amount;
            Rough += LayerRough * Amount;
            Uncovered -= Share;
        }
    }

    return max(Uncovered, 0.0);
}

// How far a pixel goes across the ground, for GroundLod.
void SetFootprint(VSOutput Input)
{
    float3 Place = float3(Input.GroundXZ.x, Input.World.y, Input.GroundXZ.y);
    float2 Organic = MeadowCoordinates(Input.GroundXZ);
    PlaceAcross = ddx(Place);
    PlaceDown = ddy(Place);
    OrganicAcross = ddx(Organic);
    OrganicDown = ddy(Organic);
}

// The bed of a water shows from its edge down. Where the bank has gravel, the gravel goes on under the edge and only gives way to the bed farther in.
float BedShare(VSOutput Input, float Patches)
{
    float Inside = Input.Gravel < -900.0 ? 1.0 : smoothstep(15.0, 36.0, Input.Gravel);
    return smoothstep(0.0, 0.16, Input.WaterDepth + Patches * 0.10) * Inside * GroundTint[FirstBedGround + (int)Input.WaterLook].w;
}

// Over how much of its width the gravel of a bank melts into the grass, in units, and how far past its edge a few pebbles go.
static const float GravelFade = 40.0;
static const float GravelSpill = 6.0;

// The gravel of a bank melts into the grass over more than a meter, unevenly: its highest pebbles go the farthest.
float GravelShare(VSOutput Input, float Patches, float Height)
{
    float Share = smoothstep(-GravelSpill, GravelFade, Input.Gravel + Patches * GravelFade * 0.5);
    float Pebbles = smoothstep(0.0, 0.7, Share * 1.7 - 0.85 + Height * 0.9);
    return lerp(Share, Pebbles, 0.55 * saturate(Share * 5.0));
}

// The color the gravel takes under the edge of the water.
static const float3 SunkenGravel = float3(0.78, 0.93, 0.97);

// From where to where the lighting of the near ground turns into that of the far ground. NavMapGameManager.DrawChunkRadius is a little past the end.
static const float PlainStart = 256.0;
static const float PlainEnd = 720.0;

// How far under the edge of the water the ground is soaked whole, in samples: the first row of a bank.
static const float SoakReach = 0.2;

// How much a river or a lake soaks the ground under it, from its depth at each pixel. Marked at the vertices, it would darken whole faces, as long as the
// ground's samples are apart, and leak on the dry side of the bank.
float SoakUnderWater(VSOutput input, float3 normal)
{
    float slope = sqrt(saturate(1.0 - normal.y * normal.y)) / max(normal.y, 0.05);
    return smoothstep(0.0, 1.0, input.WaterDepth / max(slope, 0.02) / SoakReach);
}

// How wet the ground is, from the rain and from the water over it.
float SoakedWetness(float Wet, float Soaked, float3 World, float4 Blend)
{
    return max(GroundWetness(Wet, World, Blend), Soaked * (1 - Blend.z) * (1 - Blend.w * 0.65));
}

float3 SoakedTint(float Wet, float Soaked)
{
    return lerp(WetTint(Wet), WetTint(1.0), Soaked);
}

// How much of the sun or of the moon ground gets where its relief is too far to show. It is what PS gives up close without the relief: a low sun would draw a line where the two meet.
float EvenSunlight(float3 Normal, float Lift)
{
    float3 LightDir = normalize(lerp(NightKey, SunDir, Lift));
    float SunLength = length(SunDir);
    float3 Sun = SunLength > 0.001 ? SunDir / SunLength : LightDir;
    return lerp(saturate(dot(Normal, LightDir)), saturate(dot(Normal, Sun)), Lift);
}

float4 PS(VSOutput input) : COLOR0
{
    SetFootprint(input);
    float3 normal = normalize(input.Normal);
    float soaked = SoakUnderWater(input, normal);
    float3 weight = pow(abs(normal), 4);
    weight /= max(weight.x + weight.y + weight.z, 0.0001);
    float4 blend = max(input.Blend, 0);
    float sum = dot(blend, 1.0);
    blend = sum > 0.001 ? blend / sum : float4(1, 0, 0, 0);
    float wet = SoakedWetness(input.Wet, soaked, input.World, blend);
    float pool = PoolAt(input.Wet, input.GroundXZ, normal.y, blend) * (1.0 - soaked);
    wet = max(wet, pool);
    float4 soil = SoilMix(input.World.y, normal.y, wet) * blend.y;
    float detailFade = 1 - smoothstep(1024.0, 1536.0, length(input.World - Eye));
    float3 albedo = 0, bumped = 0;
    float rough = 0;
    float2 organicUv = MeadowCoordinates(input.GroundXZ);
    float variation = MeadowVariation(input.GroundXZ);
    float meadow = soil.x * MeadowCover(input.World.y, normal.y);
    soil.x -= meadow;
    float patches = GroundPatches(input.GroundXZ);
    GroundShares shares;
    float4 look = MeadowLookAt(input.GroundXZ, patches, shares);
    soil.x += (blend.x + meadow) * look.a;
    blend.x *= 1.0 - look.a;
    meadow *= 1.0 - look.a;
    float3 stains = GrassStains(input.GroundXZ, shares);
    float3 glow = 0;
    float uncovered = AddLayers(input, shares, look.rgb, patches, normal, weight, detailFade, blend.x + meadow + dot(soil, 1.0), albedo, bumped, rough, glow);
    blend.x *= uncovered;
    meadow *= uncovered;
    soil *= uncovered;
    float floorShare = ForestFloorShare(input.GroundXZ);
    float forestFloor = (blend.x + meadow) * floorShare;
    meadow *= 1.0 - floorShare;
    float grass = blend.x * (1.0 - floorShare) + meadow;
    if (forestFloor > 0.002)
    {
        float3 C, N; float R;
        ReadEarth(input, normal, weight, organicUv, detailFade, C, N, R);
        albedo += HumusColor(C) * forestFloor;
        bumped += N * forestFloor;
        rough += R * forestFloor;
    }
    if (grass > 0.002)
    {
        float3 C, N; float R;
        if (weight.y > 0.86)
        {
            float3 tangent;
            float3 view = normalize(Eye - input.World);
            float2 scale = GroundRepeat[GrassGround].xy;
            float2 uv = ReliefUv(organicUv * scale, GrassGround, GroundLod(OrganicAcross * scale, OrganicDown * scale), view.xz, view.y, detailFade * 0.38);
            ScatteredSurface(uv, OrganicAcross * scale, OrganicDown * scale, GrassGround, 0.42 * detailFade, C, tangent);
            N = FlatNormal(tangent, normal);
            R = 0.94;
        }
        else
        {
            ReadSurface(GrassGround, input, normal, weight, true, detailFade, C, N, R);
        }
        albedo += grass * look.rgb * stains * MeadowColor(C, variation, meadow / grass) * MeadowWindShade(input, variation);
        bumped += grass * N;
        rough += grass * R;
    }
    if (soil.x > 0.002)
    {
        float3 C, N; float R;
        ReadEarth(input, normal, weight, organicUv, detailFade, C, N, R);
        albedo += C * soil.x;
        bumped += N * soil.x;
        rough += R * soil.x;
    }
    ADD_SAND(SandGround, soil.y)
    ADD_SAND(BeachGround, soil.z)
    ADD_SAND(DampGround, soil.w)
    if (blend.z > 0.002)
    {
        float3 C, N; float R;
        ReadCliff(input, normal, weight, detailFade, C, N, R);
        albedo += C * blend.z;
        bumped += N * blend.z;
        rough += R * blend.z;
    }
    [branch]
    if (StoneSoil < 1.5)
    {
        float2 stoneScale = GroundRepeat[StoneGround].xy;
        float2 stoneUv = input.GroundXZ * stoneScale;
        float stoneLod = GroundLod(PlaceAcross.xz * stoneScale, PlaceDown.xz * stoneScale);
        float4 stoneSurface = GroundSurfaceAt(stoneUv, StoneGround, stoneLod);
        float bare = smoothstep(StoneSoil - 0.07, StoneSoil + 0.07, stoneSurface.a) * (1.0 - blend.w);
        albedo = lerp(albedo, LaidColorAt(stoneUv, StoneGround, PlaceAcross.xz * stoneScale, PlaceDown.xz * stoneScale), bare);
        bumped = lerp(bumped, normalize(FlatNormal(GroundNormalAt(stoneUv, StoneGround, stoneLod), normal)), bare);
        rough = lerp(rough, stoneSurface.r, bare);
    }
    if (blend.w > 0.002)
    {
        float3 C, N; float R;
        ReadSurface(SnowGround, input, normal, weight, false, detailFade, C, N, R);
        albedo += C * blend.w;
        bumped += N * blend.w;
        rough += R * blend.w;
    }
    // The gravel along a water and the bed under it take the place of all but the snow. Their pictures are already wet.
    [branch]
    if (input.Gravel > -GravelFade * 0.5)
    {
        int gravelGround = FirstGravelGround + (int)input.WaterLook;
        float3 C, N; float R;
        ReadSurface(gravelGround, input, normal, weight, false, detailFade, C, N, R);
        float gravel = GravelShare(input, patches, GroundSurfaceAt(ReadUv, gravelGround, ReadLod).a) * (1.0 - blend.w);
        C *= lerp(0.88, 1.12, FadeNoise(input.GroundXZ * 0.035)) * lerp(1.0, SunkenGravel, smoothstep(-0.02, 0.14, input.WaterDepth));
        albedo = lerp(albedo, C, gravel);
        bumped = lerp(bumped, N, gravel);
        rough = lerp(rough, R, gravel);
    }
    float bed = 0;
    [branch]
    if (input.WaterDepth > -0.5)
    {
        int bedGround = FirstBedGround + (int)input.WaterLook;
        bed = BedShare(input, patches) * (1.0 - blend.w);
        [branch]
        if (bed > 0.002)
        {
            float3 C, N; float R;
            ReadSurface(bedGround, input, normal, weight, false, detailFade, C, N, R);
            albedo = lerp(albedo, C, bed);
            bumped = lerp(bumped, N, bed);
            rough = lerp(rough, R, bed);
        }

        wet *= 1.0 - GroundTint[bedGround].w * saturate(1.0 + input.WaterDepth * 6.0);
    }
    bumped = normalize(bumped);
    if (pool > 0.001)
    {
        bumped = normalize(lerp(bumped, PoolNormal(input.GroundXZ), pool));
    }
    rough = lerp(rough, rough * 0.4, wet);
    rough = lerp(rough, 0.04, pool);
    albedo *= lerp(0.9, 1.06, FadeNoise(input.GroundXZ * 0.007));
    if (weight.y > 0.86 && detailFade < 0.001)
    {
        float lift = saturate(SunDir.y * 1.6 + 0.05);
        float clouds = CloudSunlight(input.World);
        float shade = GroundSunlight(input.Shade, input.World, normal) * clouds;
        float3 open;
        float3 sunBounce;
        float3 bakedLamp;
        bool mapped = GroundMapAt(input.World, open, sunBounce, bakedLamp);
        if (mapped)
        {
            open *= ShadeShare(normal, 1.0);
        }
        else
        {
            open = ShadeShare(normal, SkyOpenOr(input.Open, input.World));
        }
        open *= RockSky(input.UnderRock);

        // Daylight drowns the lamps only where it reaches: under rock they keep their whole light, as on models.
        float lampLift = lift * RockSky(input.UnderRock);
        float3 lamps = LampGlow(input.World, normal, 0.82, lampLift, mapped);
        if (mapped)
        {
            lamps += bakedLamp * lerp(1.0, 0.12, lampLift);
        }

        float3 light = SkyLight * open * lerp(0.9, 1.0, clouds) + (EvenSunlight(normal, lift) * shade + sunBounce * clouds) * SunLight + LightFromScreen(lamps);
        float3 color = albedo * LightToScreen(light);
        color = lerp(color, color * SoakedTint(input.Wet, soaked), wet);
        color = PoolSurface(color, input.World, normal, pool, lift, clouds) + glow;
        float haze = saturate((length(input.World - Eye) - FogStart) / max(FogSpan, 1.0));
        return float4(lerp(color, FogColor, haze * haze), 1);
    }
    float lift = saturate(SunDir.y * 1.6 + 0.05);
    float3 lightDir = normalize(lerp(NightKey, SunDir, lift));
    float3 sun = SunDir;
    float sunLen = length(sun);
    sun = sunLen > 0.001 ? sun / sunLen : lightDir;
    // The cascades take the sun away from the ground in shadow; the sky and the light bounced from the sun stay.
    float sunShade = GroundSunlight(input.Shade, input.World, normal);
    float3 viewDir = normalize(Eye - input.World);
    float NdotV = saturate(dot(bumped, viewDir));
    float roughLit = saturate(rough);
    float3 sunHalf = normalize(sun + viewDir);
    float sunBody = Burley(saturate(dot(bumped, sun)), NdotV, saturate(dot(sun, sunHalf)), roughLit);
    // PlainPS lights the ground past the loaded chunks without the glow of a rough surface at low angles. It fades before them, so the two meet without a seam.
    float away = length(input.World - Eye);
    sunBody = lerp(sunBody, saturate(dot(bumped, sun)), smoothstep(PlainStart, PlainEnd, away));
    float fill = saturate(dot(bumped, lightDir));
    float clouds = CloudSunlight(input.World);
    float light = lerp(fill, sunBody, lift) * sunShade * clouds;
    float3 halfDir = normalize(lightDir + viewDir);
    float shine = pow(saturate(dot(bumped, halfDir)), lerp(56.0, 5.0, saturate(rough)));
    float3 open;
    float3 sunBounce;
    float3 bakedLamp;
    bool mapped = GroundMapAt(input.World, open, sunBounce, bakedLamp);
    if (mapped)
    {
        open *= ShadeShare(bumped, 1.0);
    }
    else
    {
        open = ShadeShare(bumped, SkyOpenOr(input.Open, input.World));
    }
    open *= RockSky(input.UnderRock);

    // Daylight drowns the lamps only where it reaches: under rock they keep their whole light, as on models.
    float lampLift = lift * RockSky(input.UnderRock);
    float3 lamps = LampGlow(input.World, bumped, rough, lampLift, mapped);
    if (mapped)
    {
        lamps += bakedLamp * lerp(1.0, 0.12, lampLift);
    }

    float3 received = SkyLight * lerp(0.9, 1.0, clouds) * open + (light + sunBounce * clouds) * SunLight + LightFromScreen(lamps);
    float3 color = albedo * LightToScreen(received);
    color += shine * (1.0 - saturate(rough)) * 0.32 * lift * sunShade * clouds;
    color = lerp(color, color * SoakedTint(input.Wet, soaked), wet);

    color = PoolSurface(color, input.World, bumped, pool, lift, clouds) + glow;
    float haze = saturate((away - FogStart) / max(FogSpan, 1.0));
    color = lerp(color, FogColor, haze * haze);
    return float4(color, 1);
}

// A road strip lying on the ground. Lateral runs from 0 on the centre line to 1 on the shoulders.
struct RoadInput
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float Lateral : TEXCOORD0;
    float Wet : TEXCOORD1;
    float Shade : TEXCOORD2;
    float Open : TEXCOORD3;
    float Snow : TEXCOORD4;
    // The kind of the road, a number of WorldRoads.
    float Kind : TEXCOORD5;
};

struct RoadOutput
{
    float4 Position : SV_Position;
    float3 World : TEXCOORD0;
    float3 Normal : TEXCOORD1;
    float4 Blend : TEXCOORD2;
    float Wet : TEXCOORD3;
    float Shade : TEXCOORD4;
    float Open : TEXCOORD5;
    float2 GroundXZ : TEXCOORD6;
    float Lateral : TEXCOORD7;
    nointerpolation float Kind : TEXCOORD8;
};

RoadOutput RoadVS(RoadInput input)
{
    RoadOutput output;
    float3 world = input.Position + ChunkOrigin;
    output.Position = mul(float4(world, 1), WorldViewProj);
    output.World = world;
    output.GroundXZ = world.xz + MaterialAnchor;
    output.Normal = input.Normal;
    output.Blend = lerp(float4(0, 1, 0, 0), float4(0, 0, 0, 1), saturate(input.Snow));
    output.Wet = input.Wet;
    output.Shade = input.Shade;
    output.Open = input.Open;
    output.Lateral = input.Lateral;
    output.Kind = input.Kind;
    return output;
}

// The road is shaded as earth with the picture of its kind, or with that picture as stones over the earth, then its shoulders wear away into the ground beside
// it along a noisy line.
float4 RoadPS(RoadOutput input) : COLOR0
{
    VSOutput ground;
    ground.Position = input.Position;
    ground.World = input.World;
    ground.Normal = input.Normal;
    ground.Blend = input.Blend;
    ground.Wet = input.Wet;
    ground.Shade = input.Shade;
    ground.Open = input.Open;
    ground.GroundXZ = input.GroundXZ;
    ground.UnderRock = 0;
    ground.WaterDepth = -1000.0;
    ground.Gravel = -1000.0;
    ground.WaterLook = 0;
    HidesLayers = true;
    int kind = (int)input.Kind;
    float earth = RoadEarth[kind].x;
    float stony = step(0.001, earth);
    float wear = (FadeNoise(input.GroundXZ * 0.08) - 0.5) * 0.34 + (FadeNoise(input.GroundXZ * 0.42) - 0.5) * 0.16;
    float side = input.Lateral + wear;
    if (stony > 0.5)
    {
        StoneGround = FirstRoadGround + kind;
        StoneSoil = lerp(earth * (0.6 + 0.8 * FadeNoise(input.GroundXZ * 0.03)), 1.05, smoothstep(0.52, 0.95, side));
    }
    else
    {
        BareGround = FirstRoadGround + kind;
    }
    float3 color = PS(ground).rgb;
    float cover = 1.0 - smoothstep(0.62 + 0.10 * stony, 0.92 + 0.04 * stony, side);
    // Two ruts, with grass left between them in long patches.
    float between = 1.0 - smoothstep(0.12, 0.34, input.Lateral + wear * 0.7);
    cover *= 1.0 - between * GroundTint[FirstRoadGround + kind].w * smoothstep(0.30, 0.52, FadeNoise(input.GroundXZ * 0.018));
    return float4(color * cover, cover);
}

float4 DepthPS(VSOutput input) : SV_Target0
{
    return input.Position.z;
}

float3 PlainScattered(float2 Uv, float2 Across, float2 Down, int Ground)
{
    float3 Color, Tangent;
    ScatteredSurface(Uv, Across, Down, Ground, 0, Color, Tangent);
    return Color;
}

float3 PlainColor(float2 Place, int Ground)
{
    float2 Scale = GroundRepeat[Ground].xy;
    float2 Across = PlaceAcross.xz * Scale;
    float2 Down = PlaceDown.xz * Scale;
    return TopColorAt(Place * Scale, Ground, GroundLod(Across, Down), Across, Down);
}

float3 PlainSand(float2 Place, int Ground)
{
    float2 Scale = GroundRepeat[Ground].xy;
    return PlainScattered(Place * Scale, PlaceAcross.xz * Scale, PlaceDown.xz * Scale, Ground);
}

// HasBeds is false for the far ground, which shows neither the beds under its waters nor the gravel along them.
float4 ShadePlain(VSOutput input, bool HasBeds)
{
    SetFootprint(input);
    float3 normal = normalize(input.Normal);
    float soaked = SoakUnderWater(input, normal);
    float4 blend = input.Blend;
    float sum = blend.x + blend.y + blend.z + blend.w;
    if (sum < 0.001)
    {
        blend = float4(1, 0, 0, 0);
        sum = 1;
    }

    blend /= sum;
    float3 albedo = 0;
    float3 glow = 0;
    float pool = PoolAt(input.Wet, input.GroundXZ, normal.y, blend) * (1.0 - soaked);
    float plainWet = max(SoakedWetness(input.Wet, soaked, input.World, blend), pool);
    float4 Soil = SoilMix(input.World.y, normal.y, plainWet) * blend.y;
    float2 organicUv = MeadowCoordinates(input.GroundXZ);
    float variation = MeadowVariation(input.GroundXZ);
    float meadow = Soil.x * MeadowCover(input.World.y, normal.y);
    Soil.x -= meadow;
    float patches = GroundPatches(input.GroundXZ);
    GroundShares shares;
    float4 look = MeadowLookAt(input.GroundXZ, patches, shares);
    Soil.x += (blend.x + meadow) * look.a;
    blend.x *= 1.0 - look.a;
    meadow *= 1.0 - look.a;
    float3 stains = GrassStains(input.GroundXZ, shares);
    float open = blend.x + meadow + dot(Soil, 1.0);
    float uncovered = 1.0;
    [loop]
    for (int L = LayerCount - 1; L >= 0; L--)
    {
        int layer = FirstLayerGround + L;
        float share = PatchyShare(LayerShare(shares, L), patches) * uncovered;
        [branch]
        if (share > 0.002 && !IsStain(layer))
        {
            float3 layerColor = PlainColor(input.GroundXZ, layer) * LayerTint(layer, look.rgb);
            float2 layerScale = GroundRepeat[layer].xy;
            glow += layerColor * GroundSurfaceAt(input.GroundXZ * layerScale, layer, GroundLod(PlaceAcross.xz * layerScale, PlaceDown.xz * layerScale)).b * GroundRepeat[layer].w * share * open;
            albedo += layerColor * share * open;
            uncovered -= share;
        }
    }

    uncovered = max(uncovered, 0.0);
    blend.x *= uncovered;
    meadow *= uncovered;
    Soil *= uncovered;
    float floorShare = ForestFloorShare(input.GroundXZ);
    float forestFloor = (blend.x + meadow) * floorShare;
    meadow *= 1.0 - floorShare;
    float grass = blend.x * (1.0 - floorShare) + meadow;
    float2 earthPlace = lerp(input.GroundXZ, organicUv, MeadowEnabled);
    if (forestFloor > 0.002)
    {
        albedo += HumusColor(PlainColor(earthPlace, EarthGround)) * forestFloor;
    }
    if (grass > 0.002)
    {
        float2 grassScale = GroundRepeat[GrassGround].xy;
        float3 baseColor = PlainScattered(organicUv * grassScale, OrganicAcross * grassScale, OrganicDown * grassScale, GrassGround);
        albedo += grass * look.rgb * stains * MeadowColor(baseColor, variation, meadow / grass) * MeadowWindShade(input, variation);
    }
    if (dot(Soil, 1.0) > 0.002)
    {
        if (Soil.x > 0.002) albedo += PlainColor(earthPlace, EarthGround) * StainedEarth * Soil.x;
        if (Soil.y > 0.002) albedo += PlainSand(input.GroundXZ, SandGround) * Soil.y;
        if (Soil.z > 0.002) albedo += PlainSand(input.GroundXZ, BeachGround) * Soil.z;
        if (Soil.w > 0.002) albedo += PlainSand(input.GroundXZ, DampGround) * Soil.w;
    }

    if (blend.z > 0.02)
    {
        float3 sides = pow(abs(normal), 4);
        sides /= sides.x + sides.y + sides.z;
        float3 face = ColorFromSides(RockGround, input.GroundXZ, input.World.y, sides);
        albedo += face * CliffShapes(ColorFromSides(MountainGround, input.GroundXZ, input.World.y, sides), input.World) * blend.z;
    }
    if (blend.w > 0.002)
    {
        albedo += PlainColor(input.GroundXZ, SnowGround) * blend.w;
    }
    if (HasBeds)
    {
        [branch]
        if (input.Gravel > -GravelFade * 0.5)
        {
            int gravelGround = FirstGravelGround + (int)input.WaterLook;
            float2 gravelScale = GroundRepeat[gravelGround].xy;
            float gravelHeight = GroundSurfaceAt(input.GroundXZ * gravelScale, gravelGround, GroundLod(PlaceAcross.xz * gravelScale, PlaceDown.xz * gravelScale)).a;
            float3 gravel = PlainColor(input.GroundXZ, gravelGround) * lerp(0.88, 1.12, FadeNoise(input.GroundXZ * 0.035)) * lerp(1.0, SunkenGravel, smoothstep(-0.02, 0.14, input.WaterDepth));
            albedo = lerp(albedo, gravel, GravelShare(input, patches, gravelHeight) * (1.0 - blend.w));
        }
        [branch]
        if (input.WaterDepth > -0.5)
        {
            int bedGround = FirstBedGround + (int)input.WaterLook;
            albedo = lerp(albedo, PlainColor(input.GroundXZ, bedGround), BedShare(input, patches) * (1.0 - blend.w));
            plainWet *= 1.0 - GroundTint[bedGround].w * saturate(1.0 + input.WaterDepth * 6.0);
        }
    }

    // Lit as the near ground is, so the two meet without a seam: the clouds' shadows, the sky's openness and the same patchy brightness.
    albedo *= lerp(0.9, 1.06, FadeNoise(input.GroundXZ * 0.007));
    float clouds = CloudSunlight(input.World);
    float ndotl = EvenSunlight(normal, saturate(SunDir.y * 1.6 + 0.05)) * GroundSunlight(input.Shade, input.World, normal) * clouds;
    float3 skyOpen = ShadeShare(normal, SkyOpenOr(input.Open, input.World)) * RockSky(input.UnderRock);
    float3 color = albedo * SheetTint * LightToScreen(SkyLight * skyOpen * lerp(0.9, 1.0, clouds) + ndotl * SunLight);
    color = lerp(color, color * SoakedTint(input.Wet, soaked), plainWet);
    color = PoolSurface(color, input.World, normal, pool, saturate(SunDir.y * 1.6 + 0.05), clouds) + glow;
    float away = length(input.World - Eye);
    float haze = saturate((away - FogStart) / max(FogSpan, 1.0));
    color = lerp(color, FogColor, haze * haze);
    return float4(color, 1);
}

float4 PlainPS(VSOutput input) : COLOR0
{
    return ShadePlain(input, true);
}

float4 FarPS(VSOutput input) : COLOR0
{
    return ShadePlain(input, false);
}

struct FarInput
{
    // The vertex on the patch's grid, in cells.
    float2 Grid : TEXCOORD0;
    // The patch's lowest corner across the ground in xy, and its level in z.
    float3 Patch : TEXCOORD1;
};

float FarHeightAt(float2 Ground, float Lod)
{
    return tex2Dlod(FarHeightSampler, float4((Ground - FarSheet.xy) * FarSheet.zw, 0, Lod)).r;
}

// Places a far patch's vertex across the ground. A level's cells are 2^level samples wide, so it reads that mip, given in Lod. Near
// the end of the level's range, the odd vertices slide onto their even neighbours, which leaves the next level's grid where the next
// level begins. Reach is the distance to the vertex's neighbours on the grid it ends on.
float2 FarGroundAt(FarInput input, out float Lod, out float2 Reach)
{
    float Level = input.Patch.z;
    float2 Cell = FarLeaf * exp2(Level) / FarGridCells;
    float2 Ground = clamp(input.Patch.xy + input.Grid * Cell, FarBounds.xy, FarBounds.zw);
    float Height = FarHeightAt(Ground, Level);
    float2 Morph = FarMorph[(int)Level];
    float Slide = saturate((length(float3(Ground.x, Height, Ground.y) + ChunkOrigin - Eye) - Morph.x) * Morph.y);
    float2 Grid = input.Grid - frac(input.Grid * 0.5) * 2.0 * Slide;
    Lod = Level + Slide;
    Reach = Cell * (1.0 + Slide);
    return clamp(input.Patch.xy + Grid * Cell, FarBounds.xy, FarBounds.zw);
}

// How far apart the samples of the far ground are, in units.
float FarSampleStep()
{
    return FarLeaf.x / FarGridCells;
}

VSOutput FarVS(FarInput input)
{
    VSOutput output;
    float Lod;
    float2 Reach;
    float2 Ground = FarGroundAt(input, Lod, Reach);
    float Height = FarHeightAt(Ground, Lod);
    float Left = FarHeightAt(Ground - float2(Reach.x, 0), Lod);
    float Right = FarHeightAt(Ground + float2(Reach.x, 0), Lod);
    float Down = FarHeightAt(Ground - float2(0, Reach.y), Lod);
    float Up = FarHeightAt(Ground + float2(0, Reach.y), Lod);
    float3 Normal = normalize(float3((Left - Right) / (Reach.x * 2.0), 1.0, (Down - Up) / (Reach.y * 2.0)));
    float4 Paint = tex2Dlod(FarPaintSampler, float4((Ground - FarSheet.xy) * FarSheet.zw, 0, Lod));
    float3 World = float3(Ground.x, Height, Ground.y) + ChunkOrigin;
    output.Position = mul(float4(World, 1), WorldViewProj);
    output.World = World;
    output.GroundXZ = World.xz + MaterialAnchor;
    output.Normal = Normal;
    output.Blend = lerp(Paint, float4(0, 0, 0, 1), SeasonSnow(output.GroundXZ, Normal.y, Height));
    float WaterLevel = tex2Dlod(FarWaterSampler, float4((Ground - FarSheet.xy) * FarSheet.zw, 0, Lod)).r;
    output.Shade = tex2Dlod(CanopyShadeSampler, float4((Ground - CanopyShadeFrame.xy) * CanopyShadeFrame.zw, 0, 0)).r;
    // The crowns keep a part of the rain, and the ground just short of the 1 that marks what is under a lake or river (HeightDraw.Soaked).
    float Rained = min(RainWet * lerp(0.45, 1.0, saturate((output.Shade - DeepestGroundShade) / (1.0 - DeepestGroundShade))), 0.98);
    output.Wet = Rained;
    output.Open = 1;
    output.UnderRock = 0;
    output.WaterDepth = (WaterLevel - Height) / FarSampleStep();
    output.Gravel = -1000.0;
    output.WaterLook = 0;
    return output;
}

// A strip laid beside the ground's samples, such as the grass over a cliff, with the shade and the rain of the far ground around it.
VSOutput FarStripVS(VSInput input)
{
    VSOutput output = VS(input);
    float2 Ground = input.Position.xz;
    output.Shade = tex2Dlod(CanopyShadeSampler, float4((Ground - CanopyShadeFrame.xy) * CanopyShadeFrame.zw, 0, 0)).r;
    output.Wet = min(RainWet * lerp(0.45, 1.0, saturate((output.Shade - DeepestGroundShade) / (1.0 - DeepestGroundShade))), 0.98);
    output.Open = 1;
    output.UnderRock = 0;
    float WaterLevel = tex2Dlod(FarWaterSampler, float4((Ground - FarSheet.xy) * FarSheet.zw, 0, 0)).r;
    output.WaterDepth = (WaterLevel - input.Position.y) / FarSampleStep();
    output.Gravel = -1000.0;
    output.WaterLook = 0;
    return output;
}

#include "Broken Light.fxh"
#include "Stream.fxh"
#include "Water Wakes.fxh"

struct FarWaterOutput
{
    float4 Position : SV_Position;
    float3 World : TEXCOORD0;
    // How far the water's surface stands over the ground. The water ends where it falls under zero.
    float Depth : TEXCOORD1;
};

// Places the water over a far patch's vertex, on the same grid as the ground's.
FarWaterOutput FarWaterVS(FarInput input)
{
    FarWaterOutput output;
    float Lod;
    float2 Reach;
    float2 Ground = FarGroundAt(input, Lod, Reach);
    float Height = FarHeightAt(Ground, Lod);
    float Level = tex2Dlod(FarWaterSampler, float4((Ground - FarSheet.xy) * FarSheet.zw, 0, Lod)).r;
    float3 World = float3(Ground.x, Level, Ground.y) + ChunkOrigin;
    output.Position = mul(float4(World, 1), WorldViewProj);
    output.World = World;
    output.Depth = Level - Height;
    return output;
}

// How far each way the drop of a fall is read, and how much of it makes the water white, as in Water Mesh.cs.
static const float FallReach = 75.0;
static const float WhiteFall = 28.0;
// How deep the water must stand to hide its bed, as in Water Mesh.cs, and how deep it starts to show over its shore, as in Water Surface.fx.
static const float OpaqueDepth = 24.0;
static const float ThinDepth = 2.0;

// The level of the far water at a place across the ground, from its samples themselves.
float FarLevelAt(float2 Ground)
{
    return tex2Dlod(FarWaterSampler, float4((Ground - FarSheet.xy) * FarSheet.zw, 0, 0)).r;
}

// Shades the far water as a still surface: the body of the deep water of each look, as Water Surface.fx shades it near the eye,
// that reflects the hazy sky more as the eye looks across it, with the sun's glint.
float4 FarWaterPS(FarWaterOutput input) : COLOR0
{
    clip(input.Depth);
    // Still water lies flat. Between a wet sample and a dry one far below, at the top of a cliff, the sheet would hang down the rock.
    float3 lie = cross(ddx(input.World), ddy(input.World));
    clip(abs(lie.y) - 0.92 * length(lie));
    float3 toEye = Eye - input.World;
    float away = length(toEye);
    float3 view = toEye / max(away, 0.001);
    float lift = saturate(SunDir.y * 1.6 + 0.05);
    float2 ground = input.World.xz - ChunkOrigin.xz;
    int look = (int)(tex2Dlod(FarWaterLookSampler, float4((ground - FarSheet.xy) * FarSheet.zw, 0, 0)).a * 255.0 + 0.5);
    float4 shallow = FarWaterShallow[look];
    float4 deep = FarWaterDeep[look];
    float3 body = lerp(deep.rgb, shallow.rgb, lerp(0.11, 0.36, saturate(view.y)));
    float stream = FarWaterStream[look].w;
    float depthShare = saturate(input.Depth / OpaqueDepth);
    body = lerp(body, FarWaterStream[look].rgb, stream);
    float clouds = CloudSunlight(input.World);
    float3 light = LightToScreen(SkyLight + SunLight * saturate(SunDir.y) * clouds);
    body *= LightToScreen(SkyLight + SunLight * saturate(SunDir.y) * clouds * 0.75);
    float fresnel = 0.02 + 0.98 * pow(1.0 - saturate(view.y), 5.0);
    body *= 1.0 + BrokenLight(ground, FarWaterTime) * deep.w * (1.0 - fresnel);
    // The sky and the banks it mirrors, as Water Surface.fx mirrors them near the eye: no line shows where one takes over from the other. Far away,
    // the banks are too small to color the water.
    float3 shore = float3(0.46, 0.38, 0.26) * light * 0.8;
    float bank = saturate(0.85 - view.y * 1.35) * 0.7 * saturate(2.0 - away / 6000.0);
    // Only the thin rim near the shore takes the bank's tint, as near the eye.
    float edge = saturate((0.25 - depthShare * 0.7) / 0.25) * (1.0 - stream);
    float3 mirror = lerp(lerp(FogColor, FarZenith, pow(saturate(view.y), 0.55)), shore, saturate(bank + edge));
    body = lerp(body, shore, edge * 0.55);
    float3 color = lerp(body, mirror, saturate(fresnel + edge * 0.35));
    float3 sun = normalize(SunDir + float3(0, 0.00001, 0));
    // The froth over the last shallows of the banks, as thick and as torn as Water Mesh.cs and Water Surface.fx make it near the eye.
    float wash = shallow.w * saturate(1.6 - input.Depth / 8.6);
    // The froth of a fall, where the water stays as deep and drops, as Water Surface.fx shades it near the eye. Beside a bank, the sheet slopes to a
    // dry sample instead.
    [branch]
    if (input.Depth > 45.0 && shallow.w > 0.0)
    {
        float2 drop = float2(FarLevelAt(ground + float2(FallReach, 0)) - FarLevelAt(ground - float2(FallReach, 0)),
            FarLevelAt(ground + float2(0, FallReach)) - FarLevelAt(ground - float2(0, FallReach)));
        wash = max(wash, 0.55 * saturate(length(drop) / WhiteFall) * saturate((input.Depth - 45.0) / 15.0));
    }

    float washMip = WakeLevel(ground, WashTexels, WashWidth);
    [branch]
    if (wash > 0.004)
    {
        color = lerp(color, float3(0.84, 0.89, 0.92) * light, WashFoam(ground, wash, washMip, FarWaterTime) * 0.95);
    }

    float glint = pow(saturate(normalize(sun + view).y), 600.0) * lift;
    color += glint * 2.0 * clouds;
    color *= Flash;
    float haze = saturate((away - FogStart) / max(FogSpan, 1.0));
    color = lerp(color, FogColor, haze * haze);
    // The bed shows through the shallows, as near the eye. Far away, the samples no longer tell how deep they are.
    float alpha = lerp(lerp(0.25, 0.94, stream), 0.94, depthShare * depthShare * (3.0 - 2.0 * depthShare)) * saturate(input.Depth / ThinDepth);
    return float4(color, lerp(alpha, 1.0, saturate(away / 6000.0 - 1.0)));
}

technique FarWater
{
    pass
    {
        VertexShader = compile vs_4_0 FarWaterVS();
        PixelShader = compile ps_4_1 FarWaterPS();
    }
}

// How far under the ground of the loaded chunks the far ground with gaps lies, so that it never comes through it.
static const float IslandDrop = 3.0;

// The far ground of islands in the open sky. Where the paint is empty, there is none.
VSOutput FarIslandVS(FarInput input)
{
    VSOutput output = FarVS(input);
    float Lod;
    float2 Reach;
    float2 Ground = FarGroundAt(input, Lod, Reach);
    float4 Paint = tex2Dlod(FarPaintSampler, float4((Ground - FarSheet.xy) * FarSheet.zw, 0, Lod));
    output.Blend *= saturate(dot(Paint, 1.0));
    output.World.y -= IslandDrop;
    output.Position = mul(float4(output.World, 1), WorldViewProj);
    return output;
}

float4 FarIslandPS(VSOutput input) : COLOR0
{
    clip(dot(input.Blend, 1.0) - 0.5);
    return PlainPS(input);
}

technique FarIsland
{
    pass
    {
        VertexShader = compile vs_4_0 FarIslandVS();
        PixelShader = compile ps_4_1 FarIslandPS();
    }
}

technique FarGround
{
    pass
    {
        VertexShader = compile vs_4_0 FarVS();
        PixelShader = compile ps_4_1 FarPS();
    }
}

// The far ground for the depth alone.
float4 FarDepthVS(FarInput input) : SV_Position
{
    float Lod;
    float2 Reach;
    float2 Ground = FarGroundAt(input, Lod, Reach);
    return mul(float4(float3(Ground.x, FarHeightAt(Ground, Lod), Ground.y) + ChunkOrigin, 1), WorldViewProj);
}

float4 NoColorPS() : COLOR0
{
    return 0;
}

technique FarDepth
{
    pass
    {
        VertexShader = compile vs_4_0 FarDepthVS();
        PixelShader = compile ps_4_1 NoColorPS();
    }
}

technique FarStrip
{
    pass
    {
        VertexShader = compile vs_4_0 FarStripVS();
        PixelShader = compile ps_4_1 FarPS();
    }
}

technique Plain
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_1 PlainPS();
    }
}

technique Height
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_1 PS();
    }
}

technique Road
{
    pass P0
    {
        VertexShader = compile vs_4_0 RoadVS();
        PixelShader = compile ps_4_1 RoadPS();
    }
}

technique Depth
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_1 DepthPS();
    }
}
