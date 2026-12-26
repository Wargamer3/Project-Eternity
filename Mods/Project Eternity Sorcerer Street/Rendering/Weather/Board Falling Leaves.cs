using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// One kind of petals or leaves that fall over a board. A few of them lie on its squares for a while.
    /// </summary>
    public class BoardFallingLeaves
    {
        public enum LeafKinds { CherryPetals, AutumnLeaves }

        private readonly BoardWeatherParticles Particles;
        private readonly BoardWeatherMovement LeafMovement;
        // Their row in the texture of the leaves.
        private readonly float TextureRow;
        private readonly float LeafShare;
        // In squares.
        private readonly float LeafRadius;
        private readonly float SwingWidth;
        // In squares per second, then sideways for each point of wind speed.
        private readonly float LeafFall;
        private readonly float LeafWind;
        // The part of them that turns over while falling, from 0 to 1.
        private readonly float TurningLeaves;
        private readonly Vector3 FirstColor;
        private readonly Vector3 SecondColor;
        private readonly Vector3 ThirdColor;

        public BoardFallingLeaves(BoardWeatherParticles Particles, LeafKinds LeafKind)
        {
            this.Particles = Particles;
            LeafMovement = new BoardWeatherMovement();

            switch (LeafKind)
            {
                case LeafKinds.CherryPetals:
                    TextureRow = 0f;
                    LeafShare = 0.14f;
                    LeafRadius = 0.042f;
                    SwingWidth = 0.28f;
                    LeafFall = 0.6f;
                    LeafWind = 0.24f;
                    TurningLeaves = 0.65f;
                    FirstColor = new Vector3(1f, 0.74f, 0.84f);
                    SecondColor = new Vector3(1f, 0.9f, 0.94f);
                    ThirdColor = new Vector3(0.97f, 0.6f, 0.75f);
                    break;

                case LeafKinds.AutumnLeaves:
                    TextureRow = 1f;
                    LeafShare = 0.075f;
                    LeafRadius = 0.076f;
                    SwingWidth = 0.42f;
                    LeafFall = 0.75f;
                    LeafWind = 0.26f;
                    TurningLeaves = 0.3f;
                    FirstColor = new Vector3(0.86f, 0.3f, 0.09f);
                    SecondColor = new Vector3(0.98f, 0.68f, 0.14f);
                    ThirdColor = new Vector3(0.6f, 0.3f, 0.12f);
                    break;
            }
        }

        public void Update(float ElapsedSeconds, BoardWeatherValues ShownValues)
        {
            LeafMovement.Update(ElapsedSeconds, new Vector3(ShownValues.Wind.X * LeafWind, -LeafFall, ShownValues.Wind.Y * LeafWind));
        }

        public void Draw(GraphicsDevice g, BoardWeatherShader Shader, float Strength, bool IsBoardIn3D)
        {
            if (Strength <= 0)
            {
                return;
            }

            Effect WeatherEffect = Shader.WeatherEffect;
            WeatherEffect.Parameters["LeafRow"].SetValue(TextureRow);
            WeatherEffect.Parameters["LeafRadius"].SetValue(LeafRadius);
            WeatherEffect.Parameters["SwingWidth"].SetValue(SwingWidth);
            WeatherEffect.Parameters["TurningLeaves"].SetValue(TurningLeaves);
            WeatherEffect.Parameters["FirstLeafColor"].SetValue(FirstColor);
            WeatherEffect.Parameters["SecondLeafColor"].SetValue(SecondColor);
            WeatherEffect.Parameters["ThirdLeafColor"].SetValue(ThirdColor);
            if (IsBoardIn3D)
            {
                Particles.DrawOnSquares(g, Shader, "LyingLeaf", Strength, LeafMovement);
            }
            Particles.DrawInAir(g, Shader, "Leaf", Strength * LeafShare, LeafMovement);
        }
    }
}
