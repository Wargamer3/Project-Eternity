float4x4 WorldViewProj;
float4x4 World;
float4x4 PartWorld;
float4x4 ViewProj;
float3 Pivot;
float WindTime;
float2 WindDir = float2(1, 0.2);
float WindStrength = 22;
float AlphaCut = 0.4;
// In a buffer of its own: with the other settings, all of it was sent again for each thing drawn, walls and trees too.
cbuffer BonePalette
{
    float4x4 Bones[256];
};

// The same for a part that few bones move: sending the whole palette takes longer than drawing the part. GltfModel.FewBoneCount is its size.
cbuffer FewBonePalette
{
    float4x4 FewBones[64];
};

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

struct VSInput
{
    float3 Position : POSITION0;
};

struct VSOutput
{
    float4 Clip : SV_Position;
    float Depth : TEXCOORD0;
};

struct LeafIn
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
    float4 Color : COLOR0;
};

struct LeafOut
{
    float4 Clip : SV_Position;
    float2 Uv : TEXCOORD0;
    float Depth : TEXCOORD1;
};

VSOutput VS(VSInput input)
{
    VSOutput output;
    float4 Clip = mul(float4(input.Position, 1), WorldViewProj);
    output.Clip = Clip;
    output.Depth = Clip.z / Clip.w;
    return output;
}

float4 PS(VSOutput input) : SV_Target0
{
    return input.Clip.z;
}

// The tree's height in the mesh units of the part being drawn, so the trunk bends over its whole height at any scale.
float MeshHeight = 1.7;

// A smooth noise between 0 and 1, blended from the corners of its unit cell.
float CellNoise(float2 Place)
{
    float2 Cell = floor(Place);
    float2 Inside = Place - Cell;
    Inside = Inside * Inside * (3.0 - 2.0 * Inside);
    float A = frac(sin(dot(Cell, float2(127.1, 311.7))) * 43758.5453);
    float B = frac(sin(dot(Cell + float2(1, 0), float2(127.1, 311.7))) * 43758.5453);
    float C = frac(sin(dot(Cell + float2(0, 1), float2(127.1, 311.7))) * 43758.5453);
    float D = frac(sin(dot(Cell + float2(1, 1), float2(127.1, 311.7))) * 43758.5453);
    return lerp(lerp(A, B, Inside.x), lerp(C, D, Inside.x), Inside.y);
}

// How hard the wind blows at a place on the ground, from 0 to 1: two layers of noise drifting downwind, so gusts roll across the
// forest instead of every tree swaying together.
float GustAt(float2 Place)
{
    float2 Drift = Place * 0.0016 - WindDir * WindTime * 0.07;
    return CellNoise(Drift) * 0.65 + CellNoise(Drift * 2.7 + 19.3) * 0.35;
}

// The wind in three levels, as Crysis (GPU Gems 3, chapter 16) and Horizon Zero Dawn bend their vegetation: the trunk leans downwind
// with its height and sways around that lean, each limb swings in its own phase by how far it reaches from the trunk, and the rim of
// each leaf card flutters. Wind holds the vertex's TreeWind values: x its distance from its limb's attach and z from its card's
// center, in mesh units, which the part's scale turns into world units; y and w the limb's and the card's phases, in turns.
// The terms of the wind that hold for a whole tree, from its root: x the gust, y the trunk's lean, z its sway across the wind and w
// the tree's phase. ForestCull.hlsl's TreeWindAt computes the same values once per visible tree.
float4 TreeWindAt(float3 Root)
{
    float Gust = GustAt(Root.xz);
    float TreePhase = dot(Root.xz, float2(0.012, 0.009));
    float Lean = Gust * 0.7 + (0.3 + Gust * 0.4) * sin(WindTime * 0.9 + TreePhase) + 0.12 * sin(WindTime * 1.7 + TreePhase * 1.3);
    float Sway = sin(WindTime * 0.7 + TreePhase * 2.1) * (0.3 + Gust);
    return float4(Gust, Lean, Sway, TreePhase);
}

