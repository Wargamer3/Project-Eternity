using System;
using System.Collections.Generic;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The sounds of a line on screen: the syllables of its text, spread over the moments its voice opens the mouth when it has a voice.
    /// </summary>
    public sealed class SceneLineSpeech
    {
        // Between two syllables that follow each other, the mouth goes to the next consonant at once; before a longer pause, it closes.
        private const int LongestLink = 14;
        // Frames the mouth takes to get ready for a syllable after a pause, and between two syllables said without closing it.
        private const int ConsonantFrames = 6;
        private const int LinkedConsonantFrames = 4;

        public readonly string Text;
        public readonly string VoicePath;
        private readonly List<TextSyllable> ListSyllable;
        // From the first frame of the voice; empty for a line without a voice.
        private readonly List<SceneSpokenSound> ListVoiceSound;

        public SceneLineSpeech(SceneDialoguePage Page, VoiceMouthMovement VoiceMovement)
        {
            Text = Page.Text;
            VoicePath = Page.VoicePath;
            ListSyllable = TextSyllable.GetSyllables(Text);
            ListVoiceSound = new List<SceneSpokenSound>();
            if (VoiceMovement != null)
            {
                AddVoiceSounds(GetVoiceSounds(VoiceMovement.ArrayOpenFrame));
            }
        }

        /// <summary>
        /// The sounds of the voice, each with the frames it lasts.
        /// </summary>
        public List<SceneSpokenSound> GetVoiceSounds()
        {
            return ListVoiceSound;
        }

        /// <summary>
        /// The vowel being said once that many characters of the text have appeared.
        /// </summary>
        public SceneFacePose.MouthSounds GetVowel(int SaidCharacterCount)
        {
            TextSyllable SaidSyllable = GetSyllable(SaidCharacterCount);
            if (SaidSyllable == null)
            {
                return SceneFacePose.MouthSounds.Silence;
            }

            return SaidSyllable.Vowel;
        }

        /// <summary>
        /// The consonant that leads to that vowel.
        /// </summary>
        public SceneFacePose.MouthSounds GetConsonant(int SaidCharacterCount)
        {
            TextSyllable SaidSyllable = GetSyllable(SaidCharacterCount);
            if (SaidSyllable == null)
            {
                return SceneFacePose.MouthSounds.Silence;
            }

            return SaidSyllable.Consonant;
        }

        private TextSyllable GetSyllable(int SaidCharacterCount)
        {
            TextSyllable SaidSyllable = null;
            foreach (TextSyllable NextSyllable in ListSyllable)
            {
                if (NextSyllable.CharacterIndex >= SaidCharacterCount)
                {
                    break;
                }

                SaidSyllable = NextSyllable;
            }

            return SaidSyllable;
        }

        /// <summary>
        /// The sound of each frame of a voice, from the frames it opens the mouth: each time it does is a syllable, or a few of them said together.
        /// </summary>
        private SceneFacePose.MouthSounds[] GetVoiceSounds(bool[] ArrayOpenFrame)
        {
            SceneFacePose.MouthSounds[] ArraySound = new SceneFacePose.MouthSounds[ArrayOpenFrame.Length];
            int OpeningCount = CountOpenings(ArrayOpenFrame);
            int OpeningIndex = 0;
            int LastOpenFrame = -LongestLink - 1;
            int F = 0;
            while (F < ArrayOpenFrame.Length)
            {
                if (!ArrayOpenFrame[F])
                {
                    F++;
                    continue;
                }

                int OpeningEnd = F;
                while (OpeningEnd < ArrayOpenFrame.Length && ArrayOpenFrame[OpeningEnd])
                {
                    OpeningEnd++;
                }

                if (ListSyllable.Count == 0)
                {
                    // A sigh, or a line of dots with a voice.
                    Array.Fill(ArraySound, SceneFacePose.MouthSounds.Hum, F, OpeningEnd - F);
                }
                else
                {
                    int FirstSyllable = OpeningIndex * ListSyllable.Count / OpeningCount;
                    int LastSyllable = Math.Max(FirstSyllable, (OpeningIndex + 1) * ListSyllable.Count / OpeningCount - 1);
                    SayConsonant(ArraySound, ListSyllable[FirstSyllable].Consonant, LastOpenFrame + 1, F);
                    SaySyllables(ArraySound, FirstSyllable, LastSyllable, F, OpeningEnd);
                }

                OpeningIndex++;
                LastOpenFrame = OpeningEnd - 1;
                F = OpeningEnd;
            }

            return ArraySound;
        }

        private static int CountOpenings(bool[] ArrayOpenFrame)
        {
            int OpeningCount = 0;
            for (int F = 0; F < ArrayOpenFrame.Length; F++)
            {
                if (ArrayOpenFrame[F] && (F == 0 || !ArrayOpenFrame[F - 1]))
                {
                    OpeningCount++;
                }
            }

            return OpeningCount;
        }

        /// <summary>
        /// Gets the mouth ready for a syllable while the voice doesn't open it.
        /// </summary>
        private static void SayConsonant(SceneFacePose.MouthSounds[] ArraySound, SceneFacePose.MouthSounds Consonant, int ClosedStart, int ClosedEnd)
        {
            int FirstFrame = Math.Max(0, ClosedStart);
            if (ClosedEnd - ClosedStart > LongestLink)
            {
                FirstFrame = Math.Max(FirstFrame, ClosedEnd - ConsonantFrames);
            }

            Array.Fill(ArraySound, Consonant, FirstFrame, ClosedEnd - FirstFrame);
        }

        /// <summary>
        /// Shares the frames of an opening between its syllables.
        /// </summary>
        private void SaySyllables(SceneFacePose.MouthSounds[] ArraySound, int FirstSyllable, int LastSyllable, int OpeningStart, int OpeningEnd)
        {
            int SyllableCount = LastSyllable - FirstSyllable + 1;
            int SyllableStart = OpeningStart;
            for (int S = FirstSyllable; S <= LastSyllable; S++)
            {
                TextSyllable SaidSyllable = ListSyllable[S];
                int SyllableEnd = OpeningStart + (S - FirstSyllable + 1) * (OpeningEnd - OpeningStart) / SyllableCount;
                int VowelStart = SyllableStart;
                if (S > FirstSyllable && SaidSyllable.Consonant != SceneFacePose.MouthSounds.Silence)
                {
                    VowelStart += Math.Min(LinkedConsonantFrames, (SyllableEnd - SyllableStart) / 2);
                }

                int LastVowelStart = VowelStart + (SyllableEnd - VowelStart + 1) / 2;
                Array.Fill(ArraySound, SaidSyllable.Consonant, SyllableStart, VowelStart - SyllableStart);
                Array.Fill(ArraySound, SaidSyllable.Vowel, VowelStart, LastVowelStart - VowelStart);
                Array.Fill(ArraySound, SaidSyllable.LastVowel, LastVowelStart, SyllableEnd - LastVowelStart);
                SyllableStart = SyllableEnd;
            }
        }

        private void AddVoiceSounds(SceneFacePose.MouthSounds[] ArraySound)
        {
            int SoundStart = 0;
            for (int F = 1; F <= ArraySound.Length; F++)
            {
                if (F == ArraySound.Length || ArraySound[F] != ArraySound[SoundStart])
                {
                    ListVoiceSound.Add(new SceneSpokenSound(ArraySound[SoundStart], F - SoundStart));
                    SoundStart = F;
                }
            }
        }
    }
}
