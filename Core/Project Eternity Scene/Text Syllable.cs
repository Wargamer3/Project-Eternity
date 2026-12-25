using System.Collections.Generic;
using System.Text;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// One syllable of a text as its mouth says it. The sounds are guessed from the letters, with what English and French have in common: a lip reader could be fooled, not a player.
    /// </summary>
    public sealed class TextSyllable
    {
        private const string Vowels = "aeiouy";

        // Where its first letter is in the text.
        public readonly int CharacterIndex;
        // The sound that leads to the vowel; silence when the syllable starts with it.
        public readonly SceneFacePose.MouthSounds Consonant;
        // The vowel, then the one it slides to: the same one for most syllables.
        public readonly SceneFacePose.MouthSounds Vowel;
        public readonly SceneFacePose.MouthSounds LastVowel;

        private TextSyllable(int CharacterIndex, SceneFacePose.MouthSounds Consonant, SceneFacePose.MouthSounds Vowel, SceneFacePose.MouthSounds LastVowel)
        {
            this.CharacterIndex = CharacterIndex;
            this.Consonant = Consonant;
            this.Vowel = Vowel;
            this.LastVowel = LastVowel;
        }

        /// <summary>
        /// The syllables of a text, in order.
        /// </summary>
        public static List<TextSyllable> GetSyllables(string Text)
        {
            List<TextSyllable> ListSyllable = new List<TextSyllable>();
            int WordStart = 0;
            while (WordStart < Text.Length)
            {
                int WordEnd = WordStart;
                while (WordEnd < Text.Length && char.IsLetter(Text[WordEnd]))
                {
                    WordEnd++;
                }

                if (WordEnd > WordStart)
                {
                    AddWord(ListSyllable, Text.Substring(WordStart, WordEnd - WordStart), WordStart);
                }

                WordStart = WordEnd + 1;
            }

            return ListSyllable;
        }

        private static void AddWord(List<TextSyllable> ListSyllable, string Word, int WordStart)
        {
            string PlainWord = GetPlainWord(Word);
            int FirstSyllableIndex = ListSyllable.Count;
            int ConsonantStart = 0;
            while (ConsonantStart < PlainWord.Length)
            {
                int VowelStart = ConsonantStart;
                while (VowelStart < PlainWord.Length && !IsVowel(PlainWord, VowelStart))
                {
                    VowelStart++;
                }

                int VowelEnd = VowelStart;
                while (VowelEnd < PlainWord.Length && IsVowel(PlainWord, VowelEnd))
                {
                    VowelEnd++;
                }

                if (VowelStart == VowelEnd)
                {
                    return;
                }

                // The E that ends a word is heard when it is its only vowel, or when it has an accent.
                bool IsLastE = VowelStart == PlainWord.Length - 1 && PlainWord[VowelStart] == 'e' && Word[VowelStart] == 'e';
                if (IsLastE && ListSyllable.Count > FirstSyllableIndex)
                {
                    return;
                }

                string Consonants = PlainWord.Substring(ConsonantStart, VowelStart - ConsonantStart);
                string SyllableVowels = PlainWord.Substring(VowelStart, VowelEnd - VowelStart);
                SceneFacePose.MouthSounds Vowel = GetVowel(SyllableVowels);
                SceneFacePose.MouthSounds LastVowel = GetLastVowel(SyllableVowels);
                if (HasAccentedE(PlainWord, Word, VowelStart, VowelEnd))
                {
                    // The E with an accent is said on its own: "lumière", "réel".
                    Vowel = GetVowelSound(SyllableVowels[0]);
                    LastVowel = GetVowelSound(SyllableVowels[SyllableVowels.Length - 1]);
                }

                ListSyllable.Add(new TextSyllable(WordStart + ConsonantStart, GetConsonant(Consonants), Vowel, LastVowel));
                ConsonantStart = VowelEnd;
            }
        }

        private static bool HasAccentedE(string PlainWord, string Word, int VowelStart, int VowelEnd)
        {
            for (int L = VowelStart; L < VowelEnd; L++)
            {
                if (PlainWord[L] == 'e' && char.ToLowerInvariant(Word[L]) != 'e')
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The letters of a word without their accents, one for each letter.
        /// </summary>
        private static string GetPlainWord(string Word)
        {
            StringBuilder PlainWord = new StringBuilder();
            foreach (char Letter in Word)
            {
                char PlainLetter = Letter.ToString().Normalize(NormalizationForm.FormD)[0];
                if (Letter == '\u0153' || Letter == '\u0152')
                {
                    // The letter of "coeur".
                    PlainLetter = 'u';
                }

                PlainWord.Append(char.ToLowerInvariant(PlainLetter));
            }

            return PlainWord.ToString();
        }

        /// <summary>
        /// Whether a letter is part of a vowel. A Y is a consonant when it starts a word or stands between two vowels, and a U is silent after a Q and in "gue".
        /// </summary>
        private static bool IsVowel(string PlainWord, int LetterIndex)
        {
            char Letter = PlainWord[LetterIndex];
            bool HasVowelAfter = LetterIndex + 1 < PlainWord.Length && Vowels.IndexOf(PlainWord[LetterIndex + 1]) >= 0;
            if (Letter == 'y')
            {
                return !HasVowelAfter;
            }

            if (Letter == 'u' && HasVowelAfter && LetterIndex > 0 && (PlainWord[LetterIndex - 1] == 'q' || PlainWord[LetterIndex - 1] == 'g'))
            {
                return false;
            }

            return Vowels.IndexOf(Letter) >= 0;
        }

        /// <summary>
        /// The mouth of the consonants before a vowel: that of the last one, or of one before it that closes the lips.
        /// </summary>
        private static SceneFacePose.MouthSounds GetConsonant(string Consonants)
        {
            if (Consonants.Length == 0)
            {
                return SceneFacePose.MouthSounds.Silence;
            }

            if (Consonants.EndsWith("ph"))
            {
                return SceneFacePose.MouthSounds.F;
            }

            if (Consonants.EndsWith("th"))
            {
                return SceneFacePose.MouthSounds.L;
            }

            if (Consonants.EndsWith("ch"))
            {
                return SceneFacePose.MouthSounds.D;
            }

            if (Consonants.EndsWith("sh"))
            {
                return SceneFacePose.MouthSounds.N;
            }

            for (int C = Consonants.Length - 1; C >= 0; C--)
            {
                SceneFacePose.MouthSounds LipSound = GetLetterSound(Consonants[C]);
                if (LipSound == SceneFacePose.MouthSounds.M || LipSound == SceneFacePose.MouthSounds.F)
                {
                    return LipSound;
                }
            }

            return GetLetterSound(Consonants[Consonants.Length - 1]);
        }

        private static SceneFacePose.MouthSounds GetLetterSound(char Consonant)
        {
            switch (Consonant)
            {
                case 'b':
                case 'm':
                case 'p':
                    return SceneFacePose.MouthSounds.M;

                case 'f':
                case 'v':
                    return SceneFacePose.MouthSounds.F;

                case 's':
                case 'x':
                case 'z':
                    return SceneFacePose.MouthSounds.S;

                case 'd':
                    return SceneFacePose.MouthSounds.D;

                case 'h':
                    return SceneFacePose.MouthSounds.H;

                case 'j':
                    return SceneFacePose.MouthSounds.J;

                case 'l':
                    return SceneFacePose.MouthSounds.L;

                case 'n':
                    return SceneFacePose.MouthSounds.N;

                case 'r':
                    return SceneFacePose.MouthSounds.R;

                case 'w':
                    return SceneFacePose.MouthSounds.U;

                case 'y':
                    return SceneFacePose.MouthSounds.Y;

                default:
                    return SceneFacePose.MouthSounds.K;
            }
        }

        private static SceneFacePose.MouthSounds GetVowel(string SyllableVowels)
        {
            switch (SyllableVowels)
            {
                case "ai":
                case "ay":
                case "ei":
                case "ey":
                case "ae":
                    return SceneFacePose.MouthSounds.E;

                case "au":
                case "eau":
                case "oa":
                    return SceneFacePose.MouthSounds.O;

                case "ee":
                case "ea":
                case "ie":
                    return SceneFacePose.MouthSounds.I;

                case "ou":
                case "oo":
                case "oui":
                case "you":
                    return SceneFacePose.MouthSounds.U;

                case "eu":
                    return SceneFacePose.MouthSounds.ShortU;

                default:
                    return GetVowelSound(SyllableVowels[0]);
            }
        }

        private static SceneFacePose.MouthSounds GetLastVowel(string SyllableVowels)
        {
            switch (SyllableVowels)
            {
                case "oi":
                case "oy":
                    return SceneFacePose.MouthSounds.E;

                case "oui":
                    return SceneFacePose.MouthSounds.I;

                case "ai":
                case "ay":
                case "ei":
                case "ey":
                case "ae":
                case "au":
                case "eau":
                case "oa":
                case "ee":
                case "ea":
                case "ie":
                case "ou":
                case "oo":
                case "eu":
                    return GetVowel(SyllableVowels);

                default:
                    return GetVowelSound(SyllableVowels[SyllableVowels.Length - 1]);
            }
        }

        private static SceneFacePose.MouthSounds GetVowelSound(char VowelLetter)
        {
            switch (VowelLetter)
            {
                case 'a':
                    return SceneFacePose.MouthSounds.A;

                case 'e':
                    return SceneFacePose.MouthSounds.E;

                case 'o':
                    return SceneFacePose.MouthSounds.O;

                case 'u':
                    return SceneFacePose.MouthSounds.U;

                default:
                    return SceneFacePose.MouthSounds.I;
            }
        }
    }
}