// Winded with the tree's terms already computed by TreeWindAt.
float3 WindedTree(float3 Position, float4x4 Bend, float3 Root, float4 Wind, float4 TreeWind)
{
    float3 WorldPos = mul(float4(Position, 1), Bend).xyz;
    float Scale = length(Bend[0].xyz);
    float TreeHeight = max(MeshHeight * Scale, 1.0);
    // The share of its height the top of a tree leans at full strength.
    float Strength = WindStrength / 200.0;
    float Gust = TreeWind.x;
    float TreePhase = TreeWind.w;
    float3 Push = float3(WindDir.x, 0, WindDir.y);
    float3 Side = float3(-Push.z, 0, Push.x);

    float Above = saturate((WorldPos.y - Root.y) / TreeHeight);
    Above = Above * Above;
    float3 Moved = Push * TreeWind.y * Above * Strength * TreeHeight * 0.45;
    Moved += Side * TreeWind.z * Above * Strength * TreeHeight * 0.06;

    float LimbPhase = Wind.y * 6.2831853 + TreePhase;
    float Swing = sin(WindTime * 1.6 + LimbPhase) * 0.6 + sin(WindTime * 2.9 + LimbPhase * 1.7) * 0.4;
    float Bob = sin(WindTime * 2.3 + LimbPhase * 1.3);
    float LimbBend = Wind.x * Scale * Strength * (0.3 + Gust) * 0.5;
    Moved += (Push * (0.5 + Swing) * 0.6 + Side * Swing * 0.25 + float3(0, Bob * 0.35, 0)) * LimbBend;

    float Flutter = sin(WindTime * 8.5 + Wind.w * 6.2831853 + dot(WorldPos.xz, float2(0.11, 0.07)));
    Moved += (float3(0, 0.8, 0) + Side * 0.4) * Flutter * Wind.z * Scale * Strength * (0.25 + Gust) * 1.6;
    return WorldPos + Moved;
}

float3 Winded(float3 Position, float4x4 Bend, float3 Root, float4 Wind)
{
    return WindedTree(Position, Bend, Root, Wind, TreeWindAt(Root));
}

LeafOut LeafVS(LeafIn input)
{
    LeafOut output;
    float3 WorldPos = Winded(input.Position, World, Pivot, float4(0, 0, 0, 0));
    float4 Clip = mul(float4(WorldPos, 1), ViewProj);
    output.Clip = Clip;
    output.Uv = input.Uv;
    output.Depth = Clip.z / Clip.w;
    return output;
}

float4 LeafPS(LeafOut input) : SV_Target0
{
    clip(tex2D(ColorSampler, input.Uv).a - AlphaCut);
    return input.Clip.z;
}

technique Depth
{
    pass
    {
        VertexShader = compile vs_4_0 VS();
        PixelShader = compile ps_4_0 PS();
    }
}

technique Foliage
{
    pass
    {
        VertexShader = compile vs_4_0 LeafVS();
        PixelShader = compile ps_4_0 LeafPS();
    }
}

struct RigidIn
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
    float4 Color : COLOR0;
};

struct InstIn
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
    float4 Color : COLOR0;
    float4 Row0 : TEXCOORD1;
    float4 Row1 : TEXCOORD2;
    float4 Row2 : TEXCOORD3;
    float4 Row3 : TEXCOORD4;
    float4 Wind : TEXCOORD6;
};

float4x4 Planted(InstIn input)
{
    return mul(PartWorld, float4x4(input.Row0, input.Row1, input.Row2, input.Row3));
}

// The trees the forest cull kept, 80 bytes each: the tree's transform, then its TreeWindAt terms. VisibleStart is the first tree of the level being drawn.
ByteAddressBuffer VisibleTrees : register(t8);
float VisibleStart;

struct VisibleIn
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
    float4 Color : COLOR0;
    float4 Wind : TEXCOORD6;
    uint Instance : SV_InstanceID;
};

