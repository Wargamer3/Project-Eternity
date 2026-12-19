using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public sealed class AnimationOrbitPreview : IDisposable
    {
        private const int GridSpacing = 32;
        private const int GridHalfWidth = 320;

        private readonly BasicEffect GridEffect;
        private readonly VertexPositionColor[] ArrayGridVertex;
        private float Yaw = 0.65f;
        private float Pitch = -0.45f;
        private float Zoom = 1;

        public AnimationOrbitPreview(GraphicsDevice Graphics)
        {
            GridEffect = new BasicEffect(Graphics);
            GridEffect.VertexColorEnabled = true;

            List<VertexPositionColor> ListGridVertex = new List<VertexPositionColor>();
            Color GridColor = new Color(60, 67, 77);
            for (int G = -GridHalfWidth; G <= GridHalfWidth; G += GridSpacing)
            {
                ListGridVertex.Add(new VertexPositionColor(new Vector3(G, 0, -GridHalfWidth), GridColor));
                ListGridVertex.Add(new VertexPositionColor(new Vector3(G, 0, GridHalfWidth), GridColor));
                ListGridVertex.Add(new VertexPositionColor(new Vector3(-GridHalfWidth, 0, G), GridColor));
                ListGridVertex.Add(new VertexPositionColor(new Vector3(GridHalfWidth, 0, G), GridColor));
            }

            Color XColor = new Color(238, 100, 95);
            Color YColor = new Color(100, 228, 136);
            Color ZColor = new Color(106, 157, 255);
            ListGridVertex.Add(new VertexPositionColor(Vector3.Zero, XColor));
            ListGridVertex.Add(new VertexPositionColor(Vector3.Right * GridHalfWidth, XColor));
            ListGridVertex.Add(new VertexPositionColor(Vector3.Zero, YColor));
            ListGridVertex.Add(new VertexPositionColor(Vector3.Up * GridHalfWidth / 2, YColor));
            ListGridVertex.Add(new VertexPositionColor(Vector3.Zero, ZColor));
            ListGridVertex.Add(new VertexPositionColor(Vector3.Backward * GridHalfWidth, ZColor));
            ArrayGridVertex = ListGridVertex.ToArray();
        }

        public void Rotate(int Horizontal, int Vertical)
        {
            Yaw = MathHelper.WrapAngle(Yaw - Horizontal * 0.01f);
            Pitch = MathHelper.Clamp(Pitch - Vertical * 0.01f, -1.5f, 1.5f);
        }

        public void ChangeZoom(int WheelDelta)
        {
            float ZoomChange = Convert.ToSingle(Math.Pow(1.15, -WheelDelta / 120d));
            Zoom = MathHelper.Clamp(Zoom * ZoomChange, 0.2f, 5);
        }

        public void Draw(GraphicsDevice Graphics, AnimationClassEditor Animation, int Frame)
        {
            float Distance = Math.Max(Animation.ScreenWidth, Animation.ScreenHeight) * Zoom;
            Matrix CameraRotation = Matrix.CreateFromYawPitchRoll(Yaw, Pitch, 0);
            Vector3 CameraPosition = Vector3.Transform(Vector3.Backward * Distance, CameraRotation);
            Matrix View = Matrix.CreateLookAt(CameraPosition, Vector3.Zero, Vector3.Up);
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Graphics.Viewport.AspectRatio, 1, Distance + 10000);

            Graphics.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, new Color(28, 33, 41), 1, 0);
            BlendState PreviousBlend = Graphics.BlendState;
            DepthStencilState PreviousDepth = Graphics.DepthStencilState;
            RasterizerState PreviousRasterizer = Graphics.RasterizerState;
            try
            {
                Graphics.BlendState = BlendState.Opaque;
                Graphics.DepthStencilState = DepthStencilState.None;
                Graphics.RasterizerState = RasterizerState.CullNone;
                GridEffect.View = View;
                GridEffect.Projection = Projection;
                foreach (EffectPass GridPass in GridEffect.CurrentTechnique.Passes)
                {
                    GridPass.Apply();
                    Graphics.DrawUserPrimitives(PrimitiveType.LineList, ArrayGridVertex, 0, ArrayGridVertex.Length / 2);
                }

                Animation.DrawWorld(Graphics, Matrix.Identity, View, Projection, Frame, SceneLighting.Unlit, false, 1);
            }
            finally
            {
                Graphics.BlendState = PreviousBlend;
                Graphics.DepthStencilState = PreviousDepth;
                Graphics.RasterizerState = PreviousRasterizer;
            }
        }

        public void Dispose()
        {
            GridEffect.Dispose();
        }
    }
}
