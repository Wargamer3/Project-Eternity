using System;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A line a character says out loud, shown in a bubble over their head until its time runs out.
    public sealed class SpeechBubble
    {
        public const double FadeSeconds = .4d;
        private const int SaidLettersPerSecond = 13;
        private const int FramesPerSecond = 60;
        // The mouth closes before a syllable that comes later than that.
        private const int LongestSyllableFrames = 16;
        private const int ConsonantFrames = 4;

        public readonly string Text;
        private readonly double ShownSeconds;
        private readonly List<SceneSpokenSound> ListSound;
        public double Remaining;

        public SpeechBubble(string Text, double Seconds)
        {
            this.Text = Text;
            ShownSeconds = Seconds;
            Remaining = Seconds;
            ListSound = new List<SceneSpokenSound>();
            AddSounds();
        }

        // Each syllable of the line comes when the letters reach it.
        private void AddSounds()
        {
            List<TextSyllable> ListSyllable = TextSyllable.GetSyllables(Text);
            int SaidFrames = 0;
            for (int S = 0; S < ListSyllable.Count; S++)
            {
                int SyllableStart = GetLetterFrame(ListSyllable[S].CharacterIndex);
                int SyllableEnd = GetLetterFrame(Text.Length);
                if (S + 1 < ListSyllable.Count)
                {
                    SyllableEnd = GetLetterFrame(ListSyllable[S + 1].CharacterIndex);
                }

                SyllableEnd = Math.Min(SyllableEnd, SyllableStart + LongestSyllableFrames);
                int VowelStart = SyllableStart;
                if (ListSyllable[S].Consonant != SceneFacePose.MouthSounds.Silence)
                {
                    VowelStart += Math.Min(ConsonantFrames, (SyllableEnd - SyllableStart) / 2);
                }

                int LastVowelStart = (VowelStart + SyllableEnd + 1) / 2;
                AddSound(SceneFacePose.MouthSounds.Silence, SaidFrames, SyllableStart);
                AddSound(ListSyllable[S].Consonant, SyllableStart, VowelStart);
                AddSound(ListSyllable[S].Vowel, VowelStart, LastVowelStart);
                AddSound(ListSyllable[S].LastVowel, LastVowelStart, SyllableEnd);
                SaidFrames = SyllableEnd;
            }
        }

        private static int GetLetterFrame(int LetterIndex)
        {
            return LetterIndex * FramesPerSecond / SaidLettersPerSecond;
        }

        private void AddSound(SceneFacePose.MouthSounds Sound, int StartFrame, int EndFrame)
        {
            if (EndFrame > StartFrame)
            {
                ListSound.Add(new SceneSpokenSound(Sound, EndFrame - StartFrame));
            }
        }

        // The mouth of the character says the line from the moment the bubble appears.
        public void Say(SceneFacePose Face)
        {
            Face.Say(ListSound, Convert.ToSingle((ShownSeconds - Remaining) * FramesPerSecond));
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
