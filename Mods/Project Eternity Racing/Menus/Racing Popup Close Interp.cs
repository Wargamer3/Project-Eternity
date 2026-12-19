namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The interpolation the pause menu, its pop-ups and its options play as they close, FIPauseMenu's close interpolation: the band fades out
    /// and narrows, the darkened background clears and the texts fade out, all done in half a second.
    /// </summary>
    public class RacingPopupCloseInterp
    {
        private readonly RacingMenuCurve BandAlphaCurve;
        /// <summary>
        /// Added to the band's height at the end of its opening.
        /// </summary>
        private readonly RacingMenuCurve BandHeightOffsetCurve;
        private readonly RacingMenuCurve BackgroundAlphaCurve;
        private readonly RacingMenuCurve TextOpacityCurve;

        public RacingPopupCloseInterp()
        {
            BandAlphaCurve = new RacingMenuCurve().AddKey(0f, 1f).AddKey(0.50124f, 0f);
            BandHeightOffsetCurve = new RacingMenuCurve().AddKey(0.06807f, 0f).AddKey(0.50124f, -0.24f);
            BackgroundAlphaCurve = new RacingMenuCurve().AddKey(0.13614f, 1f).AddKey(0.50124f, 0f);
            TextOpacityCurve = new RacingMenuCurve().AddKey(0f, 1f).AddKey(0.33416f, 0f);
        }

        public float GetEndTime()
        {
            return BandAlphaCurve.GetEndTime();
        }

        public float GetBandAlpha(float InterpTime)
        {
            return BandAlphaCurve.GetValue(InterpTime);
        }

        public float GetBandHeightOffset(float InterpTime)
        {
            return BandHeightOffsetCurve.GetValue(InterpTime);
        }

        public float GetBackgroundAlpha(float InterpTime)
        {
            return BackgroundAlphaCurve.GetValue(InterpTime);
        }

        public float GetTextOpacity(float InterpTime)
        {
            return TextOpacityCurve.GetValue(InterpTime);
        }
    }
}
