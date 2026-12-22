using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A puff of the opening's smoke in the air (CEffect).
    /// </summary>
    public class OpeningPuff
    {
        /// <summary>
        /// The part of the smoke's picture it shows.
        /// </summary>
        public readonly Rectangle Source;
        public Vector3 Position;
        public float Rise;
        public float Sway;
        public float SwayRate;
        public float Scale;
        public float Opacity;
        public float OpacityStep;
        public int Age;

        public OpeningPuff(Vector3 Position, Rectangle Source)
        {
            this.Position = Position;
            this.Source = Source;
            Rise = 0f;
            Sway = 0f;
            SwayRate = 0f;
            Scale = 1f;
            Opacity = 0f;
            OpacityStep = 0f;
            Age = 0;
        }
    }
}
