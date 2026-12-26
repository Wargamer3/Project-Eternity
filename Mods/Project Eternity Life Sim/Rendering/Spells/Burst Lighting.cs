using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Throws the light of the effects that play on everything the scene drew before them: walls, ground, bodies.
    public static class BurstLighting
    {
        // As many as the shader counts.
        private const int LightCount = 16;
        // Each pass doubles the picture at most.
        private const int BrightenPassCount = 2;

        private static readonly BlendState MultiplyAdd = new BlendState { ColorSourceBlend = Blend.DestinationColor, ColorDestinationBlend = Blend.One, AlphaSourceBlend = Blend.Zero,
            AlphaDestinationBlend = Blend.One };
        private static readonly List<Vector4> ListPlace = new List<Vector4>();
        private static readonly List<Vector3> ListColor = new List<Vector3>();
        private static readonly VertexPositionTexture[] ArrayCorner = new VertexPositionTexture[]
        {
            new VertexPositionTexture(new Vector3(-1f, 1f, 0f), new Vector2(0f, 0f)),
            new VertexPositionTexture(new Vector3(1f, 1f, 0f), new Vector2(1f, 0f)),
            new VertexPositionTexture(new Vector3(-1f, -1f, 0f), new Vector2(0f, 1f)),
            new VertexPositionTexture(new Vector3(1f, -1f, 0f), new Vector2(1f, 1f)),
        };

        private static Effect LightEffect;

        public static void Draw(GraphicsDevice Device, ContentManager Content, Matrix View, Matrix Projection)
        {
            Vector3 Eye = Matrix.Invert(View).Translation;
            WorldBursts.CollectLights(Content, ListPlace, ListColor, Eye, LightCount);
            if (ListPlace.Count == 0)
            {
                return;
            }

            Texture2D SceneDepth = SceneShade.CopySurfaceDepth(Device);
            if (SceneDepth == null)
            {
                return;
            }

            if (LightEffect == null || LightEffect.GraphicsDevice != Device)
            {
                LightEffect = new Effect(Device, File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "SpellLight.mgfx")));
            }

            while (ListPlace.Count < LightCount)
            {
                ListPlace.Add(Vector4.Zero);
                ListColor.Add(Vector3.Zero);
            }

            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            LightEffect.Parameters["InverseViewProjection"].SetValue(Matrix.Invert(View * Projection));
            LightEffect.Parameters["ScreenSize"].SetValue(new Vector2(SceneDepth.Width, SceneDepth.Height));
            LightEffect.Parameters["Eye"].SetValue(Eye);
            LightEffect.Parameters["LightPlace"].SetValue(ListPlace.ToArray());
            LightEffect.Parameters["LightColor"].SetValue(ListColor.ToArray());
            LightEffect.Parameters["DepthMap"].SetValue(SceneDepth);
            Device.BlendState = BlendState.Additive;
            DrawPass(Device, "Lift");
            Device.BlendState = MultiplyAdd;
            for (int P = 0; P < BrightenPassCount; P++)
            {
                DrawPass(Device, "Brighten");
            }

            // The depth goes back to the scene, which writes it again.
            LightEffect.Parameters["DepthMap"].SetValue((Texture2D)null);
            Device.Textures[0] = null;
            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
        }

        private static void DrawPass(GraphicsDevice Device, string TechniqueName)
        {
            LightEffect.CurrentTechnique = LightEffect.Techniques[TechniqueName];
            foreach (EffectPass ActivePass in LightEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayCorner, 0, 2);
            }
        }
    }
}
