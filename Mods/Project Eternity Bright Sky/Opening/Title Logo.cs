using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The title's logo coming up (CLogo, title/logo.cpp): each letter of the model fades in ten ticks after the one before, with a burst of
    /// sparks, then the painted logo takes the model's place.
    /// </summary>
    public class TitleLogo
    {
        public const int LetterCount = 9;
        public const float EndFrame = 116f;
        private const float StartFrame = 1f;
        private const int LetterDelay = 10;
        private const int FadeStep = 4;
        private const int PaintingShownAlpha = 64;
        public const int FullAlpha = 128;

        public static readonly string[] ArrayLetterNode = { "logo_D1", "logo_A1", "logo_R1", "logo_K1", "logo_C1", "logo_L1", "logo_O1", "logo_U1", "logo_D2" };

        /// <summary>
        /// The frames between which each letter's sparks are drawn.
        /// </summary>
        private static readonly float[] ArraySparkStart = { 1f, 10f, 20f, 30f, 40f, 50f, 60f, 70f, 80f };
        private static readonly float[] ArraySparkEnd = { 41f, 50f, 60f, 70f, 80f, 90f, 100f, 110f, 105f };

        public static readonly Vector3 Position = new Vector3(0f, 17.599f, -19.099f);
        public static readonly Vector3 SparkPosition = new Vector3(0f, 11.599f, -19.099f);

        /// <summary>
        /// A letter's light of 40: half of it red, a quarter green, all of it blue.
        /// </summary>
        public static readonly Vector3 LetterAmbient = new Vector3(20f, 10f, 40f);

        public readonly int[] ArrayAlpha;

        /// <summary>
        /// The frame of the letters' motion, and of the sparks' that run with it.
        /// </summary>
        public float Frame;

        /// <summary>
        /// The painted logo's (Fade4).
        /// </summary>
        public int PaintingAlpha;
        private int FadeTicks;

        public TitleLogo()
        {
            ArrayAlpha = new int[LetterCount];
            Reset();
        }

        public void Reset()
        {
            for (int L = 0; L < LetterCount; ++L)
            {
                ArrayAlpha[L] = 0;
            }

            Frame = StartFrame;
            PaintingAlpha = 0;
            FadeTicks = 0;
        }

        public bool IsSparkShown(int Letter)
        {
            return Frame > ArraySparkStart[Letter] && Frame < ArraySparkEnd[Letter];
        }

        /// <summary>
        /// A tick of the letters coming up.
        /// </summary>
        public void StepLetters()
        {
            ++Frame;
            ++FadeTicks;
            for (int L = 0; L < LetterCount; ++L)
            {
                if (FadeTicks > L * LetterDelay)
                {
                    ArrayAlpha[L] = Math.Min(ArrayAlpha[L] + FadeStep, FullAlpha);
                }
            }
        }

        /// <summary>
        /// A tick of the painting coming up, the letters going once it is half there.
        /// </summary>
        public void StepPainting()
        {
            if (PaintingAlpha < FullAlpha)
            {
                PaintingAlpha += FadeStep;
            }

            if (PaintingAlpha <= PaintingShownAlpha)
            {
                return;
            }

            for (int L = 0; L < LetterCount; ++L)
            {
                ArrayAlpha[L] = Math.Max(ArrayAlpha[L] - FadeStep, 0);
            }
        }

        /// <summary>
        /// Every letter but one, for a draw of that one alone.
        /// </summary>
        public static List<string> GetOtherLetters(int Letter)
        {
            List<string> ListOther = new List<string>();
            for (int L = 0; L < LetterCount; ++L)
            {
                if (L != Letter)
                {
                    ListOther.Add(ArrayLetterNode[L]);
                }
            }

            return ListOther;
        }
    }
}
