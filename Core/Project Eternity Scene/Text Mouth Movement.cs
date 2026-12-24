using System.Text;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The shapes the letters of a line give to the mouth of its speaker, for a line without a voice.
    /// </summary>
    public static class TextMouthMovement
    {
        /// <summary>
        /// The shape of a letter: a vowel opens the mouth its own way, anything else closes it.
        /// </summary>
        public static VoiceMouthMovement.MouthShapes GetLetterShape(char Letter)
        {
            // The letter without its accent.
            char PlainLetter = Letter.ToString().Normalize(NormalizationForm.FormD)[0];
            switch (char.ToLowerInvariant(PlainLetter))
            {
                case 'a':
                    return VoiceMouthMovement.MouthShapes.Open;

                case 'e':
                case 'i':
                case 'y':
                    return VoiceMouthMovement.MouthShapes.HalfOpen;

                case 'o':
                case 'u':
                case 'w':
                    return VoiceMouthMovement.MouthShapes.Round;

                default:
                    return VoiceMouthMovement.MouthShapes.Closed;
            }
        }

        /// <summary>
        /// The shape of the last vowel said in a word that is still being said, for a text that appears too fast to show each letter.
        /// </summary>
        public static VoiceMouthMovement.MouthShapes GetWordShape(string Text, int SaidCharacterCount)
        {
            for (int C = SaidCharacterCount - 1; C >= 0 && !char.IsWhiteSpace(Text[C]); C--)
            {
                VoiceMouthMovement.MouthShapes LetterShape = GetLetterShape(Text[C]);
                if (LetterShape != VoiceMouthMovement.MouthShapes.Closed)
                {
                    return LetterShape;
                }
            }

            return VoiceMouthMovement.MouthShapes.HalfOpen;
        }
    }
}
