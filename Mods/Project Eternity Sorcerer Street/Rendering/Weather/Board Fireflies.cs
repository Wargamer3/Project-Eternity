using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The fireflies that wander around a board, just over its squares and beside them.
    /// </summary>
    public class BoardFireflies
    {
        private const float FireflyShare = 0.035f;
        // Sideways, for each point of wind speed.
        private const float FireflyWind = 0.03f;
        // In squares, under the lowest square and over the highest one.
        private const float LowestFlight = 0.8f;
        private const float HighestFlight = 1.3f;

        private readonly BoardWeatherParticles Particles;
        private readonly BoardWeatherMovement FireflyMovement;

        public BoardFireflies(BoardWeatherParticles Particles)
        {
            this.Particles = Particles;
            FireflyMovement = new BoardWeatherMovement();
        }

        public void Update(float ElapsedSeconds, BoardWeatherValues ShownValues)
        {
            FireflyMovement.Update(ElapsedSeconds, new Vector3(ShownValues.Wind.X, 0f, ShownValues.Wind.Y) * FireflyWind);
        }

        public void Draw(GraphicsDevice g, BoardWeatherShader Shader, BoardWeatherValues ShownValues, BoardWeatherSquares Squares)
        {
            if (ShownValues.Fireflies <= 0)
            {
                return;
            }

            Shader.WeatherEffect.Parameters["LowestLayer"].SetValue(Squares.LowestHeight - LowestFlight * Shader.SquareSize);
            Shader.WeatherEffect.Parameters["HighestLayer"].SetValue(Squares.HighestHeight + HighestFlight * Shader.SquareSize);
            Particles.DrawInAir(g, Shader, "Firefly", ShownValues.Fireflies * FireflyShare, FireflyMovement);
        }
    }
}
