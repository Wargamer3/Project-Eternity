using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// What every part of the weather shares when it is drawn: the camera, the light and the state of the graphics card.
    /// </summary>
    public class BoardWeatherShader
    {
        // A camera that looks at the horizon never sees the board in the middle of its screen.
        private const float LowestCameraSlope = 0.1f;

        public Effect WeatherEffect;
        public float SquareSize;
        private Texture2D sprClouds;
        private Texture2D sprLeaves;
        private SamplerState PreviousSamplerState;

        public void Begin(GraphicsDevice g, ContentManager Content, Camera3D BoardCamera, float SquareSize, Vector3 Light, float BoardHeight, bool IsBoardIn3D)
        {
            if (WeatherEffect == null)
            {
                WeatherEffect = Content.Load<Effect>("Shaders/Board Weather");
                sprClouds = Content.Load<Texture2D>("Sorcerer Street/Ressources/Weather/Clouds");
                sprLeaves = Content.Load<Texture2D>("Sorcerer Street/Ressources/Weather/Leaves");
            }

            this.SquareSize = SquareSize;
            Matrix CameraWorld = Matrix.Invert(BoardCamera.View);
            WeatherEffect.Parameters["ViewProjection"].SetValue(BoardCamera.View * BoardCamera.Projection);
            WeatherEffect.Parameters["Target"].SetValue(GetTarget(CameraWorld, BoardHeight));
            WeatherEffect.Parameters["CameraRight"].SetValue(CameraWorld.Right);
            WeatherEffect.Parameters["CameraUp"].SetValue(CameraWorld.Up);
            WeatherEffect.Parameters["CameraForward"].SetValue(CameraWorld.Forward);
            WeatherEffect.Parameters["CameraPlace"].SetValue(CameraWorld.Translation);
            WeatherEffect.Parameters["LensSize"].SetValue(new Vector2(1f / BoardCamera.Projection.M11, 1f / BoardCamera.Projection.M22));
            WeatherEffect.Parameters["PixelSize"].SetValue(2f / (BoardCamera.Projection.M22 * g.Viewport.Height));
            WeatherEffect.Parameters["SquareSize"].SetValue(SquareSize);
            WeatherEffect.Parameters["Light"].SetValue(Light);
            WeatherEffect.Parameters["CloudTexture"].SetValue(sprClouds);
            WeatherEffect.Parameters["LeafTexture"].SetValue(sprLeaves);

            PreviousSamplerState = g.SamplerStates[0];
            g.BlendState = BlendState.AlphaBlend;
            g.RasterizerState = RasterizerState.CullNone;
            if (IsBoardIn3D)
            {
                g.DepthStencilState = DepthStencilState.DepthRead;
            }
            else
            {
                g.DepthStencilState = DepthStencilState.None;
            }
        }

        /// <summary>
        /// The place of the board in the middle of the screen.
        /// </summary>
        private Vector3 GetTarget(Matrix CameraWorld, float BoardHeight)
        {
            float Slope = Math.Max(LowestCameraSlope, -CameraWorld.Forward.Y);

            return CameraWorld.Translation + CameraWorld.Forward * (CameraWorld.Translation.Y - BoardHeight) / Slope;
        }

        public void End(GraphicsDevice g)
        {
            g.SamplerStates[0] = PreviousSamplerState;
            g.DepthStencilState = DepthStencilState.Default;
            g.RasterizerState = RasterizerState.CullCounterClockwise;
        }
    }
}
