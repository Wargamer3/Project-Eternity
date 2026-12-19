namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A line a character says out loud, shown in a bubble over their head until its time runs out.
    public sealed class SpeechBubble
    {
        public const double FadeSeconds = .4d;

        public readonly string Text;
        public double Remaining;

        public SpeechBubble(string Text, double Seconds)
        {
            this.Text = Text;
            Remaining = Seconds;
        }

        // From 1 down to 0 over the last FadeSeconds.
        public float GetOpacity()
        {
            if (Remaining >= FadeSeconds)
            {
                return 1f;
            }
            return System.Convert.ToSingle(System.Math.Max(0d, Remaining / FadeSeconds));
        }
    }
}