float4x4 VisibleTree(uint Instance)
{
    uint Address = ((uint)VisibleStart + Instance) * 80;
    return float4x4(asfloat(VisibleTrees.Load4(Address)), asfloat(VisibleTrees.Load4(Address + 16)), asfloat(VisibleTrees.Load4(Address + 32)),
        asfloat(VisibleTrees.Load4(Address + 48)));
}

float4 VisibleTreeWind(uint Instance)
{
    return asfloat(VisibleTrees.Load4(((uint)VisibleStart + Instance) * 80 + 64));
}

VSOutput RigidVS(RigidIn input)
{
    VSOutput output;
    float3 WorldPos = mul(float4(input.Position, 1), World).xyz;
    float4 Clip = mul(float4(WorldPos, 1), ViewProj);
    output.Clip = Clip;
    output.Depth = Clip.z / Clip.w;
    return output;
}

VSOutput RigidAt(float3 Position, float4 Wind, float4x4 Bend, float4 TreeWind)
{
    VSOutput output;
    float3 WorldPos = WindedTree(Position, Bend, float3(Bend._41, Bend._42, Bend._43), Wind, TreeWind);
    float4 Clip = mul(float4(WorldPos, 1), ViewProj);
    output.Clip = Clip;
    output.Depth = Clip.z / Clip.w;
    return output;
}

VSOutput RigidInstVS(InstIn input)
{
    float4x4 Bend = Planted(input);
    return RigidAt(input.Position, input.Wind, Bend, TreeWindAt(float3(Bend._41, Bend._42, Bend._43)));
}

VSOutput RigidVisibleVS(VisibleIn input)
{
    return RigidAt(input.Position, input.Wind, mul(PartWorld, VisibleTree(input.Instance)), VisibleTreeWind(input.Instance));
}

LeafOut LeafAt(float3 Position, float2 Uv, float4 Wind, float4x4 Bend, float4 TreeWind)
{
    LeafOut output;
    float3 WorldPos = WindedTree(Position, Bend, float3(Bend._41, Bend._42, Bend._43), Wind, TreeWind);
    float4 Clip = mul(float4(WorldPos, 1), ViewProj);
    output.Clip = Clip;
    output.Uv = Uv;
    output.Depth = Clip.z / Clip.w;
    return output;
}

LeafOut LeafInstVS(InstIn input)
{
    float4x4 Bend = Planted(input);
    return LeafAt(input.Position, input.Uv, input.Wind, Bend, TreeWindAt(float3(Bend._41, Bend._42, Bend._43)));
}

LeafOut LeafVisibleVS(VisibleIn input)
{
    return LeafAt(input.Position, input.Uv, input.Wind, mul(PartWorld, VisibleTree(input.Instance)), VisibleTreeWind(input.Instance));
}

technique Rigid
{
    pass
    {
        VertexShader = compile vs_4_0 RigidVS();
        PixelShader = compile ps_4_0 PS();
    }
}

LeafOut CutOutVS(RigidIn input)
{
    LeafOut output;
    float4 Clip = mul(float4(input.Position, 1), WorldViewProj);
    output.Clip = Clip;
    output.Uv = input.Uv;
    output.Depth = Clip.z / Clip.w;
    return output;
}

// A still surface whose picture has holes, such as a crop or the ragged border of a path.
technique CutOut
{
    pass
    {
        VertexShader = compile vs_4_0 CutOutVS();
        PixelShader = compile ps_4_0 LeafPS();
    }
}

technique RigidInst
{
    pass
    {
        VertexShader = compile vs_4_0 RigidInstVS();
        PixelShader = compile ps_4_0 PS();
    }
}

technique FoliageInst
{
    pass
    {
        VertexShader = compile vs_4_0 LeafInstVS();
        PixelShader = compile ps_4_0 LeafPS();
    }
}

technique RigidVisible
{
    pass
    {
        VertexShader = compile vs_4_0 RigidVisibleVS();
        PixelShader = compile ps_4_0 PS();
    }
}

