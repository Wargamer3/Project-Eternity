using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Draws a section of a wall raised by a spell with the picture of what it is made of: stone, ice, thorns, bone.
    public static class SpellWallDraw
    {
        // The picture covers this much of the wall.
        private const float PictureMeters = 3.2f;
        private const float LeastOpacity = .5f;
        // Under the ground, the lamps give at least this much.
        private static readonly Vector3 LampLight = new Vector3(.92f, .80f, .64f);

        private static readonly VertexPositionNormalTexture[] ArrayVertex = new VertexPositionNormalTexture[36];

        private static BasicEffect WallEffect;
        private static int VertexCount;

        // Center: in render space. The size goes along the wall, upward and across it, and Angle turns it around the vertical.
        public static void DrawBox(GraphicsDevice Device, Texture2D Picture, Vector3 Center, float Width, float Height, float Length, float Angle, float Opacity, Matrix View,
            Matrix Projection)
        {
            if (WallEffect == null || WallEffect.GraphicsDevice != Device)
            {
                WallEffect = new BasicEffect(Device);
                WallEffect.TextureEnabled = true;
                WallEffect.LightingEnabled = true;
                WallEffect.PreferPerPixelLighting = true;
                WallEffect.SpecularColor = Vector3.Zero;
                WallEffect.DirectionalLight0.Enabled = true;
                WallEffect.DirectionalLight1.Enabled = true;
            }

            ModelLight ShownLight = LifeSimModelLighting.ShownWorld;
            WallEffect.AmbientLightColor = ShownLight.Ambient;
            if (UndergroundView.IsInDungeon)
            {
                WallEffect.AmbientLightColor = Vector3.Max(ShownLight.Ambient, LampLight);
            }

            WallEffect.DirectionalLight0.Direction = -SkyDraw.KeyDirection;
            WallEffect.DirectionalLight0.DiffuseColor = ShownLight.Color;
            WallEffect.DirectionalLight1.Direction = -SkyDraw.FillDirection;
            WallEffect.DirectionalLight1.DiffuseColor = ShownLight.FillColor;
            WallEffect.Texture = Picture;
            WallEffect.World = Matrix.CreateRotationY(-Angle) * Matrix.CreateTranslation(Center);
            // The picture goes on from one section to the next.
            float Along = Vector3.Dot(Center, Vector3.TransformNormal(Vector3.UnitX, WallEffect.World));
            WallEffect.View = View;
            WallEffect.Projection = Projection;
            Vector3 Across = Vector3.UnitX * (Width * .5f);
            Vector3 Upward = Vector3.UnitY * (Height * .5f);
            Vector3 Outward = Vector3.UnitZ * (Length * .5f);
            VertexCount = 0;
            AddFace(Outward, Across, Upward, Along);
            AddFace(-Outward, -Across, Upward, -Along);
            // The ends would show between two sections one can see through.
            if (Opacity >= 1f)
            {
                AddFace(Across, -Outward, Upward, 0f);
                AddFace(-Across, Outward, Upward, 0f);
            }

            AddFace(Upward, Across, -Outward, Along);
            AddFace(-Upward, Across, Outward, Along);
            // One that lets see through it still shows what it is made of.
            WallEffect.Alpha = Math.Max(Opacity, LeastOpacity);
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SamplerState.AnisotropicWrap;
            foreach (EffectPass ActivePass in WallEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, VertexCount / 3);
            }
        }

        // The face at the end of Out, from its middle to its right and its top. Along: how far along the wall its middle is, to the right.
        private static void AddFace(Vector3 Out, Vector3 Right, Vector3 Up, float Along)
        {
            Vector3 Normal = Vector3.Normalize(Out);
            float PictureUnits = PictureMeters * PracticeMath.UnitsPerMeter;
            float Left = (Along - Right.Length()) / PictureUnits;
            float RightEnd = (Along + Right.Length()) / PictureUnits;
            float Top = -Up.Length() * 2f / PictureUnits;
            VertexPositionNormalTexture TopLeft = new VertexPositionNormalTexture(Out - Right + Up, Normal, new Vector2(Left, Top));
            VertexPositionNormalTexture TopRight = new VertexPositionNormalTexture(Out + Right + Up, Normal, new Vector2(RightEnd, Top));
            VertexPositionNormalTexture BottomLeft = new VertexPositionNormalTexture(Out - Right - Up, Normal, new Vector2(Left, 0f));
            VertexPositionNormalTexture BottomRight = new VertexPositionNormalTexture(Out + Right - Up, Normal, new Vector2(RightEnd, 0f));
            ArrayVertex[VertexCount++] = TopLeft;
            ArrayVertex[VertexCount++] = TopRight;
            ArrayVertex[VertexCount++] = BottomRight;
            ArrayVertex[VertexCount++] = TopLeft;
            ArrayVertex[VertexCount++] = BottomRight;
            ArrayVertex[VertexCount++] = BottomLeft;
        }
    }
}
