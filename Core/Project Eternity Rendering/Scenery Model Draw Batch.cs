using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Rendering
{
    // Draws many scenery models together: every opaque texel first, then the translucent ones, then the additive parts.
    public sealed class SceneryModelDrawBatch : IDisposable
    {
        private struct SceneryPartDraw
        {
            public SceneryModel Model;
            public SceneryPart Part;
            public AlphaTestEffect Effect;
            public Matrix World;
            public float Opacity;
        }

        private readonly GraphicsDevice Device;
        private readonly DepthStencilState ReadDepth;
        private readonly List<SceneryPartDraw> ListOpaqueDraw;
        private readonly List<SceneryPartDraw> ListTranslucentDraw;
        private readonly List<SceneryPartDraw> ListAdditiveDraw;
        private Matrix View;
        private Matrix Projection;

        public SceneryModelDrawBatch(GraphicsDevice Device)
        {
            this.Device = Device;
            ReadDepth = new DepthStencilState();
            ReadDepth.DepthBufferFunction = CompareFunction.Less;
            ReadDepth.DepthBufferWriteEnable = false;
            ListOpaqueDraw = new List<SceneryPartDraw>();
            ListTranslucentDraw = new List<SceneryPartDraw>();
            ListAdditiveDraw = new List<SceneryPartDraw>();
        }

        public void Begin(Matrix View, Matrix Projection)
        {
            this.View = View;
            this.Projection = Projection;
            ListOpaqueDraw.Clear();
            ListTranslucentDraw.Clear();
            ListAdditiveDraw.Clear();
        }

        public void Add(SceneryModel Model, AlphaTestEffect ModelEffect, Matrix World, float Opacity)
        {
            foreach (SceneryPart ActivePart in Model.ListPart)
            {
                SceneryPartDraw PartDraw = new SceneryPartDraw();
                PartDraw.Model = Model;
                PartDraw.Part = ActivePart;
                PartDraw.Effect = ModelEffect;
                PartDraw.World = World;
                PartDraw.Opacity = Opacity;
                if (ActivePart.IsAdditive)
                {
                    ListAdditiveDraw.Add(PartDraw);
                }
                else if (ActivePart.IsTranslucent || Opacity < 1f)
                {
                    ListTranslucentDraw.Add(PartDraw);
                }
                else
                {
                    ListOpaqueDraw.Add(PartDraw);
                }
            }
        }

        public void Draw()
        {
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            SamplerState PreviousSampler = Device.SamplerStates[0];
            Texture PreviousTexture = Device.Textures[0];

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            foreach (SceneryPartDraw OpaqueDraw in ListOpaqueDraw)
            {
                DrawPart(OpaqueDraw, CompareFunction.Always);
            }

            // A faded part has no opaque texel.
            foreach (SceneryPartDraw TranslucentDraw in ListTranslucentDraw)
            {
                if (TranslucentDraw.Opacity == 1f)
                {
                    DrawPart(TranslucentDraw, CompareFunction.Equal);
                }
            }

            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = ReadDepth;
            foreach (SceneryPartDraw TranslucentDraw in ListTranslucentDraw)
            {
                DrawPart(TranslucentDraw, CompareFunction.Less);
            }

            foreach (SceneryPartDraw AdditiveDraw in ListAdditiveDraw)
            {
                Device.BlendState = AdditiveDraw.Model.AdditiveBlend;
                DrawPart(AdditiveDraw, CompareFunction.Always);
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
            Device.SamplerStates[0] = PreviousSampler;
            Device.Textures[0] = PreviousTexture;
        }

        private void DrawPart(SceneryPartDraw PartDraw, CompareFunction AlphaFunction)
        {
            Animated3DModel.SetModelDrawMatrices(PartDraw.Effect, View, Projection, PartDraw.World);
            PartDraw.Effect.Alpha = PartDraw.Opacity;
            PartDraw.Effect.AlphaFunction = AlphaFunction;
            PartDraw.Effect.ReferenceAlpha = byte.MaxValue;
            PartDraw.Model.DrawPart(Device, PartDraw.Effect, PartDraw.Part);
        }

        public void Dispose()
        {
            ReadDepth.Dispose();
        }
    }
}
