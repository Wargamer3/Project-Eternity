using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A whole tree's relightable views, shared by every tree of the model: the leaves and the bark seen from 8 directions at
    // 3 elevations, captured once while the model loads.
    public sealed class FoliageImpostor : IDisposable
    {
        public const int Directions = 8;
        public const int Elevations = 3;
        public const int TileSize = 256;
        public const int Padding = 16;
        // Each view is captured at this many times the atlas's resolution, so an atlas texel holds the share of it the tree covers.
        public const int Supersample = 4;
        public readonly Vector3 Center;
        public readonly float Radius;
        // The tree's reach from its upright axis, and its height above and below Center, in shares of Radius. The card is cut to the
        // upright cylinder they make as the eye sees it, so it leaves out the empty corners of the views.
        public readonly float CardReach;
        public readonly float CardAbove;
        public readonly float CardBelow;
        public bool Ready { get; private set; }
        public Texture2D ColorAtlas { get; private set; }
        public Texture2D NormalAtlas { get; private set; }
        // How far each view's front surface stands out of the center toward the view, in radii, in x, and its share of bark in y,
        // both weighted by coverage.
        public Texture2D DepthAtlas { get; private set; }

        readonly GraphicsDevice Device;
        readonly float Height;
        readonly VertexBuffer Quad;
        readonly IndexBuffer QuadIndices;

        // Center and Radius frame the whole tree in the model's space. Height is the tree's height in that space. Reach, Above and
        // Below are the tree's reach from its upright axis through Center, and its extent above and below Center, in that space.
        public FoliageImpostor(GraphicsDevice Device, Vector3 Center, float Radius, float Height, float Reach, float Above, float Below)
        {
            this.Device = Device;
            this.Height = Height;
            this.Center = Center;
            this.Radius = Math.Max(0.01f, Radius * 1.02f);
            CardReach = Math.Min(1f, Reach * 1.02f / this.Radius);
            CardAbove = Math.Min(1f, Above * 1.02f / this.Radius);
            CardBelow = Math.Min(1f, Below * 1.02f / this.Radius);
            VertexPositionTexture[] ArrayCorners =
            {
                new VertexPositionTexture(new Vector3(-1, 1, 0), new Vector2(0, 0)),
                new VertexPositionTexture(new Vector3(1, 1, 0), new Vector2(1, 0)),
                new VertexPositionTexture(new Vector3(-1, -1, 0), new Vector2(0, 1)),
                new VertexPositionTexture(new Vector3(1, -1, 0), new Vector2(1, 1))
            };
            Quad = new VertexBuffer(Device, VertexPositionTexture.VertexDeclaration, 4, BufferUsage.WriteOnly);
            Quad.SetData(ArrayCorners);
            QuadIndices = new IndexBuffer(Device, IndexElementSize.SixteenBits, 6, BufferUsage.WriteOnly);
            QuadIndices.SetData(new short[] { 0, 1, 2, 1, 3, 2 });
        }

        // Renders every part into every view at Supersample times the atlas's resolution, then averages each block of the view into its
        // atlas texel. All the parts share each view's depth, so the trunk hides behind the leaves in front of it.
        public void Capture(Effect Shader, List<FoliageImpostorPart> ListParts)
        {
            Effect CaptureEffect = Shader.Clone();
            CaptureEffect.Parameters["AlphaCut"].SetValue(0.4f);
            int ViewTexels = (TileSize - Padding * 2) * Supersample;
            CaptureEffect.Parameters["CaptureTexels"].SetValue(Convert.ToSingle(ViewTexels));
            RenderTarget2D AtlasColor = new RenderTarget2D(Device, Directions * TileSize, Elevations * TileSize, true, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            RenderTarget2D AtlasNormal = new RenderTarget2D(Device, Directions * TileSize, Elevations * TileSize, true, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            RenderTarget2D AtlasDepth = new RenderTarget2D(Device, Directions * TileSize, Elevations * TileSize, true, SurfaceFormat.HalfVector2, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            RenderTarget2D ViewColor = new RenderTarget2D(Device, ViewTexels, ViewTexels, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
            RenderTarget2D ViewNormal = new RenderTarget2D(Device, ViewTexels, ViewTexels, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            RenderTarget2D ViewDepth = new RenderTarget2D(Device, ViewTexels, ViewTexels, false, SurfaceFormat.HalfVector2, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            RenderTargetBinding[] ArrayOutput = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            Device.SetRenderTargets(AtlasColor, AtlasNormal, AtlasDepth);
            Device.Clear(Color.Transparent);
            Device.BlendState = BlendState.Opaque;
            Device.RasterizerState = RasterizerState.CullNone;
            for (int V = 0; V < Directions * Elevations; V++)
            {
                int Direction = V % Directions;
                int Elevation = V / Directions;
                float Yaw = Direction * MathHelper.TwoPi / Directions;
                float Pitch = Elevation * MathHelper.PiOver4;
                Vector3 Facing = new Vector3(Convert.ToSingle(Math.Sin(Yaw) * Math.Cos(Pitch)), Convert.ToSingle(Math.Sin(Pitch)), Convert.ToSingle(Math.Cos(Yaw) * Math.Cos(Pitch)));
                Vector3 Right = new Vector3(Convert.ToSingle(Math.Cos(Yaw)), 0, -Convert.ToSingle(Math.Sin(Yaw)));
                Matrix View = Matrix.CreateLookAt(Center + Facing * Radius * 3f, Center, Vector3.Cross(Facing, Right));
                Matrix Projection = Matrix.CreateOrthographic(Radius * 2f, Radius * 2f, Radius, Radius * 5f);
                Device.SetRenderTargets(ViewColor, ViewNormal, ViewDepth);
                Device.Viewport = new Viewport(0, 0, ViewTexels, ViewTexels);
                Device.Clear(Color.Transparent);
                Device.DepthStencilState = DepthStencilState.Default;
                CaptureEffect.Parameters["ViewProj"].SetValue(View * Projection);
                foreach (FoliageImpostorPart CapturedPart in ListParts)
                {
                    DrawCapturedPart(CaptureEffect, CapturedPart);
                }

                Device.SetRenderTargets(AtlasColor, AtlasNormal, AtlasDepth);
                Device.Viewport = new Viewport(Direction * TileSize + Padding, Elevation * TileSize + Padding, TileSize - Padding * 2, TileSize - Padding * 2);
                Device.DepthStencilState = DepthStencilState.None;
                CaptureEffect.Parameters["CaptureColor"].SetValue(ViewColor);
                CaptureEffect.Parameters["CaptureNormal"].SetValue(ViewNormal);
                CaptureEffect.Parameters["CaptureDepth"].SetValue(ViewDepth);
                CaptureEffect.CurrentTechnique = CaptureEffect.Techniques["ImpostorResolve"];
                Device.SetVertexBuffer(Quad);
                Device.Indices = QuadIndices;
                CaptureEffect.CurrentTechnique.Passes[0].Apply();
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, 2);
            }

            // Unbinding the render targets generates their complete mip chains on the GPU.
            Device.SetRenderTargets(ArrayOutput);
            Device.Viewport = PreviousViewport;
            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
            CaptureEffect.Dispose();
            ViewColor.Dispose();
            ViewNormal.Dispose();
            ViewDepth.Dispose();
            ColorAtlas = AtlasColor;
            NormalAtlas = AtlasNormal;
            DepthAtlas = AtlasDepth;
            Ready = true;
        }

        void DrawCapturedPart(Effect CaptureEffect, FoliageImpostorPart CapturedPart)
        {
            if (CapturedPart.IsLeaf)
            {
                CaptureEffect.CurrentTechnique = CaptureEffect.Techniques["ImpostorCapture"];
            }
            else
            {
                CaptureEffect.CurrentTechnique = CaptureEffect.Techniques["ImpostorBarkCapture"];
            }

            CaptureEffect.Parameters["World"].SetValue(CapturedPart.Node);
            CaptureEffect.Parameters["FoliageCenter"].SetValue(CapturedPart.FoliageCenter);
            CaptureEffect.Parameters["ColorMap"].SetValue(CapturedPart.Texture);
            if (CapturedPart.NormalMap == null)
            {
                CaptureEffect.Parameters["NormalStrength"].SetValue(0f);
            }
            else
            {
                CaptureEffect.Parameters["NormalMap"].SetValue(CapturedPart.NormalMap);
                CaptureEffect.Parameters["NormalStrength"].SetValue(1f);
            }
            Device.SetVertexBuffer(CapturedPart.Vertices);
            Device.Indices = CapturedPart.Indices;
            CaptureEffect.CurrentTechnique.Passes[0].Apply();
            Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, CapturedPart.Triangles);
        }

        // Draws one card per visible tree. The caller binds the visible trees and sets VisibleStart to the far level's first tree.
        public void Draw(Effect Shader, Matrix View, Matrix Projection, ComputeBuffer Arguments, int Offset)
        {
            Shader.Parameters["ViewProj"].SetValue(View * Projection);
            Shader.Parameters["SceneEye"].SetValue(Matrix.Invert(View).Translation);
            Shader.Parameters["ImpostorCenter"].SetValue(Center);
            Shader.Parameters["ImpostorRadius"].SetValue(Radius);
            Shader.Parameters["ImpostorHeight"].SetValue(Height);
            Shader.Parameters["ImpostorColor"].SetValue(ColorAtlas);
            Shader.Parameters["ImpostorNormal"].SetValue(NormalAtlas);
            Shader.Parameters["ImpostorDepth"].SetValue(DepthAtlas);
            Shader.Parameters["ImpostorCard"].SetValue(new Vector3(CardReach, CardAbove, CardBelow));
            if (PictureOptions.Msaa)
            {
                Shader.CurrentTechnique = Shader.Techniques["ImpostorSmoothVisible"];
            }
            else
            {
                Shader.CurrentTechnique = Shader.Techniques["ImpostorVisible"];
            }

            Device.SetVertexBuffer(Quad);
            Device.Indices = QuadIndices;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Shader.CurrentTechnique.Passes[0].Apply();
            Device.DrawIndexedInstancedIndirect(PrimitiveType.TriangleList, Arguments, Offset);
        }

        // Draws one card per visible tree into a depth pass, facing the pass's eye, at the depth of the tree's front surface. An
        // orthographic eye, such as the sun's, faces every card the same way.
        public void DrawDepth(Effect Shader, Matrix View, Matrix Projection, ComputeBuffer Arguments, int Offset)
        {
            Matrix Camera = Matrix.Invert(View);
            Vector4 SceneEye = new Vector4(Camera.Translation, 1f);
            if (Projection.M44 != 0f)
            {
                SceneEye = new Vector4(Camera.Backward, 0f);
            }

            Shader.Parameters["ViewProj"].SetValue(View * Projection);
            Shader.Parameters["SceneEye"].SetValue(SceneEye);
            Shader.Parameters["ImpostorCenter"].SetValue(Center);
            Shader.Parameters["ImpostorRadius"].SetValue(Radius);
            Shader.Parameters["ImpostorColor"].SetValue(ColorAtlas);
            Shader.Parameters["ImpostorDepth"].SetValue(DepthAtlas);
            Shader.CurrentTechnique = Shader.Techniques["ImpostorDepth"];
            Device.SetVertexBuffer(Quad);
            Device.Indices = QuadIndices;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Shader.CurrentTechnique.Passes[0].Apply();
            Device.DrawIndexedInstancedIndirect(PrimitiveType.TriangleList, Arguments, Offset);
        }

        public void Dispose()
        {
            Quad.Dispose();
            QuadIndices.Dispose();
            if (ColorAtlas != null)
            {
                ColorAtlas.Dispose();
            }

            if (NormalAtlas != null)
            {
                NormalAtlas.Dispose();
            }

            if (DepthAtlas != null)
            {
                DepthAtlas.Dispose();
            }
            Ready = false;
        }
    }
}
