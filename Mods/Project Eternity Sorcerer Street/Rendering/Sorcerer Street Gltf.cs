using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;
using ProjectEternity.Core.Rendering;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class SorcererStreetGltf
    {
        // Character select draws the compiled models at 2.5 and these GLBs at 8.5.
        public const float ScaleVersusXnb = 8.5f / 2.5f;

        private sealed class BoardModels
        {
            public readonly Dictionary<string, Animated3DModel> DicModelByPath;

            public BoardModels(Texture2D SourceTexture)
            {
                DicModelByPath = new Dictionary<string, Animated3DModel>(StringComparer.OrdinalIgnoreCase);
                SourceTexture.Disposing += Unload;
            }

            private void Unload(object Sender, EventArgs e)
            {
                foreach (Animated3DModel LoadedModel in DicModelByPath.Values)
                {
                    LoadedModel.Dispose();
                }
                DicModelByPath.Clear();
            }
        }

        private static readonly ConditionalWeakTable<Texture2D, BoardModels> ModelsBySourceTexture = new ConditionalWeakTable<Texture2D, BoardModels>();
        static AlphaTestEffect Effect;
        static readonly GameTime DrawTime = new GameTime();

        public static Animated3DModel LoadBoardModel(ContentManager Content, Texture2D SourceTexture, string ModelPath)
        {
            BoardModels LoadedModels;
            if (!ModelsBySourceTexture.TryGetValue(SourceTexture, out LoadedModels))
            {
                LoadedModels = new BoardModels(SourceTexture);
                ModelsBySourceTexture.Add(SourceTexture, LoadedModels);
            }

            Animated3DModel BoardModel;
            if (!LoadedModels.DicModelByPath.TryGetValue(ModelPath, out BoardModel))
            {
                BoardModel = new Animated3DModel(SourceTexture.GraphicsDevice, Content, ModelPath, null, SorcererStreetModelLighting.Default);
                BoardModel.Lighting = SorcererStreetModelLighting.CharacterSelection;
                PlayCreatureIdle(BoardModel);
                LoadedModels.DicModelByPath.Add(ModelPath, BoardModel);
            }
            return BoardModel;
        }

        public static void Draw(Animated3DModel Model, Matrix View, Matrix Projection, Matrix World)
        {
            if (Model == null)
            {
                return;
            }

            GraphicsDevice Device = GameScreen.GraphicsDevice;
            if (Effect == null || Effect.IsDisposed || Effect.GraphicsDevice != Device)
            {
                if (Effect != null)
                {
                    Effect.Dispose();
                }
                Effect = new AlphaTestEffect(Device);
            }

            Model.Draw(Device, DrawTime, Effect, View, Projection, World);
        }

        public static void PlayCreatureIdle(Animated3DModel Model)
        {
            if (Model == null || Model.AnimationNames.Count == 0)
            {
                return;
            }

            Model.IsLooping = true;
            int IdleAnimationIndex = 0;
            if (Model.AnimationNames.Count > 1)
            {
                IdleAnimationIndex = 1;
            }

            Model.PlayAnimation(IdleAnimationIndex);
        }

        public static Matrix Board(Matrix Place)
        {
            // Character select turns the model over because that camera's Y axis points down the screen.
            // The board is Y-up. Yaw 180 faces the models in their direction of travel.
            return Matrix.CreateRotationY(MathHelper.ToRadians(0f)) * Matrix.CreateScale(ScaleVersusXnb) * Place;
        }

        public static Matrix Portrait(float XnbScale, float X, float Y)
        {
            return Matrix.CreateRotationZ(MathHelper.ToRadians(180f)) * Matrix.CreateRotationY(MathHelper.ToRadians(180f)) * Matrix.CreateScale(XnbScale * ScaleVersusXnb) * Matrix.CreateTranslation(X,
                Y, 0f);
        }

        public static Matrix PortraitProjection(float Near, float Far)
        {
            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Constants.Width, Constants.Height, 0, Near, Far);
            if (GameScreen.GraphicsDevice != null && GameScreen.GraphicsDevice.UseHalfPixelOffset)
            {
                Projection = Matrix.CreateTranslation(-0.5f, -0.5f, 0) * Projection;
            }

            return Projection;
        }
    }
}
