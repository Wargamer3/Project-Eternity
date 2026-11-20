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
        const int Format = 1;
        const float SampleMeters = 128f;

        static float[] Samples;
        static int CountX;
        static int CountZ;
        static float OriginX;
        static float OriginZ;
        static float StepX;
        static float StepZ;
        static VertexBuffer Vertices;
        static IndexBuffer Indices;
        static int Triangles;
        static VertexBuffer ReflectionVertices;
        static IndexBuffer ReflectionIndices;
        static int ReflectionTriangles;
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
        static bool MeshReady;

        public static bool Ready { get; private set; }

        static HorizonSheet()
        {
            Samples = Array.Empty<float>();
        }


        public static int Cells(float Span)
        {
            float Target = SampleMeters * PracticeMath.UnitsPerMeter;
            if (Span <= Target)
            {
                return 2;
            }

            int Count = (int)Math.Floor(Span / Target) + 1;
            if (Count > 513)
            {
                return 513;
            }
            else
            {
                return Count;
            }
        }

        public static float[] Downsample(float[,] Grid, int Size, float Origin, float Spacing, float Span, out int Count, out float Step)
        {
            Count = Cells(Span);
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

        public static void Write(WorldSlot Slot, float[,] Heights, int Size, float Origin, float Spacing, float Span)
        {
            if (Slot == null || string.IsNullOrEmpty(Slot.Folder) || Heights == null)
            {
                return;
            }

            float[] ArrayDown = Downsample(Heights, Size, Origin, Spacing, Span, out int Count, out float Step);
            Save(Slot, Count, Count, Origin, Origin, Step, Step, ArrayDown);
        }

        public static void Load(WorldSlot Slot)
        {
            Ready = false;
            MeshReady = false;
            Release();
            if (Slot == null || string.IsNullOrEmpty(Slot.Folder))
            {
                return;
            }

            if (!File.Exists(Slot.HorizonPath))
            {
                if (!BuildFromChunks(Slot))
                {
                    return;
                }
            }

            Read(Slot.HorizonPath);
        }

        public static void Draw(GraphicsDevice Device, Camera3D Camera, WorldClock Clock, NavMapGameManager World, PlayerCharacter Who)
        {
            if (!Ready || Device == null || Camera == null)
            {
                return;
            }

            float Span = Math.Max(StepX * Math.Max(1, CountX - 1), StepZ * Math.Max(1, CountZ - 1));
            float Near = 800f;
            float Far = Math.Max(20000f, Span * 2f);
            float Scale = Far * 0.92f / 8000f;
            SkyDraw.Draw(Device, Camera, Clock, World, Near, Far, Scale);
            EnsureMesh(Device);
            if (!MeshReady)
            {
                return;
            }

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
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, Near, Far);
            Vector3 Origin = new Vector3(-(float)WorldAnchor.X, 0f, -(float)WorldAnchor.Z);
            SkyDraw.FarFogSpan = Math.Max(24000f, Span * 0.35f);
            float Haze = SkyDraw.FogSpan;
            HeightDraw.DrawSheet(Device, Vertices, Indices, Triangles, Camera.View, Projection, Origin, SkyDraw.FogStart, Haze, SkyDraw.FogColor, Vector3.One, true);
            ForestCanopy.Draw(Device, Camera.View, Projection, Origin, SkyDraw.FogStart, Haze, SkyDraw.FogColor);
            RoadRibbon.Draw(Device, Camera.View, Projection, Origin, SkyDraw.FogStart, Haze, SkyDraw.FogColor);
            RideGuide.Draw(Device, Camera.View, Projection, Origin, SkyDraw.FogStart, Haze, SkyDraw.FogColor, Who);
            TownMass.Draw(Device, Camera.View, Projection, Origin, SkyDraw.FogStart, Haze, SkyDraw.FogColor);
            Ocean.HazeSpan = Haze;
            Ocean.DrawHorizon(Device, Camera.View, Projection, Far * 0.92f);
        }

        public static int DrawReflection(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            if (!Ready)
            {
                return 0;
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
                int XCount = Math.Min(129, CountX), ZCount = Math.Min(129, CountZ);
                float XStep = StepX * (CountX - 1) / (XCount - 1);
                float ZStep = StepZ * (CountZ - 1) / (ZCount - 1);
                HeightVertex[] ArrayPoints = new HeightVertex[XCount * ZCount];
                for (int Z = 0; Z < ZCount; Z++)
                {
                    for (int X = 0; X < XCount; X++)
                    {
                        float AtX = OriginX + X * XStep, AtZ = OriginZ + Z * ZStep;
                        HeightAt(AtX, AtZ, out float Height);
                        HeightAt(Math.Max(OriginX, AtX - XStep), AtZ, out float Left);
                        HeightAt(Math.Min(OriginX + StepX * (CountX - 1), AtX + XStep), AtZ, out float Right);
                        HeightAt(AtX, Math.Max(OriginZ, AtZ - ZStep), out float Down);
                        HeightAt(AtX, Math.Min(OriginZ + StepZ * (CountZ - 1), AtZ + ZStep), out float Up);
                        Vector3 Normal = Vector3.Normalize(new Vector3((Left - Right) / Math.Max(XStep * 2, 1), 1, (Down - Up) / Math.Max(ZStep * 2, 1)));
                        float Slope = new Vector2(Normal.X, Normal.Z).Length() / Math.Max(Normal.Y, 0.001f);
                        ArrayPoints[Z * XCount + X] = new HeightVertex(new Vector3(AtX, Height, AtZ), Normal, Paint(Height, Slope));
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
        
            HeightDraw.DrawSheet(Device, ReflectionVertices, ReflectionIndices, ReflectionTriangles, View, Projection, new Vector3(-(float)WorldAnchor.X, 0, -(float)WorldAnchor.Z), SkyDraw.FogStart, SkyDraw.FogSpan, SkyDraw.FogColor, Vector3.One, true);
            return ReflectionTriangles;
        }

        static void Read(string PathName)
        {
            using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    byte[] ArrayMagic = BR.ReadBytes(4);
                    if (ArrayMagic.Length < 4 || ArrayMagic[0] != (byte)'L' || ArrayMagic[1] != (byte)'S' || ArrayMagic[2] != (byte)'H' || ArrayMagic[3] != (byte)'1')
                    {
                        return;
                    }
        
        
                    int Version = BR.ReadInt32();
                    if (Version != Format)
                    {
                        return;
                    }
        
        
                    int Wide = BR.ReadInt32();
                    int Deep = BR.ReadInt32();
                    float AtX = BR.ReadSingle();
                    float AtZ = BR.ReadSingle();
                    float Across = BR.ReadSingle();
                    float Along = BR.ReadSingle();
                    if (Wide < 2 || Deep < 2 || Wide > 513 || Deep > 513)
                    {
                        return;
                    }
        
        
                    int Count = Wide * Deep;
                    float[] ArrayDown = new float[Count];
                    for (int D = 0; D < Count; D++)
                    {
                        ArrayDown[D] = BR.ReadSingle();
                    }
        
        
                    Hold(Wide, Deep, AtX, AtZ, Across, Along, ArrayDown);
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
            int Wide = Cells(SpanX);
            int Deep = Cells(SpanZ);
            float Across = SpanX / (Wide - 1);
            float Along = SpanZ / (Deep - 1);
            float[] ArrayDown = new float[Wide * Deep];
            if (!Directory.Exists(Slot.ChunkFolder))
            {
                return false;
            }

            MapInfo Info = new MapInfo(new MapContainer("Horizon", null), null, null);
            int CachedX = int.MinValue;
            int CachedZ = int.MinValue;
            HeightField Field = null;
            bool Found = false;
            int Total = Wide * Deep;
            int Done = 0;
            for (int Z = 0; Z < Deep; Z++)
            {
                float WorldZ = AtZ + Z * Along;
                for (int X = 0; X < Wide; X++)
                {
                    Done++;
                    if ((Done & 63) == 0)
                    {
                        LifeSimLoadScreen.Report("Horizon", Done, Total);
                    }

                    float Height = SampleChunk(Slot, Info, ref Field, ref CachedX, ref CachedZ, AtX + X * Across, WorldZ);
                    if (Field != null)
                    {
                        Found = true;
                    }

                    ArrayDown[Z * Wide + X] = Height;
                }
            }

            if (!Found)
            {
                return false;
            }

            Save(Slot, Wide, Deep, AtX, AtZ, Across, Along, ArrayDown);
            return true;
        }

        static float SampleChunk(WorldSlot Slot, MapInfo Info, ref HeightField Field, ref int CachedX, ref int CachedZ, float WorldX, float WorldZ)
        {
            int ChunkX = (int)Math.Floor(WorldX / Slot.ChunkSize);
            int ChunkZ = (int)Math.Floor(WorldZ / Slot.ChunkSize);
            if (ChunkX < Slot.ChunkMinX)
            {
                ChunkX = Slot.ChunkMinX;
            }

            if (ChunkZ < Slot.ChunkMinZ)
            {
                ChunkZ = Slot.ChunkMinZ;
            }

            if (ChunkX > Slot.ChunkMaxX)
            {
                ChunkX = Slot.ChunkMaxX;
            }

            if (ChunkZ > Slot.ChunkMaxZ)
            {
                ChunkZ = Slot.ChunkMaxZ;
            }

            if (Field == null || CachedX != ChunkX || CachedZ != ChunkZ)
            {
                Field = null;
                CachedX = ChunkX;
                CachedZ = ChunkZ;
                Info.ChunkX = ChunkX;
                Info.ChunkZ = ChunkZ;
                Info.Heights = null;
                if (ChunkFile.Read(Slot, Info, true, false) && Info.Kind == GroundKind.Heightmap)
                {
                    Field = Info.Heights;
                }
            }

            if (Field == null)
            {
                return 0f;
            }

            float Height;
            float SlopeX;
            float SlopeZ;
            float LocalX = WorldX - ChunkX * Slot.ChunkSize;
            float LocalZ = WorldZ - ChunkZ * Slot.ChunkSize;
            if (Field.Sample(LocalX, LocalZ, out Height, out SlopeX, out SlopeZ))
            {
                return Height;
            }
            else
            {
                return 0f;
            }
        }

        static void Save(WorldSlot Slot, int Wide, int Deep, float AtX, float AtZ, float Across, float Along, float[] Down)
        {
            Directory.CreateDirectory(Slot.Folder);
            using (FileStream Stream = new FileStream(Slot.HorizonPath, FileMode.Create, FileAccess.Write))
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
                }
            }
        }

        static void Hold(int Wide, int Deep, float AtX, float AtZ, float Across, float Along, float[] Down)
        {
            CountX = Wide;
            CountZ = Deep;
            OriginX = AtX;
            OriginZ = AtZ;
            StepX = Across;
            StepZ = Along;
            Samples = Down;
            Ready = Down != null && Down.Length == Wide * Deep;
            MeshReady = false;
            Release();
        }

        static void EnsureMesh(GraphicsDevice Device)
        {
            if (MeshReady || !Ready || Device == null)
            {
                return;
            }

            Release();
            int Count = CountX * CountZ;
            HeightVertex[] ArrayPoints = new HeightVertex[Count];
            for (int Z = 0; Z < CountZ; Z++)
            {
                for (int X = 0; X < CountX; X++)
                {
                    int At = Z * CountX + X;
                    float Height = Samples[At];
                    float Left;
                    if (X > 0)
                    {
                        Left = Samples[At - 1];
                    }
                    else
                    {
                        Left = Height;
                    }
                    float Right;
                    if (X + 1 < CountX)
                    {
                        Right = Samples[At + 1];
                    }
                    else
                    {
                        Right = Height;
                    }
                    float Down;
                    if (Z > 0)
                    {
                        Down = Samples[At - CountX];
                    }
                    else
                    {
                        Down = Height;
                    }
                    float Up;
                    if (Z + 1 < CountZ)
                    {
                        Up = Samples[At + CountX];
                    }
                    else
                    {
                        Up = Height;
                    }
                    Vector3 Normal = new Vector3(Left - Right, StepX * 2f, Down - Up);
                    if (Normal.LengthSquared() < 0.0001f)
                    {
                        Normal = Vector3.Up;
                    }
                    else
                    {
                        Normal.Normalize();
                    }

                    float Slope = (float)Math.Sqrt((Right - Left) * (Right - Left) + (Up - Down) * (Up - Down)) / Math.Max(StepX * 2f, 1f);
                    Vector3 Position = new Vector3(OriginX + X * StepX, Height, OriginZ + Z * StepZ);
                    HeightVertex Vertex = new HeightVertex(Position, Normal, Paint(Height, Slope));
                    if (Height < Ocean.Level + 1f)
                    {
                        Vertex.Wet = 1f;
                    }
                    else
                    {
                        Vertex.Wet = 0f;
                    }
                    Vertex.Shade = 1f;
                    Vertex.Open = 1f;
                    ArrayPoints[At] = Vertex;
                }
            }

            int QuadsX = CountX - 1;
            int QuadsZ = CountZ - 1;
            int[] ArrayTris = new int[QuadsX * QuadsZ * 6];
            int Write = 0;
            for (int Z = 0; Z < QuadsZ; Z++)
            {
                for (int X = 0; X < QuadsX; X++)
                {
                    int A = Z * CountX + X;
                    int B = A + 1;
                    int C = A + CountX;
                    int D = C + 1;
                    ArrayTris[Write++] = A;
                    ArrayTris[Write++] = C;
                    ArrayTris[Write++] = B;
                    ArrayTris[Write++] = B;
                    ArrayTris[Write++] = C;
                    ArrayTris[Write++] = D;
                }
            }

            Vertices = new VertexBuffer(Device, HeightVertex.Declaration, ArrayPoints.Length, BufferUsage.WriteOnly);
            Vertices.SetData(ArrayPoints);
            Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayTris.Length, BufferUsage.WriteOnly);
            Indices.SetData(ArrayTris);
            Triangles = ArrayTris.Length / 3;
            MeshReady = true;
        }

        static Vector4 Paint(float Height, float Slope)
        {
            WorldSlot Slot2 = WorldStream.Slot;

            float? ElevationScale2 = null;

            if (Slot2 != null)
            {
                ElevationScale2 = Slot2.ElevationScale;
            }

            float? ElevationScale3 = ElevationScale2;

            float ElevationScaleOrDefault;

            if (ElevationScale3 != null)
            {
                ElevationScaleOrDefault = ElevationScale3.Value;
            }
            else
            {
                ElevationScaleOrDefault = 1f;
            }

            Height = Ocean.Level + (Height - Ocean.Level) / (ElevationScaleOrDefault);
            float Snow = Fade(Height, 26f, 46f);
            float Rock = Fade(Slope, 0.22f, 0.7f) * (1f - Snow);
            float Beach = (1f - Fade(Height, Ocean.Level + 0.3f, Ocean.Level + 4.5f)) * (1f - Fade(Slope, 0.1f, 0.38f));
            Beach *= 1f - Snow;
            float Cover = 1f - Snow - Rock;
            if (Cover < 0f)
            {
                Cover = 0f;
            }

            float Grass = Cover * (1f - Beach);
            float Dirt = Cover * Beach;
            float Sum = Grass + Dirt + Rock + Snow;
            if (Sum < 0.001f)
            {
                return new Vector4(1f, 0f, 0f, 0f);
            }

            return new Vector4(Grass / Sum, Dirt / Sum, Rock / Sum, Snow / Sum);
        }

        static float Fade(float Value, float Edge0, float Edge1)
        {
            float Span = Edge1 - Edge0;
            if (Span < 0.0001f)
            {
                if (Value >= Edge1)
                {
                    return 1f;
                }
                else
                {
                    return 0f;
                }
            }

            float T = (Value - Edge0) / Span;
            if (T < 0f)
            {
                T = 0f;
            }

            if (T > 1f)
            {
                T = 1f;
            }

            return T * T * (3f - 2f * T);
        }

        public static bool HeightAt(float WorldX, float WorldZ, out float Height)
        {
            Height = 0f;
            if (!Ready || CountX < 2 || CountZ < 2 || StepX < 0.01f || StepZ < 0.01f)
            {
                return false;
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

            float Left;
            float Right;
            float Down;
            float Up;
            HeightAt(WorldX - StepX, WorldZ, out Left);
            HeightAt(WorldX + StepX, WorldZ, out Right);
            HeightAt(WorldX, WorldZ - StepZ, out Down);
            HeightAt(WorldX, WorldZ + StepZ, out Up);
            float Rise = (float)Math.Sqrt((Right - Left) * (Right - Left) + (Up - Down) * (Up - Down));
            float Slope = Rise / Math.Max(StepX * 2f, 1f);
            Vector4 Ink = Paint(Height, Slope);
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
            if (Vertices != null)
            {
                Vertices.Dispose();
                Vertices = null;
            }

            if (Indices != null)
            {
                Indices.Dispose();
                Indices = null;
            }

            if (ReflectionVertices != null)
            {
                ReflectionVertices.Dispose();
            } ReflectionVertices = null;
            if (ReflectionIndices != null)
            {
                ReflectionIndices.Dispose();
            } ReflectionIndices = null;
            ReflectionTriangles = 0;
            Triangles = 0;
        }
    }
}
