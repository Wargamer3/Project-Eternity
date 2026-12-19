namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A copy of the combat points total as it was before a gain, growing around the total as it fades.
    /// Its scale is the text scale of the original's scene, where the total has TotalPointScale.
    /// </summary>
    public class PoppingCombatPoints
    {
        public bool IsAwake;
        public string Text;
        public float Scale;
        public float Opacity;
        public float FadeSpeed;

        public PoppingCombatPoints()
        {
            IsAwake = false;
            Text = string.Empty;
            Scale = 0f;
            Opacity = 0f;
            FadeSpeed = 0f;
        }
    }
}
