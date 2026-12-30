using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the ground map bake of a chunk sees, in the chunk's frame: the chunk's own ground, which gets the texels, and within Margin
    // around it the neighbouring ground, the pieces of structures and loose pieces, the trees, and the lamps.
    // The map is a grid seen from above, a texel every TexelUnits or more, with texel centers on the chunk's edges, so two chunks that
    // touch share the values along their seam.
    public class GroundMapScene
    {
        // How far around the chunk the bake looks for what shades its ground: 16 meters.
        public const float Margin = 512f;
        // The world size of a texel at its finest, an eighth of a meter. A large chunk gets coarser texels to stay in MaxResolution.
        const float FinestTexelUnits = 4f;
        const int MaxResolution = 129;

        // The chunk first, then every loaded neighbour within Margin, and the shift of each one's corner into the chunk's frame.
        public readonly List<MapInfo> ListGroundChunk;
        public readonly List<Vector3> ListGroundShift;
        // Structures and loose pieces, with their shift into the chunk's frame on the ground plane, as StructureWorld gives them.
        public readonly List<PieceGroup> ListPieceGroup;
        readonly List<Structure> ListStructureScratch;

        public MapInfo Chunk;
        public int Resolution;
        public float TexelUnits;

        public GroundMapScene()
        {
            ListGroundChunk = new List<MapInfo>();
            ListGroundShift = new List<Vector3>();
            ListPieceGroup = new List<PieceGroup>();
            ListStructureScratch = new List<Structure>();
        }

        // A chunk whose ground is a height field, not dug into, as a map seen from above cannot hold a tunnel.
        public static bool HasMappableGround(MapInfo Chunk)
        {
            return Chunk != null && Chunk.BodyReady && Chunk.Kind == GroundKind.Heightmap && Chunk.Heights != null && Chunk.MapMapContainer != null
                && (Chunk.Heights.Excavation == null || Chunk.Heights.Excavation.ListCuts.Count == 0);
        }

        // Gathers what shades the chunk's ground. False when the chunk cannot be baked now: its ground cannot be mapped, or a neighbour
        // within the margin is still loading.
        public bool Gather(MapInfo Chunk)
        {
            this.Chunk = Chunk;
            ListGroundChunk.Clear();
            ListGroundShift.Clear();
            ListPieceGroup.Clear();
            if (!HasMappableGround(Chunk))
            {
                return false;
            }

            HeightField Field = Chunk.Heights;
            float Span = (Field.SamplesX - 1) * Field.Spacing;
            Resolution = Math.Min(MaxResolution, Convert.ToInt32(MathF.Ceiling(Span / FinestTexelUnits)) + 1);
            TexelUnits = Span / (Resolution - 1);
            int Rings = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Margin / Math.Max(Chunk.MapMapContainer.SpanX, 1f))));
            for (int DZ = -Rings; DZ <= Rings; DZ++)
            {
                for (int DX = -Rings; DX <= Rings; DX++)
                {
                    int X = Chunk.ChunkX + DX;
                    int Z = Chunk.ChunkZ + DZ;
                    if (DX == 0 && DZ == 0)
                    {
                        ListGroundChunk.Insert(0, Chunk);
                        ListGroundShift.Insert(0, Vector3.Zero);
                        continue;
                    }

                    if (WorldStream.Slot == null || !WorldStream.Slot.Holds(X, Z))
                    {
                        continue;
                    }

                    MapInfo Neighbour;
                    if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(X, Z), out Neighbour) || !Neighbour.BodyReady || Neighbour.MapMapContainer == null)
                    {
                        return false;
                    }

                    if (Neighbour.Kind != GroundKind.Heightmap || Neighbour.Heights == null)
                    {
                        continue;
                    }

                    Vector2 Shift = StructureWorld.Between(Neighbour, Chunk);
                    ListGroundChunk.Add(Neighbour);
                    ListGroundShift.Add(new Vector3(Shift.X, 0f, Shift.Y));
                }
            }

            StructureWorld.Near(Chunk, -Margin, -Margin, Span + Margin, Span + Margin, ListStructureScratch, ListPieceGroup);
            for (int G = 1; G < ListGroundChunk.Count; G++)
            {
                MapInfo Neighbour = ListGroundChunk[G];
                Vector3 Shift = ListGroundShift[G];
                ListPieceGroup.Add(new PieceGroup(Neighbour.LooseFurniture, Neighbour.LooseBuildings, new Vector3(Shift.X, Shift.Z, 0f)));
            }

            return true;
        }

        // The chart every texel of the map follows: seen from above, a texel center at every TexelUnits from the chunk's corner.
        public Vector4 Chart()
        {
            return new Vector4(2f, 1f / TexelUnits, 0.5f, 0.5f);
        }

        // The chunk's ground, mapped, and the neighbours' ground as blockers, with the albedo the terrain shader starts from.
        public void AddGround(LightmapTriangles Triangles, Color[] ArrayMaterials)
        {
            Vector4 GroundChart = Chart();
            for (int G = 0; G < ListGroundChunk.Count; G++)
            {
                MapInfo GroundChunk = ListGroundChunk[G];
                HeightField Field = GroundChunk.Heights;
                Vector3 Shift = ListGroundShift[G];
                Vector3 Corner = ChunkOrigin.Shift(GroundChunk);
                Color[] ArrayAlbedo = new Color[Field.SamplesX * Field.SamplesZ];
                for (int Z = 0; Z < Field.SamplesZ; Z++)
                {
                    for (int X = 0; X < Field.SamplesX; X++)
                    {
                        ArrayAlbedo[Z * Field.SamplesX + X] = GroundAlbedo(Field, X, Z, Corner, ArrayMaterials);
                    }
                }

                for (int Z = 0; Z < Field.SamplesZ - 1; Z++)
                {
                    for (int X = 0; X < Field.SamplesX - 1; X++)
                    {
                        int A = Z * Field.SamplesX + X;
                        int B = A + 1;
                        int C = A + Field.SamplesX;
                        int D = C + 1;
                        if (G == 0)
                        {
                            AddMappedGround(Triangles, Field, ArrayAlbedo, A, C, B, GroundChart);
                            AddMappedGround(Triangles, Field, ArrayAlbedo, B, C, D, GroundChart);
                        }
                        else
                        {
                            AddGroundBlocker(Triangles, Field, ArrayAlbedo, Shift, A, C, B);
                            AddGroundBlocker(Triangles, Field, ArrayAlbedo, Shift, B, C, D);
                        }
                    }
                }
            }
        }

        static void AddMappedGround(LightmapTriangles Triangles, HeightField Field, Color[] ArrayAlbedo, int A, int B, int C, Vector4 GroundChart)
        {
            foreach (int Corner in new int[] { A, B, C })
            {
                Triangles.ListCorner.Add(Field.DrawVertices[Corner].Position);
                Triangles.ListCornerNormal.Add(Field.DrawVertices[Corner].Normal);
                Triangles.ListCornerUv.Add(Vector2.Zero);
                Triangles.ListCornerColor.Add(ArrayAlbedo[Corner]);
            }

            Triangles.ListTriangleMap.Add(null);
            Triangles.ListTriangleMapped.Add(true);
            Triangles.ListTriangleFixture.Add(false);
            Triangles.ListChart.Add(GroundChart);
        }

        static void AddGroundBlocker(LightmapTriangles Triangles, HeightField Field, Color[] ArrayAlbedo, Vector3 Shift, int A, int B, int C)
        {
            Vector3 Albedo = LinearGroundAlbedo(ArrayAlbedo[A], ArrayAlbedo[B], ArrayAlbedo[C]);
            Triangles.AddBlocker(Field.DrawVertices[A].Position + Shift, Field.DrawVertices[B].Position + Shift, Field.DrawVertices[C].Position + Shift, Albedo, 1f, false);
        }

        // The linear albedo of a ground triangle, from the albedo of its corners.
        public static Vector3 LinearGroundAlbedo(Color A, Color B, Color C)
        {
            Vector3 Average = (A.ToVector3() + B.ToVector3() + C.ToVector3()) / 3f;
            return new Vector3(MathF.Pow(Average.X, 2.2f), MathF.Pow(Average.Y, 2.2f), MathF.Pow(Average.Z, 2.2f));
        }

        // The terrain shader's albedo before its texture detail: the material blend, the soil by height and slope, and the meadow.
        public static Color GroundAlbedo(HeightField Field, int X, int Z, Vector3 Corner, Color[] ArrayMaterials)
        {
            HeightVertex Vertex = Field.DrawVertices[Z * Field.SamplesX + X];
            Vector4 Blend = Vertex.Blend;
            float Sum = Blend.X + Blend.Y + Blend.Z + Blend.W;
            if (Sum > 0.001f)
            {
                Blend /= Sum;
            }
            else
            {
                Blend = new Vector4(1f, 0f, 0f, 0f);
            }

            float ShoreScale = TerrainMaterials.GetShoreScale(Field);
            Vector4 Soil = TerrainMaterials.SoilMix(Vertex.Position.Y, Vertex.Normal.Y, 0f, ShoreScale) * Blend.Y;
            float Meadow = Soil.X * TerrainMaterials.MeadowWeight(Vertex.Position.Y, Vertex.Normal.Y, ShoreScale);
            return TerrainMaterials.GrassGroundColor(Corner.X + Vertex.Position.X, Corner.Z + Vertex.Position.Z, ArrayMaterials, Blend, Soil, Meadow);
        }

        // The pieces with a model, as model paths and poses in the chunk's frame, and whether each is a lamp, which lets the lamps' rays
        // through.
        public void CopyPieceModels(List<string> ListModelPath, List<Matrix> ListWorld, List<bool> ListFixture)
        {
            List<PlacedPiece> ListPiece = new List<PlacedPiece>();
            List<Matrix> ListPieceWorld = new List<Matrix>();
            List<bool> ListPieceFixture = new List<bool>();
            foreach (PieceGroup ActiveGroup in ListPieceGroup)
            {
                ListPiece.Clear();
                ListPieceWorld.Clear();
                ListPieceFixture.Clear();
                PlacedBoxDraw.CopyLightmapPieces(ActiveGroup.Buildings, ActiveGroup.Furniture, ListPiece, ListPieceWorld, ListPieceFixture);
                Matrix Shift = Matrix.CreateTranslation(ActiveGroup.Shift.X, 0f, ActiveGroup.Shift.Y);
                for (int P = 0; P < ListPiece.Count; P++)
                {
                    ListModelPath.Add(ListPiece[P].Model);
                    ListWorld.Add(ListPieceWorld[P] * Shift);
                    ListFixture.Add(ListPieceFixture[P]);
                }
            }
        }

        // The pieces drawn as plain boxes, as blockers with their tint.
        public void AddPieceBoxes(LightmapTriangles Triangles)
        {
            List<Vector3> ListCorner = new List<Vector3>();
            List<Vector3> ListAlbedo = new List<Vector3>();
            foreach (PieceGroup ActiveGroup in ListPieceGroup)
            {
                ListCorner.Clear();
                ListAlbedo.Clear();
                PlacedBoxDraw.CopyLightmapBlockers(ActiveGroup.Buildings, ActiveGroup.Furniture, ListCorner, ListAlbedo);
                Vector3 Shift = new Vector3(ActiveGroup.Shift.X, 0f, ActiveGroup.Shift.Y);
                for (int B = 0; B < ListAlbedo.Count; B++)
                {
                    Triangles.AddBlocker(ListCorner[B * 3] + Shift, ListCorner[B * 3 + 1] + Shift, ListCorner[B * 3 + 2] + Shift, ListAlbedo[B], 1f, false);
                }
            }
        }

        // Every lamp of the pieces that is on at every hour, with its bulb in the chunk's frame and its reach, and its color times its
        // intensity. Night lamps stay real time.
        public void CopyLamps(List<Vector4> ListLamp, List<Vector3> ListLampColor)
        {
            foreach (PieceGroup ActiveGroup in ListPieceGroup)
            {
                Vector3 Shift = new Vector3(ActiveGroup.Shift.X, 0f, ActiveGroup.Shift.Y);
                foreach (FurnitureItem ActiveFurniture in ActiveGroup.Furniture)
                {
                    Vector4 Bulb;
                    if (ActiveFurniture != null && LampGlow.IsAlwaysOn(ActiveFurniture) && LampGlow.HasLampLight(ActiveFurniture, Shift, out Bulb))
                    {
                        ListLamp.Add(Bulb);
                        ListLampColor.Add(LampGlow.ScaledLightColor(ActiveFurniture));
                    }
                }
            }
        }

        // The planted trees within Margin of the chunk, as tree models and poses in the chunk's frame.
        public void CopyTrees(GraphicsDevice Device, List<LifeSimForestModel> ListTreeModel, List<Matrix> ListWorld)
        {
            float Span = (Chunk.Heights.SamplesX - 1) * Chunk.Heights.Spacing;
            for (int G = 0; G < ListGroundChunk.Count; G++)
            {
                List<ScatterSpot> ListSpot = ListGroundChunk[G].Scatter;
                if (ListSpot == null)
                {
                    continue;
                }

                foreach (ScatterSpot PlantedSpot in ListSpot)
                {
                    Matrix World;
                    if (!ForestScatter.GlbWorld(PlantedSpot, ListGroundShift[G], out World))
                    {
                        continue;
                    }

                    Vector3 Foot = World.Translation;
                    if (Foot.X < -Margin || Foot.Z < -Margin || Foot.X > Span + Margin || Foot.Z > Span + Margin)
                    {
                        continue;
                    }

                    LifeSimForestModel TreeModel = ForestScatter.TreeModel(Device, PlantedSpot.Model);
                    if (TreeModel != null && TreeModel.BakeMesh != null)
                    {
                        ListTreeModel.Add(TreeModel);
                        ListWorld.Add(World);
                    }
                }
            }
        }
    }
}
