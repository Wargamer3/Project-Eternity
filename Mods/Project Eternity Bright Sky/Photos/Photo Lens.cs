using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the camera's picture is drawn into: the whole 4 by 3 view shrunk to a photo, and how far the map is in its middle (mgStoreZBuffImage).
    /// </summary>
    public class PhotoLens
    {
        /// <summary>
        /// The distance of a picture whose middle shows no map.
        /// </summary>
        public const float SkyDistance = 100000f;

        private const float PictureAspect = 4f / 3f;
        private const int PictureScale = 4;

        /// <summary>
        /// The 8 by 8 points of the game's 512 by 416 screen the distance is read from. The map is drawn there with a fog, once white and once black: how
        /// far apart the two are is how far the map is.
        /// </summary>
        private const int DistanceSize = 8;
        private const float ScreenWidth = 512f;
        private const float ScreenHeight = 416f;
        private const float MinimumOpacity = 0.01f;

        private readonly GraphicsDevice Device;
        public readonly RenderTarget2D PictureTarget;
        private readonly RenderTarget2D DistanceTarget;

        public PhotoLens(GraphicsDevice Device)
        {
            this.Device = Device;
            int TargetSize = Photo.Size * PictureScale;
            PictureTarget = new RenderTarget2D(Device, TargetSize, TargetSize, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8, 0,
                RenderTargetUsage.PreserveContents);
            DistanceTarget = new RenderTarget2D(Device, DistanceSize, DistanceSize, false, SurfaceFormat.Vector4, DepthFormat.Depth24Stencil8, 0,
                RenderTargetUsage.PreserveContents);
        }

        /// <summary>
        /// The screen's projection for a picture 4 by 3.
        /// </summary>
        public static Matrix GetProjection(Matrix ScreenProjection)
        {
            Matrix PictureProjection = ScreenProjection;
            PictureProjection.M11 = ScreenProjection.M22 / PictureAspect;
            return PictureProjection;
        }

        /// <summary>
        /// Where a point of the world is in the picture, in points of the game's screen from its middle. False when it is behind the camera.
        /// </summary>
        public static bool GetPicturePlace(Vector3 World, Matrix ViewProjection, out Vector2 Place)
        {
            Vector4 Projected = Vector4.Transform(new Vector4(World, 1f), ViewProjection);
            Place = Vector2.Zero;
            if (Projected.W <= 0f)
            {
                return false;
            }

            Place = new Vector2(Projected.X / Projected.W * ScreenWidth / 2f, -Projected.Y / Projected.W * ScreenHeight / 2f);
            return true;
        }

        /// <summary>
        /// The picture just drawn into PictureTarget, at a photo's size.
        /// </summary>
        public Color[] ReadPicture()
        {
            Color[] ArrayPoint = new Color[PictureTarget.Width * PictureTarget.Height];
            PictureTarget.GetData(ArrayPoint);
            Color[] ArrayColor = new Color[Photo.Size * Photo.Size];
            for (int C = 0; C < ArrayColor.Length; ++C)
            {
                int Left = C % Photo.Size * PictureScale;
                int Top = C / Photo.Size * PictureScale;
                Vector3 Sum = Vector3.Zero;
                for (int P = 0; P < PictureScale * PictureScale; ++P)
                {
                    Sum += ArrayPoint[(Top + P / PictureScale) * PictureTarget.Width + Left + P % PictureScale].ToVector3();
                }

                ArrayColor[C] = new Color(Sum / (PictureScale * PictureScale));
            }

            return ArrayColor;
        }

        /// <summary>
        /// How far the nearest point of the map is in the middle of the picture.
        /// </summary>
        public float MeasureDistance(GameTime gameTime, AlphaTestEffect ModelEffect, GridFloor Floor, GridFloorCamera Camera)
        {
            Matrix MiddleProjection = Camera.Projection * Matrix.CreateScale(ScreenWidth / DistanceSize, ScreenHeight / DistanceSize, 1f);
            Vector4[] ArrayWhite = DrawFogged(gameTime, ModelEffect, Floor, Camera, MiddleProjection, Vector3.One);
            Vector4[] ArrayBlack = DrawFogged(gameTime, ModelEffect, Floor, Camera, MiddleProjection, Vector3.Zero);
            float Nearest = SkyDistance;
            for (int P = 0; P < ArrayWhite.Length; ++P)
            {
                if (ArrayWhite[P].W < MinimumOpacity)
                {
                    continue;
                }

                float FogShare = (ArrayWhite[P].X - ArrayBlack[P].X) / ArrayWhite[P].W;
                if (FogShare > 0f)
                {
                    Nearest = Math.Min(Nearest, FogShare * GridFloorCamera.OpenFarPlane);
                }
            }

            return Nearest;
        }

        private Vector4[] DrawFogged(GameTime gameTime, AlphaTestEffect ModelEffect, GridFloor Floor, GridFloorCamera Camera, Matrix MiddleProjection, Vector3 FogColor)
        {
            Device.SetRenderTarget(DistanceTarget);
            Device.Clear(Color.Transparent);
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SamplerState.LinearWrap;
            ModelEffect.FogEnabled = true;
            ModelEffect.FogStart = 0f;
            ModelEffect.FogEnd = GridFloorCamera.OpenFarPlane;
            ModelEffect.FogColor = FogColor;
            Floor.Draw(Device, gameTime, ModelEffect, Camera.View, MiddleProjection, Camera.Target);
            ModelEffect.FogEnabled = false;
            Vector4[] ArrayPoint = new Vector4[DistanceSize * DistanceSize];
            Device.SetRenderTarget(null);
            DistanceTarget.GetData(ArrayPoint);
            return ArrayPoint;
        }

        public void Dispose()
        {
            PictureTarget.Dispose();
            DistanceTarget.Dispose();
        }
    }
}
