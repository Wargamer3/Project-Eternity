using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// sky_bg.mds: the ring of eight sides behind the clouds, from the colour of the sky's foot to that of its top, and the same upside down under the horizon.
    /// </summary>
    public class GridSkyRing
    {
        private const int SideCount = 8;
        private const float RingRadius = 13200f;
        private const float RingHeight = 6000f;
        private const float RingNearPlane = 10f;
        private const float RingFarPlane = 40000f;

        private readonly VertexPositionColor[] ArrayVertex;
        private readonly BasicEffect RingEffect;

        public GridSkyRing(GraphicsDevice g)
        {
            RingEffect = new BasicEffect(g);
            RingEffect.VertexColorEnabled = true;
            RingEffect.LightingEnabled = false;
            RingEffect.FogEnabled = false;
            ArrayVertex = new VertexPositionColor[(SideCount + 1) * 2];
        }

        /// <summary>
        /// A camera's projection with the distances of the sky.
        /// </summary>
        public static Matrix GetSkyProjection(Matrix CameraProjection)
        {
            Matrix SkyProjection = CameraProjection;
            SkyProjection.M33 = RingFarPlane / (RingNearPlane - RingFarPlane);
            SkyProjection.M43 = RingNearPlane * RingFarPlane / (RingNearPlane - RingFarPlane);
            return SkyProjection;
        }

        /// <summary>
        /// The ring in the colours of the light the map has now. It has no texture, so its colours are the screen's own and its top meets the cleared
        /// background without a seam.
        /// </summary>
        public void SetColors(Color TopColor, Color FootColor)
        {
            for (int S = 0; S <= SideCount; ++S)
            {
                float Angle = S * MathHelper.TwoPi / SideCount;
                Vector3 Foot = new Vector3((float)Math.Sin(Angle) * RingRadius, 0f, (float)Math.Cos(Angle) * RingRadius);
                ArrayVertex[S * 2] = new VertexPositionColor(Foot, FootColor);
                ArrayVertex[S * 2 + 1] = new VertexPositionColor(Foot + new Vector3(0f, RingHeight, 0f), TopColor);
            }
        }

        public void Draw(GraphicsDevice g, Matrix View, Matrix SkyProjection, Matrix Place)
        {
            RingEffect.View = View;
            RingEffect.Projection = SkyProjection;
            DrawRing(g, Place);
            DrawRing(g, Matrix.CreateScale(1f, -1f, 1f) * Place);
        }

        private void DrawRing(GraphicsDevice g, Matrix World)
        {
            RingEffect.World = World;
            foreach (EffectPass ActivePass in RingEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayVertex, 0, SideCount * 2);
            }
        }

        public void Dispose()
        {
            RingEffect.Dispose();
        }
    }
}
