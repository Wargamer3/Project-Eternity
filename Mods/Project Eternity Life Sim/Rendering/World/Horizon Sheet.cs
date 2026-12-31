using System.Collections.Generic;
using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class HorizonSheet
    {
        // Each sample keeps the ground's height, its paint, and the level of the water over it, so the far ground shows the lakes and
        // rivers of the chunks past the loaded ones.
        // Finer grounds held no strips.
        const int StriplessFormat = 5;
        const int Format = 6;
        // Where no water covers a sample, its water level sits this far under the ground. The far water's shore then falls between a wet
        // sample and a dry one.
        public const float DryDepth = 8f;
        // The most samples along a side. The generators' grids stay within it, so the sheet keeps their spacing.
        const int MaximumSamples = 4097;

        // The ground of the whole map, which this sheet holds the samples of.
        public static readonly FarGround MapGround = new FarGround();
        // The parts of the map with a finer ground than its samples, and how close the eye comes before they are drawn.
        static readonly List<FinerGround> ListFinerGround = new List<FinerGround>();
        // Those of them that the last view drew.
        static readonly List<FinerGround> ListShownFinerGround = new List<FinerGround>();
        const float FinerReach = 24000f;
        static WorldSlot LoadedSlot;
        static float[] Samples;
        static Color[] ArrayGroundPaint;
        static float[] ArrayWaterLevel;
        // The number of the look of the water over each sample.
        static byte[] ArrayWaterLook;
        static int CountX;
        static int CountZ;
        static float OriginX;
        static float OriginZ;
        static float StepX;
        static float StepZ;
        static VertexBuffer ReflectionVertices;
        static IndexBuffer ReflectionIndices;
        static int ReflectionTriangles;
        // The mirrored ground has at most this many points each way.
        const int ReflectionPoints = 129;
        // Spread over a wide world, the points would make hills wider than its lakes, and mirror them in the water. Past this distance between
        // two points, the mirrored ground covers only the surroundings of the eye, at the sheet's own spacing.
        const float WidestReflectionStep = 1024f;
        // The middle of the mirrored ground, in the space of the world.
        static Vector2 ReflectionCenter;
        public static float ReflectionFar
        {
            get
            {
                if (Ready)
                {
                    return Math.Max(20000f, Math.Max(StepX * (CountX - 1), StepZ * (CountZ - 1)) * 2f);
                }
                else
                {
                    return 10000f;
                }
            }
        }
        // The ground's own grid spacing, which sheets drawn over the far ground follow.
        public static float SampleSpacing
        {
            get
            {
                return Math.Min(StepX, StepZ);
            }
        }
        static bool SavePending;

        public static bool Ready { get; private set; }
        // The projection the horizon drew with this frame, from 4 units to its far plane.
        public static Matrix GroundProjection { get; private set; }

        static HorizonSheet()
        {
            Samples = Array.Empty<float>();
        }


        // How many samples cover Span at Spacing, the spacing of the ground's own grid.
        public static int Cells(float Span, float Spacing)
        {
            int Count = Convert.ToInt32(Math.Round(Span / Spacing)) + 1;
            return Math.Clamp(Count, 2, MaximumSamples);
        }

        public static float[] Downsample(float[,] Grid, int Size, float Origin, float Spacing, float Span, out int Count, out float Step)
        {
            Count = Cells(Span, Spacing);
            if (Count > 1)
            {
                Step = Span / (Count - 1);
            }
            else
            {
                Step = Span;
            }
            float[] ArrayDown = new float[Count * Count];
            if (Grid == null || Size < 2 || Spacing <= 0.01f)
            {
                return ArrayDown;
            }

            for (int Z = 0; Z < Count; Z++)
            {
                float WorldZ = Origin + Z * Step;
                for (int X = 0; X < Count; X++)
                {
                    ArrayDown[Z * Count + X] = Bilinear(Grid, Size, Origin, Spacing, Origin + X * Step, WorldZ);
                }
            }

            return ArrayDown;
        }

        public static void Load(WorldSlot Slot)
        {
            LoadedSlot = Slot;
            SavePending = false;
            Ready = false;
            Release();
            foreach (FinerGround LastGround in ListFinerGround)
            {
                LastGround.Release();
            }

            ListFinerGround.Clear();
            if (Slot == null || string.IsNullOrEmpty(Slot.Folder))
            {
                return;
            }

            string SavedPath = Slot.GetReadPath(Slot.HorizonPath);
            if (File.Exists(SavedPath))
            {
                Read(SavedPath);
            }
            if (!Ready && BuildFromChunks(Slot))
            {
                Read(Slot.HorizonPath);
            }
        }

        public static void Draw(GraphicsDevice Device, Camera3D Camera, WorldClock Clock, NavMapGameManager World, PlayerCharacter Who)
        {
            Draw(Device, Camera, Clock, World, Who, null, null);
        }

        internal static void Draw(GraphicsDevice Device, Camera3D Camera, WorldClock Clock, NavMapGameManager World, PlayerCharacter Who,
            HashSet<Structure> Detailed, SceneVisibility Visibility)
        {
            if (!LandscapeView.HasHorizon() || Device == null || Camera == null)
            {
                return;
            }

            FarGround SeenGround = LandscapeView.GetFarGround();
            float Span = SeenGround.GetSpan();
            float Near = 800f;
            float Far = Math.Max(20000f, Span * 2f);
            float Scale = Far * 0.92f / 8000f;
            LifeSimPassTimings PassTimings = LifeSimRenderResources.Get(Device).PassTimings;
            PassTimings.BeginPass(LifeSimPassTimings.Passes.HorizonSky);
            SkyDraw.Draw(Device, Camera, Clock, World, Near, Far, Scale);
            // The sky writes its depth with its own projection, from Near. The far ground and the sea use a projection from 4 units, whose
            // depth would put them behind the sky past about a hundred units, so the sky's depth is dropped.
            Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            PassTimings.EndPass();
            Viewport Pane = Device.Viewport;
            float Aspect;
            if (Pane.Height > 0)
            {
                Aspect = Pane.Width / (float)Pane.Height;
            }
            else
            {
                Aspect = 1.6f;
            }
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 4f, Far);
            GroundProjection = Projection;
            Vector3 Origin = new Vector3(-(float)WorldAnchor.X, 0f, -(float)WorldAnchor.Z);
            SkyDraw.FarFogSpan = Math.Max(24000f, Span * 0.35f);
            float Haze = SkyDraw.FogSpan;
            // In a closed cave, the rock hides the far ground and the forests' roofs.
            if (!UndergroundView.IsEnclosed)
            {
                PassTimings.BeginPass(LifeSimPassTimings.Passes.HorizonGround);
                if (SeenGround == MapGround)
                {
                    DrawMapGround(Device, Camera.View, Projection, Origin, Haze);
                }
                else
                {
                    SeenGround.Draw(Device, Camera.View, Projection, Origin, SkyDraw.FogStart, Haze, SkyDraw.FogColor);
                }

                PassTimings.EndPass();
                PassTimings.BeginPass(LifeSimPassTimings.Passes.Roofs);
                if (ForestCanopy.GetRoofRange().Y > ForestCanopy.SceneDepth)
                {
                    ForestDraw Forest = LifeSimRenderResources.Get(Device).Forest;
                    Forest.DrawHorizon(Device, Camera.View, Projection, false);
                    Forest.DrawHorizon(Device, Camera.View, Projection, true);
                }

                ForestCanopy.Draw(Device, Camera.View, Projection, Origin, SkyDraw.FogStart, Haze, SkyDraw.FogColor);
                PassTimings.EndPass();
            }
            PassTimings.BeginPass(LifeSimPassTimings.Passes.Roads);
            RoadRibbon.Draw(Device, Camera.View, Projection, Origin, SkyDraw.FogStart, Haze, SkyDraw.FogColor);
            PassTimings.EndPass();
            PassTimings.BeginPass(LifeSimPassTimings.Passes.RideGuide);
            RideGuide.Draw(Device, Camera.View, Projection, Origin, SkyDraw.FogStart, Haze, SkyDraw.FogColor, Who);
            PassTimings.EndPass();
            PassTimings.BeginPass(LifeSimPassTimings.Passes.Towns);
            TownMass.Draw(Device, Camera.View, Projection, Origin, SkyDraw.FogStart, Haze, SkyDraw.FogColor, Detailed, Visibility);
            PassTimings.EndPass();
            PassTimings.BeginPass(LifeSimPassTimings.Passes.Ocean);
            Ocean.HazeSpan = Haze;
            Ocean.DrawHorizon(Device, Camera.View, Projection, Far * 0.92f);
            PassTimings.EndPass();
            TownMass.DrawMovingWater(Device, Camera.View, Projection, SkyDraw.FogStart, Haze, SkyDraw.FogColor);
            LandscapeView.DrawClouds(Device, Camera.View, Projection);
        }

        // Draws the map's ground, with each finer ground near the eye in its place.
        static void DrawMapGround(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float Haze)
        {
            Vector3 Eye = Matrix.Invert(View).Translation - Origin;
            ListShownFinerGround.Clear();
            MapGround.ClearLeftOut();
            foreach (FinerGround Finer in ListFinerGround)
            {
                if (Finer.GetDistance(new Vector2(Eye.X, Eye.Z)) < FinerReach && MapGround.LeaveOut(Finer.GetCorner(), Finer.GetOppositeCorner()))
                {
                    ListShownFinerGround.Add(Finer);
                }
            }

            MapGround.Draw(Device, View, Projection, Origin, SkyDraw.FogStart, Haze, SkyDraw.FogColor);
            foreach (FinerGround Shown in ListShownFinerGround)
            {
                Shown.Draw(Device, View, Projection, Origin, SkyDraw.FogStart, Haze, SkyDraw.FogColor);
            }
        }

        // Puts the map's ground under some chunks back in the scene's depth, without color, after the scene clears the horizon's depth. Its banks and
        // hills then hide what the scene draws behind them.
        internal static void DrawGroundDepth(GraphicsDevice Device, Matrix View, Matrix Projection, List<Point> ListChunk)
        {
            if (ListChunk.Count == 0 || !Ready || LandscapeView.Landscape != null || UndergroundView.IsEnclosed)
            {
                return;
            }

            Vector3 Origin = new Vector3(-(float)WorldAnchor.X, 0f, -(float)WorldAnchor.Z);
            List<Point> ListMapChunk = new List<Point>(ListChunk);
            foreach (FinerGround Shown in ListShownFinerGround)
            {
                List<Point> ListFinerChunk = new List<Point>();
                foreach (Point Chunk in ListChunk)
                {
                    if (Shown.Chunks.Contains(Chunk))
                    {
                        ListFinerChunk.Add(Chunk);
                        ListMapChunk.Remove(Chunk);
                    }
                }

                if (ListFinerChunk.Count > 0)
                {
                    Shown.DrawDepth(Device, View, Projection, Origin, ListFinerChunk);
                }
            }

            MapGround.ClearDepthParts();
            foreach (Point Chunk in ListMapChunk)
            {
                Vector2 Corner = new Vector2(Chunk.X * LoadedSlot.ChunkSize, Chunk.Y * LoadedSlot.ChunkSize);
                MapGround.AddDepthPart(Corner, Corner + new Vector2(LoadedSlot.ChunkSize));
            }

            MapGround.DrawDepth(Device, View, Projection, Origin);
        }

        public static int DrawReflection(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            // Only the map has lakes and rivers.
            if (!Ready || LandscapeView.Landscape != null)
            {
                return 0;
            }
            Vector3 MirroredEye = Matrix.Invert(View).Translation;
            Vector2 GroundEye = new Vector2(MirroredEye.X + Convert.ToSingle(WorldAnchor.X), MirroredEye.Z + Convert.ToSingle(WorldAnchor.Z));
            if (IsReflectionLocal() && Vector2.Distance(GroundEye, ReflectionCenter) > StepX * ReflectionPoints / 8f)
            {
                ReleaseReflection();
                ReflectionCenter = GroundEye;
            }

            WarmReflection(Device);
            HeightDraw.DrawSheet(Device, ReflectionVertices, ReflectionIndices, ReflectionTriangles, View, Projection, new Vector3(-(float)WorldAnchor.X, 0, -(float)WorldAnchor.Z), SkyDraw.FogStart, SkyDraw.FogSpan, SkyDraw.FogColor, Vector3.One, true);
            return ReflectionTriangles;
        }

        static bool IsReflectionLocal()
        {
            return Math.Max(StepX * (CountX - 1), StepZ * (CountZ - 1)) / (ReflectionPoints - 1) > WidestReflectionStep;
        }

        internal static void WarmReflection(GraphicsDevice Device)
        {
            if (!Ready)
            {
                return;
            }
        
            if (ReflectionVertices == null || ReflectionVertices.GraphicsDevice != Device)
            {
                if (ReflectionVertices != null)
                {
                    ReflectionVertices.Dispose();
                }
                if (ReflectionIndices != null)
                {
                    ReflectionIndices.Dispose();
                }
                int XCount = Math.Min(ReflectionPoints, CountX), ZCount = Math.Min(ReflectionPoints, CountZ);
                float XStep = StepX * (CountX - 1) / (XCount - 1);
                float ZStep = StepZ * (CountZ - 1) / (ZCount - 1);
                float FirstX = OriginX;
                float FirstZ = OriginZ;
                if (IsReflectionLocal())
                {
                    XStep = StepX;
                    ZStep = StepZ;
                    FirstX += Math.Clamp(Convert.ToInt32((ReflectionCenter.X - OriginX) / StepX) - XCount / 2, 0, CountX - XCount) * StepX;
                    FirstZ += Math.Clamp(Convert.ToInt32((ReflectionCenter.Y - OriginZ) / StepZ) - ZCount / 2, 0, CountZ - ZCount) * StepZ;
                }

                HeightVertex[] ArrayPoints = new HeightVertex[XCount * ZCount];
                for (int Z = 0; Z < ZCount; Z++)
                {
                    for (int X = 0; X < XCount; X++)
                    {
                        float AtX = FirstX + X * XStep, AtZ = FirstZ + Z * ZStep;
                        HeightAt(AtX, AtZ, out float Height);
                        HeightAt(Math.Max(OriginX, AtX - XStep), AtZ, out float Left);
                        HeightAt(Math.Min(OriginX + StepX * (CountX - 1), AtX + XStep), AtZ, out float Right);
                        HeightAt(AtX, Math.Max(OriginZ, AtZ - ZStep), out float Down);
                        HeightAt(AtX, Math.Min(OriginZ + StepZ * (CountZ - 1), AtZ + ZStep), out float Up);
                        Vector3 Normal = Vector3.Normalize(new Vector3((Left - Right) / Math.Max(XStep * 2, 1), 1, (Down - Up) / Math.Max(ZStep * 2, 1)));

                        ArrayPoints[Z * XCount + X] = new HeightVertex(new Vector3(AtX, Height, AtZ), Normal, PaintAt(AtX, AtZ));
                    }
                }
        
                int[] ArrayFaces = new int[(XCount - 1) * (ZCount - 1) * 6];
                int Index = 0;
                for (int Z = 0; Z < ZCount - 1; Z++)
                {
                    for (int X = 0; X < XCount - 1; X++)
                    {
                        int A = Z * XCount + X;
                        ArrayFaces[Index++] = A;
                        ArrayFaces[Index++] = A + XCount;
                        ArrayFaces[Index++] = A + 1;
                        ArrayFaces[Index++] = A + 1;
                        ArrayFaces[Index++] = A + XCount;
                        ArrayFaces[Index++] = A + XCount + 1;
                    }
                }
        
                ReflectionVertices = new VertexBuffer(Device, HeightVertex.Declaration, ArrayPoints.Length, BufferUsage.WriteOnly);
                ReflectionIndices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayFaces.Length, BufferUsage.WriteOnly);
                ReflectionVertices.SetData(ArrayPoints);
                ReflectionIndices.SetData(ArrayFaces);
                ReflectionTriangles = ArrayFaces.Length / 3;
            }
        
        }

        static void Read(string PathName)
        {
            using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    if (Stream.Length < 32)
                    {
                        return;
                    }
                    byte[] ArrayMagic = BR.ReadBytes(4);
                    if (ArrayMagic.Length < 4 || ArrayMagic[0] != (byte)'L' || ArrayMagic[1] != (byte)'S' || ArrayMagic[2] != (byte)'H' || ArrayMagic[3] != (byte)'1')
                    {
                        return;
                    }
        
        
                    int Version = BR.ReadInt32();
                    if (Version != Format && Version != StriplessFormat)
                    {
                        return;
                    }
        
        
                    int Wide = BR.ReadInt32();
                    int Deep = BR.ReadInt32();
                    float AtX = BR.ReadSingle();
                    float AtZ = BR.ReadSingle();
                    float Across = BR.ReadSingle();
                    float Along = BR.ReadSingle();
                    if (Wide < 2 || Deep < 2 || Wide > MaximumSamples || Deep > MaximumSamples)
                    {
                        return;
                    }
        
        
                    int Count = Wide * Deep;
                    if (Stream.Length - Stream.Position < 13L * Count + 4L)
                    {
                        return;
                    }
                    float[] ArrayDown = new float[Count];
                    for (int D = 0; D < Count; D++)
                    {
                        ArrayDown[D] = BR.ReadSingle();
                    }
        
        
                    Color[] ArrayPaint = new Color[Count];
                    for (int P = 0; P < Count; P++)
                    {
                        ArrayPaint[P].PackedValue = BR.ReadUInt32();
                    }

                    float[] ArrayWater = new float[Count];
                    for (int W = 0; W < Count; W++)
                    {
                        ArrayWater[W] = BR.ReadSingle();
                    }

                    byte[] ArrayLook = BR.ReadBytes(Count);
                    Hold(Wide, Deep, AtX, AtZ, Across, Along, ArrayDown, ArrayPaint, ArrayWater, ArrayLook);
                    int FinerCount = BR.ReadInt32();
                    for (int F = 0; F < FinerCount; F++)
                    {
                        ListFinerGround.Add(new FinerGround(BR, LoadedSlot.ChunkSize, Version == Format));
                    }
                }
            }
        }

        static bool BuildFromChunks(WorldSlot Slot)
        {
            if (Slot.ChunkSize < 1f || Slot.ChunkMaxX < Slot.ChunkMinX || Slot.ChunkMaxZ < Slot.ChunkMinZ)
            {
                return false;
            }

            float AtX = Slot.ChunkMinX * Slot.ChunkSize;
            float AtZ = Slot.ChunkMinZ * Slot.ChunkSize;
            float SpanX = (Slot.ChunkMaxX - Slot.ChunkMinX + 1) * Slot.ChunkSize;
            float SpanZ = (Slot.ChunkMaxZ - Slot.ChunkMinZ + 1) * Slot.ChunkSize;
            int Wide = Cells(SpanX, Slot.Spacing);
            int Deep = Cells(SpanZ, Slot.Spacing);
            float Across = SpanX / (Wide - 1);
            float Along = SpanZ / (Deep - 1);
            float[] ArrayDown = new float[Wide * Deep];
            if (!Slot.HasChunkFiles())
            {
                return false;
            }

            MapInfo Chunk = new MapInfo(new MapContainer("Horizon", null), null, null);
            Color[] ArrayPaint = new Color[ArrayDown.Length];
            float[] ArrayWater = new float[ArrayDown.Length];
            byte[] ArrayLook = new byte[ArrayDown.Length];
            List<Rectangle> ListFinerChunks = new List<Rectangle>();
            float FinestSpacing = Slot.Spacing;
            bool Found = false;
            for (int Z = Slot.ChunkMinZ; Z <= Slot.ChunkMaxZ; Z++)
            {
                LifeSimLoadScreen.Report("Sampling horizon ground", Z - Slot.ChunkMinZ + 1, Slot.ChunkMaxZ - Slot.ChunkMinZ + 1);
                int FirstZ = Math.Max(0, Convert.ToInt32(Math.Ceiling((Z * Slot.ChunkSize - AtZ) / Along)));
                int EndZ = SampleEnd(Z, Slot.ChunkMaxZ, Slot.ChunkSize, AtZ, Along, Deep);
                if (FirstZ >= EndZ)
                {
                    continue;
                }
                for (int X = Slot.ChunkMinX; X <= Slot.ChunkMaxX; X++)
                {
                    int FirstX = Math.Max(0, Convert.ToInt32(Math.Ceiling((X * Slot.ChunkSize - AtX) / Across)));
                    int EndX = SampleEnd(X, Slot.ChunkMaxX, Slot.ChunkSize, AtX, Across, Wide);
                    if (FirstX >= EndX)
                    {
                        continue;
                    }
                    Chunk.ChunkX = X;
                    Chunk.ChunkZ = Z;
                    Chunk.Heights = null;
                    Chunk.Structures = new StructureWorld();
                    if (!ChunkFile.Read(Slot, Chunk, true, false) || Chunk.Heights == null)
                    {
                        continue;
                    }
                    Found = true;
                    if (Chunk.Heights.Spacing < Slot.Spacing)
                    {
                        ListFinerChunks.Add(new Rectangle(X, Z, 1, 1));
                        FinestSpacing = Math.Min(FinestSpacing, Chunk.Heights.Spacing);
                    }

                    Rectangle Region = new Rectangle(FirstX, FirstZ, EndX - FirstX, EndZ - FirstZ);
                    SampleGround(Chunk, Region, AtX - X * Slot.ChunkSize, AtZ - Z * Slot.ChunkSize, Across, Along, Wide, ArrayDown, ArrayPaint, ArrayWater, ArrayLook);
                }
            }
            if (Found)
            {
                List<FinerGround> ListFiner = CreateFinerGrounds(Slot, Chunk, ListFinerChunks, FinestSpacing);
                Save(Slot, Wide, Deep, AtX, AtZ, Across, Along, ArrayDown, ArrayPaint, ArrayWater, ArrayLook, ListFiner);
            }
            return Found;
        }

        // Gathers the chunks that touch each other into rectangles, and samples each as one finer ground. Reader takes the content of each chunk's file.
        static List<FinerGround> CreateFinerGrounds(WorldSlot Slot, MapInfo Reader, List<Rectangle> ListFinerChunks, float FinestSpacing)
        {
            bool Joined = true;
            while (Joined)
            {
                Joined = false;
                for (int F = 0; F < ListFinerChunks.Count && !Joined; F++)
                {
                    for (int S = F + 1; S < ListFinerChunks.Count && !Joined; S++)
                    {
                        Rectangle Reach = ListFinerChunks[F];
                        Reach.Inflate(1, 1);
                        if (Reach.Intersects(ListFinerChunks[S]))
                        {
                            ListFinerChunks[F] = Rectangle.Union(ListFinerChunks[F], ListFinerChunks[S]);
                            ListFinerChunks.RemoveAt(S);
                            Joined = true;
                        }
                    }
                }
            }

            List<FinerGround> ListFiner = new List<FinerGround>();
            foreach (Rectangle FinerChunks in ListFinerChunks)
            {
                FinerGround Finer = new FinerGround(FinerChunks, FinestSpacing, Slot.ChunkSize);
                for (int Z = FinerChunks.Top; Z < FinerChunks.Bottom; Z++)
                {
                    for (int X = FinerChunks.Left; X < FinerChunks.Right; X++)
                    {
                        Reader.ChunkX = X;
                        Reader.ChunkZ = Z;
                        Reader.Heights = null;
                        Reader.Structures = new StructureWorld();
                        if (ChunkFile.Read(Slot, Reader, true, false) && Reader.Heights != null)
                        {
                            Finer.SampleChunk(Reader);
                        }
                    }
                }

                ListFiner.Add(Finer);
            }

            return ListFiner;
        }

        internal static bool SampleGround(MapInfo Chunk, Rectangle Region, float OffsetX, float OffsetZ, float Across, float Along, int Wide, float[] ArrayHeights, Color[] ArrayPaint,
            float[] ArrayWater, byte[] ArrayLook)
        {
            HeightField Field = Chunk.Heights;
            bool Changed = false;
            for (int R = Region.Top; R < Region.Bottom; R++)
            {
                for (int C = Region.Left; C < Region.Right; C++)
                {
                    float X = OffsetX + C * Across;
                    float Z = OffsetZ + R * Along;
                    int Index = R * Wide + C;
                    Field.Sample(X, Z, out float Height, out _, out _);
                    Color Paint = new Color(Field.ReadBlend(X, Z));
                    float Water = WaterLevelAt(Chunk.Water, X, Z, Height);
                    byte Look = Convert.ToByte(WaterLookAt(Chunk.Water, X, Z, Height));
                    if (Height != ArrayHeights[Index] || Paint != ArrayPaint[Index] || Water != ArrayWater[Index] || Look != ArrayLook[Index])
                    {
                        ArrayHeights[Index] = Height;
                        ArrayPaint[Index] = Paint;
                        ArrayWater[Index] = Water;
                        ArrayLook[Index] = Look;
                        Changed = true;
                    }
                }
            }
            return Changed;
        }

        // The level of the highest water over a point of a chunk, from the chunk's own frame, or DryDepth under Ground where none covers it.
        public static float WaterLevelAt(IList<WaterVolume> ListWater, float X, float Z, float Ground)
        {
            float Level = Ground - DryDepth;
            foreach (WaterVolume CoveringWater in ListWater)
            {
                if (CoveringWater.Kind == WaterKind.Waterfall)
                {
                    continue;
                }

                if (CoveringWater.Footprint(X, Z, out float Surface, out _) && Surface > Ground && Surface > Level)
                {
                    Level = Surface;
                }
            }

            return Level;
        }

        // The look of the highest water over a point of a chunk. A dry point takes the look of the chunk's first water, which the shore beside it shows.
        public static int WaterLookAt(List<WaterVolume> ListWater, float X, float Z, float Ground)
        {
            int Look = WorldWater.Northern;
            if (ListWater.Count > 0)
            {
                Look = ListWater[0].Look;
            }

            float Level = Ground;
            foreach (WaterVolume CoveringWater in ListWater)
            {
                if (CoveringWater.Kind != WaterKind.Waterfall && CoveringWater.Footprint(X, Z, out float Surface, out _) && Surface > Level)
                {
                    Level = Surface;
                    Look = CoveringWater.Look;
                }
            }

            return Look;
        }

        public static void UpdateSavedGround(WorldSlot Slot, MapInfo Chunk)
        {
            if (!Ready || Slot == null || Slot != LoadedSlot || Chunk.Heights == null)
            {
                return;
            }
            float OffsetX = OriginX - Chunk.ChunkX * Slot.ChunkSize;
            float OffsetZ = OriginZ - Chunk.ChunkZ * Slot.ChunkSize;
            int FirstX = Math.Max(0, Convert.ToInt32(Math.Ceiling(-OffsetX / StepX)));
            int FirstZ = Math.Max(0, Convert.ToInt32(Math.Ceiling(-OffsetZ / StepZ)));
            int EndX = SampleEnd(Chunk.ChunkX, Slot.ChunkMaxX, Slot.ChunkSize, OriginX, StepX, CountX);
            int EndZ = SampleEnd(Chunk.ChunkZ, Slot.ChunkMaxZ, Slot.ChunkSize, OriginZ, StepZ, CountZ);
            Rectangle Region = new Rectangle(FirstX, FirstZ, EndX - FirstX, EndZ - FirstZ);
            if (SampleGround(Chunk, Region, OffsetX, OffsetZ, StepX, StepZ, CountX, Samples, ArrayGroundPaint, ArrayWaterLevel, ArrayWaterLook))
            {
                SavePending = true;
                ReleaseReflection();
                MapGround.MarkSamplesChanged();
            }

            UpdateFinerGround(Slot, Chunk);
        }

        static void UpdateFinerGround(WorldSlot Slot, MapInfo Chunk)
        {
            FinerGround Covering = null;
            foreach (FinerGround Finer in ListFinerGround)
            {
                if (Finer.Chunks.Contains(Chunk.ChunkX, Chunk.ChunkZ))
                {
                    Covering = Finer;
                    break;
                }
            }

            if (Covering == null)
            {
                if (Chunk.Heights.Spacing >= Slot.Spacing)
                {
                    return;
                }

                Covering = new FinerGround(new Rectangle(Chunk.ChunkX, Chunk.ChunkZ, 1, 1), Chunk.Heights.Spacing, Slot.ChunkSize);
                ListFinerGround.Add(Covering);
            }

            if (Covering.SampleChunk(Chunk))
            {
                SavePending = true;
                Covering.HoldSamples();
            }
        }

        // Writes the samples the saved chunks changed, once for all the chunks a save wrote.
        internal static void WritePreview(WorldSlot Destination)
        {
            if (SavePending && LoadedSlot == WorldStream.Slot)
            {
                Save(Destination, CountX, CountZ, OriginX, OriginZ, StepX, StepZ, Samples, ArrayGroundPaint, ArrayWaterLevel, ArrayWaterLook, ListFinerGround);
            }
        }

        public static void WritePending(WorldSlot Slot)
        {
            if (!SavePending || Slot == null || Slot != LoadedSlot)
            {
                return;
            }

            Save(Slot, CountX, CountZ, OriginX, OriginZ, StepX, StepZ, Samples, ArrayGroundPaint, ArrayWaterLevel, ArrayWaterLook, ListFinerGround);
            SavePending = false;
        }

        static int SampleEnd(int Chunk, int Last, float Size, float Origin, float Step, int Count)
        {
            if (Chunk == Last)
            {
                return Count;
            }
            return Math.Min(Count, Convert.ToInt32(Math.Ceiling(((Chunk + 1) * Size - Origin) / Step)));
        }

        internal static void Save(WorldSlot Slot, int Wide, int Deep, float AtX, float AtZ, float Across, float Along, float[] Down, Color[] ArrayPaint, float[] ArrayWater,
            byte[] ArrayLook, List<FinerGround> ListFiner)
        {
            Directory.CreateDirectory(Slot.Folder);
            string Temporary = Slot.HorizonPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (FileStream Stream = new FileStream(Temporary, FileMode.CreateNew, FileAccess.Write))
                {
                    using (BinaryWriter BW = new BinaryWriter(Stream))
                    {
                        BW.Write((byte)'L');
                        BW.Write((byte)'S');
                        BW.Write((byte)'H');
                        BW.Write((byte)'1');
                        BW.Write(Format);
                        BW.Write(Wide);
                        BW.Write(Deep);
                        BW.Write(AtX);
                        BW.Write(AtZ);
                        BW.Write(Across);
                        BW.Write(Along);
                        for (int D = 0; D < Down.Length; D++)
                        {
                            BW.Write(Down[D]);
                        }
                        foreach (Color GroundPaint in ArrayPaint)
                        {
                            BW.Write(GroundPaint.PackedValue);
                        }
                        foreach (float WaterLevel in ArrayWater)
                        {
                            BW.Write(WaterLevel);
                        }

                        BW.Write(ArrayLook);
                        BW.Write(ListFiner.Count);
                        foreach (FinerGround Finer in ListFiner)
                        {
                            Finer.Write(BW);
                        }
                    }
                }
                File.Move(Temporary, Slot.HorizonPath, true);
            }
            finally
            {
                File.Delete(Temporary);
            }
        }

        static void Hold(int Wide, int Deep, float AtX, float AtZ, float Across, float Along, float[] Down, Color[] ArrayPaint, float[] ArrayWater,
            byte[] ArrayLook)
        {
            CountX = Wide;
            CountZ = Deep;
            OriginX = AtX;
            OriginZ = AtZ;
            StepX = Across;
            StepZ = Along;
            Samples = Down;
            ArrayGroundPaint = ArrayPaint;
            ArrayWaterLevel = ArrayWater;
            ArrayWaterLook = ArrayLook;
            Ready = Down != null && Down.Length == Wide * Deep;
            Release();
            if (Ready)
            {
                MapGround.HoldWaterLooks(ArrayLook);
                MapGround.Hold(Wide, Deep, AtX, AtZ, Across, Along, Down, ArrayPaint, ArrayWater);
            }
        }

        static Vector4 PaintAt(float WorldX, float WorldZ)
        {
            float X = MathHelper.Clamp((WorldX - OriginX) / StepX, 0, CountX - 1);
            float Z = MathHelper.Clamp((WorldZ - OriginZ) / StepZ, 0, CountZ - 1);
            int Column = Math.Min(Convert.ToInt32(Math.Floor(X)), CountX - 2);
            int Row = Math.Min(Convert.ToInt32(Math.Floor(Z)), CountZ - 2);
            int North = Row * CountX + Column;
            int South = North + CountX;
            Vector4 Top = Vector4.Lerp(ArrayGroundPaint[North].ToVector4(), ArrayGroundPaint[North + 1].ToVector4(), X - Column);
            Vector4 Bottom = Vector4.Lerp(ArrayGroundPaint[South].ToVector4(), ArrayGroundPaint[South + 1].ToVector4(), X - Column);
            return Vector4.Lerp(Top, Bottom, Z - Row);
        }

        // How far apart the samples of the ground are where it is the finest.
        public static float GetFinestSpacing()
        {
            float FinestSpacing = SampleSpacing;
            foreach (FinerGround Finer in ListFinerGround)
            {
                FinestSpacing = Math.Min(FinestSpacing, Finer.Spacing);
            }

            return FinestSpacing;
        }

        public static bool HeightAt(float WorldX, float WorldZ, out float Height)
        {
            Height = 0f;
            if (!Ready || CountX < 2 || CountZ < 2 || StepX < 0.01f || StepZ < 0.01f)
            {
                return false;
            }

            foreach (FinerGround Finer in ListFinerGround)
            {
                if (Finer.HeightAt(WorldX, WorldZ, out Height))
                {
                    return true;
                }
            }

            float GX = (WorldX - OriginX) / StepX;
            float GZ = (WorldZ - OriginZ) / StepZ;
            if (GX < 0f)
            {
                GX = 0f;
            }

            if (GZ < 0f)
            {
                GZ = 0f;
            }

            if (GX > CountX - 1)
            {
                GX = CountX - 1;
            }

            if (GZ > CountZ - 1)
            {
                GZ = CountZ - 1;
            }

            int X0 = (int)Math.Floor(GX);
            int Z0 = (int)Math.Floor(GZ);
            if (X0 >= CountX - 1)
            {
                X0 = CountX - 2;
            }

            if (Z0 >= CountZ - 1)
            {
                Z0 = CountZ - 2;
            }

            float TX = GX - X0;
            float TZ = GZ - Z0;
            float H00 = Samples[Z0 * CountX + X0];
            float H10 = Samples[Z0 * CountX + X0 + 1];
            float H01 = Samples[(Z0 + 1) * CountX + X0];
            float H11 = Samples[(Z0 + 1) * CountX + X0 + 1];
            float Left = H00 + (H10 - H00) * TX;
            Height = Left + (H01 + (H11 - H01) * TX - Left) * TZ;
            return true;
        }

        public static Color Tint(float WorldX, float WorldZ)
        {
            if (!Ready)
            {
                return new Color(20, 24, 18);
            }

            float Height;
            HeightAt(WorldX, WorldZ, out Height);
            if (Height < Ocean.Level)
            {
                return new Color(28, 78, 148);
            }

            Vector4 Ink = PaintAt(WorldX, WorldZ);
            return new Color(Channel(62f * Ink.X + 150f * Ink.Y + 120f * Ink.Z + 236f * Ink.W), Channel(130f * Ink.X + 118f * Ink.Y + 122f * Ink.Z + 240f * Ink.W), Channel(54f * Ink.X + 64f * Ink.Y + 118f * Ink.Z + 244f * Ink.W));
        }

        static int Channel(float Value)
        {
            if (Value < 0f)
            {
                return 0;
            }

            if (Value > 255f)
            {
                return 255;
            }

            return (int)Value;
        }

        static float Bilinear(float[,] Grid, int Size, float Origin, float Spacing, float WorldX, float WorldZ)
        {
            float GX = (WorldX - Origin) / Spacing;
            float GZ = (WorldZ - Origin) / Spacing;
            if (GX < 0f)
            {
                GX = 0f;
            }

            if (GZ < 0f)
            {
                GZ = 0f;
            }

            if (GX > Size - 1)
            {
                GX = Size - 1;
            }

            if (GZ > Size - 1)
            {
                GZ = Size - 1;
            }

            int X0 = (int)Math.Floor(GX);
            int Z0 = (int)Math.Floor(GZ);
            if (X0 >= Size - 1)
            {
                X0 = Size - 2;
            }

            if (Z0 >= Size - 1)
            {
                Z0 = Size - 2;
            }

            float TX = GX - X0;
            float TZ = GZ - Z0;
            float H00 = Grid[X0, Z0];
            float H10 = Grid[X0 + 1, Z0];
            float H01 = Grid[X0, Z0 + 1];
            float H11 = Grid[X0 + 1, Z0 + 1];
            float Left = H00 + (H10 - H00) * TX;
            float Right = H01 + (H11 - H01) * TX;
            return Left + (Right - Left) * TZ;
        }

        static void Release()
        {
            ReleaseReflection();
            MapGround.Release();
        }

        static void ReleaseReflection()
        {
            if (ReflectionVertices != null)
            {
                ReflectionVertices.Dispose();
                ReflectionVertices = null;
            }

            if (ReflectionIndices != null)
            {
                ReflectionIndices.Dispose();
                ReflectionIndices = null;
            }

            ReflectionTriangles = 0;
        }
    }
}
