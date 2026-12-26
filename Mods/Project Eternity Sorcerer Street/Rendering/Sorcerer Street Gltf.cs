using System;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;
using ProjectEternity.Core.Rendering;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class SorcererStreetGltf
    {
        public const float ScaleVersusXnb = 8.5f / 2.5f;
        // In pixels of a screen 720 high.
        private const float DialogPortraitX = 160f;
        private const float DialogPortraitTop = 335f;
        private const float DialogPortraitReach = 175f;
        private const float LargestDialogPortraitScale = 23.8f;

        static AlphaTestEffect Effect;
        static readonly GameTime DrawTime = new GameTime();

        public static Animated3DModel LoadBoardModel(ContentManager Content, string ModelPath)
        {
            Animated3DModel BoardModel = new Animated3DModel(GameScreen.GraphicsDevice, Content, ModelPath, null, SorcererStreetModelLighting.Default);
            StartBoardModel(BoardModel);
            return BoardModel;
        }

        public static Animated3DModel LoadBoardModel(ContentManager Content, ModelFile BoardModelFile)
        {
            Animated3DModel BoardModel = new Animated3DModel(GameScreen.GraphicsDevice, Content, BoardModelFile);
            StartBoardModel(BoardModel);
            return BoardModel;
        }

        private static void StartBoardModel(Animated3DModel BoardModel)
        {
            BoardModel.Lighting = SorcererStreetModelLighting.CharacterSelection;
            PlayCreatureIdle(BoardModel);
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
            return Matrix.CreateRotationY(MathHelper.ToRadians(0f)) * Matrix.CreateScale(ScaleVersusXnb) * Place;
        }

        /// <summary>
        /// Shows a model from the front at a position counted from the top left of the screen. PortraitProjection goes with it.
        /// </summary>
        public static Matrix Portrait(float XnbScale, float X, float Y)
        {
            return Matrix.CreateScale(XnbScale * ScaleVersusXnb) * Matrix.CreateTranslation(X, -Y, 0f);
        }

        /// <summary>
        /// Shows the head and the shoulders of a character in the window of a dialogue, whatever its size and its proportions. PortraitProjection goes with it.
        /// </summary>
        public static Matrix DialogPortrait(Animated3DModel Model, float Ratio)
        {
            float PortraitScale = Math.Min(LargestDialogPortraitScale, DialogPortraitReach / Model.UpperReach);

            return Matrix.CreateScale(PortraitScale * Ratio) * Matrix.CreateTranslation(DialogPortraitX * Ratio, -(DialogPortraitTop + Model.Top * PortraitScale) * Ratio, 0f);
        }

        public static Matrix PortraitProjection(float Near, float Far)
        {
            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Constants.Width, -Constants.Height, 0, Near, Far);
            if (GameScreen.GraphicsDevice != null && GameScreen.GraphicsDevice.UseHalfPixelOffset)
            {
                Projection = Matrix.CreateTranslation(-0.5f, 0.5f, 0) * Projection;
            }

            return Projection;
        }
    }
}
