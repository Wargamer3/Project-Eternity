using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class ForestScatter
    {
        [ThreadStatic]
        static List<Structure> NearStructures;
        [ThreadStatic]
        static List<PieceGroup> NearGroups;

        // Height of Tree 1 after its node scale. Tree 2 is a little shorter and stays that way.
        const float GlbHeight = 1.70f;


        static int PlacedDetail = int.MinValue;

        static ForestScatter()
        {
        }


        public static void Fill(MapInfo Info)
        {
            Info.Scatter = new List<ScatterSpot>();
            if (Info == null || Info.Forest == null || !Info.Forest.HasTrees || Info.Heights == null)
            {
                return;
            }

            HeightField Field = Info.Heights;
            float Span = (Field.SamplesX - 1) * Field.Spacing;
            int Seed;
            if (Info.Forest.Seed == 0)
            {
                Seed = Info.ChunkX * 73856093 ^ Info.ChunkZ * 19349663;
            }
            else
            {
                Seed = Info.Forest.Seed;
            }
            float Step = 18f;
            if (Info.Forest.Density > 0.01f)
            {
                Step = 18f / Info.Forest.Density;
            }

            if (Step < 10f)
            {
                Step = 10f;
            }

            int Guard = 0;
            for (float Y = Step * 0.5f; Y < Span && Guard < 80; Y += Step)
            {
                for (float X = Step * 0.5f; X < Span && Guard < 80; X += Step)
                {
                    float JitterX = Hash(Seed, (int)X, (int)Y) * Step * 0.6f;
                    float JitterY = Hash(Seed, (int)Y, (int)X) * Step * 0.6f;
                    float LocalX = X + JitterX;
                    float LocalY = Y + JitterY;
                    float Height;
                    float SlopeX;
                    float SlopeY;
                    if (!Field.Sample(LocalX, LocalY, out Height, out SlopeX, out SlopeY))
                    {
                        continue;
                    }

                    float Slope = (float)Math.Sqrt(SlopeX * SlopeX + SlopeY * SlopeY);
                    if (Slope > Info.Forest.MaxSlope || Height < Info.Forest.MinHeight || Height > Info.Forest.MaxHeight || Height < Ocean.Level + 0.8f)
                    {
                        continue;
                    }

                    if (OnWater(Info, LocalX, LocalY) || NearBuilding(Info, LocalX, LocalY))
                    {
                        continue;
                    }

                    Vector4 Blend = Field.ReadBlend(LocalX, LocalY);
                    if (Blend.Z > 0.55f)
                    {
                        continue;
                    }

                    if (Blend.Y > 0.5f && Hash(Seed, (int)LocalY, (int)LocalX + 3) > 0.4f)
                    {
                        continue;
                    }

                    if (Blend.W <= 0.4f && Blend.Y > 0.45f && Height < 22f && !DesertPocket(Info))
                    {
                        continue;
                    }

                    string Kind = Species(Blend, Height, Seed, (int)LocalX, (int)LocalY);
                    if (Kind == "Cactus")
                    {
                        if (Height < Ocean.Level + 2.5f || Hash(Seed, (int)LocalX + 5, (int)LocalY + 13) > 0.16f || Crowded(Info.Scatter, LocalX, LocalY, 72f))
                        {
                            continue;
                        }
                    }
                    else if (Crowded(Info.Scatter, LocalX, LocalY, 104f))
                    {
                        continue;
                    }

                    string Model = Pick(Kind, Seed, (int)LocalX, (int)LocalY, Height);
                    if (string.IsNullOrEmpty(Model))
                    {
                        continue;
                    }

                    ScatterSpot Spot = new ScatterSpot();
                    Spot.Position = new Vector3(LocalX, LocalY, Height);
                    Spot.Model = Model;
                    bool Rock = Model.IndexOf("Rock", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool Low = Model.IndexOf("Bush", StringComparison.OrdinalIgnoreCase) >= 0 || Model.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0
                        || Model.IndexOf("Flower", StringComparison.OrdinalIgnoreCase) >= 0 || Model.IndexOf("Plant", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (Rock)
                    {
                        Spot.Meters = 1.5f;
                    }
                    else
                    {
                        Spot.Meters = 6f;
                    }
                    if (Rock)
                    {
                        Spot.Height = 48f;
                    }
                    else
 if (Low)
                        {
                            Spot.Height = 60f;
                        }
                        else
                        {
                            Spot.Height = 240f;
                        }
                    Info.Scatter.Add(Spot);
                    Guard++;
                }
            }

            Cover(Info, Field, Span, Seed);
        }

        static void Cover(MapInfo Info, HeightField Field, float Span, int Seed)
        {
            int Guard = 0;
            float Step = 10f;
            for (float Y = Step * 0.5f; Y < Span && Guard < 100; Y += Step)
            {
                for (float X = Step * 0.5f; X < Span && Guard < 100; X += Step)
                {
                    if (Hash(Seed, (int)X + 17, (int)Y + 29) > 0.3f)
                    {
                        continue;
                    }

                    float JitterX = Hash(Seed, (int)X + 2, (int)Y + 8) * Step * 0.7f;
                    float JitterY = Hash(Seed, (int)Y + 5, (int)X + 11) * Step * 0.7f;
                    float LocalX = X + JitterX;
                    float LocalY = Y + JitterY;
                    float Height;
                    float SlopeX;
                    float SlopeY;
                    if (!Field.Sample(LocalX, LocalY, out Height, out SlopeX, out SlopeY))
                    {
                        continue;
                    }

                    float Slope = (float)Math.Sqrt(SlopeX * SlopeX + SlopeY * SlopeY);
                    if (Slope > Info.Forest.MaxSlope || Height < Info.Forest.MinHeight || Height > Info.Forest.MaxHeight || Height < Ocean.Level + 0.8f)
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
                    Info.Scatter.Add(Spot);
                    Guard++;
                }
            }
        }

        public static void Collect(MapInfo Info, List<BoxVolume> Solids)
        {
            if (Info == null || Info.Scatter == null || Solids == null)
            {
                return;
            }

            for (int S = 0; S < Info.Scatter.Count; S++)
            {
                BoxVolume Trunk;
                if (TrunkOf(Info.Scatter[S], out Trunk))
                {
                    Solids.Add(Trunk);
                }
            }
        }

        public static bool Hits(MapInfo Info, Vector3 From, Vector3 To)
        {
            if (Info == null || Info.Scatter == null)
            {
                return false;
            }

            for (int S = 0; S < Info.Scatter.Count; S++)
            {
                BoxVolume Trunk;
                if (TrunkOf(Info.Scatter[S], out Trunk) && Trunk.Hits(From, To))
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

        static bool IsLow(string Model)
        {
            if (string.IsNullOrEmpty(Model))
            {
                return false;
            }

            return Model.IndexOf("Bush", StringComparison.OrdinalIgnoreCase) >= 0 || Model.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0
                || Model.IndexOf("Flower", StringComparison.OrdinalIgnoreCase) >= 0 || Model.IndexOf("Plant", StringComparison.OrdinalIgnoreCase) >= 0;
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

        // How far the ground contact around a trunk reaches. Bushes and grass return 0.
        // How much rain still reaches the ground. 1 in the open, lower under a crown, never a solid roof.
        public static float Shade(float WorldX, float WorldZ)
        {
            float Open = 1f;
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

                for (int S = 0; S < Info.Scatter.Count; S++)
                {
                    ScatterSpot Spot = Info.Scatter[S];
                    if (Spot.Height < 140f)
                    {
                        continue;
                    }

                    float DX = Spot.Position.X - LocalX;
                    float DY = Spot.Position.Y - LocalY;
                    float Radius = Spot.Height * 0.42f;
                    float Reach = Radius * Radius;
                    float Dist2 = DX * DX + DY * DY;
                    if (Dist2 >= Reach)
                    {
                        continue;
                    }

                    float Dist = (float)Math.Sqrt(Dist2) / Radius;
                    float Leaf = (1f - Dist) * (1f - Dist) * 0.62f;
                    Open *= 1f - Leaf;
                    if (Open < 0.22f)
                    {
                        return 0.22f;
                    }
                }
            }

            return Open;
        }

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
            MatchDetail();
            if (Device == null || Info == null || Info.Scatter == null || Info.Scatter.Count == 0)
            {
                return;
            }

            Vector3 Shift = ChunkOrigin.Near(Info);
            PrepareWind(Device);
            LifeSimRenderResources.Get(Device).ForestBatches.Reset();
            DrawPlaced(Device, Info, View, Projection, Shift, Leaves);
            LifeSimRenderResources.Get(Device).ForestBatches.Draw(View, Projection, Leaves);
            LifeSimRenderResources.Get(Device).Forest.Draw(Device, Info, View, Projection, Leaves);
        }

        public static void Draw(GraphicsDevice Device, IList<MapInfo> Maps, Matrix View, Matrix Projection, bool Leaves)
        {
            MatchDetail();
            if (Device == null || Maps == null || Maps.Count == 0)
            {
                return;
            }

            PrepareWind(Device);
            LifeSimRenderResources.Get(Device).ForestBatches.Reset();
            for (int M = 0; M < Maps.Count; M++)
            {
                MapInfo Info = Maps[M];
                if (Info == null || Info.Scatter == null || Info.Scatter.Count == 0)
                {
                    continue;
                }
                DrawPlaced(Device, Info, View, Projection, ChunkOrigin.Near(Info), Leaves);
            }
            LifeSimRenderResources.Get(Device).ForestBatches.Draw(View, Projection, Leaves);
            LifeSimRenderResources.Get(Device).Forest.Draw(Device, Maps, View, Projection, Leaves);
        }

        static void DrawPlaced(GraphicsDevice Device, MapInfo Info, Matrix View, Matrix Projection, Vector3 Shift, bool Translucent)
        {
            for (int S = 0; S < Info.Scatter.Count; S++)
            {
                ScatterSpot Spot = Info.Scatter[S];
                if (Spot.Meters <= 0.01f || IsGrass(Spot.Model))
                {
                    continue;
                }

                Vector3 Feet = new Vector3(Spot.Position.X + Shift.X, Spot.Position.Z + Shift.Y, Spot.Position.Y + Shift.Z);
                Matrix World = Place(Spot, Feet);
                if (IsGlb(Spot.Model))
                {
                    LifeSimForestModel Model = LoadGlb(Device, Spot.Model);
                    if (Model == null || LifeSimRenderResources.Get(Model.GraphicsDevice).Forest.Takes(Model))
                    {
                        continue;
                    }

                    LifeSimRenderResources.Get(Model.GraphicsDevice).ForestBatches.Add(Model, World);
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
            MatchDetail();
            if (Depth == null || Maps == null || Radius <= 0f)
            {
                return;
            }

            float Limit = Radius * Radius;
            PrepareWind(Depth.GraphicsDevice);
            LifeSimRenderResources.Get(Depth.GraphicsDevice).ForestBatches.Reset();
            for (int M = 0; M < Maps.Count; M++)
            {
                MapInfo Info = Maps[M];
                if (Info == null || Info.Scatter == null)
                {
                    continue;
                }

                Vector3 Shift = ChunkOrigin.Near(Info);
                for (int S = 0; S < Info.Scatter.Count; S++)
                {
                    ScatterSpot Spot = Info.Scatter[S];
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

                    Matrix World = Place(Spot, Feet);
                    if (IsGlb(Spot.Model))
                    {
                        LifeSimForestModel Model = LoadGlb(Depth.GraphicsDevice, Spot.Model);
                        if (Model != null && !LifeSimRenderResources.Get(Depth.GraphicsDevice).Forest.TakesDepth(Model, Depth))
                        {
                            LifeSimRenderResources.Get(Model.GraphicsDevice).ForestBatches.Add(Model, World);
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

        static bool DesertPocket(MapInfo Info)
        {
            int RegionX;
            if (Info.ChunkX >= 0)
            {
                RegionX = Info.ChunkX / 3;
            }
            else
            {
                RegionX = -((-Info.ChunkX + 2) / 3);
            }
            int RegionZ;
            if (Info.ChunkZ >= 0)
            {
                RegionZ = Info.ChunkZ / 3;
            }
            else
            {
                RegionZ = -((-Info.ChunkZ + 2) / 3);
            }
            int Salt;
            if (Info.Forest.Seed == 0)
            {
                Salt = 1;
            }
            else
            {
                Salt = Info.Forest.Seed;
            }
            return Hash(Salt, RegionX + 29, RegionZ + 47) < 0.12f;
        }

        static bool NearBuilding(MapInfo Info, float X, float Y)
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

        static bool HitsBuilding(MapInfo Info, float X, float Y)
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
                foreach (BuildingItem Box in ActiveGroup.Buildings)
                {
                    if (Box == null)
                    {
                        continue;
                    }

                    float Reach = 48f;
                    if (!string.IsNullOrEmpty(Box.Model) && Box.Model.IndexOf("Medieval Village Pack", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (Box.Model.IndexOf("Props", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            Reach = 40f;
                        }
                        else
                        {
                            Reach = 150f;
                        }
                    }

                    float DX = Box.Position.X + ActiveGroup.Shift.X - X;
                    float DY = Box.Position.Y + ActiveGroup.Shift.Y - Y;
                    if (DX * DX + DY * DY < Reach * Reach)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        static bool Crowded(List<ScatterSpot> Spots, float X, float Y, float Gap)
        {
            if (Spots == null)
            {
                return false;
            }

            float Limit = Gap * Gap;
            for (int S = 0; S < Spots.Count; S++)
            {
                float DX = Spots[S].Position.X - X;
                float DY = Spots[S].Position.Y - Y;
                if (DX * DX + DY * DY < Limit)
                {
                    return true;
                }
            }

            return false;
        }

        static bool OnWater(MapInfo Info, float X, float Y)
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

        public static void MatchDetail()
        {
            int Want;
            if (PictureOptions.Trees <= 0)
            {
                Want = 0;
            }
            else
            {
                Want = 1;
            }
            if (PlacedDetail == Want)
            {
                return;
            }

            PlacedDetail = Want;
            List<MapInfo> ListMaps = ChunkCross.Maps;
            if (ListMaps == null)
            {
                return;
            }

            for (int M = 0; M < ListMaps.Count; M++)
            {
                MapInfo Info = ListMaps[M];
                if (Info != null && Info.BodyReady && Info.Heights != null)
                {
                    Fill(Info);
                }
            }
        }

        static string Pick(string SetName, int Seed, int X, int Y, float Height)
        {
            if (PictureOptions.Trees <= 0)
            {
                return LowTree(SetName, Seed, X, Y);
            }

            int Which;
            if (Hash(Seed, X, Y) < 0.5f)
            {
                Which = 1;
            }
            else
            {
                Which = 2;
            }
            return Path.Combine(WorldSlot.ModelsRoot(), "Trees 2", "Tree " + Which.ToString() + ".glb");
        }

        static string LowTree(string SetName, int Seed, int X, int Y)
        {
            int Variant = 1 + (int)(Hash(Seed, X, Y) * 5f);
            if (Variant > 5)
            {
                Variant = 5;
            }

            string Name = SetName;
            float Roll = Hash(Seed, Y, X);
            if (Roll > 0.82f && SetName.IndexOf("Snow", StringComparison.OrdinalIgnoreCase) < 0 && SetName.IndexOf("Cactus", StringComparison.OrdinalIgnoreCase) < 0
                && SetName.IndexOf("Palm", StringComparison.OrdinalIgnoreCase) < 0)
            {
                Name = SetName + "_Autumn";
            }
            else if (Roll < 0.08f && SetName.IndexOf("Dead", StringComparison.OrdinalIgnoreCase) < 0 && SetName.IndexOf("Cactus", StringComparison.OrdinalIgnoreCase) < 0)
            {
                Name = SetName + "_Dead";
            }

            if (Name.StartsWith("Palm", StringComparison.OrdinalIgnoreCase) && Variant > 4)
            {
                Variant = 4;
            }

            string FileName = Name + "_" + Variant.ToString() + ".fbx";
            string Full = Path.Combine(WorldSlot.ModelsRoot(), "Trees", FileName);
            if (!File.Exists(Full))
            {
                Full = Path.Combine(WorldSlot.ModelsRoot(), "Trees", SetName + "_" + Variant.ToString() + ".fbx");
            }

            return Full;
        }

        public static void Warm(GraphicsDevice Device)
        {
            PrepareWind(Device);
            if (PictureOptions.Trees > 0 && LifeSimRenderResources.Get(Device).GetForestEffect() != null)
            {
                for (int T = 1; T <= 2; T++)
                {
                    string TreePath = Path.Combine(WorldSlot.ModelsRoot(), "Trees 2", "Tree " + T.ToString() + ".glb");
                    LifeSimForestModel Model = LoadGlb(Device, TreePath);
                    if (Model != null)
                    {
                        Model.PrepareForestImpostors(LifeSimRenderResources.Get(Device).GetForestEffect());
                    }
                }
            }
        }

        static void PrepareWind(GraphicsDevice Device)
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
        }

        static bool IsGlb(string PathName)
        {
            return PathName != null && PathName.EndsWith(".glb", StringComparison.OrdinalIgnoreCase);
        }

        static Matrix Place(ScatterSpot Spot, Vector3 Feet)
        {
            if (IsGlb(Spot.Model))
            {
                float Scale = Spot.Height / GlbHeight;
                return Matrix.CreateScale(Scale) * Matrix.CreateTranslation(Feet);
            }

            float FbxScale = Spot.Height / Spot.Meters;
            return Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateScale(FbxScale) * Matrix.CreateTranslation(Feet);
        }

        static LifeSimForestModel LoadGlb(GraphicsDevice Device, string PathName)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            if (string.IsNullOrEmpty(PathName) || !File.Exists(PathName))
            {
                return null;
            }

            LifeSimForestModel Model;
            if (Resources.DicForestModel.TryGetValue(PathName, out Model))
            {
                return Model;
            }

            Model = new LifeSimForestModel(Device, LifeSimRenderResources.Get(Device).Content, PathName, Resources.GetForestEffect());
            Resources.DicForestModel.Add(PathName, Model);
            return Model;
        }

        static FbxModel Load(GraphicsDevice Device, string PathName)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            if (string.IsNullOrEmpty(PathName) || !File.Exists(PathName))
            {
                return null;
            }

            FbxModel Model;
            if (Resources.DicForestFbxModel.TryGetValue(PathName, out Model))
            {
                Model.Light = LifeSimModelLighting.FbxWorld;
                return Model;
            }

            Model = new FbxModel(Device, LifeSimRenderResources.Get(Device).Content, PathName);
            Resources.DicForestFbxModel.Add(PathName, Model);
            Model.Light = LifeSimModelLighting.FbxWorld;
            return Model;
        }

        static float Hash(int Seed, int X, int Y)
        {
            int N = Seed * 374761393 + X * 668265263 + Y * 2146121005;
            N = (N ^ (N >> 13)) * 1274126177;
            return ((N ^ (N >> 16)) & 255) / 255f;
        }
    }

}
