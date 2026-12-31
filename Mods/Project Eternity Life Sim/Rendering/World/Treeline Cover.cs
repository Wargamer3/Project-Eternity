using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.GameScreens;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class TreelineCover
    {
        // The layers of the forest floor under the stand: ferns in patches, saplings alone, deadwood on gentle ground and dead leaves
        // over all of it.
        private enum FloorLayers { None, Fern, Sapling, Deadwood, Litter }

        private struct Placement
        {
            public Matrix Local;
            public float Radius;
            public bool Bush;
            // A forest floor plant draws the model at FloorIndex in its layer's folder. Shrubs and stones have no layer.
            public FloorLayers FloorLayer;
            public int FloorIndex;
        }

        private struct CoverTile
        {
            public int Start;
            public int End;
            public BoundingBox Bounds;
        }

        private readonly List<CoverTile> ListTiles;
        private static readonly string BushPath;
        private static readonly string DistantBushPath;
        private static readonly string StonePath;
        private readonly List<Placement> ListPlacements;
        private readonly List<ScatterSpot> ListSource;
        private readonly HeightField Ground;
        private readonly int Revision;
        private readonly int MeadowRevision;
        private const int TrunkReach = 1200;
        // The forest floor grows in cells this wide, as far as this from a trunk. Ferns show to this share of the shrubs' reach.
        private const int FloorSpacing = 204;
        private const float FloorReach = 420f;
        private const float FernReachShare = 0.6f;
        private const float LitterReachShare = 0.45f;
        // How far each plant spreads from its foot on the ground, for a scale of one.
        private const float BushSpread = 1.1f;
        private const float StoneSpread = 0.09f;
        private const float FernSpread = 0.8f;
        private const float SaplingSpread = 1.7f;
        private const float DeadwoodSpread = 3.2f;
        private const float LitterSpread = 0.65f;
        // Each layer's models are in meters, in a folder of Forest Floor.
        private static readonly string[] ArrayFernPaths = GetFloorPaths("Ferns");
        private static readonly string[] ArraySaplingPaths = GetFloorPaths("Saplings");
        private static readonly string[] ArrayDeadwoodPaths = GetFloorPaths("Deadwood");
        private static readonly string[] ArrayLitterPaths = GetFloorPaths("Litter");

        static TreelineCover()
        {
            string Folder = Path.Combine(WorldSlot.ModelsRoot(), "Treeline");
            BushPath = Path.Combine(Folder, "Woodland Shrub.glb");
            DistantBushPath = Path.Combine(Folder, "Woodland Shrub Distant.glb");
            StonePath = Path.Combine(Folder, "Fieldstone.glb");
        }

        public TreelineCover(MapInfo Chunk, int Seed)
            : this(Chunk, Chunk.Scatter)
        {
            foreach (int CompletedRow in GrowTiles(Chunk, Seed))
            {
            }
        }

        internal TreelineCover(MapInfo Chunk, List<ScatterSpot> ListPlanted)
        {
            ListSource = ListPlanted;
            Ground = Chunk.Heights;
            Revision = Ground.SurfaceRevision;
            MeadowRevision = GetMeadowRevision();
            ListPlacements = new List<Placement>();
            ListTiles = new List<CoverTile>();
        }

        internal IEnumerable<int> GrowTiles(MapInfo Chunk, int Seed)
        {
            float Width = (Ground.SamplesX - 1) * Ground.Spacing;
            float Length = (Ground.SamplesZ - 1) * Ground.Spacing;
            List<Vector2> ListTrunks = new List<Vector2>();
            foreach (ScatterSpot Tree in ListSource)
            {
                if (Tree.Height >= 100f)
                {
                    ListTrunks.Add(new Vector2(Tree.Position.X, Tree.Position.Y));
                }
            }
            Vector2 Origin = new Vector2(Chunk.ChunkX * Width, Chunk.ChunkZ * Length);
            ForestCanopy.AddBorderTrunks(Origin, new Vector2(Width, Length), TrunkReach, ListTrunks);
            if (ListTrunks.Count == 0)
            {
                yield break;
            }
            Dictionary<Point, List<Vector2>> DicTrunks = new Dictionary<Point, List<Vector2>>();
            foreach (Vector2 Trunk in ListTrunks)
            {
                Point Cell = TrunkCell(Trunk);
                if (!DicTrunks.TryGetValue(Cell, out List<Vector2> ListCellTrunks))
                {
                    ListCellTrunks = new List<Vector2>();
                    DicTrunks.Add(Cell, ListCellTrunks);
                }
                ListCellTrunks.Add(Trunk);
            }
            const int Spacing = 340;
            const int TileSize = Spacing * 3;
            for (int Z = 0; Z < Length; Z += TileSize)
            {
                for (int X = 0; X < Width; X += TileSize)
                {
                    CoverTile Tile = new CoverTile();
                    Tile.Start = ListPlacements.Count;
                    for (int V = Z; V < Math.Min(Z + TileSize, Length); V += Spacing)
                    {
                        for (int U = X; U < Math.Min(X + TileSize, Width); U += Spacing)
                        {
                            int GroupSeed = Seed ^ (U * 397 + V * 7919);
                            Vector2 Center = new Vector2(U + Spacing * ForestScatter.Hash(GroupSeed, 3, 11), V + Spacing * ForestScatter.Hash(GroupSeed, 7, 19));
                            float Nearest = NearestTrunkSquared(DicTrunks, Center);
                            // Follow the stand out into the meadow, with fewer groups at its outer edge.
                            float Open = MathHelper.Clamp((MathF.Sqrt(Nearest) - 580f) / 620f, 0f, 1f);
                            if (Nearest < 80f * 80f || ForestScatter.Hash(GroupSeed, 11, 23) >= 0.78f * (1f - Open))
                            {
                                continue;
                            }
                            int Count = 2 + Convert.ToInt32(ForestScatter.Hash(GroupSeed, 13, 29) * 3f);
                            for (int P = 0; P < Count; P++)
                            {
                                float Bearing = ForestScatter.Hash(GroupSeed, P, 41) * MathHelper.TwoPi;
                                float Distance = ForestScatter.Hash(GroupSeed, P, 53) * 112f;
                                AddPlacement(Chunk, Center + new Vector2(MathF.Cos(Bearing), MathF.Sin(Bearing)) * Distance, GroupSeed, P);
                            }
                        }
                    }
                    for (int V = Z; V < Math.Min(Z + TileSize, Length); V += FloorSpacing)
                    {
                        for (int U = X; U < Math.Min(X + TileSize, Width); U += FloorSpacing)
                        {
                            AddFloorCell(Chunk, DicTrunks, new Vector2(U, V), Seed ^ (U * 1543 + V * 6151));
                        }
                    }
                    Tile.End = ListPlacements.Count;
                    if (Tile.End > Tile.Start)
                    {
                        Vector3 Min = new Vector3(float.MaxValue);
                        Vector3 Max = new Vector3(float.MinValue);
                        for (int P = Tile.Start; P < Tile.End; P++)
                        {
                            Placement Prop = ListPlacements[P];
                            Vector3 Extent = new Vector3(Prop.Radius);
                            Min = Vector3.Min(Min, Prop.Local.Translation - Extent);
                            Max = Vector3.Max(Max, Prop.Local.Translation + Extent);
                        }
                        Tile.Bounds = new BoundingBox(Min, Max);
                        ListTiles.Add(Tile);
                    }
                }
                yield return Z;
            }
        }

        public bool IsCurrent(MapInfo Chunk)
        {
            return ListSource == Chunk.Scatter && Ground == Chunk.Heights && Revision == Ground.SurfaceRevision && MeadowRevision == GetMeadowRevision();
        }

        // A map without a saved world has the common grass everywhere.
        private static int GetMeadowRevision()
        {
            if (WorldStream.Slot == null)
            {
                return 0;
            }

            return WorldStream.Slot.Meadows.Revision + GroundPictures.GetGrounds().Revision;
        }

        private static bool HasGrass(MapInfo Chunk, Vector2 Site)
        {
            if (WorldStream.Slot == null)
            {
                return true;
            }

            return WorldStream.Slot.Meadows.HasGrass(Chunk, WorldStream.Slot.ChunkSize, Site);
        }

        // Whether the paint is that of the bare ground of a coast, where nothing of a wood lies.
        private bool IsSand(Vector4 Surface)
        {
            return Ground.Land != null && Ground.Land.HasCoast && Surface.Y > 0.4f;
        }

        private static Point TrunkCell(Vector2 Position)
        {
            return new Point(Convert.ToInt32(MathF.Floor(Position.X / TrunkReach)), Convert.ToInt32(MathF.Floor(Position.Y / TrunkReach)));
        }

        private static float NearestTrunkSquared(Dictionary<Point, List<Vector2>> DicTrunks, Vector2 Center)
        {
            float Nearest = TrunkReach * TrunkReach;
            Point Cell = TrunkCell(Center);
            for (int Z = Cell.Y - 1; Z <= Cell.Y + 1; Z++)
            {
                for (int X = Cell.X - 1; X <= Cell.X + 1; X++)
                {
                    Vector2 Corner = new Vector2(X * TrunkReach, Z * TrunkReach);
                    Vector2 Closest = Vector2.Clamp(Center, Corner, Corner + new Vector2(TrunkReach));
                    if (Vector2.DistanceSquared(Center, Closest) >= Nearest || !DicTrunks.TryGetValue(new Point(X, Z), out List<Vector2> ListCellTrunks))
                    {
                        continue;
                    }
                    foreach (Vector2 NearbyTrunk in ListCellTrunks)
                    {
                        Nearest = Math.Min(Nearest, Vector2.DistanceSquared(Center, NearbyTrunk));
                    }
                }
            }
            return Nearest;
        }

        private void AddPlacement(MapInfo Chunk, Vector2 Site, int Seed, int Index)
        {
            if (!Ground.Sample(Site.X, Site.Y, out float Height, out float SlopeX, out float SlopeZ))
            {
                return;
            }
            bool Bush = ForestScatter.Hash(Seed, Index, 67) < 0.58f;
            if (!ForestCanopy.Grows(Chunk.Forest, Height, MathF.Sqrt(SlopeX * SlopeX + SlopeZ * SlopeZ)) || ForestScatter.OnWater(Chunk, Site.X, Site.Y))
            {
                return;
            }
            if (!HasGrass(Chunk, Site))
            {
                return;
            }
            Vector4 Surface = Ground.ReadBlend(Site.X, Site.Y);
            if (Bush && (Surface.W > 0.45f || Surface.Z > 0.65f || IsSand(Surface)))
            {
                return;
            }
            if (Ground.Excavation != null && Ground.Excavation.GetDensity(Ground, new Vector3(Site.X, Height, Site.Y)) > 0.1f)
            {
                return;
            }
            float Size = ForestScatter.Hash(Seed, Index, 79);
            float Scale;
            float HeightScale;
            float Radius;
            float Spread;
            if (Bush)
            {
                // The shrub is 1.57 model units tall, with its origin at the roots.
                Scale = (22f + Size * 32f) / 1.57f;
                HeightScale = Scale * (0.78f + Size * 0.16f);
                Radius = Scale * 2.1f + 3f;
                Spread = Scale * BushSpread;
                Height -= 1.5f;
            }
            else
            {
                // The stone is centred on its origin. Bury its underside in the slope.
                Scale = (10f + Size * 16f) / 0.11f;
                HeightScale = Scale * (0.66f + ForestScatter.Hash(Seed, Index, 89) * 0.22f);
                Radius = Scale * 0.13f;
                Spread = Scale * StoneSpread;
                Height += HeightScale * 0.018f;
            }
            if (ForestScatter.HitsBuilding(Chunk, Site.X, Site.Y, Spread))
            {
                return;
            }
            Placement Prop = new Placement();
            Prop.Bush = Bush;
            Prop.Radius = Radius;
            Prop.Local = Matrix.CreateScale(Scale, HeightScale, Scale) * Matrix.CreateRotationY(ForestScatter.Hash(Seed, Index, 83) * MathHelper.TwoPi);
            Prop.Local.Translation = new Vector3(Site.X, Height, Site.Y);
            ListPlacements.Add(Prop);
        }

        // One cell of the floor under the stand: a patch of ferns, a sapling clear of the trunks, a piece of deadwood, or bare ground,
        // under a few patches of dead leaves.
        private void AddFloorCell(MapInfo Chunk, Dictionary<Point, List<Vector2>> DicTrunks, Vector2 Corner, int CellSeed)
        {
            Vector2 Center = Corner + new Vector2(ForestScatter.Hash(CellSeed, 3, 11), ForestScatter.Hash(CellSeed, 7, 19)) * FloorSpacing;
            float Nearest = NearestTrunkSquared(DicTrunks, Center);
            if (Nearest >= FloorReach * FloorReach)
            {
                return;
            }

            int LitterCount = 3 + Convert.ToInt32(ForestScatter.Hash(CellSeed, 17, 31) * 2f);
            for (int L = 0; L < LitterCount; L++)
            {
                Vector2 Offset = new Vector2(ForestScatter.Hash(CellSeed, L, 71) - 0.5f, ForestScatter.Hash(CellSeed, L, 73) - 0.5f) * FloorSpacing;
                AddFloorPlacement(Chunk, Center + Offset, FloorLayers.Litter, CellSeed, L + 16);
            }

            float LayerDraw = ForestScatter.Hash(CellSeed, 11, 23);
            if (LayerDraw < 0.6f)
            {
                int Count = 3 + Convert.ToInt32(ForestScatter.Hash(CellSeed, 13, 29) * 4f);
                for (int F = 0; F < Count; F++)
                {
                    float Bearing = ForestScatter.Hash(CellSeed, F, 41) * MathHelper.TwoPi;
                    float Distance = ForestScatter.Hash(CellSeed, F, 53) * 70f;
                    AddFloorPlacement(Chunk, Center + new Vector2(MathF.Cos(Bearing), MathF.Sin(Bearing)) * Distance, FloorLayers.Fern, CellSeed, F);
                }
            }
            else if (LayerDraw < 0.74f)
            {
                if (Nearest >= 96f * 96f)
                {
                    AddFloorPlacement(Chunk, Center, FloorLayers.Sapling, CellSeed, 0);
                }
            }
            else if (LayerDraw < 0.8f)
            {
                AddFloorPlacement(Chunk, Center, FloorLayers.Deadwood, CellSeed, 0);
            }
        }

        // Deadwood lies along the slope under it, and stays off steep ground where its ends would float. Dead leaves lie on the ground.
        private void AddFloorPlacement(MapInfo Chunk, Vector2 Site, FloorLayers Layer, int Seed, int Index)
        {
            string[] ArrayPaths = GetLayerPaths(Layer);
            float Height;
            float SlopeX;
            float SlopeZ;
            if (ArrayPaths.Length == 0 || !Ground.Sample(Site.X, Site.Y, out Height, out SlopeX, out SlopeZ))
            {
                return;
            }

            float Slope = MathF.Sqrt(SlopeX * SlopeX + SlopeZ * SlopeZ);
            if (!ForestCanopy.Grows(Chunk.Forest, Height, Slope) || ForestScatter.OnWater(Chunk, Site.X, Site.Y))
            {
                return;
            }
            if (!HasGrass(Chunk, Site))
            {
                return;
            }

            Vector4 Surface = Ground.ReadBlend(Site.X, Site.Y);
            if (Surface.W > 0.45f || Surface.Z > 0.65f || IsSand(Surface) || (Layer == FloorLayers.Deadwood && Slope > 0.35f))
            {
                return;
            }

            if (Ground.Excavation != null && Ground.Excavation.GetDensity(Ground, new Vector3(Site.X, Height, Site.Y)) > 0.1f)
            {
                return;
            }

            float Scale = PracticeMath.UnitsPerMeter * (0.8f + ForestScatter.Hash(Seed, Index, 79) * 0.45f);
            float Yaw = ForestScatter.Hash(Seed, Index, 83) * MathHelper.TwoPi;
            Matrix Tilt = Matrix.Identity;
            float Radius = Scale;
            float Spread = Scale;
            float Sink = 1f;
            if (Layer == FloorLayers.Fern)
            {
                // The scanned ferns are young, under a meter: grown ones stand above the grass.
                Scale *= 1.25f;
                Radius = Scale;
                Spread = Scale * FernSpread;
            }
            else if (Layer == FloorLayers.Sapling)
            {
                Radius = Scale * 2.2f;
                Spread = Scale * SaplingSpread;
                Sink = 2f;
            }
            else if (Layer == FloorLayers.Deadwood)
            {
                // The model's X axis turns to (cos Yaw, -sin Yaw) on the ground; it rises as the ground does along it.
                float Rise = SlopeX * MathF.Cos(Yaw) - SlopeZ * MathF.Sin(Yaw);
                Tilt = Matrix.CreateRotationZ(MathF.Atan(Rise));
                Radius = Scale * 3f;
                Spread = Scale * DeadwoodSpread;
                Sink = Scale * 0.08f;
            }
            else if (Layer == FloorLayers.Litter)
            {
                // Grown a little, so few patches cover the ground, and turned to the ground's normal.
                Scale *= 1.5f;
                Vector3 GroundNormal = Vector3.Normalize(new Vector3(-SlopeX, 1f, -SlopeZ));
                if (GroundNormal.Y < 0.9999f)
                {
                    // Tilt comes before the yaw, so it undoes the yaw around the ground's turn.
                    Matrix GroundTurn = Matrix.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(Vector3.Up, GroundNormal)), MathF.Acos(GroundNormal.Y));
                    Tilt = Matrix.CreateRotationY(Yaw) * GroundTurn * Matrix.CreateRotationY(-Yaw);
                }
                Radius = Scale * 1.2f;
                Spread = Scale * LitterSpread;
                Sink = 0.5f;
            }

            if (ForestScatter.HitsBuilding(Chunk, Site.X, Site.Y, Spread))
            {
                return;
            }

            Placement Prop = new Placement();
            Prop.Radius = Radius;
            Prop.FloorLayer = Layer;
            Prop.FloorIndex = Math.Min(ArrayPaths.Length - 1, Convert.ToInt32(MathF.Floor(ForestScatter.Hash(Seed, Index, 61) * ArrayPaths.Length)));
            Prop.Local = Matrix.CreateScale(Scale) * Tilt * Matrix.CreateRotationY(Yaw);
            Prop.Local.Translation = new Vector3(Site.X, Height - Sink, Site.Y);
            ListPlacements.Add(Prop);
        }

        private static string[] GetFloorPaths(string LayerFolder)
        {
            string Folder = Path.Combine(WorldSlot.ModelsRoot(), "Forest Floor", LayerFolder);
            if (!Directory.Exists(Folder))
            {
                return new string[0];
            }

            string[] ArrayPaths = Directory.GetFiles(Folder, "*.glb");
            Array.Sort(ArrayPaths, StringComparer.OrdinalIgnoreCase);
            return ArrayPaths;
        }

        private static string[] GetLayerPaths(FloorLayers Layer)
        {
            switch (Layer)
            {
                case FloorLayers.Fern:
                    return ArrayFernPaths;

                case FloorLayers.Sapling:
                    return ArraySaplingPaths;

                case FloorLayers.Deadwood:
                    return ArrayDeadwoodPaths;

                case FloorLayers.Litter:
                    return ArrayLitterPaths;

                default:
                    return new string[0];
            }
        }

        private static LifeSimForestModel[] GetLayerModels(GraphicsDevice Device, FloorLayers Layer)
        {
            string[] ArrayPaths = GetLayerPaths(Layer);
            LifeSimForestModel[] ArrayModels = new LifeSimForestModel[ArrayPaths.Length];
            for (int M = 0; M < ArrayPaths.Length; M++)
            {
                ArrayModels[M] = ForestScatter.TreeModel(Device, ArrayPaths[M]);
            }
            return ArrayModels;
        }

        public static void Warm(GraphicsDevice Device)
        {
            ForestScatter.TreeModel(Device, BushPath);
            ForestScatter.TreeModel(Device, DistantBushPath);
            ForestScatter.TreeModel(Device, StonePath);
            GetLayerModels(Device, FloorLayers.Fern);
            GetLayerModels(Device, FloorLayers.Sapling);
            GetLayerModels(Device, FloorLayers.Deadwood);
            GetLayerModels(Device, FloorLayers.Litter);
        }

        public void QueueVisible(GraphicsDevice Device, ForestModelBatches Batches, Vector3 Shift, BoundingFrustum Sight, Vector3 Eye, float ProjectionScale, bool Translucent, float DetailAmount)
        {
            if (DetailAmount <= 0f)
            {
                return;
            }
            LifeSimForestModel Shrub = ForestScatter.TreeModel(Device, BushPath);
            LifeSimForestModel DistantShrub = ForestScatter.TreeModel(Device, DistantBushPath);
            LifeSimForestModel Stone = ForestScatter.TreeModel(Device, StonePath);
            LifeSimForestModel[] ArrayFerns = GetLayerModels(Device, FloorLayers.Fern);
            LifeSimForestModel[] ArraySaplings = GetLayerModels(Device, FloorLayers.Sapling);
            LifeSimForestModel[] ArrayDeadwood = GetLayerModels(Device, FloorLayers.Deadwood);
            LifeSimForestModel[] ArrayLitter = GetLayerModels(Device, FloorLayers.Litter);
            Matrix ViewProjection = Sight.Matrix;
            // The source shrub is 1.57 units tall. Switch when it covers at most 80 vertical pixels.
            float DetailScale = 1.57f * ProjectionScale / 80f;
            Vector3 LocalEye = Eye - Shift;
            // The props keep their full size up to the reach: scaling them in made saplings and bushes grow as the eye came closer.
            float Reach = 2000f + 2200f * PictureOptions.Reach;
            foreach (CoverTile Tile in ListTiles)
            {
                if (Vector3.DistanceSquared(LocalEye, Vector3.Clamp(LocalEye, Tile.Bounds.Min, Tile.Bounds.Max)) >= Reach * Reach)
                {
                    continue;
                }
                BoundingBox WorldBounds = new BoundingBox(Tile.Bounds.Min + Shift, Tile.Bounds.Max + Shift);
                if (Sight.Contains(WorldBounds) == ContainmentType.Disjoint)
                {
                    continue;
                }
                for (int P = Tile.Start; P < Tile.End; P++)
                {
                    Placement Prop = ListPlacements[P];
                    if (Translucent && !Prop.Bush && Prop.FloorLayer == FloorLayers.None)
                    {
                        continue;
                    }
                    float PropReach = Reach;
                    if (Prop.FloorLayer == FloorLayers.Fern)
                    {
                        PropReach = Reach * FernReachShare;
                    }
                    else if (Prop.FloorLayer == FloorLayers.Litter)
                    {
                        PropReach = Reach * LitterReachShare;
                    }
                    float DistanceSquared = Vector3.DistanceSquared(Prop.Local.Translation, LocalEye);
                    if (DistanceSquared >= PropReach * PropReach)
                    {
                        continue;
                    }
                    Vector3 Feet = Prop.Local.Translation + Shift;
                    if (Sight.Contains(new BoundingSphere(Feet, Prop.Radius)) == ContainmentType.Disjoint)
                    {
                        continue;
                    }
                    LifeSimForestModel Model = Stone;
                    if (Prop.FloorLayer == FloorLayers.Fern)
                    {
                        Model = ArrayFerns[Prop.FloorIndex];
                    }
                    else if (Prop.FloorLayer == FloorLayers.Sapling)
                    {
                        Model = ArraySaplings[Prop.FloorIndex];
                    }
                    else if (Prop.FloorLayer == FloorLayers.Deadwood)
                    {
                        Model = ArrayDeadwood[Prop.FloorIndex];
                    }
                    else if (Prop.FloorLayer == FloorLayers.Litter)
                    {
                        Model = ArrayLitter[Prop.FloorIndex];
                    }
                    else if (Prop.Bush)
                    {
                        Model = Shrub;
                        float ClipW = Feet.X * ViewProjection.M14 + Feet.Y * ViewProjection.M24 + Feet.Z * ViewProjection.M34 + ViewProjection.M44;
                        if (DistantShrub != null && ClipW >= Prop.Local.M22 * DetailScale)
                        {
                            if (!Translucent)
                            {
                                continue;
                            }
                            Model = DistantShrub;
                        }
                    }
                    if (Model != null)
                    {
                        Matrix World = Prop.Local;
                        World.Translation = Feet;
                        Batches.Add(Model, World);
                    }
                }
            }
        }
    }
}
