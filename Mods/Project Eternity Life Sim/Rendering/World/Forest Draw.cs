using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class ForestDraw : IDisposable
    {
        private readonly Microsoft.Xna.Framework.Content.ContentManager Content;
        const int TreesPerCluster = 16;
        const int ArgumentSlots = 48;
        const int InstanceStride = 64;
        const int ClusterStride = 32;

        readonly Dictionary<MapInfo, ChunkTrees> Cache;
        readonly List<MapInfo> One;
        readonly uint[] Args;
        readonly CullConstants[] Constants;
        ComputeShader CullShader;
        ComputeShader PublishShader;
        readonly VertexDeclaration InstanceLayout;

        ComputeBuffer ConstantBuffer;
        ComputeBuffer Visible;
        VertexBuffer VisibleVertices;
        ComputeBuffer Arguments;
        ComputeBuffer Bins;
        readonly uint[] BinClear;

        Texture2D Disk;
        BasicEffect BlobEffect;

        [StructLayout(LayoutKind.Sequential)]
        struct InstanceGpu
        {
            public Vector4 Row0;
            public Vector4 Row1;
            public Vector4 Row2;
            public Vector4 Row3;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ClusterGpu
        {
            public Vector3 Center;
            public float Radius;
            public uint Start;
            public uint Count;
            public uint Pad0;
            public uint Pad1;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct CullConstants
        {
            public Vector4 Plane0;
            public Vector4 Plane1;
            public Vector4 Plane2;
            public Vector4 Plane3;
            public Vector4 Plane4;
            public Vector4 Plane5;
            public Vector4 Sphere;
            public uint ClusterCount;
            public uint PartCount;
            public uint Capacity;
            public uint PadB;
            public Vector4 EyeScale;
        }

        sealed class ModelTrees
        {
            public LifeSimForestModel Model;
            public List<InstanceGpu> Built;
            public List<float> BuiltRadii;
            public List<ClusterGpu> BuiltGroups;
            public InstanceGpu[] Planted;
            public float[] Radii;
            public ClusterGpu[] Groups;
            public ComputeBuffer Instances;
            public ComputeBuffer RadiusBuffer;
            public ComputeBuffer Clusters;

            public ModelTrees()
            {
                Planted = Array.Empty<InstanceGpu>();
                Radii = Array.Empty<float>();
                Groups = Array.Empty<ClusterGpu>();
            }

        }

        sealed class ChunkTrees
        {
            public int Stamp;
            public readonly List<ModelTrees> Models;
            public VertexBuffer Shade;
            public int ShadeCount;
            public int ShadeSun;

            public ChunkTrees()
            {
                Models = new List<ModelTrees>();
            }

        }

        public ForestDraw(Microsoft.Xna.Framework.Content.ContentManager Content)
        {
            this.Content = Content;
            Cache = new Dictionary<MapInfo, ChunkTrees>();
            One = new List<MapInfo>(1);
            Args = new uint[ArgumentSlots * 5];
            Constants = new CullConstants[1];
            InstanceLayout = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1), new VertexElement(16, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2), new VertexElement(32, VertexElementFormat.Vector4,
                VertexElementUsage.TextureCoordinate, 3), new VertexElement(48, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 4));
            BinClear = new uint[3];
        }


        public void Reset()
        {
            foreach (ChunkTrees Chunk in Cache.Values)
            {
                Release(Chunk);
            }

            Cache.Clear();
        }

        public void Forget(MapInfo Info)
        {
            ChunkTrees Chunk;
            if (Info == null || !Cache.TryGetValue(Info, out Chunk))
            {
                return;
            }

            Cache.Remove(Info);
            Release(Chunk);
        }

        public bool Takes(LifeSimForestModel Model)
        {
            return Model != null && Model.ClusterReady && ColorReady(Model.GraphicsDevice);
        }

        public bool TakesDepth(LifeSimForestModel Model, Effect Depth)
        {
            return Model != null && Model.ClusterReady && DepthReady(Depth);
        }

        public void Draw(GraphicsDevice Device, MapInfo Info, Matrix View, Matrix Projection, bool Leaves)
        {
            One.Clear();
            if (Info != null)
            {
                One.Add(Info);
            }

            Draw(Device, One, View, Projection, Leaves);
        }

        public void Draw(GraphicsDevice Device, IList<MapInfo> Maps, Matrix View, Matrix Projection, bool Leaves)
        {
            if (Device == null || !ColorReady(Device) || Maps == null)
            {
                return;
            }

            EnsureShaders(Device);
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            for (int M = 0; M < Maps.Count; M++)
            {
                DrawChunk(Device, Maps[M], LifeSimRenderResources.Get(Device).GetForestEffect(), View, Projection, Sight, Vector3.Zero, 0f, false, Leaves, false);
            }
        }

        public void DrawShadows(Effect Depth, IList<MapInfo> Maps, Matrix View, Matrix Projection, Vector3 Focus, float Radius, bool Leaves)
        {
            if (!DepthReady(Depth) || Maps == null || Radius <= 0f)
            {
                return;
            }

            EnsureShaders(Depth.GraphicsDevice);
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            for (int M = 0; M < Maps.Count; M++)
            {
                DrawChunk(Depth.GraphicsDevice, Maps[M], Depth, View, Projection, Sight, Focus, Radius, true, Leaves, true);
            }
        }

        void DrawChunk(GraphicsDevice Device, MapInfo Info, Effect Effect, Matrix View, Matrix Projection, BoundingFrustum Sight, Vector3 Focus, float Radius, bool Depth, bool Leaves,
            bool Limit)
        {
            ChunkTrees Chunk = TreesOf(Device, Info);
            if (Chunk == null)
            {
                return;
            }

            CullConstants Framing = FramingOf(Sight, Focus, Radius, Limit, View, Projection, Device.Viewport.Height);
            for (int M = 0; M < Chunk.Models.Count; M++)
            {
                ModelTrees Model = Chunk.Models[M];
                if (Model.Groups.Length == 0 || Model.Planted.Length == 0 || Model.Radii.Length != Model.Planted.Length)
                {
                    continue;
                }

                Array.Clear(Args, 0, Args.Length);
                int Parts = Model.Model.WriteForestArgs(Effect, Args, Model.Planted.Length, Leaves, Depth, Leaves);
                if (Parts <= 0 || Parts * 3 > ArgumentSlots)
                {
                    continue;
                }

                Framing.ClusterCount = (uint)Model.Groups.Length;
                Framing.PartCount = (uint)Parts;
                Framing.Capacity = (uint)Model.Planted.Length;
                Constants[0] = Framing;
                ConstantBuffer.SetData(Constants);
                Arguments.SetData(Args);
                Bins.SetData(BinClear);
                EnsureVisible(Device, Model.Planted.Length * 3);
                Device.SetComputeShader(CullShader);
                Device.SetComputeConstantBuffer(0, ConstantBuffer);
                Device.SetComputeResource(0, Model.Clusters);
                Device.SetComputeResource(1, Model.Instances);
                Device.SetComputeResource(2, Model.RadiusBuffer);
                Device.SetComputeUnorderedAccess(0, Visible);
                Device.SetComputeUnorderedAccess(1, Arguments);
                Device.SetComputeUnorderedAccess(2, Bins);
                Device.DispatchCompute((Model.Groups.Length + 63) / 64, 1, 1);
                Device.SetComputeShader(PublishShader);
                Device.DispatchCompute(1, 1, 1);
                Device.CopyBuffer(Visible, VisibleVertices);
                Model.Model.DrawForestLevels(Effect, View, Projection, VisibleVertices, Arguments, Leaves, Depth, Leaves);
            }
        }

        CullConstants FramingOf(BoundingFrustum Sight, Vector3 Focus, float Radius, bool Limit, Matrix View, Matrix Projection, int ViewHeight)
        {
            CullConstants Framing = new CullConstants();
            Framing.Plane0 = PlaneOf(Sight.Near);
            Framing.Plane1 = PlaneOf(Sight.Far);
            Framing.Plane2 = PlaneOf(Sight.Left);
            Framing.Plane3 = PlaneOf(Sight.Right);
            Framing.Plane4 = PlaneOf(Sight.Top);
            Framing.Plane5 = PlaneOf(Sight.Bottom);
            if (Limit)
            {
                Framing.Sphere = new Vector4(Focus.X, Focus.Z, Radius, 1f);
            }

            Matrix Inverse = Matrix.Invert(View);
            float Scale = Projection.M22 * Math.Max(ViewHeight, 1) * 0.5f;
            Framing.EyeScale = new Vector4(Inverse.Translation, Scale);
            return Framing;
        }

        Vector4 PlaneOf(Plane Value)
        {
            return new Vector4(Value.Normal.X, Value.Normal.Y, Value.Normal.Z, Value.D);
        }

        ChunkTrees TreesOf(GraphicsDevice Device, MapInfo Info)
        {
            if (Info == null || Info.Scatter == null || Info.Scatter.Count == 0)
            {
                return null;
            }

            int Stamp = StampOf(Info);
            ChunkTrees Chunk;
            if (!Cache.TryGetValue(Info, out Chunk))
            {
                Chunk = new ChunkTrees();
                Cache.Add(Info, Chunk);
            }
            else if (Chunk.Stamp == Stamp)
            {
                return Chunk;
            }
            else
            {
                Release(Chunk);
            }

            Chunk.Stamp = Stamp;
            Build(Device, Info, Chunk);
            return Chunk;
        }

        void Build(GraphicsDevice Device, MapInfo Info, ChunkTrees Chunk)
        {
            Vector3 Shift = ChunkOrigin.Near(Info);
            Dictionary<string, ModelTrees> DicByModel = new Dictionary<string, ModelTrees>();
            for (int S = 0; S < Info.Scatter.Count; S++)
            {
                ScatterSpot Spot = Info.Scatter[S];
                Matrix World;
                if (!ForestScatter.GlbWorld(Spot, Shift, out World))
                {
                    continue;
                }

                LifeSimForestModel Model = ForestScatter.TreeModel(Device, Spot.Model);
                if (Model == null || !Model.ClusterReady)
                {
                    continue;
                }

                ModelTrees Trees;
                if (!DicByModel.TryGetValue(Spot.Model, out Trees))
                {
                    Trees = new ModelTrees();
                    Trees.Model = Model;
                    Trees.Built = new List<InstanceGpu>();
                    Trees.BuiltRadii = new List<float>();
                    Trees.BuiltGroups = new List<ClusterGpu>();
                    DicByModel.Add(Spot.Model, Trees);
                    Chunk.Models.Add(Trees);
                }

                InstanceGpu Row = new InstanceGpu();
                Row.Row0 = new Vector4(World.M11, World.M12, World.M13, World.M14);
                Row.Row1 = new Vector4(World.M21, World.M22, World.M23, World.M24);
                Row.Row2 = new Vector4(World.M31, World.M32, World.M33, World.M34);
                Row.Row3 = new Vector4(World.M41, World.M42, World.M43, World.M44);
                Trees.Built.Add(Row);
                Trees.BuiltRadii.Add(Math.Max(1f, Spot.Height * 0.65f));
                Vector3 Crown = World.Translation + new Vector3(0f, Spot.Height * 0.5f, 0f);
                float Reach = Math.Max(1f, Spot.Height * 0.65f);
                if (Trees.BuiltGroups.Count == 0 || Trees.BuiltGroups[Trees.BuiltGroups.Count - 1].Count >= TreesPerCluster)
                {
                    ClusterGpu Opened = new ClusterGpu();
                    Opened.Start = (uint)(Trees.Built.Count - 1);
                    Opened.Count = 1;
                    Opened.Center = Crown;
                    Opened.Radius = Reach;
                    Trees.BuiltGroups.Add(Opened);
                }
                else
                {
                    ClusterGpu Group = Trees.BuiltGroups[Trees.BuiltGroups.Count - 1];
                    Vector3 Delta = Crown - Group.Center;
                    float Dist = Delta.Length();
                    if (Dist + Reach > Group.Radius)
                    {
                        if (Dist < 0.001f)
                        {
                            Group.Radius = Math.Max(Group.Radius, Reach);
                        }
                        else
                        {
                            float Wider = (Group.Radius + Dist + Reach) * 0.5f;
                            Group.Center = Group.Center + Delta * ((Wider - Group.Radius) / Dist);
                            Group.Radius = Wider;
                        }
                    }

                    Group.Count++;
                    Trees.BuiltGroups[Trees.BuiltGroups.Count - 1] = Group;
                }
            }

            for (int M = 0; M < Chunk.Models.Count; M++)
            {
                ModelTrees Trees = Chunk.Models[M];
                Trees.Planted = Trees.Built.ToArray();
                Trees.Radii = Trees.BuiltRadii.ToArray();
                Trees.Groups = Trees.BuiltGroups.ToArray();
                Trees.Built = null;
                Trees.BuiltRadii = null;
                Trees.BuiltGroups = null;
                Trees.Instances = new ComputeBuffer(Device, ComputeBufferKind.Structured, Trees.Planted.Length, InstanceStride);
                Trees.RadiusBuffer = new ComputeBuffer(Device, ComputeBufferKind.Structured, Trees.Radii.Length, sizeof(float));
                Trees.Clusters = new ComputeBuffer(Device, ComputeBufferKind.Structured, Trees.Groups.Length, ClusterStride);
                Trees.Instances.SetData(Trees.Planted);
                Trees.RadiusBuffer.SetData(Trees.Radii);
                Trees.Clusters.SetData(Trees.Groups);
            }
        }

        int StampOf(MapInfo Info)
        {
            int Stamp = Info.Scatter.Count * 31 + Info.ChunkX * 17 + Info.ChunkZ;
            Stamp = Stamp * 31 + ChunkOrigin.Near(Info).GetHashCode();
            for (int S = 0; S < Info.Scatter.Count; S++)
            {
                ScatterSpot Spot = Info.Scatter[S];
                Stamp = Stamp * 31 + Spot.Position.GetHashCode();
                Stamp = Stamp * 31 + Spot.Height.GetHashCode();
                int StampBeforeSelection = Stamp * 31;

                int StampAdjustment;

                if (Spot.Model == null)
                {
                    StampAdjustment = 0;
                }
                else
                {
                    StampAdjustment = Spot.Model.GetHashCode();
                }

                Stamp = StampBeforeSelection + (StampAdjustment);
            }

            return Stamp;
        }

        void EnsureShaders(GraphicsDevice Device)
        {
            if (Marshal.SizeOf(typeof(CullConstants)) != 144 || Marshal.SizeOf(typeof(ClusterGpu)) != ClusterStride || Marshal.SizeOf(typeof(InstanceGpu)) != InstanceStride)
            {
                throw new InvalidOperationException("The forest cull constants do not match the shader layout.");
            }

            if (CullShader != null && !CullShader.IsDisposed && CullShader.GraphicsDevice == Device)
            {
                return;
            }

            CullShader = new ComputeShader(Device, ShaderBytes("ForestCull.cso"));
            PublishShader = new ComputeShader(Device, ShaderBytes("ForestPublish.cso"));
            ConstantBuffer = new ComputeBuffer(Device, ComputeBufferKind.Constant, 1, 144);
            Arguments = new ComputeBuffer(Device, ComputeBufferKind.IndirectArguments, ArgumentSlots, 20);
            Bins = new ComputeBuffer(Device, ComputeBufferKind.Structured, 3, sizeof(uint));
        }

        void EnsureVisible(GraphicsDevice Device, int Count)
        {
            if (Visible != null && !Visible.IsDisposed && Visible.GraphicsDevice == Device && Visible.ElementCount >= Count)
            {
                return;
            }

            if (Visible != null && !Visible.IsDisposed)
            {
                Visible.Dispose();
            }

            if (VisibleVertices != null && !VisibleVertices.IsDisposed)
            {
                VisibleVertices.Dispose();
            }

            int Capacity = Math.Max(Count, 64);
            Visible = new ComputeBuffer(Device, ComputeBufferKind.Structured, Capacity, InstanceStride);
            VisibleVertices = new VertexBuffer(Device, InstanceLayout, Capacity, BufferUsage.WriteOnly);
        }

        byte[] ShaderBytes(string Name)
        {
            using (Stream Stream = typeof(ForestDraw).Assembly.GetManifestResourceStream(Name))
            {
                if (Stream == null)
                {
                    throw new InvalidOperationException("Missing forest cull shader " + Name + ".");
                }

                byte[] ArrayData = new byte[Stream.Length];
                int Read = 0;
                while (Read < ArrayData.Length)
                {
                    int Step = Stream.Read(ArrayData, Read, ArrayData.Length - Read);
                    if (Step <= 0)
                    {
                        break;
                    }

                    Read += Step;
                }

                return ArrayData;
            }
        }

        bool ColorReady(GraphicsDevice Device)
        {
            return HasTechnique(LifeSimRenderResources.Get(Device).GetForestEffect(), "LeafInst") && HasTechnique(LifeSimRenderResources.Get(Device).GetForestEffect(), "BarkInst");
        }

        bool DepthReady(Effect Depth)
        {
            return HasTechnique(Depth, "RigidInst") && HasTechnique(Depth, "FoliageInst");
        }

        bool HasTechnique(Effect Effect, string Name)
        {
            if (Effect == null)
            {
                return false;
            }

            foreach (EffectTechnique Technique in Effect.Techniques)
            {
                if (Technique.Name == Name)
                {
                    return true;
                }
            }

            return false;
        }

        void Release(ChunkTrees Chunk)
        {
            for (int M = 0; M < Chunk.Models.Count; M++)
            {
                ModelTrees Model = Chunk.Models[M];
                if (Model.Instances != null)
                {
                    Model.Instances.Dispose();
                    Model.Instances = null;
                }

                if (Model.Clusters != null)
                {
                    Model.Clusters.Dispose();
                    Model.Clusters = null;
                }

                if (Model.RadiusBuffer != null)
                {
                    Model.RadiusBuffer.Dispose();
                    Model.RadiusBuffer = null;
                }
            }

            if (Chunk.Shade != null)
            {
                Chunk.Shade.Dispose();
                Chunk.Shade = null;
            }

            Chunk.ShadeCount = 0;
            Chunk.Models.Clear();
        }

        /// <summary>
        /// How far the ground disc sits from the trunk, in radii, leaning away from the sun. Capped so a low sun cannot throw it across the chunk.
        /// </summary>
        public static Vector2 ShadowLean(Vector3 Sun)
        {
            float Drop;
            if (Sun.Y < 0.35f)
            {
                Drop = 0.35f;
            }
            else
            {
                Drop = Sun.Y;
            }
            Vector2 Lean = new Vector2(-Sun.X / Drop, -Sun.Z / Drop);
            float Length = Lean.Length();
            const float Cap = 1.35f;
            if (Length > Cap)
            {
                Lean *= Cap / Length;
            }

            return Lean;
        }

        public void DrawBlobs(GraphicsDevice Device, IList<MapInfo> Maps, Matrix View, Matrix Projection)
        {
            if (Device == null || Maps == null || Maps.Count == 0 || !PictureOptions.TreeDiscs)
            {
                return;
            }

            EnsureDisk(Device);
            if (Disk == null || BlobEffect == null)
            {
                return;
            }

            Vector3 Eye = Matrix.Invert(View).Translation;
            float Start = PictureOptions.TreeDiscStart;
            float End = PictureOptions.TreeDiscEnd;
            Vector2 Lean = ShadowLean(SkyDraw.SunDirection);
            int Key = (int)Math.Round(Lean.X * 100f) * 100000 + (int)Math.Round(Lean.Y * 100f);
            if (Start > 0f || End < float.MaxValue)
            {
                Key = Key * 31 + (int)Math.Floor(Eye.X / 64f);
                Key = Key * 31 + (int)Math.Floor(Eye.Z / 64f);
                Key = Key * 31 + (int)Math.Round(Start);
                int KeyBeforeSelection = Key * 31;

                int KeyAdjustment;

                if (End >= float.MaxValue)
                {
                    KeyAdjustment = -1;
                }
                else
                {
                    KeyAdjustment = (int)Math.Round(End);
                }

                Key = KeyBeforeSelection + (KeyAdjustment);
            }
            BlobEffect.World = Matrix.Identity;
            BlobEffect.View = View;
            BlobEffect.Projection = Projection;
            for (int M = 0; M < Maps.Count; M++)
            {
                ChunkTrees Chunk = TreesOf(Device, Maps[M]);
                if (Chunk == null)
                {
                    continue;
                }

                EnsureShade(Device, Chunk, Lean, Key, Eye, Start, End);
                if (Chunk.Shade == null || Chunk.ShadeCount < 3)
                {
                    continue;
                }

                Device.SetVertexBuffer(Chunk.Shade);
                foreach (EffectPass Pass in BlobEffect.CurrentTechnique.Passes)
                {
                    Pass.Apply();
                    Device.BlendState = BlendState.AlphaBlend;
                    Device.DepthStencilState = DepthStencilState.DepthRead;
                    Device.RasterizerState = RasterizerState.CullNone;
                    Device.SamplerStates[0] = SamplerState.LinearClamp;
                    Device.DrawPrimitives(PrimitiveType.TriangleList, 0, Chunk.ShadeCount / 3);
                }
            }
        }

        void EnsureDisk(GraphicsDevice Device)
        {
            if (BlobEffect != null && !BlobEffect.IsDisposed && BlobEffect.GraphicsDevice == Device && Disk != null && !Disk.IsDisposed)
            {
                return;
            }

            if (Disk != null && !Disk.IsDisposed)
            {
                Disk.Dispose();
            }

            if (BlobEffect != null && !BlobEffect.IsDisposed)
            {
                BlobEffect.Dispose();
            }

            const int Size = 64;
            Color[] ArrayPixels = new Color[Size * Size];
            float Half = (Size - 1) * 0.5f;
            for (int Y = 0; Y < Size; Y++)
            {
                for (int X = 0; X < Size; X++)
                {
                    float DX = (X - Half) / Half;
                    float DY = (Y - Half) / Half;
                    float Distance = (float)Math.Sqrt(DX * DX + DY * DY);
                    float Fade;
                    if (Distance >= 1f)
                    {
                        Fade = 0f;
                    }
                    else
                    {
                        Fade = 1f - Distance;
                    }
                    Fade = Fade * Fade * (3f - 2f * Fade);
                    ArrayPixels[Y * Size + X] = new Color(0f, 0f, 0f, Fade * 0.55f);
                }
            }

            Disk = new Texture2D(Device, Size, Size, false, SurfaceFormat.Color);
            Disk.SetData(ArrayPixels);
            BlobEffect = new BasicEffect(Device);
            BlobEffect.TextureEnabled = true;
            BlobEffect.Texture = Disk;
            BlobEffect.VertexColorEnabled = false;
            BlobEffect.LightingEnabled = false;
            BlobEffect.FogEnabled = false;
        }

        void EnsureShade(GraphicsDevice Device, ChunkTrees Chunk, Vector2 Lean, int Key, Vector3 Eye, float Start, float End)
        {
            if (Chunk.Shade != null && !Chunk.Shade.IsDisposed && Chunk.ShadeSun == Key)
            {
                return;
            }

            if (Chunk.Shade != null)
            {
                Chunk.Shade.Dispose();
                Chunk.Shade = null;
            }

            Chunk.ShadeCount = 0;
            Chunk.ShadeSun = Key;
            List<VertexPositionTexture> ListCorners = new List<VertexPositionTexture>();
            for (int M = 0; M < Chunk.Models.Count; M++)
            {
                ModelTrees Model = Chunk.Models[M];
                int Count;
                if (Model.Planted.Length < Model.Radii.Length)
                {
                    Count = Model.Planted.Length;
                }
                else
                {
                    Count = Model.Radii.Length;
                }
                for (int R = 0; R < Count; R++)
                {
                    float Radius = Model.Radii[R];
                    if (Radius < 1f)
                    {
                        continue;
                    }

                    float Wide = Radius * 1.15f;
                    Vector4 Row = Model.Planted[R].Row3;
                    if (Start > 0f || End < float.MaxValue)
                    {
                        float DX = Row.X - Eye.X;
                        float DZ = Row.Z - Eye.Z;
                        float Distance = DX * DX + DZ * DZ;
                        if ((Start > 0f && Distance < Start * Start) || (End < float.MaxValue && Distance > End * End))
                        {
                            continue;
                        }
                    }

                    Vector3 Center = new Vector3(Row.X + Lean.X * Wide, Row.Y + 10f, Row.Z + Lean.Y * Wide);
                    AddDisc(ListCorners, Center, Wide);
                }
            }

            if (ListCorners.Count < 3)
            {
                return;
            }

            Chunk.Shade = new VertexBuffer(Device, VertexPositionTexture.VertexDeclaration, ListCorners.Count, BufferUsage.WriteOnly);
            Chunk.Shade.SetData(ListCorners.ToArray());
            Chunk.ShadeCount = ListCorners.Count;
        }

        void AddDisc(List<VertexPositionTexture> Corners, Vector3 Center, float Wide)
        {
            Vector3 A = new Vector3(Center.X - Wide, Center.Y, Center.Z - Wide);
            Vector3 B = new Vector3(Center.X + Wide, Center.Y, Center.Z - Wide);
            Vector3 C = new Vector3(Center.X + Wide, Center.Y, Center.Z + Wide);
            Vector3 D = new Vector3(Center.X - Wide, Center.Y, Center.Z + Wide);
            Corners.Add(new VertexPositionTexture(A, new Vector2(0f, 0f)));
            Corners.Add(new VertexPositionTexture(B, new Vector2(1f, 0f)));
            Corners.Add(new VertexPositionTexture(C, new Vector2(1f, 1f)));
            Corners.Add(new VertexPositionTexture(A, new Vector2(0f, 0f)));
            Corners.Add(new VertexPositionTexture(C, new Vector2(1f, 1f)));
            Corners.Add(new VertexPositionTexture(D, new Vector2(0f, 1f)));
        }
        public void Dispose()
        {
            Reset();
            if (CullShader != null)
            {
                CullShader.Dispose();
            }
            if (PublishShader != null)
            {
                PublishShader.Dispose();
            }
            if (ConstantBuffer != null)
            {
                ConstantBuffer.Dispose();
            }
            if (Visible != null)
            {
                Visible.Dispose();
            }
            if (VisibleVertices != null)
            {
                VisibleVertices.Dispose();
            }
            if (Arguments != null)
            {
                Arguments.Dispose();
            }
            if (Bins != null)
            {
                Bins.Dispose();
            }
            if (Disk != null)
            {
                Disk.Dispose();
            }
            if (BlobEffect != null)
            {
                BlobEffect.Dispose();
            }
            if (InstanceLayout != null)
            {
                InstanceLayout.Dispose();
            }
        }
    }
}
