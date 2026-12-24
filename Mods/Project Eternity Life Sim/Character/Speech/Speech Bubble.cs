using System;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A line a character says out loud, shown in a bubble over their head until its time runs out.
    public sealed class SpeechBubble
    {
        public const double FadeSeconds = .4d;
        private const double SaidLettersPerSecond = 13d;

        public readonly string Text;
        private readonly double ShownSeconds;
        public double Remaining;

        public SpeechBubble(string Text, double Seconds)
        {
            this.Text = Text;
            ShownSeconds = Seconds;
            Remaining = Seconds;
        }

        // The mouth of the character says the line letter by letter from the moment the bubble appears.
        public VoiceMouthMovement.MouthShapes GetMouthShape()
        {
            int SaidLetterIndex = Convert.ToInt32(Math.Floor((ShownSeconds - Remaining) * SaidLettersPerSecond));
            if (SaidLetterIndex >= Text.Length)
            {
                return VoiceMouthMovement.MouthShapes.AtRest;
            }

            return TextMouthMovement.GetLetterShape(Text[SaidLetterIndex]);
        }

        // From 1 down to 0 over the last FadeSeconds.
        public float GetOpacity()
        {
            if (Remaining >= FadeSeconds)
            {
                return 1f;
            }
            return Convert.ToSingle(Math.Max(0d, Remaining / FadeSeconds));
        }
    }
}
