using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;
using ProjectEternity.Core.Rendering;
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

        static AlphaTestEffect Effect;
        static readonly GameTime DrawTime;

        static SorcererStreetGltf()
        {
            DrawTime = new GameTime();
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
                Effect?.Dispose();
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
            Model.PlayAnimation(Model.AnimationNames.Count > 1 ? 1 : 0);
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