technique FoliageVisible
{
    pass
    {
        VertexShader = compile vs_4_0 LeafVisibleVS();
        PixelShader = compile ps_4_0 LeafPS();
    }
}

// A far tree's impostor, a card facing the pass's eye that writes the depth of the tree's front surface from the impostor's depth
// views. SceneEye holds the eye's position in xyz when w is 1, or the direction toward an orthographic eye when w is 0.
float4 SceneEye;
float3 ImpostorCenter;
float ImpostorRadius;
texture ImpostorColor;
texture ImpostorDepth;
sampler ImpostorColorSampler = sampler_state
{
    Texture = (ImpostorColor);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};
sampler ImpostorDepthSampler = sampler_state
{
    Texture = (ImpostorDepth);
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};

struct ImpostorIn
{
    float3 Position : POSITION0;
    float2 Uv : TEXCOORD0;
    uint Instance : SV_InstanceID;
};

struct ImpostorOut
{
    float4 Clip : SV_Position;
    float2 Uv : TEXCOORD0;
    float4 Frames : TEXCOORD1;
    float2 Blend : TEXCOORD2;
    float3 World : TEXCOORD3;
    // Toward the eye, in world units per radius of the captured views.
    float3 Toward : TEXCOORD4;
};

struct ImpostorDepthOut
{
    float4 Color : SV_Target0;
    float Depth : SV_Depth;
};

// Picks the 4 views around the eye and turns the card to it, as the color pass's impostors do.
ImpostorOut ImpostorVS(ImpostorIn input)
{
    ImpostorOut output;
    float4x4 Instance = VisibleTree(input.Instance);
    float3 Center = mul(float4(ImpostorCenter, 1), Instance).xyz;
    float3 ToEye = SceneEye.xyz;
    if (SceneEye.w > 0.5)
    {
        ToEye = SceneEye.xyz - Center;
    }
    ToEye = normalize(ToEye);
    float3 AxisX = normalize(Instance[0].xyz);
    float3 AxisY = normalize(Instance[1].xyz);
    float3 AxisZ = normalize(Instance[2].xyz);
    float3 LocalEye = float3(dot(ToEye, AxisX), dot(ToEye, AxisY), dot(ToEye, AxisZ));
    float Yaw = frac(atan2(LocalEye.x, LocalEye.z) / 6.28318530718 + 1.0) * 8.0;
    float Elevation = clamp(atan2(LocalEye.y, length(LocalEye.xz)) / 0.78539816339, 0.0, 2.0);
    float Yaw0 = floor(Yaw);
    float Elevation0 = min(floor(Elevation), 1.0);
    output.Frames = float4(Yaw0, fmod(Yaw0 + 1.0, 8.0), Elevation0, Elevation0 + 1.0);
    output.Blend = smoothstep(0.0, 1.0, float2(frac(Yaw), Elevation - Elevation0));
    float3 Right = cross(AxisY, ToEye);
    if (dot(Right, Right) < 0.0001)
    {
        Right = AxisX;
    }
    Right = normalize(Right);
    float3 Up = normalize(cross(ToEye, Right));
    float Scale = max(length(Instance[0].xyz), max(length(Instance[1].xyz), length(Instance[2].xyz)));
    float3 BentCenter = WindedTree(ImpostorCenter, Instance, Instance[3].xyz, float4(0, 0, 0, 0), VisibleTreeWind(input.Instance));
    float3 Position = BentCenter + (Right * input.Position.x + Up * input.Position.y) * ImpostorRadius * Scale;
    output.Clip = mul(float4(Position, 1), ViewProj);
    output.Uv = input.Uv;
    output.World = Position;
    output.Toward = ToEye * ImpostorRadius * Scale;
    return output;
}

