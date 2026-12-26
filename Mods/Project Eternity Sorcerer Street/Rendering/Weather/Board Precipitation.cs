using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The rain and the snow that fall over a board, and the splashes of the rain on its squares.
    /// </summary>
    public class BoardPrecipitation
    {
        // In squares per second.
        private const float RainFall = 10f;
        private const float SnowFall = 1.1f;
        // Sideways, for each point of wind speed.
        private const float RainWind = 0.55f;
        private const float SnowWind = 0.2f;

        private readonly BoardWeatherParticles Particles;
        private readonly BoardWeatherMovement RainMovement;
        private readonly BoardWeatherMovement SnowMovement;

        public BoardPrecipitation(BoardWeatherParticles Particles)
        {
            this.Particles = Particles;
            RainMovement = new BoardWeatherMovement();
            SnowMovement = new BoardWeatherMovement();
        }

        public void Update(float ElapsedSeconds, BoardWeatherValues ShownValues)
        {
            RainMovement.Update(ElapsedSeconds, new Vector3(ShownValues.Wind.X * RainWind, -RainFall, ShownValues.Wind.Y * RainWind));
            SnowMovement.Update(ElapsedSeconds, new Vector3(ShownValues.Wind.X * SnowWind, -SnowFall, ShownValues.Wind.Y * SnowWind));
        }

        public void Draw(GraphicsDevice g, BoardWeatherShader Shader, BoardWeatherValues ShownValues, bool IsBoardIn3D)
        {
            if (ShownValues.Rain > 0)
            {
                if (IsBoardIn3D)
                {
                    Particles.DrawOnSquares(g, Shader, "Splash", ShownValues.Rain, RainMovement);
                }
                Particles.DrawInAir(g, Shader, "Rain", ShownValues.Rain, RainMovement);
            }
            if (ShownValues.Snow > 0)
            {
                Particles.DrawInAir(g, Shader, "Snow", ShownValues.Snow, SnowMovement);
            }
        }
    }
}
