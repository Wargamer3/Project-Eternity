using System;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The frames of a voice during which the mouth of its speaker is open: the strong part of each syllable.
    /// </summary>
    public sealed class VoiceMouthMovement
    {
        public enum MouthShapes { AtRest, Closed, HalfOpen, Open, Round }

        // About half the length of a syllable at a normal talking speed, on each side of a frame.
        private const int SyllableFrames = 7;
        // Quieter than this part of the loudest moment of the voice, nothing is said.
        private const float SilentPart = 0.08f;
        // A held sound keeps the mouth open: between syllables, the voice drops under this part of their loudness.
        private const float LargestDipPart = 0.4f;
        // A mouth that opens or closes for fewer frames than this flickers.
        private const int ShortestMove = 4;
        // Frames a mouth stays half open while it opens or closes.
        private const int HalfOpenFrames = 3;
        public readonly bool[] ArrayOpenFrame;

        public VoiceMouthMovement(float[] ArrayLoudness)
        {
            float[] ArraySmoothLoudness = GetSmoothLoudness(ArrayLoudness);
            ArrayOpenFrame = new bool[ArrayLoudness.Length];
            float LargestLoudness = 0;
            foreach (float Loudness in ArraySmoothLoudness)
            {
                LargestLoudness = Math.Max(LargestLoudness, Loudness);
            }

            for (int F = 0; F < ArraySmoothLoudness.Length; F++)
            {
                float SyllableLoudness = 0;
                float DipLoudness = float.MaxValue;
                int LastFrame = Math.Min(ArraySmoothLoudness.Length - 1, F + SyllableFrames);
                for (int N = Math.Max(0, F - SyllableFrames); N <= LastFrame; N++)
                {
                    SyllableLoudness = Math.Max(SyllableLoudness, ArraySmoothLoudness[N]);
                    DipLoudness = Math.Min(DipLoudness, ArraySmoothLoudness[N]);
                }

                DipLoudness = Math.Min(DipLoudness, SyllableLoudness * LargestDipPart);
                ArrayOpenFrame[F] = SyllableLoudness > LargestLoudness * SilentPart && ArraySmoothLoudness[F] > (SyllableLoudness + DipLoudness) / 2;
            }

            RemoveShortMoves(false);
            RemoveShortMoves(true);
        }

        /// <summary>
        /// The shape of the mouth on a frame of the voice, for a face with a half open mouth; at rest before the voice and after it.
        /// </summary>
        public MouthShapes GetMouthShape(int Frame)
        {
            if (Frame < 0 || Frame >= ArrayOpenFrame.Length)
            {
                return MouthShapes.AtRest;
            }

            bool WasOpen = Frame >= HalfOpenFrames && ArrayOpenFrame[Frame - HalfOpenFrames];
            if (ArrayOpenFrame[Frame] && WasOpen)
            {
                return MouthShapes.Open;
            }

            if (ArrayOpenFrame[Frame] || WasOpen)
            {
                return MouthShapes.HalfOpen;
            }

            return MouthShapes.Closed;
        }

        private static float[] GetSmoothLoudness(float[] ArrayLoudness)
        {
            float[] ArraySmoothLoudness = new float[ArrayLoudness.Length];
            for (int F = 0; F < ArrayLoudness.Length; F++)
            {
                float PreviousLoudness = ArrayLoudness[Math.Max(0, F - 1)];
                float NextLoudness = ArrayLoudness[Math.Min(ArrayLoudness.Length - 1, F + 1)];
                ArraySmoothLoudness[F] = (PreviousLoudness + ArrayLoudness[F] * 2 + NextLoudness) / 4;
            }

            return ArraySmoothLoudness;
        }

        /// <summary>
        /// Fills the moments between two others where the mouth is open, or closed, for too few frames.
        /// </summary>
        private void RemoveShortMoves(bool Open)
        {
            int MoveStart = 0;
            for (int F = 1; F < ArrayOpenFrame.Length; F++)
            {
                if (ArrayOpenFrame[F] == ArrayOpenFrame[F - 1])
                {
                    continue;
                }

                if (MoveStart > 0 && ArrayOpenFrame[MoveStart] == Open && F - MoveStart < ShortestMove)
                {
                    Array.Fill(ArrayOpenFrame, !Open, MoveStart, F - MoveStart);
                }

                MoveStart = F;
            }
        }
    }
}