float4 SampleCrown(sampler Atlas, float2 Uv, float4 Frames, float2 Blend, float Mip)
{
    float2 Within = (16.0 + Uv * 224.0) / 256.0;
    float2 Size = float2(8.0, 3.0);
    float4 A = tex2Dlod(Atlas, float4((float2(Frames.x, Frames.z) + Within) / Size, 0, Mip));
    float4 B = tex2Dlod(Atlas, float4((float2(Frames.y, Frames.z) + Within) / Size, 0, Mip));
    float4 C = tex2Dlod(Atlas, float4((float2(Frames.x, Frames.w) + Within) / Size, 0, Mip));
    float4 D = tex2Dlod(Atlas, float4((float2(Frames.y, Frames.w) + Within) / Size, 0, Mip));
    return lerp(lerp(A, B, Blend.x), lerp(C, D, Blend.x), Blend.y);
}

// A value from 0 to 1 that stays with a texel of the impostor's views.
float ViewTexelHash(float2 Texel)
{
    return frac(sin(dot(Texel, float2(12.9898, 78.233))) * 43758.5453);
}

// The filtered coverage is the share of the crown the leaves cover at that size, so the card keeps that share of its texels, as a
// shadow map rasterizes far leaves. A threshold would turn a sparse crown into a solid shadow.
ImpostorDepthOut ImpostorDepthPS(ImpostorOut input)
{
    float2 Dx = ddx(input.Uv * 224.0);
    float2 Dy = ddy(input.Uv * 224.0);
    // Sixteen-texel gutters remain isolated through mip 3.
    float Mip = clamp(0.5 * log2(max(max(dot(Dx, Dx), dot(Dy, Dy)), 1.0)), 0.0, 3.0);
    float Coverage = SampleCrown(ImpostorColorSampler, input.Uv, input.Frames, input.Blend, Mip).a;
    float2 ViewTexel = floor(input.Uv * 224.0 / exp2(round(Mip))) + input.Frames.xz * 512.0;
    clip(Coverage - max(ViewTexelHash(ViewTexel), 0.02));
    float Rise = SampleCrown(ImpostorDepthSampler, input.Uv, input.Frames, input.Blend, Mip).r / Coverage;
    float4 Surface = mul(float4(input.World + input.Toward * Rise, 1), ViewProj);
    ImpostorDepthOut output;
    output.Depth = Surface.z / Surface.w;
    output.Color = output.Depth;
    return output;
}

technique ImpostorDepth
{
    pass
    {
        VertexShader = compile vs_4_0 ImpostorVS();
        PixelShader = compile ps_4_0 ImpostorDepthPS();
    }
}

struct SkinIn
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
    int4 Indices : BLENDINDICES0;
    float4 Weights : BLENDWEIGHT0;
};

VSOutput PlaceSkinned(float3 Bound, float4x4 Skinning)
{
    VSOutput output;
    float4 Position = mul(float4(Bound, 1), Skinning);
    float4 Clip = mul(Position, WorldViewProj);
    output.Clip = Clip;
    output.Depth = Clip.z / Clip.w;
    return output;
}

VSOutput SkinVS(SkinIn input)
{
    float4x4 Skinning = 0;
    Skinning += Bones[input.Indices.x] * input.Weights.x;
    Skinning += Bones[input.Indices.y] * input.Weights.y;
    Skinning += Bones[input.Indices.z] * input.Weights.z;
    Skinning += Bones[input.Indices.w] * input.Weights.w;
    return PlaceSkinned(input.Position, Skinning);
}

VSOutput SkinFewVS(SkinIn input)
{
    float4x4 Skinning = 0;
    Skinning += FewBones[input.Indices.x] * input.Weights.x;
    Skinning += FewBones[input.Indices.y] * input.Weights.y;
    Skinning += FewBones[input.Indices.z] * input.Weights.z;
    Skinning += FewBones[input.Indices.w] * input.Weights.w;
    return PlaceSkinned(input.Position, Skinning);
}

technique Skin
{
    pass
    {
        VertexShader = compile vs_4_0 SkinVS();
        PixelShader = compile ps_4_0 PS();
    }
}

technique SkinFew
{
    pass
    {
        VertexShader = compile vs_4_0 SkinFewVS();
        PixelShader = compile ps_4_0 PS();
    }
}
