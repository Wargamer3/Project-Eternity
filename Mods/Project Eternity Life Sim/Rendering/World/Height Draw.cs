using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class HeightDraw
    {
        static Effect Effect;
        static Texture2D Noise;
        static Texture2D ColorAtlas;
        static Texture2D NormalAtlas;
        static Texture2D RoughAtlas;
        static bool Failed;
        sealed class ChunkMesh : IDisposable
        {
            public MapInfo Info;
            public HeightField Field;
            public VertexBuffer Vertices;
            public IndexBuffer Indices;
            public HeightVertex[] Scratch;
            public HeightVertex[] Source;
            public int[] SourceIndices;
            public int Revision = -1;
            public float[] Shade;
            public float[] Open;
            public int Wet;
            public readonly List<DetailMesh> Details;
            public DetailMesh ActiveDetail;

            public ChunkMesh()
            {
                Details = new List<DetailMesh>();
            }

            public void ReleaseDetail()
            {
                foreach (DetailMesh Detail in Details)
                {
                    Detail.Dispose();
                }
            
                Details.Clear();
                ActiveDetail = null;
            }

            public void Dispose()
            {
                ReleaseDetail();
                if (Vertices != null)
                {
                    Vertices.Dispose();
                }
                if (Indices != null)
                {
                    Indices.Dispose();
                }
            }
        }

        sealed class DetailMesh : IDisposable
        {
            public FootprintBuild PendingFootprints;
            public int FootprintRevision;
            public Vector2 FootprintEye;
            public VertexBuffer Vertices;
            public IndexBuffer Indices;
            public int Revision = -1, Wet, Used;
            public Vector2 Eye;
            public float[] Shade, Open;
            public void Dispose()
            {
                if (Vertices != null)
                {
                    Vertices.Dispose();
                }
                if (Indices != null)
                {
                    Indices.Dispose();
                }
            }
        }

        sealed class FootprintBuild
        {
            static int PendingCount;
            readonly HeightField Field;
            readonly HeightVertex[] ArraySource;
            readonly Vector2 Eye;
            readonly Vector2 Origin;
            readonly List<GroundFootprints.Impression> ListFootprints;
            public readonly int Revision;
            public HeightVertex[] ArrayVertices;
            public int[] ArrayIndices;
            public volatile bool Complete;
            public Exception Failure;

            public FootprintBuild(HeightField SourceField, HeightVertex[] Source, Vector2 Eye, Vector2 Origin, List<GroundFootprints.Impression> ListFootprints)
            {
                Field = new HeightField();
                Field.SamplesX = SourceField.SamplesX;
                Field.SamplesZ = SourceField.SamplesZ;
                Field.Spacing = SourceField.Spacing;
                if (SourceField.Excavation != null)
                {
                    Field.Excavation = new TerrainExcavation();
                    Field.Excavation.ListCuts.AddRange(SourceField.Excavation.ListCuts);
                }
                Field.DrawIndices = new int[SourceField.DrawIndices.Length];
                Array.Copy(SourceField.DrawIndices, Field.DrawIndices, Field.DrawIndices.Length);
                ArraySource = new HeightVertex[Source.Length];
                Array.Copy(Source, ArraySource, Source.Length);
                this.Eye = Eye;
                this.Origin = Origin;
                this.ListFootprints = ListFootprints;
                Revision = GroundFootprints.Revision;
            }

            public static bool Reserve()
            {
                if (Interlocked.Increment(ref PendingCount) <= 2)
                {
                    return true;
                }
                Interlocked.Decrement(ref PendingCount);
                return false;
            }

            public void Build()
            {
                try
                {
                    TerrainDetail.Build(Field, ArraySource, Eye, Origin, ListFootprints, out ArrayVertices, out ArrayIndices);
                }
                catch (Exception Error)
                {
                    Failure = Error;
                }
                finally
                {
                    Complete = true;
                    Interlocked.Decrement(ref PendingCount);
                }
            }
        }

        static readonly Dictionary<MapInfo, ChunkMesh> Cache;
        static readonly HashSet<MapInfo> Retained;
        static readonly List<MapInfo> Released;
        static readonly List<ChunkMesh> Shown;
        static readonly List<Structure> RoofStructures;
        static readonly List<PieceGroup> RoofGroups;
        static int DetailedChunks, DetailBuilds, DetailFrame;
        public static int DetailTriangles { get; private set; }
        public static int UploadedVertices { get; private set; }
        public static int UploadedIndices { get; private set; }

        static HeightDraw()
        {
            Cache = new Dictionary<MapInfo, ChunkMesh>();
            Retained = new HashSet<MapInfo>();
            Released = new List<MapInfo>();
            Shown = new List<ChunkMesh>();
            RoofStructures = new List<Structure>();
            RoofGroups = new List<PieceGroup>();
        }


        public static void Draw(GraphicsDevice Device, MapInfo Info, Matrix View, Matrix Projection)
        {
            if (Device == null || Info == null || Info.Heights == null || Info.Heights.DrawVertices == null || Info.Heights.DrawVertices.Length == 0)
            {
                return;
            }

            Ensure(Device);
            if (Failed || Effect == null)
            {
                return;
            }

            ShadeBed(Info);
            BindFrame(Device, View, Projection, ChunkOrigin.Near(Info));
            foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, Info.Heights.DrawVertices, 0, Info.Heights.DrawVertices.Length, Info.Heights.DrawIndices, 0, Info.Heights.DrawIndices.Length / 3, HeightVertex.Declaration);
            }
        }

        public static void DrawDepth(GraphicsDevice Device, MapInfo Info, Matrix View, Matrix Projection)
        {
            if (Device == null || Info == null || Info.Heights == null || Info.Heights.DrawVertices == null || Info.Heights.DrawVertices.Length == 0)
            {
                return;
            }
        
        
            Ensure(Device);
            if (Failed || Effect == null || Effect.Techniques["Depth"] == null)
            {
                return;
            }
        
        
            Effect.Parameters["WorldViewProj"].SetValue(View * Projection);
            Effect.Parameters["ChunkOrigin"].SetValue(ChunkOrigin.Near(Info));
            Effect.CurrentTechnique = Effect.Techniques["Depth"];
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            HeightField Field = Info.Heights;
            if (!Cache.TryGetValue(Info, out ChunkMesh Chunk) || (Chunk.Vertices != null && Chunk.Vertices.GraphicsDevice != Device))
            {
                if (Chunk != null)
                {
                    Chunk.Dispose();
                }
                Chunk = new ChunkMesh
                { Info = Info };
                Cache[Info] = Chunk;
            }
        
            bool Geometry = Chunk.Field != Field || Chunk.Revision != Field.Revision || Chunk.Source != Field.DrawVertices;
            if (Geometry)
            {
                Chunk.ReleaseDetail();
            }
        
            bool Topology = Chunk.SourceIndices != Field.DrawIndices;
            if (Chunk.Vertices == null || Chunk.Vertices.IsDisposed || Chunk.Vertices.VertexCount != Field.DrawVertices.Length)
            {
                if (Chunk.Vertices != null)
                {
                    Chunk.Vertices.Dispose();
                }
                Chunk.Vertices = new VertexBuffer(Device, HeightVertex.Declaration, Field.DrawVertices.Length, BufferUsage.WriteOnly);
                Geometry = true;
            }
        
            if (Chunk.Indices == null || Chunk.Indices.IsDisposed || Chunk.Indices.IndexCount != Field.DrawIndices.Length)
            {
                if (Chunk.Indices != null)
                {
                    Chunk.Indices.Dispose();
                }
                Chunk.Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, Field.DrawIndices.Length, BufferUsage.WriteOnly);
                Topology = true;
            }
        
            if (Geometry)
            {
                Chunk.Vertices.SetData(Field.DrawVertices);
                Chunk.Field = Field;
                Chunk.Revision = Field.Revision;
                Chunk.Source = Field.DrawVertices;
                // Material data is filled when this chunk enters the color view.
                Chunk.Shade = null;
                Chunk.Open = null;
            }
        
            if (Topology)
            {
                Chunk.Indices.SetData(Field.DrawIndices);
                Chunk.SourceIndices = Field.DrawIndices;
            }
        
            DrawChunk(Device, Chunk);
        
            Effect.CurrentTechnique = Effect.Techniques["Height"];
        }

        public static void DrawLoaded(GraphicsDevice Device, IList<MapInfo> Maps, Matrix View, Matrix Projection)
        {
            Shown.Clear();
            DetailedChunks = DetailTriangles = DetailBuilds = 0;
            DetailFrame++;
            Retained.Clear();
            UploadedVertices = 0;
            UploadedIndices = 0;
            if (Device == null)
            {
                return;
            }
        
        
            Ensure(Device);
            if (Failed || Effect == null)
            {
                return;
            }
        
        
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            Vector3 Eye = Matrix.Invert(View).Translation;
            if (Maps != null)
            {
                foreach (MapInfo Info in Maps)
                {
                    HeightField Field = FieldOf(Info);
                    if (Field == null)
                    {
                        continue;
                    }
        
                    Retained.Add(Info);
                    Vector3 Origin = ChunkOrigin.Near(Info);
                    BoundingBox Bounds = new BoundingBox(Origin + new Vector3(0f, Field.MinimumHeight, 0f), Origin + new Vector3((Field.SamplesX - 1) * Field.Spacing, Field.MaximumHeight, (Field.SamplesZ - 1) * Field.Spacing));
                    if (!Sight.Intersects(Bounds))
                    {
                        continue;
                    }
        
        
                    ChunkMesh Chunk = HoldChunk(Device, Info, Field);
                    HoldDetail(Device, Chunk, Eye - Origin, Matrix.Invert(View).Forward);
                    Shown.Add(Chunk);
                    BindFrame(Device, View, Projection, Origin);
                    DrawChunk(Device, Chunk, true);
                }
            }
        
        
            // Release GPU buffers as chunks leave streaming reach, rather than
            // retaining every terrain mesh visited during the session.
            Released.Clear();
            foreach (MapInfo Info in Cache.Keys)
            {
                if (!Retained.Contains(Info))
                {
                    Released.Add(Info);
                }
            }
        
            foreach (MapInfo Info in Released)
            {
                SunShade.Release(Cache[Info].Field);
                GroundOpen.Release(Cache[Info].Field);
                Cache[Info].Dispose();
                Cache.Remove(Info);
            }
        }

        public static void DrawReflection(GraphicsDevice Device, IList<MapInfo> Maps, Matrix View, Matrix Projection, out int Drawn, out int Triangles, int Budget = WaterReflection.MaximumTriangles)
        {
            Drawn = Triangles = 0;
            Ensure(Device);
            if (Failed || Effect == null)
            {
                return;
            }
        
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            foreach (MapInfo Info in Maps)
            {
                HeightField Field = FieldOf(Info);
                if (Field == null)
                {
                    continue;
                }
        
                Vector3 Origin = ChunkOrigin.Near(Info);
                if (!Sight.Intersects(new BoundingBox(Origin + new Vector3(0, Field.MinimumHeight, 0), Origin + new Vector3((Field.SamplesX - 1) * Field.Spacing, Field.MaximumHeight,
                    (Field.SamplesZ - 1) * Field.Spacing))))
                {
                    continue;
                }
        
                int Count = Field.DrawIndices.Length / 3;
                if (Triangles + Count > Budget)
                {
                    continue;
                }
        
                ChunkMesh Chunk = HoldChunk(Device, Info, Field);
                BindFrame(Device, View, Projection, Origin);
                Effect.CurrentTechnique = Effect.Techniques["Plain"];
                if (Effect.Parameters["SheetTint"] != null)
                {
                    Effect.Parameters["SheetTint"].SetValue(Vector3.One);
                }
                DrawChunk(Device, Chunk);
                Triangles += Count;
                Drawn++;
            }
        }

        public static bool DrawDepthLoaded(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            if (Device == null || Shown.Count == 0 || Effect == null || Failed)
            {
                return false;
            }
        
            Effect.Parameters["WorldViewProj"].SetValue(View * Projection);
            Effect.CurrentTechnique = Effect.Techniques["Depth"];
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            foreach (ChunkMesh Chunk in Shown)
            {
                Effect.Parameters["ChunkOrigin"].SetValue(ChunkOrigin.Near(Chunk.Info));
                DrawChunk(Device, Chunk, true);
            }
        
            return true;
        }

        static void HoldDetail(GraphicsDevice Device, ChunkMesh Chunk, Vector3 Eye, Vector3 Forward)
        {
            Chunk.ActiveDetail = null;
            for (int I = Chunk.Details.Count - 1; I >= 0; I--)
            {
                if (DetailFrame - Chunk.Details[I].Used > 120)
                {
                    Chunk.Details[I].Dispose();
                    Chunk.Details.RemoveAt(I);
                }
            }
        
            HeightField Field = Chunk.Field;
            if (Field.Excavation != null && Field.Excavation.ListCuts.Count > 0 && GroundFootprints.Count == 0)
            {
                return;
            }
        
            Vector2 Center = new Vector2(MathHelper.Clamp(Eye.X, 0, (Field.SamplesX - 1) * Field.Spacing), MathHelper.Clamp(Eye.Z, 0, (Field.SamplesZ - 1) * Field.Spacing));
            if ((Field.Spacing <= TerrainDetail.Step && GroundFootprints.Count == 0) || Vector2.DistanceSquared(Center, new Vector2(Eye.X, Eye.Z)) > TerrainDetail.Reach * TerrainDetail.Reach
                || DetailedChunks >= 4)
            {
                return;
            }
        
            DetailedChunks++;
            Vector2 Key = new Vector2((float)Math.Floor(Eye.X / 512f) * 512f + 256f, (float)Math.Floor(Eye.Z / 512f) * 512f + 256f);
            float GroundHeight;
            float SlopeX;
            float SlopeY;
            if (!Field.Sample(Center.X, Center.Y, out GroundHeight, out SlopeX, out SlopeY))
            {
                GroundHeight = Field.MinimumHeight;
            }
        
            float Ahead = 128f;
            if (Forward.Y < -0.1f)
            {
                Ahead = MathHelper.Clamp((Eye.Y - GroundHeight) / -Forward.Y, 0f, 512f);
            }
        
            Vector3 Focus = Eye + Forward * Ahead;
            Vector2 FootprintEye = new Vector2(Convert.ToSingle(Math.Floor(Focus.X / 64f) * 64f + 32f), Convert.ToSingle(Math.Floor(Focus.Z / 64f) * 64f + 32f));
            DetailMesh Mesh = Chunk.Details.Find(Item => Item.Eye == Key);
            bool Rebuild = Mesh == null || Mesh.Revision != Field.Revision || Mesh.Wet != Chunk.Wet || Mesh.Shade != Chunk.Shade || Mesh.Open != Chunk.Open;
            if (Mesh != null && Mesh.PendingFootprints != null)
            {
                Rebuild = true;
            }
        
            if (Mesh != null && Mesh.FootprintRevision != GroundFootprints.Revision)
            {
                Rebuild = true;
            }
        
            if (Mesh != null && GroundFootprints.Count > 0 && Mesh.FootprintEye != FootprintEye)
            {
                Rebuild = true;
            }
        
            if (Rebuild && DetailBuilds >= 1)
            {
                return; // spread camera/lighting changes across frames
            }
        
            if (Rebuild)
            {
                DetailBuilds++;
                Vector3 Origin = ChunkOrigin.Shift(Chunk.Info);
                Vector2 GroundOrigin = new Vector2(Origin.X, Origin.Z);
                List<GroundFootprints.Impression> ListFootprints = GroundFootprints.Nearby(GroundOrigin, FootprintEye);
                HeightVertex[] ArrayPoints;
                int[] ArrayFaces;
                if (Mesh == null)
                {
                    if (Chunk.Details.Count >= 4)
                    {
                        DetailMesh Oldest = Chunk.Details[0];
                        foreach (DetailMesh Item in Chunk.Details)
                        {
                            if (Item.Used < Oldest.Used)
                            {
                                Oldest = Item;
                            }
                        }
        
                        Oldest.Dispose();
                        Chunk.Details.Remove(Oldest);
                    }
        
                    Mesh = new DetailMesh
                    { Eye = Key };
                    Chunk.Details.Add(Mesh);
                }
        
                int FootprintRevision = GroundFootprints.Revision;
                Mesh.Used = DetailFrame;
                if (ListFootprints.Count > 0)
                {
                    FootprintBuild Job = Mesh.PendingFootprints;
                    if (Job == null)
                    {
                        if (FootprintBuild.Reserve())
                        {
                            // Initialize authored height samples before either worker reads them.
                            TerrainMaterials.Relief(GroundOrigin, Chunk.Scratch[0]);
                            Job = new FootprintBuild(Field, Chunk.Scratch, Key, GroundOrigin, ListFootprints);
                            Mesh.PendingFootprints = Job;
                            Mesh.FootprintEye = FootprintEye;
                            Mesh.Revision = Field.Revision;
                            Mesh.Wet = Chunk.Wet;
                            Mesh.Shade = Chunk.Shade;
                            Mesh.Open = Chunk.Open;
                            Thread Worker = new Thread(Job.Build);
                            Worker.IsBackground = true;
                            Worker.Start();
                        }
                    }
        
                    if (Job == null || !Job.Complete)
                    {
                        if (Mesh.Vertices != null)
                        {
                            Mesh.Used = DetailFrame;
                            Chunk.ActiveDetail = Mesh;
                            DetailTriangles += Mesh.Indices.IndexCount / 3;
                        }
        
                        return;
                    }
        
                    Mesh.PendingFootprints = null;
                    if (Job.Failure != null)
                    {
                        Trace.TraceWarning("Sand footprint mesh: " + Job.Failure.Message);
                        return;
                    }
        
                    bool Changed = Mesh.Revision != Field.Revision || Mesh.Wet != Chunk.Wet || Mesh.Shade != Chunk.Shade || Mesh.Open != Chunk.Open;
                    if (Changed)
                    {
                        return;
                    }
        
                    ArrayPoints = Job.ArrayVertices;
                    ArrayFaces = Job.ArrayIndices;
                    FootprintRevision = Job.Revision;
                }
                else
                {
                    Mesh.PendingFootprints = null;
                    TerrainDetail.Build(Field, Chunk.Scratch, Key, GroundOrigin, ListFootprints, out ArrayPoints, out ArrayFaces);
                    Mesh.FootprintEye = FootprintEye;
                }
        
                Mesh.Dispose();
                Mesh.Vertices = new VertexBuffer(Device, HeightVertex.Declaration, ArrayPoints.Length, BufferUsage.WriteOnly);
                Mesh.Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayFaces.Length, BufferUsage.WriteOnly);
                Mesh.Vertices.SetData(ArrayPoints);
                Mesh.Indices.SetData(ArrayFaces);
                Mesh.Revision = Field.Revision;
                Mesh.Wet = Chunk.Wet;
                Mesh.Shade = Chunk.Shade;
                Mesh.Open = Chunk.Open;
                Mesh.FootprintRevision = FootprintRevision;
                UploadedVertices += ArrayPoints.Length;
                UploadedIndices += ArrayFaces.Length;
            }
        
            Mesh.Used = DetailFrame;
            Chunk.ActiveDetail = Mesh;
            DetailTriangles += Mesh.Indices.IndexCount / 3;
        }

        static void DrawChunk(GraphicsDevice Device, ChunkMesh Chunk, bool Detail = false)
        {
            DetailMesh Mesh;
            if (Detail)
            {
                Mesh = Chunk.ActiveDetail;
            }
            else
            {
                Mesh = null;
            }
            VertexBuffer SelectedvertexBuffer;

            if (Mesh != null)
            {
                SelectedvertexBuffer = Mesh.Vertices;
            }
            else
            {
                SelectedvertexBuffer = Chunk.Vertices;
            }

            Device.SetVertexBuffer(SelectedvertexBuffer);
            if (Mesh != null)
            {
                Device.Indices = Mesh.Indices;
            }
            else
            {
                Device.Indices = Chunk.Indices;
            }
            foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Device.Indices.IndexCount / 3);
            }
        }

        static ChunkMesh HoldChunk(GraphicsDevice Device, MapInfo Info, HeightField Field)
        {
            if (!Cache.TryGetValue(Info, out ChunkMesh Chunk) || (Chunk.Vertices != null && Chunk.Vertices.GraphicsDevice != Device))
            {
                if (Chunk != null)
                {
                    Chunk.Dispose();
                }
                Chunk = new ChunkMesh
                { Info = Info };
                Cache[Info] = Chunk;
            }
        
            float[] ArrayShade = SunShade.For(Info);
            float[] ArrayOpen = GroundOpen.For(Info);
            int Wet = WetKey(Info);
            bool Geometry = Chunk.Field != Field || Chunk.Revision != Field.Revision || Chunk.Source != Field.DrawVertices;
            if (Geometry)
            {
                Chunk.ReleaseDetail();
            }
        
            bool Topology = Chunk.SourceIndices != Field.DrawIndices;
            if (Chunk.Vertices == null || Chunk.Vertices.IsDisposed || Chunk.Vertices.VertexCount != Field.DrawVertices.Length)
            {
                if (Chunk.Vertices != null)
                {
                    Chunk.Vertices.Dispose();
                }
                Chunk.Vertices = new VertexBuffer(Device, HeightVertex.Declaration, Field.DrawVertices.Length, BufferUsage.WriteOnly);
                Geometry = true;
            }
        
            if (Chunk.Indices == null || Chunk.Indices.IsDisposed || Chunk.Indices.IndexCount != Field.DrawIndices.Length)
            {
                if (Chunk.Indices != null)
                {
                    Chunk.Indices.Dispose();
                }
                Chunk.Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, Field.DrawIndices.Length, BufferUsage.WriteOnly);
                Topology = true;
            }
        
            if (Topology)
            {
                Chunk.Indices.SetData(Field.DrawIndices);
                UploadedIndices += Field.DrawIndices.Length;
            }
        
            if (Geometry || Chunk.Shade != ArrayShade || Chunk.Open != ArrayOpen || Chunk.Wet != Wet)
            {
                if (Chunk.Scratch == null || Chunk.Scratch.Length != Field.DrawVertices.Length)
                {
                    Chunk.Scratch = new HeightVertex[Field.DrawVertices.Length];
                }
        
                Vector3 Shift = ChunkOrigin.Shift(Info);
                bool HasWater = Info.Water != null && Info.Water.Count > 0;
                for (int S = 0; S < Chunk.Scratch.Length; S++)
                {
                    HeightVertex Vertex = Field.DrawVertices[S];
                    Vertex.Wet = Soaked(WetAt(Info, Field, S, HasWater), Climate.Now.WetGround, Vertex.Position.X + Shift.X, Vertex.Position.Z + Shift.Z);
                    if (S < ArrayShade.Length)
                    {
                        Vertex.Shade = ArrayShade[S];
                    }
                    else
                    {
                        Vertex.Shade = 1f;
                    }
                    if (S < ArrayOpen.Length)
                    {
                        Vertex.Open = ArrayOpen[S];
                    }
                    else
                    {
                        Vertex.Open = 1f;
                    }
                    Chunk.Scratch[S] = SnowCover.Cover(Vertex, Shift);
                }
        
                Chunk.Vertices.SetData(Chunk.Scratch);
                UploadedVertices += Chunk.Scratch.Length;
            }
        
            Chunk.Field = Field;
            Chunk.Revision = Field.Revision;
            Chunk.Source = Field.DrawVertices;
            Chunk.SourceIndices = Field.DrawIndices;
            Chunk.Shade = ArrayShade;
            Chunk.Open = ArrayOpen;
            Chunk.Wet = Wet;
            return Chunk;
        }

        static HeightField FieldOf(MapInfo Info)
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
            if (Field == null || Field.DrawVertices == null || Field.DrawVertices.Length == 0 || Field.DrawIndices == null || Field.DrawIndices.Length < 3)
            {
                return null;
            }

            return Field;
        }

        static int WetKey(MapInfo Info)
        {
            int Key;
            if (Info == null || Info.Water == null)
            {
                Key = 1;
            }
            else
            {
                Key = Info.Water.Count + 1;
            }
            int Volumes;
            if (Info == null || Info.Water == null)
            {
                Volumes = 0;
            }
            else
            {
                Volumes = Info.Water.Count;
            }
            for (int W = 0; W < Volumes; W++)
            {
                WaterVolume Volume = Info.Water[W];
                if (Volume == null)
                {
                    continue;
                }

                Key = Mix(Key, (int)Volume.Kind);
                Key = Mix(Key, Volume.Start.X);
                Key = Mix(Key, Volume.Start.Y);
                Key = Mix(Key, Volume.Start.Z);
                Key = Mix(Key, Volume.End.X);
                Key = Mix(Key, Volume.End.Y);
                Key = Mix(Key, Volume.End.Z);
                Key = Mix(Key, Volume.Radius);
                Key = Mix(Key, Volume.Width);
                Key = Mix(Key, Volume.Depth);
                Key = Mix(Key, Volume.Cell);
                int[] ArrayCells = Volume.LakeCells;
                int SelectedValue;

                if (ArrayCells == null)
                {
                    SelectedValue = 0;
                }
                else
                {
                    SelectedValue = ArrayCells.Length;
                }

                Key = Mix(Key, SelectedValue);
                if (ArrayCells != null)
                {
                    for (int C = 0; C < ArrayCells.Length; C++)
                    {
                        Key = Mix(Key, ArrayCells[C]);
                    }
                }
            }

            Key = Mix(Key, (int)(Climate.Now.WetGround * 20f));
            Key = Mix(Key, SnowCover.Revision);
            Key = Mix(Key, Convert.ToInt32(Math.Floor(SnowCover.Fallen * 8f)));
            Key = Mix(Key, RoofStamp(Info));
            return Key;
        }

        static int RoofStamp(MapInfo Info)
        {
            if (Info == null)
            {
                return 0;
            }

            RoofGroups.Clear();
            StructureWorld.Near(Info, 0f, RoofStructures, RoofGroups);
            int Key = 0;
            foreach (PieceGroup ActiveGroup in RoofGroups)
            {
                Key = Mix(Key, ActiveGroup.Buildings.Count);
                foreach (BuildingItem Box in ActiveGroup.Buildings)
                {
                    if (Box == null || Box.Kind != BuildingKind.Floor || Box.Floor <= 0)
                    {
                        continue;
                    }

                    Key = Mix(Key, Box.Floor);
                    Key = Mix(Key, Box.Position.X + ActiveGroup.Shift.X);
                    Key = Mix(Key, Box.Position.Y + ActiveGroup.Shift.Y);
                    Key = Mix(Key, Box.Width);
                    Key = Mix(Key, Box.Length);
                    Key = Mix(Key, Box.Angle);
                }
            }

            return Key;
        }

        static float Soaked(float Water, float Rain, float WorldX, float WorldZ)
        {
            if (Water >= 0.5f)
            {
                return 1f;
            }

            if (Rain <= 0.02f || WeatherDraw.CeilingAbove(WorldX, WorldZ, 0))
            {
                return 0f;
            }

            return Rain * ForestScatter.Shade(WorldX, WorldZ);
        }

        static int Mix(int Key, int Value)
        {
            return unchecked(Key * 31 + Value);
        }

        static int Mix(int Key, float Value)
        {
            return Mix(Key, BitConverter.SingleToInt32Bits(Value));
        }

        static float WetAt(MapInfo Info, HeightField Field, int Index, bool HasWater)
        {
            if (!HasWater)
            {
                return 0f;
            }

            float LocalX = Field.DrawVertices[Index].Position.X;
            float LocalY = Field.DrawVertices[Index].Position.Z;
            for (int W = 0; W < Info.Water.Count; W++)
            {
                WaterVolume Volume = Info.Water[W];
                if (Volume != null && Volume.Covers(Field, LocalX, LocalY))
                {
                    return 1f;
                }
            }

            return 0f;
        }

        static void BindFrame(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin)
        {
            Effect.Parameters["SnowSeason"].SetValue(0f);
            Effect.Parameters["SnowOceanLevel"].SetValue(Ocean.Level);
            Effect.Parameters["WorldViewProj"].SetValue(View * Projection);
            Effect.Parameters["ChunkOrigin"].SetValue(Origin);
            if (Effect.Parameters["SheetTint"] != null)
            {
                Effect.Parameters["SheetTint"].SetValue(Vector3.One);
            }
            Effect.Parameters["TileMeters"].SetValue(TerrainMaterials.TileSize);
            if (Effect.Parameters["ElevationScale"] != null)
            {
                EffectParameter SelectedEffectParameterBeforeSelection = Effect.Parameters["ElevationScale"];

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

                SelectedEffectParameterBeforeSelection.SetValue(Math.Max(1f, ElevationScaleOrDefault));
            }
            Matrix Inverse = Matrix.Invert(View);
            EffectParameter Eye = Effect.Parameters["Eye"];
            if (Eye != null)
            {
                Eye.SetValue(Inverse.Translation);
            }

            EffectParameter Sun = Effect.Parameters["SunDir"];
            if (Sun != null)
            {
                Sun.SetValue(SkyDraw.SunDirection);
            }

            EffectParameter Fog = Effect.Parameters["FogColor"];
            if (Fog != null)
            {
                Fog.SetValue(SkyDraw.FogColor);
            }

            LifeSimRenderResources.Get(Effect.GraphicsDevice).Shadows.Apply(Effect);
            LampGlow.Apply(Effect);
            // The full surface shader also supplies normal maps, rain and tiled
            // lamps. CascadeCast already disables shadow sampling when needed.
            Effect.CurrentTechnique = Effect.Techniques["Height"];
            EffectParameter Clouds = Effect.Parameters["Cloud"];
            if (Clouds != null)
            {
                Clouds.SetValue(SkyDraw.Cover);
            }

            EffectParameter CloudClock = Effect.Parameters["CloudTime"];
            if (CloudClock != null)
            {
                CloudClock.SetValue(SkyDraw.CloudClock);
            }

            EffectParameter Rain = Effect.Parameters["RainWet"];
            if (Rain != null)
            {
                Rain.SetValue(Climate.Now.WetGround);
            }

            EffectParameter Bolt = Effect.Parameters["Flash"];
            if (Bolt != null)
            {
                Bolt.SetValue(WeatherDraw.Light);
            }

            EffectParameter Disks = Effect.Parameters["Contacts"];
            if (Disks != null)
            {
                Disks.SetValue(Occlusion.Contacts);
            }

            EffectParameter DiskCount = Effect.Parameters["ContactCount"];
            if (DiskCount != null)
            {
                DiskCount.SetValue(Occlusion.Count);
            }

            Bind("Noise", Noise);
            Bind("ColorAtlas", ColorAtlas);
            Bind("NormalAtlas", NormalAtlas);
            Bind("RoughAtlas", RoughAtlas);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            for (int S = 0; S < 4; S++)
            {
                Device.SamplerStates[S] = SamplerState.LinearWrap;
            }

            SetFog(SkyDraw.FogStart, SkyDraw.FogSpan);
        }

        public static void SetFog(float Start, float Span)
        {
            if (Effect == null)
            {
                return;
            }

            EffectParameter StartParam = Effect.Parameters["FogStart"];
            if (StartParam != null)
            {
                StartParam.SetValue(Start);
            }

            EffectParameter SpanParam = Effect.Parameters["FogSpan"];
            if (SpanParam != null)
            {
                SpanParam.SetValue(Span);
            }
        }

        public static void DrawSheet(GraphicsDevice Device, VertexBuffer Vertices, IndexBuffer Indices, int SheetTriangles, Matrix View, Matrix Projection, Vector3 Origin, float FogStart,
            float FogSpan, Vector3 FogTint, Vector3? SurfaceTint = null, bool SeasonalSnow = false)
        {
            if (Device == null || Vertices == null || Indices == null || SheetTriangles < 1)
            {
                return;
            }

            Ensure(Device);
            if (Failed || Effect == null)
            {
                return;
            }

            BindFrame(Device, View, Projection, Origin);
            if (SeasonalSnow)
            {
                Effect.Parameters["SnowSeason"].SetValue(MathHelper.Clamp(SnowCover.SurfaceDepth / 0.5f, 0f, 1f));
            }
            if (Effect.Parameters["SheetTint"] != null)
            {
                Vector3? SurfaceTint2 = SurfaceTint;

                Vector3 SurfaceTintOrDefault;

                if (SurfaceTint2 != null)
                {
                    SurfaceTintOrDefault = SurfaceTint2.Value;
                }
                else
                {
                    SurfaceTintOrDefault = Vector3.One;
                }

                Effect.Parameters["SheetTint"].SetValue(SurfaceTintOrDefault);
            }
            SetFog(FogStart, FogSpan);
            EffectParameter Tint = Effect.Parameters["FogColor"];
            if (Tint != null)
            {
                Tint.SetValue(FogTint);
            }

            EffectTechnique Plain = Effect.Techniques["Plain"];
            if (Plain != null)
            {
                Effect.CurrentTechnique = Plain;
            }

            Device.SetVertexBuffer(Vertices);
            Device.Indices = Indices;
            foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, SheetTriangles);
            }
        }

        static void ShadeBed(MapInfo Info)
        {
            HeightField Field = Info.Heights;
            HeightVertex[] ArrayVertices = Field.DrawVertices;
            if (ArrayVertices == null || Field.SamplesX < 1)
            {
                return;
            }

            bool HasWater = Info.Water != null && Info.Water.Count > 0;
            float[] ArrayShade = SunShade.For(Info);
            float[] ArrayOpen = GroundOpen.For(Info);
            float Rain = Climate.Now.WetGround;
            Vector3 Shift = ChunkOrigin.Shift(Info);
            for (int V = 0; V < ArrayVertices.Length; V++)
            {
                HeightVertex Vertex = ArrayVertices[V];
                Vertex.Wet = Soaked(WetAt(Info, Field, V, HasWater), Rain, Vertex.Position.X + Shift.X, Vertex.Position.Z + Shift.Z);
                if (V < ArrayShade.Length)
                {
                    Vertex.Shade = ArrayShade[V];
                }
                else
                {
                    Vertex.Shade = 1f;
                }
                if (V < ArrayOpen.Length)
                {
                    Vertex.Open = ArrayOpen[V];
                }
                else
                {
                    Vertex.Open = 1f;
                }
                ArrayVertices[V] = Vertex;
            }
        }

        public static void Warm(GraphicsDevice Device)
        {
            Ensure(Device);
        }

        static void Ensure(GraphicsDevice Device)
        {
            if (Effect != null || Failed)
            {
                return;
            }

            try
            {
                string PathName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "HeightTriplanar.mgfx");
                if (!File.Exists(PathName))
                {
                    PathName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Mods", "HeightTriplanar.mgfx");
                }

                if (!File.Exists(PathName))
                {
                    throw new FileNotFoundException("Terrain shader was not found.", PathName);
                }

                Effect = new Effect(Device, File.ReadAllBytes(PathName));
                LifeSimLoadScreen.Report("Loading terrain materials");
                ColorAtlas = PreparedAtlas(Device, "Color", new Color(120, 110, 80));
                NormalAtlas = PreparedAtlas(Device, "Normal", new Color(128, 128, 255));
                // R = roughness; A = authored displacement. One sampler serves both.
                RoughAtlas = PreparedAtlas(Device, "Surface", new Color(210, 210, 210, 128));
                Noise = new Texture2D(Device, 64, 64, false, SurfaceFormat.Color);
                Color[] ArrayPixels = new Color[64 * 64];
                for (int Y = 0; Y < 64; Y++)
                {
                    for (int X = 0; X < 64; X++)
                    {
                        float Value = Hash(X, Y);
                        byte Byte = (byte)(150 + Value * 80f);
                        ArrayPixels[Y * 64 + X] = new Color(Byte, Byte, Byte);
                    }
                }

                Noise.SetData(ArrayPixels);
            }
            catch (Exception Ex)
            {
                Failed = true;
                PictureOptions.RenderDiagnostic = "Terrain failed: " + Ex.Message;
                Trace.TraceError("Life Sim terrain renderer: " + Ex);
            }
        }

        static void Bind(string Name, Texture2D Map)
        {
            EffectParameter Parameter = Effect.Parameters[Name];
            if (Parameter != null && Map != null)
            {
                Parameter.SetValue(Map);
            }
        }

        static Texture2D PreparedAtlas(GraphicsDevice Device, string Name, Color Fallback)
        {
            Texture2D SelectedTexture2D = TerrainMaterials.LoadTexture(Device, "Prepared/" + Name);

            if (SelectedTexture2D != null)
            {
                return SelectedTexture2D;
            }
            else
            {
                return Solid(Device, Fallback);
            }
        }

        static Texture2D Solid(GraphicsDevice Device, Color Ink)
        {
            Texture2D Tex = new Texture2D(Device, 1, 1, false, SurfaceFormat.Color);
            Tex.SetData(new[] { Ink });
            return Tex;
        }

        static float Hash(int X, int Y)
        {
            int N = X * 374761393 + Y * 668265263;
            N = (N ^ (N >> 13)) * 1274126177;
            N = N ^ (N >> 16);
            return (N & 255) / 255f;
        }
    }
}
