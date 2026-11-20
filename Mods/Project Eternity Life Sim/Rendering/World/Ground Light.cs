using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class SunShade
    {
        class Slot
        {
            public int Revision;
            public int Sun;
            public Vector3 Baked;
            public float[] Shade;
            public int Request;
            public bool Queued;
        }

        class Grid
        {
            public float OriginX;
            public float OriginZ;
            public float Spacing;
            public int SamplesX;
            public int SamplesZ;
            public float[] Heights;
        }

        class Job
        {
            public HeightField Field;
            public int Revision;
            public int Sun;
            public Vector3 Toward;
            public int Request;
            public float[] PointX;
            public float[] PointY;
            public float[] PointZ;
            public float Step;
            public bool March;
            public float DirX;
            public float DirY;
            public float Rise;
            public Grid[] Grids;
            public float[] Result;
        }

        static readonly Dictionary<HeightField, Slot> Cache;
        static readonly ConcurrentQueue<Job> Jobs;
        static readonly ConcurrentQueue<Job> Done;
        static readonly AutoResetEvent Wake;
        static readonly float[] Empty;
        static Thread Worker;
        static int Pending;
        // Either speed keeps a bake until the sun has turned about eight degrees. The fine key steps much faster than that.
        const float SunKeep = 0.99f;

        static SunShade()
        {
            Cache = new Dictionary<HeightField, Slot>();
            Jobs = new ConcurrentQueue<Job>();
            Done = new ConcurrentQueue<Job>();
            Wake = new AutoResetEvent(false);
            Empty = new float[0];
        }


        public static void Release(HeightField Field)
        {
            if (Field != null)
            {
                Cache.Remove(Field);
            }
        }

        public static float[] For(MapInfo Info)
        {
            Publish();
            HeightField Field;
            if (Info == null)
            {
                Field = null;
            }
            else
            {
                Field = Info.Heights;
            }
            HeightVertex[] ArrayVertices;
            if (Field == null)
            {
                ArrayVertices = null;
            }
            else
            {
                ArrayVertices = Field.DrawVertices;
            }
            if (ArrayVertices == null || ArrayVertices.Length == 0)
            {
                return Empty;
            }
        
        
            Vector3 Sun = SkyDraw.SunDirection;
            if (Sun.LengthSquared() > 0f)
            {
                Sun.Normalize();
            }
        
            int Key = SunKey(Sun);
            Slot Found;
            if (!Cache.TryGetValue(Field, out Found))
            {
                Found = new Slot();
                Cache[Field] = Found;
            }
        
        
            bool Current = Found.Shade != null && Found.Shade.Length == ArrayVertices.Length;
            bool Held = Current && Found.Revision == Field.Revision;
            if (Held && Vector3.Dot(Found.Baked, Sun) >= SunKeep)
            {
                return Found.Shade;
            }
        
        
            if (Found.Queued)
            {
                if (Found.Shade != null)
                {
                    return Found.Shade;
                }
                else
                {
                    return Empty;
                }
            }
        
        
            // Capture copies terrain snapshots. Bound in-flight jobs so opening
            // a large view cannot copy every chunk in a single render frame.
            if (Volatile.Read(ref Pending) >= 2)
            {
                if (Found.Shade != null)
                {
                    return Found.Shade;
                }
                else
                {
                    return Empty;
                }
            }
        
        
            Job Next = Capture(Info, Field, ArrayVertices, Sun, Key);
            if (Next == null)
            {
                if (Found.Shade != null)
                {
                    return Found.Shade;
                }
                else
                {
                    return Empty;
                }
            }
        
        
            Found.Request++;
            Next.Request = Found.Request;
            Next.Toward = Sun;
            Found.Queued = true;
            EnsureThread();
            Interlocked.Increment(ref Pending);
            Jobs.Enqueue(Next);
            Wake.Set();
            if (Found.Shade != null)
            {
                return Found.Shade;
            }
            else
            {
                return Empty;
            }
        }

        static void Publish()
        {
            Job Finished;
            while (Done.TryDequeue(out Finished))
            {
                Slot Found;
                if (Finished == null || Finished.Field == null || Finished.Result == null || !Cache.TryGetValue(Finished.Field, out Found))
                {
                    continue;
                }
        
        
                if (Finished.Request != Found.Request)
                {
                    continue;
                }
        
        
                Found.Queued = false;
                if (Finished.Field.Revision != Finished.Revision)
                {
                    continue;
                }
        
                Found.Shade = Finished.Result;
                Found.Sun = Finished.Sun;
                Found.Baked = Finished.Toward;
                Found.Revision = Finished.Revision;
            }
        }

        static void EnsureThread()
        {
            if (Worker != null)
            {
                return;
            }

            Worker = new Thread(BakeLoop);
            Worker.IsBackground = true;
            Worker.Name = "Sun shade";
            Worker.Start();
        }

        static void BakeLoop()
        {
            while (true)
            {
                Wake.WaitOne();
                Job Next;
                while (Jobs.TryDequeue(out Next))
                {
                    try
                    {
                        Next.Result = March(Next);
                    }
                    catch (Exception)
                    {
                        Next.Result = new float[Next.PointX.Length];
                        for (int R = 0; R < Next.Result.Length; R++)
                        {
                            Next.Result[R] = 1f;
                        }
                    }

                    Done.Enqueue(Next);
                    Interlocked.Decrement(ref Pending);
                }
            }
        }

        static Job Capture(MapInfo Info, HeightField Field, HeightVertex[] Vertices, Vector3 Sun, int Key)
        {
            if (Info == null || Field == null || Vertices == null || Vertices.Length == 0 || Field.Heights == null)
            {
                return null;
            }

            Vector3 Shift = ChunkOrigin.Shift(Info);
            float Flat = (float)Math.Sqrt(Sun.X * Sun.X + Sun.Z * Sun.Z);
            bool Ray = Sun.Y >= 0.08f && Flat >= 0.02f;
            float Step = Math.Max(Field.Spacing, 8f);
            Job Next = new Job();
            Next.Field = Field;
            Next.Revision = Field.Revision;
            Next.Sun = Key;
            Next.Step = Step;
            Next.March = Ray;
            if (Ray)
            {
                Next.DirX = Sun.X / Flat;
                Next.DirY = Sun.Z / Flat;
                Next.Rise = Sun.Y / Flat;
            }

            int Count = Vertices.Length;
            Next.PointX = new float[Count];
            Next.PointY = new float[Count];
            Next.PointZ = new float[Count];
            for (int P = 0; P < Count; P++)
            {
                Next.PointX[P] = Vertices[P].Position.X + Shift.X;
                Next.PointY[P] = Vertices[P].Position.Y;
                Next.PointZ[P] = Vertices[P].Position.Z + Shift.Z;
            }

            Next.Grids = CopyReach(Info, Shift, Step);
            return Next;
        }

        static Grid[] CopyReach(MapInfo Info, Vector3 Shift, float Step)
        {
            List<Grid> ListGrids = new List<Grid>();
            HashSet<MapInfo> Seen = new HashSet<MapInfo>();
            AddGrid(ListGrids, Seen, Info);
            float SpanX;
            if (Info.MapMapContainer == null)
            {
                SpanX = 0f;
            }
            else
            {
                SpanX = Info.MapMapContainer.SpanX;
            }
            float SpanZ;
            if (Info.MapMapContainer == null)
            {
                SpanZ = 0f;
            }
            else
            {
                SpanZ = Info.MapMapContainer.SpanY;
            }
            float Reach = 12f * Step;
            float Selectedval2;

            if (SpanX > 1f)
            {
                Selectedval2 = SpanX * 0.5f;
            }
            else
            {
                Selectedval2 = Step;
            }

            float Probe = Math.Max(Step, Selectedval2);
            float X0 = Shift.X - Reach;
            float X1 = Shift.X + Math.Max(SpanX, Step) + Reach;
            float Z0 = Shift.Z - Reach;
            float Z1 = Shift.Z + Math.Max(SpanZ, Step) + Reach;
            for (float Z = Z0; Z <= Z1; Z += Probe)
            {
                for (float X = X0; X <= X1; X += Probe)
                {
                    AddGrid(ListGrids, Seen, ChunkCross.At(X, Z));
                }
            }

            return ListGrids.ToArray();
        }

        static void AddGrid(List<Grid> Grids, HashSet<MapInfo> Seen, MapInfo Info)
        {
            if (Info == null || Info.Heights == null || Info.Heights.Heights == null || Info.MapMapContainer == null || !Seen.Add(Info))
            {
                return;
            }

            HeightField Field = Info.Heights;
            int Count = Field.SamplesX * Field.SamplesZ;
            if (Count <= 0 || Field.Heights.Length < Count || Field.Spacing <= 0.01f)
            {
                return;
            }

            Grid Copy = new Grid();
            Copy.OriginX = Info.MapMapContainer.OffsetX;
            Copy.OriginZ = Info.MapMapContainer.OffsetY;
            Copy.Spacing = Field.Spacing;
            Copy.SamplesX = Field.SamplesX;
            Copy.SamplesZ = Field.SamplesZ;
            Copy.Heights = new float[Count];
            Array.Copy(Field.Heights, Copy.Heights, Count);
            Grids.Add(Copy);
        }

        static float[] March(Job Next)
        {
            int Count = Next.PointX.Length;
            float[] ArrayShade = new float[Count];
            for (int P = 0; P < Count; P++)
            {
                float Value = 1f;
                if (Next.March)
                {
                    float Height = Next.PointY[P];
                    float X = Next.PointX[P];
                    float Z = Next.PointZ[P];
                    for (int S = 1; S <= 12; S++)
                    {
                        float Travel = S * Next.Step;
                        float Ground;
                        if (!GroundAt(Next.Grids, X + Next.DirX * Travel, Z + Next.DirY * Travel, out Ground))
                        {
                            break;
                        }

                        if (Ground > Height + 0.35f + Next.Rise * Travel)
                        {
                            Value = 0.42f;
                            break;
                        }
                    }
                }

                ArrayShade[P] = Value;
            }

            return ArrayShade;
        }

        static int SunKey(Vector3 Sun)
        {
            int X = (int)Math.Round(Sun.X * 50f);
            int Y = (int)Math.Round(Sun.Y * 50f);
            int Z = (int)Math.Round(Sun.Z * 50f);
            return X + Y * 128 + Z * 16384;
        }

        static bool GroundAt(Grid[] Grids, float X, float Z, out float Height)
        {
            Height = 0f;
            if (Grids == null)
            {
                return false;
            }

            for (int G = 0; G < Grids.Length; G++)
            {
                if (Sample(Grids[G], X, Z, out Height))
                {
                    return true;
                }
            }

            return false;
        }

        static bool Sample(Grid Grid, float WorldX, float WorldZ, out float Height)
        {
            Height = 0f;
            if (Grid == null || Grid.Heights == null || Grid.Spacing <= 0.01f)
            {
                return false;
            }

            float GX = (WorldX - Grid.OriginX) / Grid.Spacing;
            float GZ = (WorldZ - Grid.OriginZ) / Grid.Spacing;
            int X0 = (int)Math.Floor(GX);
            int Z0 = (int)Math.Floor(GZ);
            if (X0 < 0 || Z0 < 0 || X0 >= Grid.SamplesX || Z0 >= Grid.SamplesZ)
            {
                return false;
            }

            int X1 = X0 + 1;
            int Z1 = Z0 + 1;
            if (X1 >= Grid.SamplesX || Z1 >= Grid.SamplesZ)
            {
                Height = Grid.Heights[Z0 * Grid.SamplesX + X0];
                return true;
            }

            float TX = GX - X0;
            float TZ = GZ - Z0;
            float H00 = Grid.Heights[Z0 * Grid.SamplesX + X0];
            float H10 = Grid.Heights[Z0 * Grid.SamplesX + X1];
            float H01 = Grid.Heights[Z1 * Grid.SamplesX + X0];
            float H11 = Grid.Heights[Z1 * Grid.SamplesX + X1];
            float Along0 = H00 + (H10 - H00) * TX;
            float Along1 = H01 + (H11 - H01) * TX;
            Height = Along0 + (Along1 - Along0) * TZ;
            return true;
        }
    }

    public static class LampGlow
    {
        public const int Tile = 16;
        public const int MaxLights = 64;
        public const int PerTile = 16;
        const int Packets = PerTile / 4;

        public static readonly Vector4[] Lights;
        public static int Count;
        public static Vector2 Grid;
        public static Vector2 Origin;
        public static Texture2D Tiles;
        public static readonly Vector3 Color;

        static readonly float[] Best;
        static readonly float[] SpanX;
        static readonly float[] SpanY;
        static readonly float[] SpanRadius;
        static byte[] Slots;
        static float[] Far;
        static Color[] Pixels;
        static readonly List<Structure> Nearby;
        static readonly List<PieceGroup> Groups;
        const float Reach = 14f * PracticeMath.UnitsPerMeter;

        static LampGlow()
        {
            Lights = new Vector4[MaxLights];
            Grid = new Vector2(1f, 1f);
            Color = new Vector3(1f, 0.78f, 0.42f);
            Best = new float[MaxLights];
            SpanX = new float[MaxLights];
            SpanY = new float[MaxLights];
            SpanRadius = new float[MaxLights];
            Slots = new byte[PerTile];
            Far = new float[PerTile];
            Pixels = new Color[1];
            Nearby = new List<Structure>();
            Groups = new List<PieceGroup>();
        }


        public static void Gather(IList<MapInfo> Maps, Vector3 Eye, Matrix View, Matrix Projection, GraphicsDevice Device)
        {
            Count = 0;
            if (!PictureOptions.Lamps || Device == null)
            {
                return;
            }

            Viewport Pane = Device.Viewport;
            int TilesX = Math.Max(1, (Pane.Width + Tile - 1) / Tile);
            int TilesY = Math.Max(1, (Pane.Height + Tile - 1) / Tile);
            int Cells = TilesX * TilesY;
            if (Slots.Length != Cells * PerTile)
            {
                Slots = new byte[Cells * PerTile];
                Far = new float[Cells * PerTile];
                Pixels = new Color[Cells * Packets];
            }
            else
            {
                Array.Clear(Slots, 0, Slots.Length);
            }

            Origin = new Vector2(Pane.X, Pane.Y);
            Grid = new Vector2(TilesX, TilesY);
            if (Maps != null && Pane.Width > 0 && Pane.Height > 0)
            {
                Matrix ViewProjection = View * Projection;
                for (int M = 0; M < Maps.Count; M++)
                {
                    MapInfo Info = Maps[M];
                    if (Info == null || Info.MapMapContainer == null)
                    {
                        continue;
                    }

                    Groups.Clear();
                    StructureWorld.Near(Info, 0f, Nearby, Groups);
                    foreach (PieceGroup ActiveGroup in Groups)
                    {
                        foreach (FurnitureItem Item in ActiveGroup.Furniture)
                        {
                            if (Item == null || Item.Interaction != "Lamp")
                            {
                                continue;
                            }

                            float LocalX = Item.Position.X + ActiveGroup.Shift.X;
                            float LocalY = Item.Position.Y + ActiveGroup.Shift.Y;
                            if (LocalX < 0f || LocalY < 0f || LocalX >= Info.MapMapContainer.SpanX || LocalY >= Info.MapMapContainer.SpanY)
                            {
                                continue;
                            }

                            Vector3 ChunkShift = ChunkOrigin.Near(Info) - new Vector3(ActiveGroup.Shift.X, 0f, ActiveGroup.Shift.Y);
                            float Head = Math.Max(Item.Height, 1.4f) * 0.75f;
                            Vector3 At = new Vector3(Item.Position.X + ChunkShift.X, Item.Position.Z + Head, Item.Position.Y + ChunkShift.Z);
                            float ScreenX;
                            float ScreenY;
                            float PixelRadius;
                            float Distance;
                            if (!Covers(At, Eye, View, ViewProjection, Projection, Pane, out ScreenX, out ScreenY, out PixelRadius, out Distance))
                            {
                                continue;
                            }

                            int Index = Keep(At, Distance);
                            if (Index < 0)
                            {
                                continue;
                            }

                            SpanX[Index] = ScreenX;
                            SpanY[Index] = ScreenY;
                            SpanRadius[Index] = PixelRadius;
                        }
                    }
                }
            }

            for (int B = 0; B < Count; B++)
            {
                Stamp(B, Best[B], SpanX[B], SpanY[B], SpanRadius[B], Pane, TilesX, TilesY);
            }

            for (int I = 0; I < Cells; I++)
            {
                for (int P = 0; P < Packets; P++)
                {
                    int Base = I * PerTile + P * 4;
                    Pixels[I * Packets + P] = new Color(Slots[Base], Slots[Base + 1], Slots[Base + 2], Slots[Base + 3]);
                }
            }

            if (Device == null)
            {
                return;
            }

            if (Tiles == null || Tiles.IsDisposed || Tiles.Width != TilesX * Packets || Tiles.Height != TilesY)
            {
                if (Tiles != null && !Tiles.IsDisposed)
                {
                    Tiles.Dispose();
                }

                Tiles = new Texture2D(Device, TilesX * Packets, TilesY, false, SurfaceFormat.Color);
            }

            Tiles.SetData(Pixels);
        }

        public static void Apply(Effect Shade)
        {
            if (Shade == null)
            {
                return;
            }

            EffectParameter Packed = Shade.Parameters["Lamps"];
            if (Packed != null)
            {
                Packed.SetValue(Lights);
            }

            EffectParameter Used = Shade.Parameters["LampCount"];
            if (Used != null)
            {
                Used.SetValue(Count);
            }

            EffectParameter Size = Shade.Parameters["LampGrid"];
            if (Size != null)
            {
                Size.SetValue(Grid);
            }

            EffectParameter Corner = Shade.Parameters["LampOrigin"];
            if (Corner != null)
            {
                Corner.SetValue(Origin);
            }

            EffectParameter Map = Shade.Parameters["LampTiles"];
            if (Map != null && Tiles != null)
            {
                Map.SetValue(Tiles);
            }

            EffectParameter Tint = Shade.Parameters["LampColor"];
            if (Tint != null)
            {
                Tint.SetValue(Color);
            }
        }

        static bool Covers(Vector3 At, Vector3 Eye, Matrix View, Matrix ViewProjection, Matrix Projection, Viewport Pane, out float ScreenX, out float ScreenY, out float PixelRadius,
            out float Distance)
        {
            ScreenX = 0f;
            ScreenY = 0f;
            PixelRadius = 0f;
            Distance = Vector3.DistanceSquared(At, Eye);
            Vector3 ViewPoint = Vector3.Transform(At, View);
            float Depth = -ViewPoint.Z;
            if (Depth + Reach < 0.2f)
            {
                return false;
            }
        
        
            // A sphere intersecting the near plane can cover the whole view.
            // Projecting only its center and r/z underestimates off-axis lights.
            if (Depth <= Reach + 0.2f)
            {
                ScreenX = Pane.X + Pane.Width * 0.5f;
                ScreenY = Pane.Y + Pane.Height * 0.5f;
                PixelRadius = Math.Max(Pane.Width, Pane.Height);
                return true;
            }
        
            float Denominator = Depth * Depth - Reach * Reach;
            float Rx = Reach * (float)Math.Sqrt(ViewPoint.X * ViewPoint.X + Denominator);
            float Ry = Reach * (float)Math.Sqrt(ViewPoint.Y * ViewPoint.Y + Denominator);
            float Left = (ViewPoint.X * Depth - Rx) / Denominator * Math.Abs(Projection.M11);
            float Right = (ViewPoint.X * Depth + Rx) / Denominator * Math.Abs(Projection.M11);
            float Bottom = (ViewPoint.Y * Depth - Ry) / Denominator * Math.Abs(Projection.M22);
            float Top = (ViewPoint.Y * Depth + Ry) / Denominator * Math.Abs(Projection.M22);
            if (Right < -1f || Left > 1f || Top < -1f || Bottom > 1f)
            {
                return false;
            }
        
            ScreenX = Pane.X + ((Left + Right) * 0.25f + 0.5f) * Pane.Width;
            ScreenY = Pane.Y + (0.5f - (Top + Bottom) * 0.25f) * Pane.Height;
            PixelRadius = Math.Max((Right - Left) * Pane.Width, (Top - Bottom) * Pane.Height) * 0.25f;
            return true;
        }

        static int Keep(Vector3 At, float Distance)
        {
            Vector4 Packed = new Vector4(At, Reach);
            if (Count < Lights.Length)
            {
                Lights[Count] = Packed;
                Best[Count] = Distance;
                Count++;
                return Count - 1;
            }

            int Worst = 0;
            for (int L = 1; L < Lights.Length; L++)
            {
                if (Best[L] > Best[Worst])
                {
                    Worst = L;
                }
            }

            if (Distance >= Best[Worst])
            {
                return -1;
            }

            Lights[Worst] = Packed;
            Best[Worst] = Distance;
            return Worst;
        }

        static void Stamp(int LightIndex, float Distance, float ScreenX, float ScreenY, float PixelRadius, Viewport Pane, int TilesX, int TilesY)
        {
            int X0 = (int)Math.Floor((ScreenX - PixelRadius - Pane.X) / Tile);
            int Y0 = (int)Math.Floor((ScreenY - PixelRadius - Pane.Y) / Tile);
            int X1 = (int)Math.Floor((ScreenX + PixelRadius - Pane.X) / Tile);
            int Y1 = (int)Math.Floor((ScreenY + PixelRadius - Pane.Y) / Tile);
            if (X0 < 0)
            {
                X0 = 0;
            }

            if (Y0 < 0)
            {
                Y0 = 0;
            }

            if (X1 >= TilesX)
            {
                X1 = TilesX - 1;
            }

            if (Y1 >= TilesY)
            {
                Y1 = TilesY - 1;
            }

            byte Mark = (byte)(LightIndex + 1);
            for (int Y = Y0; Y <= Y1; Y++)
            {
                int Row = Y * TilesX;
                for (int X = X0; X <= X1; X++)
                {
                    int Base = (Row + X) * PerTile;
                    int Slot = -1;
                    for (int S = 0; S < PerTile; S++)
                    {
                        if (Slots[Base + S] == 0)
                        {
                            Slot = S;
                            break;
                        }
                    }

                    if (Slot < 0)
                    {
                        int Worst = 0;
                        for (int S = 1; S < PerTile; S++)
                        {
                            if (Far[Base + S] > Far[Base + Worst])
                            {
                                Worst = S;
                            }
                        }

                        if (Distance >= Far[Base + Worst])
                        {
                            continue;
                        }

                        Slot = Worst;
                    }

                    Slots[Base + Slot] = Mark;
                    Far[Base + Slot] = Distance;
                }
            }
        }
    }

    // How much sky each terrain vertex can see, from the height of the ground around it.
    // Flat ground stays open. A ditch or a bank closes it. Cached until the heights change.
    public static class GroundOpen
    {

        static readonly Dictionary<HeightField, Slot> Cache;
        const int Steps = 3;
        const float Floor = 0.45f;

        static readonly float[] Empty;

        static GroundOpen()
        {
            Cache = new Dictionary<HeightField, Slot>();
            Empty = new float[0];
        }

        public static void Release(HeightField Field)
        {
            if (Field != null)
            {
                Cache.Remove(Field);
            }
        }
        class Slot
        {
            public int Stamp;
            public float[] Open;
        }

        public static float[] For(MapInfo Info)
        {
            HeightField Field;
            if (Info == null)
            {
                Field = null;
            }
            else
            {
                Field = Info.Heights;
            }
            HeightVertex[] ArrayVertices;
            if (Field == null)
            {
                ArrayVertices = null;
            }
            else
            {
                ArrayVertices = Field.DrawVertices;
            }
            if (ArrayVertices == null || ArrayVertices.Length == 0 || Field.Spacing <= 0.01f)
            {
                return Empty;
            }

            int Key = StampOf(Info);
            Slot Found;
            if (!Cache.TryGetValue(Field, out Found))
            {
                Found = new Slot();
                Cache[Field] = Found;
            }

            if (Found.Open != null && Found.Open.Length == ArrayVertices.Length && Found.Stamp == Key)
            {
                return Found.Open;
            }

            float[] ArrayOpen = new float[ArrayVertices.Length];
            Vector3 Shift = ChunkOrigin.Shift(Info);
            float Spacing = Field.Spacing;
            for (int V = 0; V < ArrayVertices.Length; V++)
            {
                float WorldX = ArrayVertices[V].Position.X + Shift.X;
                float WorldZ = ArrayVertices[V].Position.Z + Shift.Z;
                float Height = ArrayVertices[V].Position.Y + Shift.Y;
                ArrayOpen[V] = Measure(WorldX, WorldZ, Height, Spacing);
            }

            Found.Open = ArrayOpen;
            Found.Stamp = Key;
            return ArrayOpen;
        }

        static float Measure(float WorldX, float WorldZ, float Height, float Spacing)
        {
            float Blocked = 0f;
            for (int D = 0; D < 8; D++)
            {
                double Angle = D * Math.PI / 4.0;
                float Dx = (float)Math.Cos(Angle);
                float Dz = (float)Math.Sin(Angle);
                float Horizon = 0f;
                for (int S = 1; S <= Steps; S++)
                {
                    float Travel = S * Spacing;
                    float Ground;
                    if (!HeightAt(WorldX + Dx * Travel, WorldZ + Dz * Travel, out Ground))
                    {
                        break;
                    }

                    float Slope = (Ground - Height - 0.6f) / Travel;
                    if (Slope > Horizon)
                    {
                        Horizon = Slope;
                    }
                }

                if (Horizon > 0f)
                {
                    float BlockedAdjustment;

                    if (Horizon > 0.74f)
                    {
                        BlockedAdjustment = 1f;
                    }
                    else
                    {
                        BlockedAdjustment = Horizon * 1.35f;
                    }

                    Blocked += BlockedAdjustment;
                }
            }

            float Cover = Blocked / 8f;
            float Open = 1f - Cover * 1.35f;
            if (Open < 0f)
            {
                Open = 0f;
            }

            return Floor + (1f - Floor) * Open;
        }

        static int StampOf(MapInfo Info)
        {
            int Key = 17;
            if (Info == null || Info.Heights == null || Info.MapMapContainer == null)
            {
                return Key;
            }

            Key = Key * 31 + Info.Heights.Revision;
            float X = Info.MapMapContainer.OffsetX;
            float Y = Info.MapMapContainer.OffsetY;
            float SpanX = Info.MapMapContainer.SpanX;
            float SpanY = Info.MapMapContainer.SpanY;
            Key = Key * 31 + RevisionAt(X - 8f, Y + SpanY * 0.5f);
            Key = Key * 31 + RevisionAt(X + SpanX + 8f, Y + SpanY * 0.5f);
            Key = Key * 31 + RevisionAt(X + SpanX * 0.5f, Y - 8f);
            Key = Key * 31 + RevisionAt(X + SpanX * 0.5f, Y + SpanY + 8f);
            return Key;
        }

        static int RevisionAt(float WorldX, float WorldY)
        {
            MapInfo Info = ChunkCross.At(WorldX, WorldY);
            if (Info == null || Info.Heights == null)
            {
                return 0;
            }

            return Info.Heights.Revision + 1;
        }

        static bool HeightAt(float X, float Z, out float Height)
        {
            Height = 0f;
            MapInfo Info = ChunkCross.At(X, Z);
            if (Info == null || Info.Heights == null || Info.MapMapContainer == null)
            {
                return false;
            }

            float SlopeX;
            float SlopeY;
            return Info.Heights.Sample(X - Info.MapMapContainer.OffsetX, Z - Info.MapMapContainer.OffsetY, out Height, out SlopeX, out SlopeY);
        }
    }
}
