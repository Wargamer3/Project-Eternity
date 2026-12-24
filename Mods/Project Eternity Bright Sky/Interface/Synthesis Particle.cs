namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// MENU_EFFECT_INFO: a piece or a spark of the item menu's effects (SynthesisEffect).
    /// </summary>
    public class SynthesisParticle
    {
        public float Frame;
        public float X;
        public float Y;
        public float SpeedX;
        public float SpeedY;
        public float Alpha;
        public float AlphaStep;
        public float Gravity;
        public float Damping;
        public float Bounce;
        public float FloorY;
        public float FirstAngle;
        public float SecondAngle;

        /// <summary>
        /// Which piece of the icon or which spark of the sheet it is, and its colour.
        /// </summary>
        public int Piece;
        public int StarColor;

        /// <summary>
        /// Its way round the middle: how far, how fast it comes closer, the frames of half a turn, its sway and how many times it starts again.
        /// </summary>
        public float Radius;
        public float RadiusStep;
        public float Period;
        public float SwayX;
        public float SwayY;
        public float SwayPeriod;
        public float Pulse;
        public float Cycles;
    }
}
