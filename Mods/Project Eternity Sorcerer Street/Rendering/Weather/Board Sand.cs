using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The grains of a sandstorm. Its dust is drawn with the fog and the gusts.
    /// </summary>
    public class BoardSand
    {
        private const float GrainShare = 0.6f;
        // In squares per second. The grains hardly fall, and still do without wind.
        private const float GrainFall = 0.6f;
        // Sideways, for each point of wind speed.
        private const float GrainWind = 0.75f;

        private readonly BoardWeatherParticles Particles;
        private readonly BoardWeatherMovement GrainMovement;

        public BoardSand(BoardWeatherParticles Particles)
        {
            this.Particles = Particles;
            GrainMovement = new BoardWeatherMovement();
        }

        public void Update(float ElapsedSeconds, BoardWeatherValues ShownValues)
        {
            GrainMovement.Update(ElapsedSeconds, new Vector3(ShownValues.Wind.X * GrainWind, -GrainFall, ShownValues.Wind.Y * GrainWind));
        }

        public void Draw(GraphicsDevice g, BoardWeatherShader Shader, BoardWeatherValues ShownValues)
        {
            if (ShownValues.Sand > 0)
            {
                Particles.DrawInAir(g, Shader, "Sand", ShownValues.Sand * GrainShare, GrainMovement);
            }
        }
    }
}
