using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One mesh of a tree, in the tree's space, for the leaf exposure bake.
    // Leaves carry their color map so cut-out texels let the air through; the trunk and branches have none and block everywhere.
    // Exposure is filled for the leaves that ask for it and left null for the rest.
    public class FoliageExposureSurface
    {
        public readonly Vector3[] ArrayPosition;
        public readonly Vector2[] ArrayUv;
        public readonly int[] ArrayIndex;
        public readonly Texture2D LeafMap;
        public readonly float[] ArrayExposure;

        public FoliageExposureSurface(Vector3[] ArrayPosition, Vector2[] ArrayUv, int[] ArrayIndex, Texture2D LeafMap, bool NeedsExposure)
        {
            this.ArrayPosition = ArrayPosition;
            this.ArrayUv = ArrayUv;
            this.ArrayIndex = ArrayIndex;
            this.LeafMap = LeafMap;
            if (NeedsExposure)
            {
                ArrayExposure = new float[ArrayPosition.Length];
            }
        }
    }

    // Bakes leaf exposure on the GPU when a tree loads: the whole tree is drawn into an orthographic depth map from directions
    // spread over the sphere, then FoliageExposure.hlsl counts, for each leaf vertex, the directions where nothing stands in front of it.
    // Both sides of a leaf see the same air, so the directions cover the whole sphere.
    public static class FoliageExposureBake
    {
        // The cbuffer of FoliageExposure.hlsl. Its counts are uint there, with the same bytes as these ints.
        [StructLayout(LayoutKind.Sequential)]
        struct ExposeFrame
        {
            public int ViewCount;
            public int Columns;
            public int TileSize;
            public int PositionCount;
            public float Bias;
            public Vector3 Pad0;
        }

        // The vertex the shadow effect's Foliage pass reads.
        [StructLayout(LayoutKind.Sequential)]
        struct LeafDepthVertex : IVertexType
        {
            public Vector3 Position;
            public Vector3 Normal;
            public Vector2 Uv;
            public Color Tint;

            public static readonly VertexDeclaration Declaration;

            VertexDeclaration IVertexType.VertexDeclaration
            {
                get
                {
                    return Declaration;
                }
            }

            static LeafDepthVertex()
            {
                Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0), new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
                    new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0), new VertexElement(32, VertexElementFormat.Color, VertexElementUsage.Color, 0));
            }
        }

        const int ViewCount = 128;
        const int Columns = 16;
        const int TileSize = 128;
        // The same cut as the leaf shadows.
        const float AlphaCut = 0.4f;

        static readonly Vector3[] ArrayDirection;

        static FoliageExposureBake()
        {
            ArrayDirection = new Vector3[ViewCount];
            for (int D = 0; D < ViewCount; D++)
            {
                float Y = 1f - 2f * (D + 0.5f) / ViewCount;
                float Spread = MathF.Sqrt(1f - Y * Y);
                float Turn = D * 2.39996323f;
                ArrayDirection[D] = new Vector3(MathF.Cos(Turn) * Spread, Y, MathF.Sin(Turn) * Spread);
            }
        }

        public static void Fill(GraphicsDevice Device, List<FoliageExposureSurface> ListSurface)
        {
            Vector3 Low = new Vector3(float.MaxValue);
            Vector3 High = new Vector3(float.MinValue);
            int PositionCount = 0;
            foreach (FoliageExposureSurface ActiveSurface in ListSurface)
            {
                foreach (Vector3 Position in ActiveSurface.ArrayPosition)
                {
                    Low = Vector3.Min(Low, Position);
                    High = Vector3.Max(High, Position);
                }

                if (ActiveSurface.ArrayExposure != null)
                {
                    PositionCount += ActiveSurface.ArrayPosition.Length;
                }
            }

            Vector3 Center = (Low + High) * 0.5f;
            float Radius = Math.Max(0.01f, (High - Low).Length() * 0.5f);
            Matrix Projection = Matrix.CreateOrthographic(Radius * 2f, Radius * 2f, Radius, Radius * 3f);
            Matrix[] ArrayView = new Matrix[ViewCount];
            for (int D = 0; D < ViewCount; D++)
            {
                Vector3 Up = Vector3.Up;
                if (Math.Abs(ArrayDirection[D].Y) > 0.99f)
                {
                    Up = Vector3.Forward;
                }

                ArrayView[D] = Matrix.CreateLookAt(Center + ArrayDirection[D] * Radius * 2f, Center, Up) * Projection;
            }

            using (RenderTarget2D Maps = new RenderTarget2D(Device, Columns * TileSize, (ViewCount / Columns) * TileSize, false, SurfaceFormat.Single, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents))
            {
                DrawMaps(Device, Maps, ListSurface, ArrayView);
                Expose(Device, Maps, ListSurface, ArrayView, PositionCount, Radius);
            }
        }

        static void DrawMaps(GraphicsDevice Device, RenderTarget2D Maps, List<FoliageExposureSurface> ListSurface, Matrix[] ArrayView)
        {
            // Each surface goes to the GPU once; the maps then draw it from every direction.
            List<VertexBuffer> ListVertices = new List<VertexBuffer>();
            List<IndexBuffer> ListIndices = new List<IndexBuffer>();
            foreach (FoliageExposureSurface ActiveSurface in ListSurface)
            {
                LeafDepthVertex[] ArrayVertex = new LeafDepthVertex[ActiveSurface.ArrayPosition.Length];
                for (int V = 0; V < ArrayVertex.Length; V++)
                {
                    ArrayVertex[V].Position = ActiveSurface.ArrayPosition[V];
                    ArrayVertex[V].Normal = Vector3.Up;
                    ArrayVertex[V].Uv = ActiveSurface.ArrayUv[V];
                    ArrayVertex[V].Tint = Color.White;
                }

                VertexBuffer Vertices = new VertexBuffer(Device, LeafDepthVertex.Declaration, ArrayVertex.Length, BufferUsage.WriteOnly);
                Vertices.SetData(ArrayVertex);
                IndexBuffer Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ActiveSurface.ArrayIndex.Length, BufferUsage.WriteOnly);
                Indices.SetData(ActiveSurface.ArrayIndex);
                ListVertices.Add(Vertices);
                ListIndices.Add(Indices);
            }

            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            Device.SetRenderTarget(Maps);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            LifeSimRenderResources.Get(Device).Shadows.DrawSceneDepth(Device, Depth =>
            {
                for (int D = 0; D < ViewCount; D++)
                {
                    Device.Viewport = new Viewport((D % Columns) * TileSize, (D / Columns) * TileSize, TileSize, TileSize);
                    for (int S = 0; S < ListSurface.Count; S++)
                    {
                        DrawSurface(Device, Depth, ListSurface[S], ListVertices[S], ListIndices[S], ArrayView[D]);
                    }
                }
            });
            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = PreviousViewport;
            for (int S = 0; S < ListSurface.Count; S++)
            {
                ListVertices[S].Dispose();
                ListIndices[S].Dispose();
            }
        }

        static void DrawSurface(GraphicsDevice Device, Effect Depth, FoliageExposureSurface Surface, VertexBuffer Vertices, IndexBuffer Indices, Matrix ViewProjection)
        {
            if (Surface.LeafMap != null)
            {
                // The tree is still and already in its own space, so the wind stays off.
                Depth.CurrentTechnique = Depth.Techniques["Foliage"];
                Depth.Parameters["World"].SetValue(Matrix.Identity);
                Depth.Parameters["ViewProj"].SetValue(ViewProjection);
                Depth.Parameters["WindStrength"].SetValue(0f);
                Depth.Parameters["AlphaCut"].SetValue(AlphaCut);
                Depth.Parameters["ColorMap"].SetValue(Surface.LeafMap);
            }
            else
            {
                Depth.CurrentTechnique = Depth.Techniques["Depth"];
                Depth.Parameters["WorldViewProj"].SetValue(ViewProjection);
            }

            Device.SetVertexBuffer(Vertices);
            Device.Indices = Indices;
            foreach (EffectPass Pass in Depth.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Surface.ArrayIndex.Length / 3);
            }
        }

        static void Expose(GraphicsDevice Device, RenderTarget2D Maps, List<FoliageExposureSurface> ListSurface, Matrix[] ArrayView, int PositionCount, float Radius)
        {
            Vector4[] ArrayPosition = new Vector4[PositionCount];
            int Next = 0;
            foreach (FoliageExposureSurface ActiveSurface in ListSurface)
            {
                if (ActiveSurface.ArrayExposure == null)
                {
                    continue;
                }

                foreach (Vector3 Position in ActiveSurface.ArrayPosition)
                {
                    ArrayPosition[Next] = new Vector4(Position, 1f);
                    Next++;
                }
            }

            ExposeFrame Frame = new ExposeFrame();
            Frame.ViewCount = ViewCount;
            Frame.Columns = Columns;
            Frame.TileSize = TileSize;
            Frame.PositionCount = PositionCount;
            // About one map texel of depth, over the maps' depth range of twice the radius.
            Frame.Bias = (Radius * 2f / TileSize) / (Radius * 2f);
            float[] ArrayExposure = new float[PositionCount];
            using (ComputeShader ExposeShader = new ComputeShader(Device, ShaderBytes("FoliageExposure.cso")))
            using (ComputeBuffer Constants = new ComputeBuffer(Device, ComputeBufferKind.Constant, 1, Marshal.SizeOf(typeof(ExposeFrame))))
            using (ComputeBuffer Views = new ComputeBuffer(Device, ComputeBufferKind.Structured, ViewCount, 64))
            using (ComputeBuffer Positions = new ComputeBuffer(Device, ComputeBufferKind.Structured, PositionCount, 16))
            using (ComputeBuffer Exposure = new ComputeBuffer(Device, ComputeBufferKind.Structured, PositionCount, 4))
            {
                Constants.SetData(new ExposeFrame[] { Frame });
                Views.SetData(ArrayView);
                Positions.SetData(ArrayPosition);
                Device.SetComputeShader(ExposeShader);
                Device.SetComputeConstantBuffer(0, Constants);
                Device.SetComputeResource(0, Views);
                Device.SetComputeResource(1, Positions);
                Device.SetComputeTexture(2, Maps);
                Device.SetComputeUnorderedAccess(0, Exposure);
                Device.DispatchCompute((PositionCount + 63) / 64, 1, 1);
                Device.UnbindCompute();
                Exposure.GetData(ArrayExposure);
            }

            Next = 0;
            foreach (FoliageExposureSurface ActiveSurface in ListSurface)
            {
                if (ActiveSurface.ArrayExposure == null)
                {
                    continue;
                }

                Array.Copy(ArrayExposure, Next, ActiveSurface.ArrayExposure, 0, ActiveSurface.ArrayExposure.Length);
                Next += ActiveSurface.ArrayExposure.Length;
            }
        }

        static byte[] ShaderBytes(string Name)
        {
            using (Stream Source = typeof(FoliageExposureBake).Assembly.GetManifestResourceStream(Name))
            {
                byte[] ArrayData = new byte[Source.Length];
                int Read = 0;
                while (Read < ArrayData.Length)
                {
                    Read += Source.Read(ArrayData, Read, ArrayData.Length - Read);
                }

                return ArrayData;
            }
        }
    }
}
