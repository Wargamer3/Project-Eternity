using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Cached piece silhouettes serve distant towns and structure depth passes.
    // Vertices remain local to a structure so moving the world anchor is cheap.
    public static class TownMass
    {
        sealed class Proxy : IDisposable
        {
            public int Revision;
            public GraphicsDevice Device;
            public int ModelRevision;
            public IList<BuildingItem> Buildings;
            public readonly List<string> Awaiting;
            public readonly List<ModelDraw> Models;
            public VertexBuffer Vertices;
            public BoundingBox Bounds;

            public Proxy()
            {
                Awaiting = new List<string>();
                Models = new List<ModelDraw>();
            }

            public void Dispose()
            {
                if (Vertices != null)
                {
                    Vertices.Dispose();
                }
            }
        }

        static readonly Dictionary<Structure, Proxy> Cache;
        static readonly HashSet<Structure> Broken;
        static readonly List<Structure> Nearby;
        static BasicEffect Effect;
        static int DiskBuilds;
        sealed class ModelMesh
        {
            public Vector3[] Points;
            public int[] Indices;
            public VertexBuffer Vertices;
            public BoundingBox Bounds;
        }
        sealed class ModelDraw
        {
            public ModelMesh Mesh;
            public Matrix Pose;
            public Vector3 Tint;
        }
        static readonly Dictionary<string, ModelMesh> Models;
        static readonly Queue<string> ModelQueue;
        static readonly HashSet<string> RequestedModels;
        static Task<ModelMesh> ModelJob;
        static string ModelPath;
        static int ModelRevision;

        static TownMass()
        {
            Cache = new Dictionary<Structure, Proxy>();
            Broken = new HashSet<Structure>();
            Nearby = new List<Structure>();
            Models = new Dictionary<string, ModelMesh>(StringComparer.OrdinalIgnoreCase);
            ModelQueue = new Queue<string>();
            RequestedModels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }


        public static bool Belongs(int Town)
        {
            return Town >= 0;
        }
        public static float Rise(BuildingItem Piece)
        {
            if (Piece == null)
            {
                return 0f;
            }
            else
            {
                return Piece.Reach().Height;
            }
        }

        public static void Reset()
        {
            foreach (Proxy Item in Cache.Values)
            {
                Item.Dispose();
            }
        
            Cache.Clear();
            Broken.Clear();
            Nearby.Clear();
            // In-flight imports only return CPU arrays; discarding the task here
            // cannot leave GPU resources attached to the previous world.
            ModelJob = null;
            foreach (ModelMesh Mesh in Models.Values)
            {
                if (Mesh != null)
                {
                    VertexBuffer Vertices2 = Mesh.Vertices;

                    if (Vertices2 != null)
                    {
                        Vertices2.Dispose();
                    }
                }
            }
        
            Models.Clear();
            ModelQueue.Clear();
            RequestedModels.Clear();
            ModelRevision++;
        }

        public static void Prepare(NavMapGameManager World)
        {
            DiskBuilds = 0;
            PublishModels();
            Nearby.Clear();
            if (World != null && World.UpdatedMaps != null)
            {
                World.Structures.Overlapping(World.UpdatedMaps, 0f, Nearby);
            }
        }

        public static void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint)
        {
            if (Device == null || WorldStream.Structures == null)
            {
                return;
            }
        
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            foreach (Structure House in WorldStream.Structures.Structures)
            {
                if (!House.Alive || House.Lot == null || !Belongs(House.Lot.Town) || House.PiecesLoaded)
                {
                    continue;
                }
        
                BoundingBox Foot = House.Bounds;
                BoundingBox Bounds = new BoundingBox(new Vector3(Foot.Min.X + Origin.X, House.Lot.Level - 128f, Foot.Min.Y + Origin.Z), new Vector3(Foot.Max.X + Origin.X, House.Lot.Level + 4000f, Foot.Max.Y + Origin.Z));
                if (!Sight.Intersects(Bounds))
                {
                    continue;
                }
        
                DrawProxy(Device, House, View, Projection, FogStart, FogSpan, FogTint);
            }
        }

        public static void DrawProxy(GraphicsDevice Device, Structure House, Matrix View, Matrix Projection, float FogStart = -1f, float FogSpan = -1f, Vector3? FogTint = null)
        {
            Proxy Mesh = Get(Device, House);
            if (Mesh == null || (Mesh.Vertices == null && Mesh.Models.Count == 0))
            {
                return;
            }
        
            Vector3 Shift = ChunkOrigin.Near(House.OriginX, House.OriginY);
            if (!new BoundingFrustum(View * Projection).Intersects(new BoundingBox(Mesh.Bounds.Min + Shift, Mesh.Bounds.Max + Shift)))
            {
                return;
            }
        
            if (Effect == null || Effect.GraphicsDevice != Device)
            {
                Effect = new BasicEffect(Device)
                { VertexColorEnabled = true, LightingEnabled = false, FogEnabled = true };
            }
        
            Matrix World = Matrix.CreateTranslation(Shift);
            Effect.View = View;
            Effect.Projection = Projection;
            if (FogStart < 0f)
            {
                Effect.FogStart = SkyDraw.FogStart;
            }
            else
            {
                Effect.FogStart = FogStart;
            }
            float FogEndAdjustment;

            if (FogSpan < 0f)
            {
                FogEndAdjustment = SkyDraw.FogSpan;
            }
            else
            {
                FogEndAdjustment = FogSpan;
            }

            Effect.FogEnd = Effect.FogStart + (FogEndAdjustment);
            if (FogTint != null)
            {
                Effect.FogColor = FogTint.Value;
            }
            else
            {
                Effect.FogColor = SkyDraw.FogColor;
            }
            Vector3 Light = Vector3.Clamp(SkyDraw.SkyAmbient + SkyDraw.KeyColor * 0.65f, new Vector3(0.08f), Vector3.One);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Effect.World = World;
            Effect.DiffuseColor = Light;
            DrawBuffer(Device, Effect, Mesh.Vertices);
            foreach (ModelDraw Part in Mesh.Models)
            {
                Effect.World = Part.Pose * World;
                Effect.DiffuseColor = Light * Part.Tint;
                DrawBuffer(Device, Effect, Part.Mesh.Vertices);
            }
        }

        public static void DrawReflection(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Eye, float Reach)
        {
            int Count = 0, Triangles = 0;
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            foreach (Structure House in Nearby)
            {
                if (!House.Alive || Vector3.DistanceSquared(ChunkOrigin.Near(House.OriginX, House.OriginY), Eye) > Reach * Reach)
                {
                    continue;
                }
        
                Proxy Mesh = Get(Device, House);
                if (Mesh == null)
                {
                    continue;
                }
        
                Vector3 Shift = ChunkOrigin.Near(House.OriginX, House.OriginY);
                if (!Sight.Intersects(new BoundingBox(Mesh.Bounds.Min + Shift, Mesh.Bounds.Max + Shift)))
                {
                    continue;
                }
        
                VertexBuffer Vertices4 = Mesh.Vertices;

                int? VertexCount4 = null;

                if (Vertices4 != null)
                {
                    VertexCount4 = Vertices4.VertexCount;
                }

                int? VertexCount5 = VertexCount4;

                int VertexCountOrDefault2;

                if (VertexCount5 != null)
                {
                    VertexCountOrDefault2 = VertexCount5.Value;
                }
                else
                {
                    VertexCountOrDefault2 = 0;
                }

                int Cost = (VertexCountOrDefault2) / 3;
                foreach (ModelDraw Part in Mesh.Models)
                {
                    VertexBuffer Vertices3 = Part.Mesh.Vertices;

                    int? VertexCount2 = null;

                    if (Vertices3 != null)
                    {
                        VertexCount2 = Vertices3.VertexCount;
                    }

                    int? VertexCount3 = VertexCount2;

                    int VertexCountOrDefault;

                    if (VertexCount3 != null)
                    {
                        VertexCountOrDefault = VertexCount3.Value;
                    }
                    else
                    {
                        VertexCountOrDefault = 0;
                    }

                    Cost += (VertexCountOrDefault) / 3;
                }
        
                if (Triangles + Cost > 32768)
                {
                    continue;
                }
        
                DrawProxy(Device, House, View, Projection);
                Triangles += Cost;
                if (++Count >= 32)
                {
                    break;
                }
            }
        }

        public static void DrawDepth(GraphicsDevice Device, Effect Depth, Matrix View, Matrix Projection)
        {
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            foreach (Structure House in Nearby)
            {
                if (!House.Alive || !House.PiecesLoaded)
                {
                    continue;
                }
        
                Proxy Mesh = Get(Device, House);
                if (Mesh == null || (Mesh.Vertices == null && Mesh.Models.Count == 0))
                {
                    continue;
                }
        
                Vector3 Shift = ChunkOrigin.Near(House.OriginX, House.OriginY);
                if (!Sight.Intersects(new BoundingBox(Mesh.Bounds.Min + Shift, Mesh.Bounds.Max + Shift)))
                {
                    continue;
                }
        
                Depth.CurrentTechnique = Depth.Techniques["Depth"];
                Matrix World = Matrix.CreateTranslation(Shift);
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
                Device.RasterizerState = RasterizerState.CullNone;
                Depth.Parameters["WorldViewProj"].SetValue(World * View * Projection);
                DrawBuffer(Device, Depth, Mesh.Vertices);
                foreach (ModelDraw Part in Mesh.Models)
                {
                    Depth.Parameters["WorldViewProj"].SetValue(Part.Pose * World * View * Projection);
                    DrawBuffer(Device, Depth, Part.Mesh.Vertices);
                }
            }
        }

        static void DrawBuffer(GraphicsDevice Device, Effect Shader, VertexBuffer Vertices)
        {
            if (Vertices == null)
            {
                return;
            }
        
            Device.SetVertexBuffer(Vertices);
            foreach (EffectPass Pass in Shader.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawPrimitives(PrimitiveType.TriangleList, 0, Vertices.VertexCount / 3);
            }
        }

        static Proxy Get(GraphicsDevice Device, Structure House)
        {
            if (House == null || !House.Alive || Broken.Contains(House))
            {
                return null;
            }
        
            if (Cache.TryGetValue(House, out Proxy Held) && Held.Revision == House.Revision && Held.Device == Device)
            {
                bool Changed = false;
                if (Held.ModelRevision != ModelRevision)
                {
                    foreach (string Path in Held.Awaiting)
                    {
                        Changed |= Models.ContainsKey(Path);
                    }
                }
        
                Held.ModelRevision = ModelRevision;
                if (!Changed)
                {
                    return Held;
                }
            }
        
            bool ReadDisk = !House.PiecesLoaded && (Held == null || Held.Revision != House.Revision);
            if (ReadDisk && DiskBuilds >= 2)
            {
                return Held;
            }
        
            try
            {
                IList<BuildingItem> ListBuildings = House.Buildings;
                if (ReadDisk)
                {
                    DiskBuilds++;
                    ListBuildings = StructureFile.ReadProxyBuildings(WorldStream.Slot, House.Id);
                }
                else if (!House.PiecesLoaded)
                {
                    ListBuildings = Held.Buildings;
                }
        
                List<VertexPositionColor> ListPoints = new List<VertexPositionColor>();
                List<string> ListAwaiting = new List<string>();
                List<ModelDraw> ListDraws = new List<ModelDraw>();
                foreach (BuildingItem Piece in ListBuildings)
                {
                    if (Piece == null)
                    {
                        continue;
                    }
        
                    Vector3 Tint;
                    if (Piece.Swatch.LengthSquared() > 0.01f)
                    {
                        Tint = Piece.Swatch;
                    }
                    else
 if (Piece.Kind == BuildingKind.Floor)
                        {
                            Tint = new Vector3(0.44f, 0.32f, 0.22f);
                        }
                        else
                        {
                            Tint = new Vector3(0.56f, 0.53f, 0.46f);
                        }
                    if (Model(Device, Piece, Tint, out ModelDraw Draw))
                    {
                        ListDraws.Add(Draw);
                    }
                    else
                    {
                        Box(ListPoints, Piece.Reach(), Tint);
                        if (!string.IsNullOrEmpty(Piece.Model) && RequestedModels.Contains(Piece.Model) && !Models.ContainsKey(Piece.Model))
                        {
                            ListAwaiting.Add(Piece.Model);
                        }
                    }
                }
        
                Proxy Made = new Proxy
                { Revision = House.Revision, ModelRevision = ModelRevision, Buildings = ListBuildings, Device = Device };
                Made.Awaiting.AddRange(ListAwaiting);
                Made.Models.AddRange(ListDraws);
                if (ListPoints.Count > 0 || ListDraws.Count > 0)
                {
                    Vector3 Min = new Vector3(float.MaxValue), Max = new Vector3(float.MinValue);
                    foreach (VertexPositionColor Point in ListPoints)
                    {
                        Min = Vector3.Min(Min, Point.Position);
                        Max = Vector3.Max(Max, Point.Position);
                    }
        
                    foreach (ModelDraw Draw in ListDraws)
                    {
                        foreach (Vector3 Corner in Draw.Mesh.Bounds.GetCorners())
                        {
                            Vector3 Position = Vector3.Transform(Corner, Draw.Pose);
                            Min = Vector3.Min(Min, Position);
                            Max = Vector3.Max(Max, Position);
                        }
                    }
        
                    Made.Bounds = new BoundingBox(Min, Max);
                    if (ListPoints.Count > 0)
                    {
                        Made.Vertices = new VertexBuffer(Device, VertexPositionColor.VertexDeclaration, ListPoints.Count, BufferUsage.WriteOnly);
                        Made.Vertices.SetData(ListPoints.ToArray());
                    }
                }
        
                if (Held != null)
                {
                    Held.Dispose();
                }
                Cache[House] = Made;
                return Made;
            }
            catch (Exception Ex)
            {
                Broken.Add(House);
                Trace.TraceError("Life Sim structure proxy " + House.Id + ": " + Ex);
                PictureOptions.RenderDiagnostic = "Could not build distant structure " + House.Id + ".";
                return null;
            }
        }

        static void PublishModels()
        {
            if (ModelJob != null && ModelJob.IsCompleted)
            {
                if (ModelJob.IsCompletedSuccessfully)
                {
                    Models[ModelPath] = ModelJob.Result;
                }
                else
                {
                    Models[ModelPath] = null;
                    Trace.TraceError("Distant mesh import " + ModelPath + ": " + ModelJob.Exception);
                }
        
                ModelJob = null;
                ModelRevision++;
            }
        
            if (ModelJob != null || ModelQueue.Count == 0)
            {
                return;
            }
        
            ModelPath = ModelQueue.Dequeue();
            string PathName = ModelPath;
            ModelJob = Task.Run(() =>
            {
                List<Vector3> ListPoints = new List<Vector3>();
                List<int> ListIndices = new List<int>();
                FbxModel.ReadStaticTriangles(PathName, ListPoints, ListIndices);
                Vector3[] ArrayPositions = ListPoints.ToArray();
                int[] ArrayReduced = MeshSimplification.Simplify(ArrayPositions, ListIndices.ToArray(), 16);
                return new ModelMesh
                { Points = ArrayPositions, Indices = ArrayReduced, Bounds = BoundingBox.CreateFromPoints(ArrayPositions) };
            });
        }

        static bool Model(GraphicsDevice Device, BuildingItem Piece, Vector3 Tint, out ModelDraw Draw)
        {
            Draw = null;
            if (string.IsNullOrEmpty(Piece.Model) || Piece.ModelMeters <= 0f || !Piece.Model.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        
            if (!Models.TryGetValue(Piece.Model, out ModelMesh Mesh))
            {
                if (RequestedModels.Add(Piece.Model) && File.Exists(Piece.Model))
                {
                    ModelQueue.Enqueue(Piece.Model);
                }
        
                return false;
            }
        
            if (Mesh == null || Mesh.Indices.Length == 0)
            {
                return false;
            }
        
            BoxVolume Box = Piece.Body;
            Vector3 Scale = new Vector3(Box.Height / Piece.ModelMeters);
            if (Piece.Model.IndexOf("Path_Straight", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                float ScaleAdjustment;

                if (Box.Height > 12f)
                {
                    ScaleAdjustment = Box.Height;
                }
                else
                {
                    ScaleAdjustment = 48f;
                }

                Scale = new Vector3(36f / 0.50f, 28f, (ScaleAdjustment) / 0.98f);
            }
            else if (Piece.Model.IndexOf("Medieval Village Pack", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                float ScaleAdjustment2;

                if (Piece.Model.IndexOf("Props", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ScaleAdjustment2 = 2.5f;
                }
                else
                {
                    ScaleAdjustment2 = 5f;
                }

                Scale *= ScaleAdjustment2;
            }
        
            Matrix Pose = Matrix.CreateTranslation(Piece.ModelShift) * Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateScale(Scale) * Matrix.CreateRotationY(
                -Box.Angle) * Matrix.CreateTranslation(Box.Position.X, Box.Position.Z, Box.Position.Y);
            if (Mesh.Vertices == null || Mesh.Vertices.IsDisposed || Mesh.Vertices.GraphicsDevice != Device)
            {
                if (Mesh.Vertices != null)
                {
                    Mesh.Vertices.Dispose();
                }
                VertexPositionColor[] ArrayPoints = new VertexPositionColor[Mesh.Indices.Length];
                for (int I = 0; I < Mesh.Indices.Length; I += 3)
                {
                    Vector3 A = Mesh.Points[Mesh.Indices[I]], B = Mesh.Points[Mesh.Indices[I + 1]], C = Mesh.Points[Mesh.Indices[I + 2]];
                    Vector3 Normal = Vector3.Cross(B - A, C - A);
                    float Up;
                    if (Normal.LengthSquared() > 0.000001f)
                    {
                        Up = Math.Abs(Vector3.Normalize(Normal).Z);
                    }
                    else
                    {
                        Up = 0f;
                    }
                    Color Shade = new Color(new Vector3(0.55f + 0.45f * Up));
                    ArrayPoints[I] = new VertexPositionColor(A, Shade);
                    ArrayPoints[I + 1] = new VertexPositionColor(B, Shade);
                    ArrayPoints[I + 2] = new VertexPositionColor(C, Shade);
                }
        
                Mesh.Vertices = new VertexBuffer(Device, VertexPositionColor.VertexDeclaration, ArrayPoints.Length, BufferUsage.WriteOnly);
                Mesh.Vertices.SetData(ArrayPoints);
            }
        
            Draw = new ModelDraw
            { Mesh = Mesh, Pose = Pose, Tint = Tint };
            return true;
        }

        static void Box(List<VertexPositionColor> Points, BoxVolume Box, Vector3 Tint)
        {
            if (Box.Width <= 0f || Box.Length <= 0f || Box.Height <= 0f)
            {
                return;
            }
        
            Matrix Pose = Matrix.CreateScale(Box.Width, Box.Height, Box.Length) * Matrix.CreateRotationY(-Box.Angle) * Matrix.CreateTranslation(Box.Position.X, Box.Position.Z + Box.Height * 0.5f,
                Box.Position.Y);
            Vector3[] ArrayCorners =
            {
                new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(0.5f,-0.5f,-0.5f),
                new Vector3(0.5f,-0.5f,0.5f), new Vector3(-0.5f,-0.5f,0.5f),
                new Vector3(-0.5f,0.5f,-0.5f), new Vector3(0.5f,0.5f,-0.5f),
                new Vector3(0.5f,0.5f,0.5f), new Vector3(-0.5f,0.5f,0.5f) };
            int[] ArrayFaces =
            { 4,5,6,4,6,7, 0,1,5,0,5,4, 1,2,6,1,6,5, 2,3,7,2,7,6, 3,0,4,3,4,7 };
            for (int F = 0; F < ArrayFaces.Length; F++)
            {
                float Light;
                if (F < 6)
                {
                    Light = 1f;
                }
                else
 if (F < 12)
                    {
                        Light = 0.72f;
                    }
                    else
 if (F < 18)
                        {
                            Light = 0.85f;
                        }
                        else
 if (F < 24)
                            {
                                Light = 0.65f;
                            }
                            else
                            {
                                Light = 0.78f;
                            }
                Points.Add(new VertexPositionColor(Vector3.Transform(ArrayCorners[ArrayFaces[F]], Pose), new Color(Tint * Light)));
            }
        }
    }
}
