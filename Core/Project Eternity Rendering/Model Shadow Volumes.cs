using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>
    /// Shadows of models on what is already drawn. Each triangle facing away from the light is stretched along the light down to a level plane; what is drawn inside these volumes is darkened once,
    /// however many of them hold it. The target needs a stencil, which Draw clears.
    /// </summary>
    public sealed class ModelShadowVolumes : IDisposable
    {
        private enum Facings { Lit, Away, Turned }

        private struct ShadowRange
        {
            public float Darkness;
            public int FirstIndex;
            public int IndexCount;
        }

        // A light closer to level than this casts no shadow: it would stretch out of sight.
        private const float LevelLight = 0.001f;
        private readonly GraphicsDevice Device;
        private readonly BasicEffect VolumeEffect;
        private readonly DepthStencilState CountState;
        private readonly DepthStencilState DarkenState;
        private readonly BlendState NoColorBlend;
        private readonly BlendState DarkenBlend;
        private readonly RasterizerState VolumeRasterizer;
        private readonly VertexPosition[] ArrayScreenVertex;
        private readonly List<ShadowRange> ListRange;
        private VertexPosition[] ArrayVertex;
        private int VertexCount;
        private int[] ArrayIndex;
        private int IndexCount;
        // Of the mesh being added.
        private Facings[] ArrayFacing;
        private Vector3 LightDirection;
        private float GroundHeight;

        public ModelShadowVolumes(GraphicsDevice Device)
        {
            this.Device = Device;
            VolumeEffect = new BasicEffect(Device);
            ListRange = new List<ShadowRange>();
            ArrayVertex = Array.Empty<VertexPosition>();
            ArrayIndex = Array.Empty<int>();
            ArrayFacing = Array.Empty<Facings>();
            // Counting the faces hidden behind the scene, not the visible ones, stays right with the camera inside a shadow.
            CountState = new DepthStencilState
            {
                DepthBufferWriteEnable = false,
                DepthBufferFunction = CompareFunction.Less,
                StencilEnable = true,
                TwoSidedStencilMode = true,
                StencilDepthBufferFail = StencilOperation.Increment,
                CounterClockwiseStencilDepthBufferFail = StencilOperation.Decrement
            };
            DarkenState = new DepthStencilState { DepthBufferEnable = false, DepthBufferWriteEnable = false, StencilEnable = true, StencilFunction = CompareFunction.NotEqual, StencilPass = StencilOperation.Zero };
            NoColorBlend = new BlendState { ColorWriteChannels = ColorWriteChannels.None };
            DarkenBlend = new BlendState
            {
                ColorSourceBlend = Blend.SourceAlpha,
                ColorDestinationBlend = Blend.InverseSourceAlpha,
                ColorWriteChannels = ColorWriteChannels.Red | ColorWriteChannels.Green | ColorWriteChannels.Blue
            };
            VolumeRasterizer = new RasterizerState { CullMode = CullMode.None, DepthClipEnable = false };
            ArrayScreenVertex = new VertexPosition[]
            {
                new VertexPosition(new Vector3(-1, 1, 0)), new VertexPosition(new Vector3(1, 1, 0)), new VertexPosition(new Vector3(-1, -1, 0)), new VertexPosition(new Vector3(1, -1, 0))
            };
        }

        public void Begin()
        {
            VertexCount = 0;
            IndexCount = 0;
            ListRange.Clear();
        }

        /// <summary>
        /// Adds the shadow of a model in its current pose. LightDirection goes toward the light; the shadow stops at the height GroundHeight.
        /// </summary>
        public void Add(Animated3DModel Model, Matrix World, Vector3 LightDirection, float GroundHeight, float Darkness)
        {
            if (LightDirection.Y <= LevelLight * LightDirection.Length())
            {
                return;
            }

            this.LightDirection = LightDirection / LightDirection.Y;
            this.GroundHeight = GroundHeight;
            int FirstIndex = IndexCount;
            Model.AddShadowVolumes(World, this);
            ListRange.Add(new ShadowRange { Darkness = Darkness, FirstIndex = FirstIndex, IndexCount = IndexCount - FirstIndex });
        }

        /// <summary>
        /// Closes the volume between the triangles facing away from the light and their fall on the ground. A double-sided triangle facing the light is turned, so it always counts.
        /// </summary>
        internal void AddMesh(Vector3[] ArrayPosition, ModelShadowOutline Outline, bool DoubleSided)
        {
            int PositionCount = Outline.ArraySourceVertex.Length;
            int[] ArrayCorner = Outline.ArrayCorner;
            int TriangleCount = ArrayCorner.Length / 3;
            Reserve(PositionCount * 2, TriangleCount * 24, TriangleCount);
            int FirstVertex = VertexCount;
            for (int P = 0; P < PositionCount; P++)
            {
                Vector3 Position = ArrayPosition[P];
                float Height = Math.Max(0, Position.Y - GroundHeight);
                ArrayVertex[FirstVertex + P * 2].Position = Position;
                ArrayVertex[FirstVertex + P * 2 + 1].Position = new Vector3(Position.X - LightDirection.X * Height, Position.Y - Height, Position.Z - LightDirection.Z * Height);
            }

            VertexCount += PositionCount * 2;
            for (int T = 0; T < TriangleCount; T++)
            {
                ArrayFacing[T] = GetFacing(ArrayPosition[ArrayCorner[T * 3]], ArrayPosition[ArrayCorner[T * 3 + 1]], ArrayPosition[ArrayCorner[T * 3 + 2]], DoubleSided);
            }

            for (int T = 0; T < TriangleCount; T++)
            {
                if (ArrayFacing[T] != Facings.Lit)
                {
                    AddTriangleVolume(Outline, T, FirstVertex);
                }
            }
        }

        private Facings GetFacing(Vector3 FirstCorner, Vector3 SecondCorner, Vector3 ThirdCorner, bool DoubleSided)
        {
            float Facing = Vector3.Dot(Vector3.Cross(SecondCorner - FirstCorner, ThirdCorner - FirstCorner), LightDirection);
            if (Facing < 0)
            {
                return Facings.Away;
            }

            if (Facing > 0 && DoubleSided)
            {
                return Facings.Turned;
            }

            return Facings.Lit;
        }

        private void AddTriangleVolume(ModelShadowOutline Outline, int Triangle, int FirstVertex)
        {
            for (int C = Triangle * 3; C < Triangle * 3 + 3; C++)
            {
                int Neighbour = Outline.ArrayNeighbour[C];
                if (Neighbour >= 0 && ArrayFacing[Neighbour] == ArrayFacing[Triangle])
                {
                    continue;
                }

                int StartVertex = FirstVertex + Outline.ArrayCorner[C] * 2;
                int EndVertex = FirstVertex + Outline.ArrayCorner[ModelShadowOutline.GetNextCorner(C)] * 2;
                if (ArrayFacing[Triangle] == Facings.Turned)
                {
                    AddSide(StartVertex, EndVertex);
                }
                else
                {
                    AddSide(EndVertex, StartVertex);
                }
            }

            // The triangle above and its fall below, each turned outward.
            int FirstCorner = FirstVertex + Outline.ArrayCorner[Triangle * 3] * 2;
            int SecondCorner = FirstVertex + Outline.ArrayCorner[Triangle * 3 + 1] * 2;
            int ThirdCorner = FirstVertex + Outline.ArrayCorner[Triangle * 3 + 2] * 2;
            if (ArrayFacing[Triangle] == Facings.Turned)
            {
                AddTriangle(FirstCorner, SecondCorner, ThirdCorner);
                AddTriangle(FirstCorner + 1, ThirdCorner + 1, SecondCorner + 1);
            }
            else
            {
                AddTriangle(FirstCorner, ThirdCorner, SecondCorner);
                AddTriangle(FirstCorner + 1, SecondCorner + 1, ThirdCorner + 1);
            }
        }

        // Each vertex is followed by its fall on the ground.
        private void AddSide(int StartVertex, int EndVertex)
        {
            AddTriangle(StartVertex, StartVertex + 1, EndVertex);
            AddTriangle(EndVertex, StartVertex + 1, EndVertex + 1);
        }

        private void AddTriangle(int FirstVertex, int SecondVertex, int ThirdVertex)
        {
            ArrayIndex[IndexCount] = FirstVertex;
            ArrayIndex[IndexCount + 1] = SecondVertex;
            ArrayIndex[IndexCount + 2] = ThirdVertex;
            IndexCount += 3;
        }

        private void Reserve(int AddedVertexCount, int AddedIndexCount, int TriangleCount)
        {
            if (ArrayVertex.Length < VertexCount + AddedVertexCount)
            {
                Array.Resize(ref ArrayVertex, Math.Max(VertexCount + AddedVertexCount, ArrayVertex.Length * 2));
            }

            if (ArrayIndex.Length < IndexCount + AddedIndexCount)
            {
                Array.Resize(ref ArrayIndex, Math.Max(IndexCount + AddedIndexCount, ArrayIndex.Length * 2));
            }

            if (ArrayFacing.Length < TriangleCount)
            {
                ArrayFacing = new Facings[TriangleCount];
            }
        }

        /// <summary>
        /// Darkens what is drawn so far. Darkness goes from 0 to 1, a black shadow; shadows as dark as each other don't add up where they meet.
        /// </summary>
        public void Draw(Matrix View, Matrix Projection)
        {
            if (IndexCount == 0)
            {
                return;
            }

            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            Device.Clear(ClearOptions.Stencil, Vector4.Zero, 1, 0);
            Device.RasterizerState = VolumeRasterizer;
            for (int R = 0; R < ListRange.Count; R++)
            {
                if (!HasEarlierRange(R))
                {
                    DrawRanges(R, View, Projection);
                }
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
        }

        private bool HasEarlierRange(int RangeIndex)
        {
            for (int R = 0; R < RangeIndex; R++)
            {
                if (ListRange[R].Darkness == ListRange[RangeIndex].Darkness)
                {
                    return true;
                }
            }

            return false;
        }

        private void DrawRanges(int FirstRange, Matrix View, Matrix Projection)
        {
            float Darkness = ListRange[FirstRange].Darkness;
            Device.BlendState = NoColorBlend;
            Device.DepthStencilState = CountState;
            VolumeEffect.View = View;
            VolumeEffect.Projection = Projection;
            VolumeEffect.CurrentTechnique.Passes[0].Apply();
            for (int R = FirstRange; R < ListRange.Count; R++)
            {
                if (ListRange[R].Darkness == Darkness && ListRange[R].IndexCount > 0)
                {
                    Device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, VertexCount, ArrayIndex, ListRange[R].FirstIndex, ListRange[R].IndexCount / 3);
                }
            }

            Device.BlendState = DarkenBlend;
            Device.DepthStencilState = DarkenState;
            VolumeEffect.View = Matrix.Identity;
            VolumeEffect.Projection = Matrix.Identity;
            VolumeEffect.DiffuseColor = Vector3.Zero;
            VolumeEffect.Alpha = Darkness;
            VolumeEffect.CurrentTechnique.Passes[0].Apply();
            Device.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayScreenVertex, 0, 2);
        }

        public void Dispose()
        {
            VolumeEffect.Dispose();
            CountState.Dispose();
            DarkenState.Dispose();
            NoColorBlend.Dispose();
            DarkenBlend.Dispose();
            VolumeRasterizer.Dispose();
        }
    }
}
