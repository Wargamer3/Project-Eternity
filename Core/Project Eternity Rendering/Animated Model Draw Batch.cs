using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Rendering
{
    public enum ModelTransparencyModes { SeparatePasses, SortedDepthWrite, SortedDepthRead }

    public sealed class AnimatedModelDrawBatch : IDisposable
    {
        private struct ModelPartDraw
        {
            public Animated3DModel Model;
            public Animated3DModel.AnimatedPart Part;
            public AlphaTestEffect Effect;
            public Matrix World;
            public float Opacity;
            public float DistanceSquared;
            public int SubmissionIndex;
            public bool FogEnabled;
            public bool Additive;
            public bool HasOpaqueTexels;
            public bool OverShadows;
        }

        private readonly GraphicsDevice Device;
        private readonly DepthStencilState ReadTranslucentDepth;
        private readonly DepthStencilState WriteTranslucentDepth;
        private readonly List<ModelPartDraw> ListOpaqueDraw;
        private readonly List<ModelPartDraw> ListTransparentDraw;
        private readonly Dictionary<Animated3DModel, ModelPartDraw> DicPreparedDrawByModel;
        private Matrix View;
        private Matrix Projection;
        private ModelTransparencyModes TransparencyMode;
        private bool UsesGpu;
        private bool GroundDrawn;

        public AnimatedModelDrawBatch(GraphicsDevice Device)
        {
            this.Device = Device;
            ReadTranslucentDepth = new DepthStencilState { DepthBufferFunction = CompareFunction.Less, DepthBufferWriteEnable = false };
            WriteTranslucentDepth = new DepthStencilState { DepthBufferFunction = CompareFunction.Less };
            ListOpaqueDraw = new List<ModelPartDraw>();
            ListTransparentDraw = new List<ModelPartDraw>();
            DicPreparedDrawByModel = new Dictionary<Animated3DModel, ModelPartDraw>();
        }

        public void Begin(Matrix View, Matrix Projection, ModelTransparencyModes TransparencyMode)
        {
            this.View = View;
            this.Projection = Projection;
            this.TransparencyMode = TransparencyMode;
            ListOpaqueDraw.Clear();
            ListTransparentDraw.Clear();
            DicPreparedDrawByModel.Clear();
            UsesGpu = false;
            GroundDrawn = false;
        }

        public void Add(Animated3DModel Model, AlphaTestEffect ModelEffect, Matrix World, float Opacity)
        {
            Add(Model, ModelEffect, World, Opacity, false);
        }

        /// <summary>
        /// Adds a model. DrawGround leaves out the opaque parts of the models drawn over the shadows.
        /// </summary>
        public void Add(Animated3DModel Model, AlphaTestEffect ModelEffect, Matrix World, float Opacity, bool OverShadows)
        {
            Matrix ModelView = World * View;
            Model.PrepareModelDraw(ModelEffect, World, ModelView, Projection);
            UsesGpu |= Model.UsesGpuMesh;
            DicPreparedDrawByModel[Model] = new ModelPartDraw { Model = Model, Effect = ModelEffect, World = World };
            foreach (Animated3DModel.AnimatedPart ModelPart in Model.ListAnimatedPart)
            {
                float PartOpacity = Model.GetPartOpacity(ModelPart, Opacity);
                if (PartOpacity <= 0 || !Model.IsPartVisible(ModelPart))
                {
                    continue;
                }

                ModelPartDraw PartDraw = new ModelPartDraw
                {
                    Model = Model,
                    Part = ModelPart,
                    Effect = ModelEffect,
                    World = World,
                    Opacity = PartOpacity,
                    FogEnabled = ModelEffect.FogEnabled,
                    Additive = Model.IsPartAdditive(ModelPart),
                    HasOpaqueTexels = Model.HasOpaqueTexels(ModelPart, PartOpacity),
                    OverShadows = OverShadows
                };

                if (PartDraw.Additive || Model.IsPartTranslucent(ModelPart, PartOpacity))
                {
                    PartDraw.DistanceSquared = Vector3.Transform(ModelPart.Centroid, ModelView).LengthSquared();
                    PartDraw.SubmissionIndex = ListTransparentDraw.Count;
                    ListTransparentDraw.Add(PartDraw);
                }
                else
                {
                    ListOpaqueDraw.Add(PartDraw);
                }
            }
        }

        /// <summary>
        /// Draws the opaque parts shadows fall on, once every model is added. Draw does the rest.
        /// </summary>
        public void DrawGround()
        {
            DrawParts(true);
            GroundDrawn = true;
        }

        public void Draw()
        {
            DrawParts(false);
        }

        private bool IsDrawnNow(ModelPartDraw PartDraw, bool GroundOnly)
        {
            if (GroundOnly)
            {
                return !PartDraw.OverShadows;
            }

            return PartDraw.OverShadows || !GroundDrawn;
        }

        private void DrawParts(bool GroundOnly)
        {
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            SamplerState PreviousSampler = Device.SamplerStates[0];
            IndexBuffer PreviousIndices = Device.Indices;
            Texture PreviousTexture = Device.Textures[0];
            Texture PreviousVertexTexture0 = null;
            SamplerState PreviousVertexSampler0 = null;
            if (UsesGpu)
            {
                PreviousVertexTexture0 = Device.VertexTextures[0];
                PreviousVertexSampler0 = Device.VertexSamplerStates[0];
            }

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            foreach (ModelPartDraw OpaqueDraw in ListOpaqueDraw)
            {
                if (IsDrawnNow(OpaqueDraw, GroundOnly))
                {
                    DrawPart(OpaqueDraw, CompareFunction.Always);
                }
            }

            if (TransparencyMode != ModelTransparencyModes.SortedDepthRead)
            {
                foreach (ModelPartDraw TransparentDraw in ListTransparentDraw)
                {
                    if (!TransparentDraw.Additive && TransparentDraw.HasOpaqueTexels && IsDrawnNow(TransparentDraw, GroundOnly))
                    {
                        DrawPart(TransparentDraw, CompareFunction.Equal);
                    }
                }
            }

            if (!GroundOnly && TransparencyMode == ModelTransparencyModes.SeparatePasses)
            {
                DrawSeparatePasses();
            }
            else if (!GroundOnly)
            {
                ListTransparentDraw.Sort(CompareBackToFront);
                foreach (ModelPartDraw SortedDraw in ListTransparentDraw)
                {
                    if (SortedDraw.Additive)
                    {
                        DrawAdditive(SortedDraw);
                    }
                    else if (TransparencyMode == ModelTransparencyModes.SortedDepthWrite)
                    {
                        Device.BlendState = BlendState.AlphaBlend;
                        Device.DepthStencilState = WriteTranslucentDepth;
                        DrawPart(SortedDraw, CompareFunction.Greater);
                    }
                    else
                    {
                        Device.BlendState = BlendState.AlphaBlend;
                        Device.DepthStencilState = ReadTranslucentDepth;
                        DrawPart(SortedDraw, CompareFunction.Always);
                    }
                }
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
            Device.SamplerStates[0] = PreviousSampler;
            Device.Indices = PreviousIndices;
            Device.Textures[0] = PreviousTexture;
            if (UsesGpu)
            {
                Device.VertexTextures[0] = PreviousVertexTexture0;
                Device.VertexSamplerStates[0] = PreviousVertexSampler0;
            }
        }

        private void DrawSeparatePasses()
        {
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = ReadTranslucentDepth;
            foreach (ModelPartDraw TransparentDraw in ListTransparentDraw)
            {
                if (!TransparentDraw.Additive)
                {
                    CompareFunction AlphaFunction = CompareFunction.Always;
                    if (TransparentDraw.HasOpaqueTexels)
                    {
                        AlphaFunction = CompareFunction.Less;
                    }

                    DrawPart(TransparentDraw, AlphaFunction);
                }
            }

            foreach (ModelPartDraw AdditiveDraw in ListTransparentDraw)
            {
                if (AdditiveDraw.Additive)
                {
                    DrawAdditive(AdditiveDraw);
                }
            }
        }

        private void DrawAdditive(ModelPartDraw AdditiveDraw)
        {
            Device.BlendState = AdditiveDraw.Model.GetAdditiveBlend(Device);
            Device.DepthStencilState = ReadTranslucentDepth;
            DrawPart(AdditiveDraw, CompareFunction.Always);
        }

        private void DrawPart(ModelPartDraw PartDraw, CompareFunction AlphaFunction)
        {
            AlphaTestEffect ModelEffect = PartDraw.Effect;
            //A model added at several places keeps the state of the last place it was prepared for.
            ModelPartDraw PreparedDraw = DicPreparedDrawByModel[PartDraw.Model];
            if (PreparedDraw.World != PartDraw.World || PreparedDraw.Effect != ModelEffect)
            {
                PartDraw.Model.PrepareModelDraw(ModelEffect, PartDraw.World, PartDraw.World * View, Projection);
                DicPreparedDrawByModel[PartDraw.Model] = PartDraw;
            }

            Animated3DModel.SetModelDrawMatrices(ModelEffect, View, Projection, PartDraw.World);
            ModelEffect.FogEnabled = PartDraw.FogEnabled;
            ModelEffect.Alpha = PartDraw.Opacity;
            ModelEffect.AlphaFunction = AlphaFunction;
            ModelEffect.ReferenceAlpha = 255;
            if (AlphaFunction == CompareFunction.Greater)
            {
                ModelEffect.ReferenceAlpha = 0;
            }

            PartDraw.Model.DrawPart(Device, ModelEffect, PartDraw.Part);
        }

        public void Dispose()
        {
            ReadTranslucentDepth.Dispose();
            WriteTranslucentDepth.Dispose();
        }

        private static int CompareBackToFront(ModelPartDraw FirstDraw, ModelPartDraw SecondDraw)
        {
            int DistanceOrder = SecondDraw.DistanceSquared.CompareTo(FirstDraw.DistanceSquared);
            if (DistanceOrder != 0)
            {
                return DistanceOrder;
            }

            return FirstDraw.SubmissionIndex.CompareTo(SecondDraw.SubmissionIndex);
        }
    }
}
