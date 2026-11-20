using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Terrain-anchored crowns per forested chunk, drawn with the horizon. The real trees stay asleep until the chunk is loaded.
    /// </summary>
    public static class ForestCanopy
    {
        const int Format = 1;
        const float Crown = 220f;

        static VertexBuffer Vertices;
        static IndexBuffer Indices;
        static int Triangles;
        static bool MeshReady;
        static bool Ready;

        public static bool Grows(ForestRecipe Recipe, float Height, float Slope)
        {
            return Recipe != null && Recipe.HasTrees && Slope <= Recipe.MaxSlope && Height >= Recipe.MinHeight && Height <= Recipe.MaxHeight && Height >= Ocean.Level + 0.8f;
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

            if (!File.Exists(Slot.CanopyPath))
            {
                Gather(Slot);
            }

            if (File.Exists(Slot.CanopyPath))
            {
                Ready = true;
            }
        }

        public static void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint)
        {
            if (Device == null || !Ready)
            {
                return;
            }

            EnsureMesh(Device, WorldStream.Slot);
            if (!MeshReady)
            {
                return;
            }

            HeightDraw.DrawSheet(Device, Vertices, Indices, Triangles, View, Projection, Origin, FogStart, FogSpan, FogTint, new Vector3(0.45f, 0.65f, 0.4f));
        }

        static void Gather(WorldSlot Slot)
        {
            if (Slot.ChunkSize < 1f || Slot.ChunkMaxX < Slot.ChunkMinX || !Directory.Exists(Slot.ChunkFolder))
            {
                return;
            }
        
        
            List<Vector4> ListCrowns = new List<Vector4>();
            MapInfo Info = new MapInfo(new MapContainer("Canopy", null), null, null);
            int Wide = Slot.ChunkMaxX - Slot.ChunkMinX + 1;
            int Deep = Slot.ChunkMaxZ - Slot.ChunkMinZ + 1;
            int Total = Wide * Deep;
            int Done = 0;
            for (int Z = Slot.ChunkMinZ; Z <= Slot.ChunkMaxZ; Z++)
            {
                for (int X = Slot.ChunkMinX; X <= Slot.ChunkMaxX; X++)
                {
                    Done++;
                    if ((Done & 63) == 0)
                    {
                        LifeSimLoadScreen.Report("Canopy", Done, Total);
                    }
        
        
                    Info.ChunkX = X;
                    Info.ChunkZ = Z;
                    Info.Heights = null;
                    Info.Structures = new StructureWorld();
                    Info.LooseBuildings.Clear();
                    if (!ChunkFile.Read(Slot, Info, true, false) || Info.Heights == null || !GrowsAt(Info, out float Ground))
                    {
                        continue;
                    }
        
        
                    float WorldX = X * Slot.ChunkSize + Slot.ChunkSize * 0.5f;
                    float WorldZ = Z * Slot.ChunkSize + Slot.ChunkSize * 0.5f;
                    ListCrowns.Add(new Vector4(WorldX, WorldZ, Ground, Math.Max(80f, Slot.ChunkSize * 0.42f)));
                }
            }
        
        
            Directory.CreateDirectory(Slot.Folder);
            using (FileStream Stream = new FileStream(Slot.CanopyPath, FileMode.Create, FileAccess.Write))
            {
                using (BinaryWriter BW = new BinaryWriter(Stream))
                {
                    BW.Write((byte)'L');
                    BW.Write((byte)'F');
                    BW.Write((byte)'C');
                    BW.Write((byte)'1');
                    BW.Write(Format);
                    BW.Write(ListCrowns.Count);
                    for (int C = 0; C < ListCrowns.Count; C++)
                    {
                        BW.Write(ListCrowns[C].X);
                        BW.Write(ListCrowns[C].Y);
                        BW.Write(ListCrowns[C].Z);
                        BW.Write(ListCrowns[C].W);
                    }
                }
            }
        }

        static bool GrowsAt(MapInfo Info, out float Ground)
        {
            Ground = 0f;
            if (Info.Forest == null || Info.Heights == null)
            {
                return false;
            }

            float SpanX;
            if (Info.MapMapContainer != null)
            {
                SpanX = Info.MapMapContainer.SpanX;
            }
            else
            {
                SpanX = 0f;
            }
            float SpanY;
            if (Info.MapMapContainer != null)
            {
                SpanY = Info.MapMapContainer.SpanY;
            }
            else
            {
                SpanY = 0f;
            }
            if (SpanX < 1f)
            {
                SpanX = Info.Heights.Spacing * Math.Max(1, Info.Heights.SamplesX - 1);
                SpanY = Info.Heights.Spacing * Math.Max(1, Info.Heights.SamplesZ - 1);
            }

            float[] ArrayAt = new float[] { 0.5f, 0.25f, 0.75f };
            int Hits = 0;
            float Sum = 0f;
            for (int Z = 0; Z < ArrayAt.Length; Z++)
            {
                for (int X = 0; X < ArrayAt.Length; X++)
                {
                    float Height;
                    float SlopeX;
                    float SlopeY;
                    if (!Info.Heights.Sample(SpanX * ArrayAt[X], SpanY * ArrayAt[Z], out Height, out SlopeX, out SlopeY))
                    {
                        continue;
                    }

                    float Slope = (float)Math.Sqrt(SlopeX * SlopeX + SlopeY * SlopeY);
                    if (!Grows(Info.Forest, Height, Slope))
                    {
                        continue;
                    }

                    Hits++;
                    Sum += Height;
                }
            }

            if (Hits == 0)
            {
                return false;
            }

            Ground = Sum / Hits;
            return true;
        }

        static void EnsureMesh(GraphicsDevice Device, WorldSlot Slot)
        {
            if (MeshReady || Device == null || Slot == null || !File.Exists(Slot.CanopyPath))
            {
                return;
            }
        
        
            List<HeightVertex> ListPoints = new List<HeightVertex>();
            List<int> ListTris = new List<int>();
            Vector4 Leaf = new Vector4(0.72f, 0.16f, 0.08f, 0.04f);
            using (FileStream Stream = new FileStream(Slot.CanopyPath, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    byte[] ArrayMagic = BR.ReadBytes(4);
                    if (ArrayMagic.Length < 4 || ArrayMagic[0] != (byte)'L' || ArrayMagic[1] != (byte)'F' || ArrayMagic[2] != (byte)'C' || ArrayMagic[3] != (byte)'1' || BR.ReadInt32() != Format)
                    {
                        return;
                    }
        
        
                    int Count = BR.ReadInt32();
                    if (Count < 0 || Count > 200000)
                    {
                        return;
                    }
        
        
                    for (int I = 0; I < Count; I++)
                    {
                        float X = BR.ReadSingle();
                        float Z = BR.ReadSingle();
                        float Ground = BR.ReadSingle();
                        float Half = BR.ReadSingle();
                        AddCrown(ListPoints, ListTris, X, Z, Half, Ground, Leaf);
                    }
                }
            }
        
        
            if (ListTris.Count < 3)
            {
                return;
            }
        
        
            Vertices = new VertexBuffer(Device, HeightVertex.Declaration, ListPoints.Count, BufferUsage.WriteOnly);
            Vertices.SetData(ListPoints.ToArray());
            Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ListTris.Count, BufferUsage.WriteOnly);
            Indices.SetData(ListTris.ToArray());
            Triangles = ListTris.Count / 3;
            MeshReady = true;
        }

        static void AddCrown(List<HeightVertex> Points, List<int> Tris, float X, float Z, float Half, float Ground, Vector4 Leaf)
        {
            const int Sides = 8;
            if (HorizonSheet.HeightAt(X, Z, out float CenterGround))
            {
                Ground = CenterGround;
            }
        
            int Start = Points.Count;
            Points.Add(new HeightVertex(new Vector3(X, Ground + Crown, Z), Vector3.Up, Leaf));
            for (int I = 0; I < Sides; I++)
            {
                float Angle = I * MathHelper.TwoPi / Sides;
                float Dx = (float)Math.Cos(Angle), Dz = (float)Math.Sin(Angle);
                float Px = X + Dx * Half, Pz = Z + Dz * Half;
                float Floor;
                if (HorizonSheet.HeightAt(Px, Pz, out float Height))
                {
                    Floor = Height;
                }
                else
                {
                    Floor = Ground;
                }
                // The skirt meets the terrain at every corner, including on slopes.
                Points.Add(new HeightVertex(new Vector3(Px, Floor + Crown * 0.45f, Pz), Vector3.Normalize(new Vector3(Dx, 1f, Dz)), Leaf));
                Points.Add(new HeightVertex(new Vector3(Px, Floor - 4f, Pz), new Vector3(Dx, 0f, Dz), Leaf));
            }
        
            for (int I = 0; I < Sides; I++)
            {
                int A = Start + 1 + I * 2;
                int B = Start + 1 + ((I + 1) % Sides) * 2;
                Tris.Add(Start);
                Tris.Add(B);
                Tris.Add(A);
                Tris.Add(A);
                Tris.Add(B);
                Tris.Add(B + 1);
                Tris.Add(A);
                Tris.Add(B + 1);
                Tris.Add(A + 1);
            }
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

            Triangles = 0;
        }
    }
}
