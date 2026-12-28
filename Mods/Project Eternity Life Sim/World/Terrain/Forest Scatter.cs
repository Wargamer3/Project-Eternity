using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class ForestScatter
    {
        // Which trees a place grows: the mixed woods of the lowlands and hills, palms on the coastal lowlands, pines up high and in snow.
        enum TreeStands { Mixed, Pine, Palm }

        [ThreadStatic]
        static List<Structure> NearStructures;
        [ThreadStatic]
        static List<PieceGroup> NearGroups;

        // How much a planted tree's size strays from its model's real size, either way.
        const float SizeSpread = 0.15f;
        // The least rain that reaches the ground under crowns, however many overlap.
        public const float DeepestShade = 0.22f;
        // The crown height reported where no crown covers the place.
        public const float NoCrown = -100000f;
        // The generator's elevations, above the sea: palms give way to the mixed woods between the first two, the mixed woods to
        // pines between the last two.
        const float PalmShoreEnd = 2.5f;
        const float PalmInlandEnd = 5f;
        const float PineLowest = 10f;
        const float PineAll = 14f;
        // Plants shorter than this have no crown that keeps the rain off.
        const float CrownHeight = 140f;


        internal static readonly string[] ArrayDetailedTrees;
        static readonly string[] ArrayMixedTrees;
        static readonly string[] ArrayPineTrees;
        static readonly string[] ArrayPalmTrees;
        // The trees of each folder of the mixed woods, for the forests that name one instead of mixing them all.
        static readonly Dictionary<string, string[]> DicTreesBySet;
        static readonly List<string> ListLeafyModels;
        static readonly Dictionary<string, TreeTrunkCollider> DicTrunkColliders;
        // Each tree model's real height, in meters: a tree glb keeps its real size.
        static readonly Dictionary<string, float> DicHeightByModel;

        static ForestScatter()
        {
            string Models = WorldSlot.ModelsRoot();
            List<string> ListDetailedTrees = new List<string>();
            DicTreesBySet = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (string TreeSet in new string[] { "Trees 3", "Trees 4", TreeGenerator.OutputFolder })
            {
                string TreeFolder = Path.Combine(Models, TreeSet);
                if (Directory.Exists(TreeFolder))
                {
                    string[] ArrayTreePaths = Directory.GetFiles(TreeFolder, "*.glb");
                    Array.Sort(ArrayTreePaths, StringComparer.OrdinalIgnoreCase);
                    ListDetailedTrees.AddRange(ArrayTreePaths);
                    if (ArrayTreePaths.Length > 0)
                    {
                        DicTreesBySet.Add(TreeSet, ArrayTreePaths);
                    }
                }
            }

            ArrayMixedTrees = ListDetailedTrees.ToArray();
            ArrayPineTrees = GetStandTrees(Models, "Pine Trees");
            ArrayPalmTrees = GetStandTrees(Models, "Palm Trees");

            DicTrunkColliders = new Dictionary<string, TreeTrunkCollider>(StringComparer.OrdinalIgnoreCase);
            DicHeightByModel = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            ListLeafyModels = new List<string>();
            ListDetailedTrees.AddRange(ArrayPineTrees);
            ListDetailedTrees.AddRange(ArrayPalmTrees);
            foreach (string TreeModelPath in ListDetailedTrees)
            {
                ModelRoot TreeAsset = ModelRoot.Load(TreeModelPath);
                foreach (Material TreeMaterial in TreeAsset.LogicalMaterials)
                {
                    if (TreeMaterial.DoubleSided && TreeMaterial.Alpha == AlphaMode.BLEND && Array.IndexOf(ArrayMixedTrees, TreeModelPath) >= 0)
                    {
                        ListLeafyModels.Add(TreeModelPath);
                        break;
                    }
                }
                DicHeightByModel.Add(TreeModelPath, MeasureModelHeight(TreeAsset));
                TreeTrunkCollider Collider = TreeTrunkCollider.Load(TreeAsset);
                if (Collider != null)
                {
                    DicTrunkColliders.Add(TreeModelPath, Collider);
                }
            }

            ArrayDetailedTrees = ListDetailedTrees.ToArray();
        }

        // The height of the model's default scene, from its lowest to its highest point.
        static float MeasureModelHeight(ModelRoot TreeAsset)
        {
            float Lowest = float.MaxValue;
            float Highest = float.MinValue;
            foreach (Node SceneNode in Node.Flatten(TreeAsset.DefaultScene))
            {
                if (SceneNode.Mesh == null)
                {
                    continue;
                }

                System.Numerics.Matrix4x4 World = SceneNode.WorldMatrix;
                foreach (MeshPrimitive ScenePrimitive in SceneNode.Mesh.Primitives)
                {
                    Accessor Positions = ScenePrimitive.GetVertexAccessor("POSITION");
                    if (Positions == null)
                    {
                        continue;
                    }

                    foreach (System.Numerics.Vector3 Position in Positions.AsVector3Array())
                    {
                        float Y = System.Numerics.Vector3.Transform(Position, World).Y;
                        Lowest = Math.Min(Lowest, Y);
                        Highest = Math.Max(Highest, Y);
                    }
                }
            }

            return Highest - Lowest;
        }

        // A tree model's real height, in meters. A model outside the tree folders, such as the generator's preview, is measured the
        // first time it is asked for.
        public static float GetModelHeight(string ModelPath)
        {
            lock (DicHeightByModel)
            {
                float Height;
                if (!DicHeightByModel.TryGetValue(ModelPath, out Height))
                {
                    Height = MeasureModelHeight(ModelRoot.Load(ModelPath));
                    DicHeightByModel.Add(ModelPath, Height);
                }

                return Height;
            }
        }

        static string[] GetStandTrees(string Models, string TreeSet)
        {
            string TreeFolder = Path.Combine(Models, TreeSet);
            if (!Directory.Exists(TreeFolder))
            {
                return new string[0];
            }

            string[] ArrayTreePaths = Directory.GetFiles(TreeFolder, "*.glb");
            Array.Sort(ArrayTreePaths, StringComparer.OrdinalIgnoreCase);
            return ArrayTreePaths;
        }


        public static void Fill(MapInfo Info)
        {
            if (Info == null)
            {
                return;
            }

            foreach (int CompletedRow in Grow(Info))
            {
                // Initial loading and explicit edits publish all rows immediately.
            }
        }

        internal static IEnumerable<int> Grow(MapInfo Info)
        {
            int WorldSeed = 731;
            if (Info.TerrainSlot != null)
            {
                WorldSeed = Info.TerrainSlot.Seed;
            }
            List<ScatterSpot> ListPlanted = new List<ScatterSpot>();
            if (Info.Landscape != null)
            {
                ListPlanted = Info.Landscape.GetTrees(Info);
            }
            else
            {
                foreach (int CompletedRow in GrowTrees(Info, WorldSeed, ListPlanted))
                {
                    yield return CompletedRow;
                }
            }

            ApplyTreeEdits(Info, ListPlanted);
            if (Info.Forest != null && Info.Forest.HasTrees && Info.Heights != null)
            {
                float Span = (Info.Heights.SamplesX - 1) * Info.Heights.Spacing;
                int Seed = ForestSeed(Info);
                Cover(Info, Info.Heights, Span, Seed, ListPlanted);
                TreelineCover Understory = new TreelineCover(Info, ListPlanted);
                foreach (int CompletedRow in Understory.GrowTiles(Info, Seed))
                {
                    yield return CompletedRow;
                }
                Info.Treeline = Understory;
            }
            Info.Scatter = ListPlanted;
        }

        static int ForestSeed(MapInfo Info)
        {
            if (Info.Forest.Seed != 0)
            {
                return Info.Forest.Seed;
            }

            return Info.ChunkX * 73856093 ^ Info.ChunkZ * 19349663;
        }

        // Each pass visits all 64 sectors once before revisiting any of them.
        static Vector2 SampleSector(int Seed, int Sample, float Span)
        {
            int Sector = (Sample * 37 + Seed) & 63;
            float X = (Sector % 8 + 0.02f + 0.96f * Hash(Seed, Sample, 13)) * Span / 8f;
            float Z = (Sector / 8 + 0.02f + 0.96f * Hash(Seed, Sample, 97)) * Span / 8f;
            return new Vector2(X, Z);
        }

        static float Woodland(int Seed, float U, float V)
        {
            int CellX = Convert.ToInt32(Math.Floor(U));
            int CellZ = Convert.ToInt32(Math.Floor(V));
            U = MathHelper.SmoothStep(0f, 1f, U - CellX);
            V = MathHelper.SmoothStep(0f, 1f, V - CellZ);
            float North = MathHelper.Lerp(Hash(Seed, CellX, CellZ), Hash(Seed, CellX + 1, CellZ), U);
            float South = MathHelper.Lerp(Hash(Seed, CellX, CellZ + 1), Hash(Seed, CellX + 1, CellZ + 1), U);
            return MathHelper.Lerp(North, South, V);
        }

        internal static void FillTrees(MapInfo Info, int WorldSeed)
        {
            List<ScatterSpot> ListPlanted = new List<ScatterSpot>();
            foreach (int CompletedRow in GrowTrees(Info, WorldSeed, ListPlanted))
            {
            }
            ApplyTreeEdits(Info, ListPlanted);
            Info.Scatter = ListPlanted;
        }

        static void ApplyTreeEdits(MapInfo Info, List<ScatterSpot> ListPlanted)
        {
            if (Info.Forest == null || Info.Heights == null || Info.Forest.TreeEdits.Count == 0)
            {
                return;
            }
            ListPlanted.RemoveAll(Spot => Info.Forest.TreeEdits.ContainsKey(new Vector2(Spot.Position.X, Spot.Position.Y)));
            foreach (KeyValuePair<Vector2, ScatterSpot> Entry in Info.Forest.TreeEdits)
            {
                ScatterSpot Spot = Entry.Value;
                if (string.IsNullOrEmpty(Spot.Model) || !Info.Heights.Sample(Entry.Key.X, Entry.Key.Y, out float Height, out _, out _))
                {
                    continue;
                }
                Spot.Model = Path.Combine(WorldSlot.ModelsRoot(), Spot.Model);
                Spot.Position = new Vector3(Entry.Key, Height);
                Spot.Meters = 6f;
                ListPlanted.Add(Spot);
            }
        }

        static IEnumerable<int> GrowTrees(MapInfo Info, int WorldSeed, List<ScatterSpot> ListPlanted)
        {
            if (Info.Forest == null || !Info.Forest.HasTrees || Info.Heights == null)
            {
                yield break;
            }

            HeightField Field = Info.Heights;
            if (Field.MaximumHeight < Math.Max(Ocean.Level + 0.8f, Info.Forest.MinHeight) || Field.MinimumHeight > Info.Forest.MaxHeight)
            {
                yield break;
            }
            const float Spacing = 124f;
            float Span = (Field.SamplesX - 1) * Field.Spacing;
            Vector2 Origin = new Vector2(Info.ChunkX * Span, Info.ChunkZ * Span);
            List<BuildingZone> ListNearbyLots = new List<BuildingZone>();
            if (Info.Lots != null)
            {
                foreach (BuildingZone Lot in Info.Lots.Lots)
                {
                    if (Lot.Bounds(out double MinX, out double MinZ, out double MaxX, out double MaxZ)
                        && MinX <= Origin.X + Span + ForestClearance.TreeMargin && MinZ <= Origin.Y + Span + ForestClearance.TreeMargin
                        && MaxX >= Origin.X - ForestClearance.TreeMargin && MaxZ >= Origin.Y - ForestClearance.TreeMargin)
                    {
                        ListNearbyLots.Add(Lot);
                    }
                }
            }
            float Density = MathHelper.Clamp(Info.Forest.Density, 0.01f, 2f);
            float Edge = 0.645f - 0.055f * (Density - 0.7f);
            float Stocking = Math.Min(1f, Density * 1.2f);
            // A single woodland belt on the slopes beyond the starting meadow. Use world
            // coordinates throughout so the stand and its clearing cross chunk borders.
            // Size the feature from the physical extent of the whole map.
            float StandSize = 8192f;
            if (Info.TerrainSlot != null)
            {
                float WorldWidth = (Info.TerrainSlot.ChunkMaxX - Info.TerrainSlot.ChunkMinX + 1) * Info.TerrainSlot.ChunkSize;
                StandSize = Math.Clamp(WorldWidth / 64f, 256f, 8192f);
            }
            Vector2 Center = new Vector2(0.04f + 0.12f * Hash(WorldSeed, 11, 29), 0.37f + 0.10f * Hash(WorldSeed, 19, 47)) * StandSize;
            Vector2 Along = Vector2.Normalize(new Vector2(1f, 0.58f * (Hash(WorldSeed, 37, 13) - 0.5f)));
            Vector2 Across = new Vector2(-Along.Y, Along.X);
            bool NearHillside = Vector2.DistanceSquared(Center, Vector2.Clamp(Center, Origin, Origin + new Vector2(Span))) < StandSize * StandSize * 0.36f;
            bool InValley = Vector2.DistanceSquared(Center, Vector2.Clamp(Center, Origin, Origin + new Vector2(Span))) < 16f * StandSize * StandSize;
            int FirstX = Convert.ToInt32(MathF.Floor(Origin.X / Spacing)) - 1;
            int LastX = Convert.ToInt32(MathF.Floor((Origin.X + Span) / Spacing));
            int FirstZ = Convert.ToInt32(MathF.Floor(Origin.Y / Spacing));
            int LastZ = Convert.ToInt32(MathF.Floor((Origin.Y + Span) / Spacing));
            for (int Z = FirstZ; Z <= LastZ; Z++)
            {
                // Staggered rows with bounded jitter keep trunks at least 89 units apart across chunk boundaries.
                float RowOffset = Hash(WorldSeed, 7919, Z);
                for (int X = FirstX; X <= LastX; X++)
                {
                    float WorldX = (X + RowOffset + 0.36f + 0.28f * Hash(WorldSeed, X, Z)) * Spacing;
                    float WorldZ = (Z + 0.36f + 0.28f * Hash(WorldSeed ^ 13, X, Z)) * Spacing;
                    float LocalX = WorldX - Origin.X;
                    float LocalZ = WorldZ - Origin.Y;
                    if (LocalX < 0f || LocalZ < 0f || LocalX >= Span || LocalZ >= Span)
                    {
                        continue;
                    }

                    // A broad stand can taper into a belt along the contour of the smaller woodland patches.
                    float Broad = Woodland(WorldSeed, (0.84f * WorldX + 0.54f * WorldZ) / 3900f, (0.84f * WorldZ - 0.54f * WorldX) / 2320f);
                    float Patch = Woodland(WorldSeed ^ 457, WorldX / 1350f, WorldZ / 1350f);
                    float Fringe = Woodland(WorldSeed ^ 917, WorldX / 500f, WorldZ / 500f);
                    float Belt = 1f - 2.1f * Math.Abs(Patch - 0.55f);
                    float Stand = Math.Max(0.67f * Broad + 0.24f * Patch + 0.09f * Fringe, 0.33f * Broad + 0.48f * Belt + 0.19f * Fringe - 0.065f);
                    float Woods = Math.Max(Stand, 0.78f * Patch + 0.22f * Fringe - 0.15f);
                    float Interior = MathHelper.Clamp((Woods - Edge) / 0.085f, 0f, 1f);
                    float TreeChance = Stocking * MathHelper.SmoothStep(0f, 1f, Interior);
                    float Hillside = 0f;
                    if (InValley)
                    {
                        float Distance = Vector2.Distance(new Vector2(WorldX, WorldZ), Center) / StandSize;
                        float Reach = MathHelper.Clamp((4f - Distance) * 1.5f, 0f, 1f);
                        float MeadowEdge = MathHelper.Clamp((WorldZ / StandSize - 0.43f + 0.12f * (Patch - 0.5f) + 0.28f * Math.Abs(WorldX / StandSize)) * 5f, 0f, 1f);
                        if (Reach * MeadowEdge > 0f && Field.Sample(LocalX, LocalZ, out _, out float RiseX, out float RiseZ))
                        {
                            float Relief = MathHelper.Clamp((MathF.Abs(RiseX) + MathF.Abs(RiseZ) - 0.018f) * 12f, 0f, 1f);
                            float Ridge = Woodland(WorldSeed ^ 641, WorldX / 6400f, WorldZ / 4400f);
                            float Cover = 0.60f * Ridge + 0.25f * Broad + 0.15f * Patch;
                            Hillside = Reach * MeadowEdge * Relief * MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((Cover - 0.27f) * 6f, 0f, 1f));
                            TreeChance = MathHelper.Lerp(TreeChance, Math.Min(1f, Density * 1.8f), Hillside);
                        }
                    }
                    if (NearHillside)
                    {
                        Vector2 Offset = (new Vector2(WorldX, WorldZ) - Center) / StandSize;
                        float Length = Vector2.Dot(Offset, Along);
                        float Width = Vector2.Dot(Offset, Across) + (Patch - 0.5f) * 0.115f;
                        float Rim = Length * Length / 0.195f + Width * Width / 0.023f + (Fringe - 0.5f) * 0.46f;
                        if (Rim < 1.15f && Field.Sample(LocalX, LocalZ, out _, out float GradeX, out float GradeZ))
                        {
                            float Grade = MathF.Sqrt(GradeX * GradeX + GradeZ * GradeZ);
                            float SlopeCover = MathHelper.Clamp((Grade - 0.025f) / 0.065f, 0f, 1f);
                            float StarterCover = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((1.15f - Rim) / 0.34f, 0f, 1f)) * SlopeCover;
                            // The glade widens downhill into the starting meadow.
                            float GladeWidth = 0.078f + 0.048f * MathHelper.Clamp((-Width - 0.015f) / 0.12f, 0f, 1f);
                            float GladeX = (Length + 0.055f + 0.13f * (Width + 0.04f) + 0.085f * (Fringe - 0.5f)) / GladeWidth;
                            float GladeZ = Math.Max(0f, Width + 0.035f) / 0.068f;
                            float GladeEdge = GladeX * GladeX + GladeZ * GladeZ + (Fringe - 0.5f) * 0.65f;
                            float TreesInGlade = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((GladeEdge - 0.7f) / 0.7f, 0f, 1f));
                            float HillsideStocking = Math.Min(1f, Density * 1.5f) * (0.68f + 0.3f * Patch);
                            TreeChance = MathHelper.Lerp(TreeChance, HillsideStocking * TreesInGlade, StarterCover);
                            Hillside = Math.Max(Hillside, StarterCover);
                        }
                    }
                    if (Hash(WorldSeed ^ 7343, X, Z) >= TreeChance)
                    {
                        continue;
                    }
                    float SizeVariation = 1f + SizeSpread * (Hash(WorldSeed ^ 241, X, Z) * 2f - 1f);
                    Vector2 Site = new Vector2(WorldX, WorldZ);
                    if (ForestCanopy.TreeSiteOccupied(Info, Site, LocalX, LocalZ) || NearLot(Site, ListNearbyLots))
                    {
                        continue;
                    }
                    PlantTree(Info, Field, WorldSeed, Site, LocalX, LocalZ, SizeVariation, Hillside, ListPlanted);
                }
                yield return Z;
            }
        }

        // One of the mixed woods, or a pine up high, of its real size give or take. The hash chooses.
        public static ScatterSpot CreateWildTree(Vector3 LocalPosition, int TreeHash, bool IsHigh)
        {
            TreeStands Stand = TreeStands.Mixed;
            if (IsHigh)
            {
                Stand = TreeStands.Pine;
            }

            ScatterSpot Spot = new ScatterSpot();
            Spot.Position = LocalPosition;
            Spot.Model = Pick(TreeHash, 0, 0, 0f, Stand);
            Spot.Meters = 6f;
            Spot.Height = GetModelHeight(Spot.Model) * PracticeMath.UnitsPerMeter * (1f + SizeSpread * (Hash(TreeHash, 1, 0) * 2f - 1f));
            return Spot;
        }

        static bool NearLot(Vector2 Site, List<BuildingZone> ListNearbyLots)
        {
            foreach (BuildingZone NearbyLot in ListNearbyLots)
            {
                if (NearbyLot.SignedDistanceWorld(Site.X, Site.Y) <= ForestClearance.TreeMargin)
                {
                    return true;
                }
            }
            return false;
        }

        static void PlantTree(MapInfo Info, HeightField Field, int Seed, Vector2 Site, float LocalX, float LocalY, float SizeVariation, float Hillside, List<ScatterSpot> ListPlanted)
        {
            float Height;
            float SlopeX;
            float SlopeY;
            if (!Field.Sample(LocalX, LocalY, out Height, out SlopeX, out SlopeY))
            {
                return;
            }

            float Slope = (float)Math.Sqrt(SlopeX * SlopeX + SlopeY * SlopeY);
            if (!ForestCanopy.Grows(Info.Forest, Height, Slope))
            {
                return;
            }

            if (Covered(Info, LocalX, LocalY, 1.4f))
            {
                return;
            }

            int SampleX = Convert.ToInt32(MathF.Floor(Site.X));
            int SampleZ = Convert.ToInt32(MathF.Floor(Site.Y));
            Vector4 Blend = Field.ReadBlend(LocalX, LocalY);
            if (Blend.Z > 0.55f)
            {
                return;
            }

            if (Blend.Y > 0.5f && Hash(Seed, SampleZ, SampleX + 3) > 0.4f + 0.6f * Hillside)
            {
                return;
            }

            if (Blend.W <= 0.4f && Blend.Y > 0.45f && Height < 22f && !DesertPocket(Site, Seed))
            {
                return;
            }

            string Kind = Species(Blend, Height, Seed, SampleX, SampleZ);
            if (Kind == "Cactus" && (Height < Ocean.Level + 2.5f || Hash(Seed, SampleX + 5, SampleZ + 13) > 0.16f))
            {
                return;
            }

            string Model;
            if (DicTreesBySet.TryGetValue(Info.Forest.SetName, out string[] ArraySetTrees))
            {
                Model = GetTreeAt(ArraySetTrees, Seed, SampleX, SampleZ);
            }
            else
            {
                Model = Pick(Seed, SampleX, SampleZ, Hillside, GetStand(Info, Blend, Height, Seed, SampleX, SampleZ));
            }

            if (string.IsNullOrEmpty(Model))
            {
                return;
            }

            ScatterSpot Spot = new ScatterSpot();
            Spot.Position = new Vector3(LocalX, LocalY, Height);
            Spot.Model = Model;
            Spot.Meters = 6f;
            Spot.Height = GetModelHeight(Model) * PracticeMath.UnitsPerMeter * SizeVariation;
            if (Field.Excavation == null || Field.Excavation.GetDensity(Field, new Vector3(LocalX, Height, LocalY)) <= .1f)
            {
                ListPlanted.Add(Spot);
            }
        }

        static void Cover(MapInfo Info, HeightField Field, float Span, int Seed, List<ScatterSpot> ListPlanted)
        {
            int Guard = 0;
            int Samples = Math.Min(1024, Math.Max(1, Convert.ToInt32(Math.Ceiling(Span * Span / 100f))));
            for (int S = 0; S < Samples && Guard < 100; S++)
            {
                Vector2 Sample = SampleSector(Seed ^ 12347, S, Span);
                float LocalX = Sample.X;
                float LocalY = Sample.Y;
                float Height;
                float SlopeX;
                float SlopeY;
                if (!Field.Sample(LocalX, LocalY, out Height, out SlopeX, out SlopeY))
                {
                    continue;
                }

                float Slope = (float)Math.Sqrt(SlopeX * SlopeX + SlopeY * SlopeY);
                if (!ForestCanopy.Grows(Info.Forest, Height, Slope))
                {
                    continue;
                }

                if (OnWater(Info, LocalX, LocalY) || NearBuilding(Info, LocalX, LocalY))
                {
                    continue;
                }

                Vector4 Blend = Field.ReadBlend(LocalX, LocalY);
                if (Blend.Z > 0.55f || Blend.Y > 0.5f)
                {
                    continue;
                }

                int Which;
                if (Hash(Seed, (int)LocalX, (int)LocalY + 4) < 0.5f)
                {
                    Which = 1;
                }
                else
                {
                    Which = 2;
                }
                ScatterSpot Spot = new ScatterSpot();
                Spot.Position = new Vector3(LocalX, LocalY, Height);
                Spot.Model = Path.Combine(WorldSlot.ModelsRoot(), "Grass", "Grass " + Which.ToString() + ".glb");
                Spot.Meters = 0.4f;
                Spot.Height = 36f;
                if (Field.Excavation == null || Field.Excavation.GetDensity(Field, new Vector3(LocalX, Height, LocalY)) <= .1f)
                {
                    ListPlanted.Add(Spot);
                }
                Guard++;
            }
        }

        public static void Collect(MapInfo Info, List<BoxVolume> Solids)
        {
            Collect(Info, Solids, null);
        }

        internal static void Collect(MapInfo Info, List<BoxVolume> Solids, List<TreeTrunk> Trunks, List<int> BoxSources = null, List<int> HullSources = null)
        {
            if (Info == null || Info.Scatter == null || Solids == null)
            {
                return;
            }

            for (int Index = 0; Index < Info.Scatter.Count; Index++)
            {
                ScatterSpot TreeSpot = Info.Scatter[Index];
                if (GetTrunk(TreeSpot, out TreeTrunk Trunk))
                {
                    if (Trunks != null)
                    {
                        Trunks.Add(Trunk);
                        HullSources?.Add(Index);
                    }
                }
                else if (TrunkOf(TreeSpot, out BoxVolume Box))
                {
                    Solids.Add(Box);
                    BoxSources?.Add(Index);
                }
            }
        }

        public static bool Hits(MapInfo Info, Vector3 From, Vector3 To)
        {
            if (Info == null || Info.Scatter == null)
            {
                return false;
            }

            Ray Segment = new Ray(new Vector3(From.X, From.Z, From.Y), new Vector3(To.X - From.X, To.Z - From.Z, To.Y - From.Y));
            foreach (ScatterSpot TreeSpot in Info.Scatter)
            {
                if (GetTrunk(TreeSpot, out TreeTrunk Trunk))
                {
                    float End = 1f;
                    if (Trunk.RayHit(Segment, ref End, out _))
                    {
                        return true;
                    }
                }
                else if (TrunkOf(TreeSpot, out BoxVolume Box) && Box.Hits(From, To))
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsGrass(string Model)
        {
            return !string.IsNullOrEmpty(Model) && Model.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsLow(string Model)
        {
            if (string.IsNullOrEmpty(Model))
            {
                return false;
            }

            return Model.IndexOf("Bush", StringComparison.OrdinalIgnoreCase) >= 0 || Model.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0
                || Model.IndexOf("Flower", StringComparison.OrdinalIgnoreCase) >= 0 || Model.IndexOf("Plant", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static bool GetTrunk(ScatterSpot Spot, out TreeTrunk Trunk)
        {
            if (!string.IsNullOrEmpty(Spot.Model) && Spot.Meters > 0.01f && Spot.Height > 0f && DicTrunkColliders.TryGetValue(Spot.Model, out TreeTrunkCollider Collider))
            {
                Trunk = new TreeTrunk(Collider, new Vector3(Spot.Position.X, Spot.Position.Z, Spot.Position.Y), Spot.Height / GetModelHeight(Spot.Model));
                return true;
            }

            Trunk = new TreeTrunk();
            return false;
        }

        internal static bool TrunkOf(ScatterSpot Spot, out BoxVolume Box)
        {
            Box = new BoxVolume();
            if (string.IsNullOrEmpty(Spot.Model) || Spot.Meters <= 0.01f)
            {
                return false;
            }

            if (IsLow(Spot.Model))
            {
                return false;
            }

            bool Rock = Spot.Model.IndexOf("Rock", StringComparison.OrdinalIgnoreCase) >= 0;
            bool Cactus = Spot.Model.IndexOf("Cactus", StringComparison.OrdinalIgnoreCase) >= 0;
            float Scale = Spot.Height / Spot.Meters;
            float Wide;
            if (Rock)
            {
                Wide = 0.75f * Scale;
            }
            else
 if (Cactus)
                {
                    Wide = 0.55f * Scale;
                }
                else
                {
                    Wide = 0.4f * Scale;
                }
            if (Wide < 14f)
            {
                Wide = 14f;
            }

            Box.Position = Spot.Position;
            Box.Width = Wide;
            Box.Length = Wide;
            float HeightAdjustment;

            if (Cactus || Rock)
            {
                HeightAdjustment = 1f;
            }
            else
            {
                HeightAdjustment = 1.8f;
            }

            Box.Height = (HeightAdjustment) * Scale;
            return true;
        }

        // How much rain still reaches the ground. 1 in the open, lower under a crown, never a solid roof.
        public static float Shade(float WorldX, float WorldZ)
        {
            float CrownBase;
            float CrownTop;
            return Shade(WorldX, WorldZ, out CrownBase, out CrownTop);
        }

        // Also gives the bottom and top of the thickest crown over the place, where it catches the rain it stops, or NoCrown.
        public static float Shade(float WorldX, float WorldZ, out float CrownBase, out float CrownTop)
        {
            float Open = 1f;
            float Thickest = 0f;
            CrownBase = NoCrown;
            CrownTop = NoCrown;
            List<MapInfo> ListMaps = ChunkCross.Maps;
            if (ListMaps == null)
            {
                return Open;
            }

            for (int M = 0; M < ListMaps.Count; M++)
            {
                MapInfo Info = ListMaps[M];
                if (Info == null || Info.Scatter == null || Info.Scatter.Count == 0 || Info.MapMapContainer == null)
                {
                    continue;
                }

                float SpanX = Info.MapMapContainer.SpanX;
                float SpanY = Info.MapMapContainer.SpanY;
                float LocalX = WorldX - Info.MapMapContainer.OffsetX;
                float LocalY = WorldZ - Info.MapMapContainer.OffsetY;
                if (LocalX < -140f || LocalY < -140f || LocalX > SpanX + 140f || LocalY > SpanY + 140f)
                {
                    continue;
                }

                foreach (ScatterSpot Spot in Info.Scatter)
                {
                    float Leaf = LeafCover(Spot, Spot.Position.X - LocalX, Spot.Position.Y - LocalY);
                    if (Leaf <= 0f)
                    {
                        continue;
                    }

                    if (Leaf > Thickest)
                    {
                        Thickest = Leaf;
                        CrownBase = CrownBottom(Spot);
                        CrownTop = Spot.Position.Z + Spot.Height;
                    }

                    Open *= 1f - Leaf;
                    if (Open < DeepestShade)
                    {
                        return DeepestShade;
                    }
                }
            }

            return Open;
        }

        // True when at least that many trees grow within the distance of the place, as in a forest. Bushes aren't trees.
        public static bool HasTreesAround(float WorldX, float WorldZ, float Distance, int LeastTrees)
        {
            List<MapInfo> ListMaps = ChunkCross.Maps;
            if (ListMaps == null)
            {
                return false;
            }

            int Trees = 0;
            foreach (MapInfo Info in ListMaps)
            {
                if (Info == null || Info.Scatter == null || Info.MapMapContainer == null)
                {
                    continue;
                }

                float LocalX = WorldX - Info.MapMapContainer.OffsetX;
                float LocalY = WorldZ - Info.MapMapContainer.OffsetY;
                if (LocalX < -Distance || LocalY < -Distance || LocalX > Info.MapMapContainer.SpanX + Distance || LocalY > Info.MapMapContainer.SpanY + Distance)
                {
                    continue;
                }

                foreach (ScatterSpot Spot in Info.Scatter)
                {
                    float OffsetX = Spot.Position.X - LocalX;
                    float OffsetY = Spot.Position.Y - LocalY;
                    if (CrownRadius(Spot) > 0f && OffsetX * OffsetX + OffsetY * OffsetY <= Distance * Distance)
                    {
                        Trees++;
                    }
                }
            }

            return Trees >= LeastTrees;
        }

        // The share of the rain one crown stops at a ground offset from its trunk: most at the trunk, none past the crown.
        public static float LeafCover(ScatterSpot Spot, float DX, float DY)
        {
            float Radius = CrownRadius(Spot);
            float Dist2 = DX * DX + DY * DY;
            if (Radius <= 0f || Dist2 >= Radius * Radius)
            {
                return 0f;
            }

            float Dist = (float)Math.Sqrt(Dist2) / Radius;
            return (1f - Dist) * (1f - Dist) * 0.62f;
        }

        // How far a crown spreads around its trunk. Bushes and grass have none.
        public static float CrownRadius(ScatterSpot Spot)
        {
            if (Spot.Height < CrownHeight)
            {
                return 0f;
            }

            return Spot.Height * 0.42f;
        }

        public static float CrownBottom(ScatterSpot Spot)
        {
            return Spot.Position.Z + Spot.Height * 0.4f;
        }

        // How far the ground contact around a trunk reaches. Bushes and grass return 0.
        public static float TrunkReach(ScatterSpot Spot)
        {
            BoxVolume Box;
            if (!TrunkOf(Spot, out Box))
            {
                return 0f;
            }

            return Box.Width * 0.95f;
        }

        public static void Draw(GraphicsDevice Device, MapInfo Info, Matrix View, Matrix Projection)
        {
            Draw(Device, Info, View, Projection, false);
            Draw(Device, Info, View, Projection, true);
        }

        public static void Draw(GraphicsDevice Device, MapInfo Info, Matrix View, Matrix Projection, bool Leaves)
        {
            if (Device == null || Info == null || Info.Scatter == null || Info.Scatter.Count == 0)
            {
                return;
            }

            Vector3 Shift = ChunkOrigin.Near(Info);
            PrepareWind(Device);
            LifeSimRenderResources.Get(Device).ForestBatches.Reset();
            DrawPlaced(Device, Info, View, Projection, Shift, Leaves, new BoundingFrustum(View * Projection), Matrix.Invert(View).Translation);
            LifeSimRenderResources.Get(Device).ForestBatches.Draw(View, Projection, Leaves);
            LifeSimRenderResources.Get(Device).Forest.Draw(Device, Info, View, Projection, Leaves);
        }

        public static void Draw(GraphicsDevice Device, IList<MapInfo> Maps, Matrix View, Matrix Projection, bool Leaves)
        {
            Draw(Device, Maps, View, Projection, Leaves, false);
        }

        // WithCanopy draws the canopy's saved trees around the eye, and the chunks leave their saved trees to it.
        public static void Draw(GraphicsDevice Device, IList<MapInfo> Maps, Matrix View, Matrix Projection, bool Leaves, bool WithCanopy)
        {
            if (Device == null || Maps == null || (Maps.Count == 0 && !WithCanopy))
            {
                return;
            }

            PrepareWind(Device);
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            Vector3 Eye = Matrix.Invert(View).Translation;
            LifeSimRenderResources.Get(Device).ForestBatches.Reset();
            for (int M = 0; M < Maps.Count; M++)
            {
                MapInfo Info = Maps[M];
                if (Info == null || Info.Scatter == null || Info.Scatter.Count == 0)
                {
                    continue;
                }
                DrawPlaced(Device, Info, View, Projection, ChunkOrigin.Near(Info), Leaves, Sight, Eye, WithCanopy);
            }
            LifeSimRenderResources.Get(Device).ForestBatches.Draw(View, Projection, Leaves);
            LifeSimRenderResources.Get(Device).Forest.Draw(Device, Maps, View, Projection, Leaves, WithCanopy);
        }

        static void DrawPlaced(GraphicsDevice Device, MapInfo Info, Matrix View, Matrix Projection, Vector3 Shift, bool Translucent, BoundingFrustum Sight, Vector3 Eye, bool WithCanopy = false)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            if (Info.Heights != null && Info.Forest != null && Info.Forest.HasTrees)
            {
                if (Info.Treeline == null || !Info.Treeline.IsCurrent(Info))
                {
                    Info.Treeline = new TreelineCover(Info, ForestSeed(Info));
                }
                // The shrubs of a chunk streaming in grow in with its detail.
                float DetailAmount = 1f;
                if (WithCanopy && Resources.Forest.ColorReady(Device) && ForestCanopy.HasSavedTrees(Info))
                {
                    DetailAmount = Resources.Forest.GetDetailAmount(Info, WorldAnchor.Absolute(Eye));
                }
                Info.Treeline.QueueVisible(Device, Resources.ForestBatches, Shift, Sight, Eye, Math.Abs(Projection.M22) * Device.Viewport.Height * 0.5f, Translucent, DetailAmount);
            }
            List<ScatterSpot> ListPlacements = Info.Scatter;
            if (Resources.Forest.ColorReady(Device))
            {
                ListPlacements = Resources.Forest.GetIndividualPlacements(Device, Info);
            }
            for (int S = 0; S < ListPlacements.Count; S++)
            {
                ScatterSpot Spot = ListPlacements[S];
                if (Spot.Meters <= 0.01f || IsGrass(Spot.Model))
                {
                    continue;
                }

                Vector3 Feet = new Vector3(Spot.Position.X + Shift.X, Spot.Position.Z + Shift.Y, Spot.Position.Y + Shift.Z);
                Matrix World = Place(Spot, Feet);
                if (IsGlb(Spot.Model))
                {
                    LifeSimForestModel Model = LoadGlb(Device, Spot.Model);
                    if (Model == null)
                    {
                        continue;
                    }

                    Resources.ForestBatches.Add(Model, World);
                    continue;
                }

                if (Translucent)
                {
                    continue;
                }

                FbxModel ModelFbx = Load(Device, Spot.Model);
                if (ModelFbx == null)
                {
                    continue;
                }

                ModelFbx.Draw(View, Projection, World);
            }
        }

        public static void DrawShadows(Effect Depth, IList<MapInfo> Maps, Matrix View, Matrix Projection, Vector3 Focus, float Radius, bool Leaves = true, bool Cover = false, bool Canopy = true)
        {
            if (Depth == null || Maps == null || Radius <= 0f)
            {
                return;
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Depth.GraphicsDevice);
            bool Clustered = Resources.Forest.DepthReady(Depth);
            float Limit = Radius * Radius;
            // Only the trees the sun's view holds cast into the map, however far toward the sun they stand.
            BoundingFrustum LightSight = new BoundingFrustum(View * Projection);
            PrepareWind(Depth.GraphicsDevice);
            LifeSimRenderResources.Get(Depth.GraphicsDevice).ForestBatches.Reset();
            for (int M = 0; M < Maps.Count; M++)
            {
                MapInfo Info = Maps[M];
                if (Info == null || Info.Scatter == null || Info.Scatter.Count == 0)
                {
                    continue;
                }

                List<ScatterSpot> ListPlacements = Info.Scatter;
                if (Clustered)
                {
                    ListPlacements = Resources.Forest.GetIndividualPlacements(Depth.GraphicsDevice, Info);
                }
                Vector3 Shift = ChunkOrigin.Near(Info);
                for (int S = 0; S < ListPlacements.Count; S++)
                {
                    ScatterSpot Spot = ListPlacements[S];
                    if (Spot.Meters <= 0.01f || IsGrass(Spot.Model) || (IsLow(Spot.Model) && !Cover))
                    {
                        continue;
                    }

                    Vector3 Feet = new Vector3(Spot.Position.X + Shift.X, Spot.Position.Z + Shift.Y, Spot.Position.Y + Shift.Z);
                    Vector3 Flat = Feet - Focus;
                    Flat.Y = 0f;
                    if (Flat.LengthSquared() > Limit)
                    {
                        continue;
                    }

                    float HalfHeight = Spot.Height * 0.5f;
                    if (!LightSight.Intersects(new BoundingSphere(Feet + Vector3.Up * HalfHeight, HalfHeight)))
                    {
                        continue;
                    }

                    Matrix World = Place(Spot, Feet);
                    if (IsGlb(Spot.Model))
                    {
                        LifeSimForestModel Model = LoadGlb(Depth.GraphicsDevice, Spot.Model);
                        if (Model != null)
                        {
                            Resources.ForestBatches.Add(Model, World);
                        }

                        continue;
                    }

                    FbxModel ModelFbx = Load(Depth.GraphicsDevice, Spot.Model);
                    if (ModelFbx == null)
                    {
                        continue;
                    }

                    ModelFbx.DrawDepth(Depth, View, Projection, World);
                }
            }

            LifeSimRenderResources.Get(Depth.GraphicsDevice).ForestBatches.DrawDepth(Depth, View, Projection, Leaves);

            if (Canopy)
            {
                LifeSimRenderResources.Get(Depth.GraphicsDevice).Forest.DrawShadows(Depth, Maps, View, Projection, Focus, Radius, Leaves);
            }
        }

        internal static bool GlbWorld(ScatterSpot Spot, Vector3 Shift, out Matrix World)
        {
            World = Matrix.Identity;
            if (!IsGlb(Spot.Model) || Spot.Meters <= 0.01f || IsGrass(Spot.Model))
            {
                return false;
            }

            Vector3 Feet = new Vector3(Spot.Position.X + Shift.X, Spot.Position.Z + Shift.Y, Spot.Position.Y + Shift.Z);
            World = Place(Spot, Feet);
            return true;
        }

        internal static LifeSimForestModel TreeModel(GraphicsDevice Device, string PathName)
        {
            return LoadGlb(Device, PathName);
        }

        // Forgets a loaded model, so its file is read again the next time it is drawn.
        internal static void ReleaseTreeModel(GraphicsDevice Device, string PathName)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            LifeSimForestModel Model;
            if (Resources.DicForestModel.TryGetValue(PathName, out Model))
            {
                Resources.DicForestModel.Remove(PathName);
                Model.Dispose();
            }

            lock (DicHeightByModel)
            {
                DicHeightByModel.Remove(PathName);
            }
        }

        static bool DesertPocket(Vector2 Site, int Seed)
        {
            const float RegionSize = 768f;
            int RegionX = Convert.ToInt32(MathF.Floor(Site.X / RegionSize));
            int RegionZ = Convert.ToInt32(MathF.Floor(Site.Y / RegionSize));
            return Hash(Seed, RegionX + 29, RegionZ + 47) < 0.12f;
        }

        internal static bool NearBuilding(MapInfo Info, float X, float Y)
        {
            if (HitsBuilding(Info, X, Y))
            {
                return true;
            }

            if (Info.Heights == null)
            {
                return false;
            }

            float SpanX = (Info.Heights.SamplesX - 1) * Info.Heights.Spacing;
            float SpanY = (Info.Heights.SamplesZ - 1) * Info.Heights.Spacing;
            const float Edge = 150f;
            if (X < Edge && HitsBuilding(Neighbor(Info, -1, 0), X + SpanX, Y))
            {
                return true;
            }

            if (X > SpanX - Edge && HitsBuilding(Neighbor(Info, 1, 0), X - SpanX, Y))
            {
                return true;
            }

            if (Y < Edge && HitsBuilding(Neighbor(Info, 0, -1), X, Y + SpanY))
            {
                return true;
            }

            return Y > SpanY - Edge && HitsBuilding(Neighbor(Info, 0, 1), X, Y - SpanY);
        }

        internal static bool HitsBuilding(MapInfo Info, float X, float Y)
        {
            if (Info == null)
            {
                return false;
            }

            if (NearStructures == null)
            {
                NearStructures = new List<Structure>();
                NearGroups = new List<PieceGroup>();
            }

            NearGroups.Clear();
            StructureWorld.Near(Info, X - 160f, Y - 160f, X + 160f, Y + 160f, NearStructures, NearGroups);
            foreach (PieceGroup ActiveGroup in NearGroups)
            {
                foreach (BuildingItem NearbyBuilding in ActiveGroup.Buildings)
                {
                    if (NearbyBuilding == null)
                    {
                        continue;
                    }

                    float Reach = 48f;
                    if (!string.IsNullOrEmpty(NearbyBuilding.Model) && NearbyBuilding.Model.IndexOf("Medieval Village Pack", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (NearbyBuilding.Model.IndexOf("Props", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            Reach = 40f;
                        }
                        else
                        {
                            Reach = 150f;
                        }
                    }

                    float DX = NearbyBuilding.Position.X + ActiveGroup.Shift.X - X;
                    float DY = NearbyBuilding.Position.Y + ActiveGroup.Shift.Y - Y;
                    if (DX * DX + DY * DY < Reach * Reach)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        internal static bool OnWater(MapInfo Info, float X, float Y)
        {
            const float Bank = 1.4f;
            if (Covered(Info, X, Y, Bank))
            {
                return true;
            }

            if (Info.Heights == null)
            {
                return false;
            }

            float LimitX = (Info.Heights.SamplesX - 1) * Info.Heights.Spacing;
            float LimitY = (Info.Heights.SamplesZ - 1) * Info.Heights.Spacing;
            if (X < Info.Heights.Spacing && Covered(Neighbor(Info, -1, 0), X + LimitX, Y, Bank))
            {
                return true;
            }

            if (X > LimitX - Info.Heights.Spacing && Covered(Neighbor(Info, 1, 0), X - LimitX, Y, Bank))
            {
                return true;
            }

            if (Y < Info.Heights.Spacing && Covered(Neighbor(Info, 0, -1), X, Y + LimitY, Bank))
            {
                return true;
            }

            if (Y > LimitY - Info.Heights.Spacing && Covered(Neighbor(Info, 0, 1), X, Y - LimitY, Bank))
            {
                return true;
            }

            return false;
        }

        static MapInfo Neighbor(MapInfo Info, int DX, int DZ)
        {
            MapInfo Other;
            if (Info == null || !WorldStream.ByCoord.TryGetValue(WorldStream.Key(Info.ChunkX + DX, Info.ChunkZ + DZ), out Other))
            {
                return null;
            }

            return Other;
        }

        static bool Covered(MapInfo Info, float X, float Y, float Bank)
        {
            if (Info == null || Info.Water == null || Info.Heights == null)
            {
                return false;
            }

            for (int W = 0; W < Info.Water.Count; W++)
            {
                WaterVolume Volume = Info.Water[W];
                if (Volume != null && Volume.Covers(Info.Heights, X, Y, Bank))
                {
                    return true;
                }
            }

            return false;
        }

        static string Species(Vector4 Blend, float Height, int Seed, int X, int Y)
        {
            float Roll = Hash(Seed, X + 9, Y + 4);
            if (Blend.W > 0.4f)
            {
                if (Roll > 0.5f)
                {
                    return "PineTree_Snow";
                }
                else
                {
                    return "BirchTree_Snow";
                }
            }

            if (Blend.Y > 0.45f && Height < 22f)
            {
                return "Cactus";
            }

            if (Height < 8f && Blend.X > 0.55f && Blend.Y < 0.2f)
            {
                return "PalmTree";
            }

            if (Height > 16f || Roll > 0.62f)
            {
                return "PineTree";
            }

            return "CommonTree";
        }

        // Elevation in the generator's units, before the world's elevation scale, so the bands hold in every world.
        static TreeStands GetStand(MapInfo Info, Vector4 Blend, float Height, int Seed, int X, int Y)
        {
            if (Blend.W > 0.4f)
            {
                return TreeStands.Pine;
            }

            float ElevationScale = 1f;
            if (Info.TerrainSlot != null)
            {
                ElevationScale = Info.TerrainSlot.ElevationScale;
            }

            float Elevation = (Height - Ocean.Level) / ElevationScale;
            float Roll = Hash(Seed, X + 17, Y + 29);
            if (Roll < 1f - MathHelper.Clamp((Elevation - PalmShoreEnd) / (PalmInlandEnd - PalmShoreEnd), 0f, 1f))
            {
                return TreeStands.Palm;
            }

            if (Roll < MathHelper.Clamp((Elevation - PineLowest) / (PineAll - PineLowest), 0f, 1f))
            {
                return TreeStands.Pine;
            }

            return TreeStands.Mixed;
        }

        static string GetTreeAt(string[] ArrayTrees, int Seed, int X, int Y)
        {
            int Index = Convert.ToInt32(MathF.Floor(Hash(Seed, X, Y) * ArrayTrees.Length));
            return ArrayTrees[Math.Min(Index, ArrayTrees.Length - 1)];
        }

        static string Pick(int Seed, int X, int Y, float Hillside, TreeStands Stand)
        {
            if (Stand == TreeStands.Palm && ArrayPalmTrees.Length > 0)
            {
                return ArrayPalmTrees[Math.Min(Convert.ToInt32(MathF.Floor(Hash(Seed, X, Y) * ArrayPalmTrees.Length)), ArrayPalmTrees.Length - 1)];
            }

            if (Stand == TreeStands.Pine && ArrayPineTrees.Length > 0)
            {
                return ArrayPineTrees[Math.Min(Convert.ToInt32(MathF.Floor(Hash(Seed, X, Y) * ArrayPineTrees.Length)), ArrayPineTrees.Length - 1)];
            }

            if (ListLeafyModels.Count > 0 && Hash(Seed ^ 677, X, Y) < Hillside * 0.94f)
            {
                int LeafyIndex = Convert.ToInt32(MathF.Floor(Hash(Seed, X, Y) * ListLeafyModels.Count));
                return ListLeafyModels[Math.Min(LeafyIndex, ListLeafyModels.Count - 1)];
            }
            int Index = Convert.ToInt32(MathF.Floor(Hash(Seed, X, Y) * ArrayMixedTrees.Length));
            return ArrayMixedTrees[Math.Min(Index, ArrayMixedTrees.Length - 1)];
        }

        public static void Warm(GraphicsDevice Device)
        {
            PrepareWind(Device);
            foreach (string TreePath in ArrayDetailedTrees)
            {
                LoadGlb(Device, TreePath);
            }

            ForestCanopy.Warm(Device);
            TreelineCover.Warm(Device);
        }

        internal static void PrepareWind(GraphicsDevice Device)
        {
            Effect LeafEffect = LifeSimRenderResources.Get(Device).GetForestEffect();
            LeafEffect.Parameters["WindTime"].SetValue(VegetationWeather.Seconds);
            LeafEffect.Parameters["WindDir"].SetValue(VegetationWeather.GetWindDirection());
            LeafEffect.Parameters["WindStrength"].SetValue(12f + Climate.Now.Strength * 1.8f);
            LeafEffect.Parameters["SunDir"].SetValue(SkyDraw.KeyDirection);
            LeafEffect.Parameters["SunColor"].SetValue(SkyDraw.KeyColor);
            LeafEffect.Parameters["Ambient"].SetValue(SkyDraw.SkyAmbient);
            LeafEffect.Parameters["FillDir"].SetValue(SkyDraw.FillDirection);
            LeafEffect.Parameters["FillColor"].SetValue(SkyDraw.FillColor);
            LifeSimRenderResources.Get(Device).Shadows.Apply(LeafEffect);
            LifeSimRenderResources.Get(Device).GroundMaps.ApplyAtlas(LeafEffect);
        }

        static bool IsGlb(string PathName)
        {
            return PathName != null && PathName.EndsWith(".glb", StringComparison.OrdinalIgnoreCase);
        }

        static Matrix Place(ScatterSpot Spot, Vector3 Feet)
        {
            if (IsGlb(Spot.Model))
            {
                float Scale = Spot.Height / GetModelHeight(Spot.Model);
                return Matrix.CreateScale(Scale) * Matrix.CreateTranslation(Feet);
            }

            float FbxScale = Spot.Height / Spot.Meters;
            return Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateScale(FbxScale) * Matrix.CreateTranslation(Feet);
        }

        static LifeSimForestModel LoadGlb(GraphicsDevice Device, string PathName)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            if (string.IsNullOrEmpty(PathName))
            {
                return null;
            }

            LifeSimForestModel Model;
            if (Resources.DicForestModel.TryGetValue(PathName, out Model))
            {
                return Model;
            }

            if (!File.Exists(PathName))
            {
                return null;
            }

            Model = new LifeSimForestModel(Device, Resources.Content, PathName, Resources.GetForestEffect(), Resources.PlacedModelOptions.SharedImages);
            Model.PrepareForestImpostors(Resources.GetForestEffect());
            Resources.DicForestModel.Add(PathName, Model);
            return Model;
        }

        static FbxModel Load(GraphicsDevice Device, string PathName)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            if (string.IsNullOrEmpty(PathName))
            {
                return null;
            }

            FbxModel Model;
            if (Resources.DicForestFbxModel.TryGetValue(PathName, out Model))
            {
                Model.Light = LifeSimModelLighting.FbxWorld;
                return Model;
            }

            if (!File.Exists(PathName))
            {
                return null;
            }

            Model = new FbxModel(Device, LifeSimRenderResources.Get(Device).Content, PathName);
            Resources.DicForestFbxModel.Add(PathName, Model);
            Model.Light = LifeSimModelLighting.FbxWorld;
            return Model;
        }

        internal static float Hash(int Seed, int X, int Y)
        {
            int N = Seed * 374761393 + X * 668265263 + Y * 2146121005;
            N = (N ^ (N >> 13)) * 1274126177;
            return ((N ^ (N >> 16)) & 255) / 255f;
        }
    }

}
