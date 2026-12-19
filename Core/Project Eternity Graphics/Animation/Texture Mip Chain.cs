using System;
using System.Collections.Generic;

namespace ProjectEternity.Core.Graphics
{
    // The levels under the first one of an RGBA image, each half the size of the level above, down to one texel. Each texel is the mean
    // of the 2 by 2 texels above it. With straight alpha, the colors are weighed by their alpha, so the color of a transparent texel does
    // not bleed into its visible neighbors.
    // With an alpha coverage reference above 0, the alpha of each smaller level is then scaled so the share of its texels at or above the
    // reference matches the first level's. An alpha-tested cutout, such as a leaf card, keeps its coverage at distance instead of thinning
    // out as the means fall under the cut.
    public static class TextureMipChain
    {
        public static List<byte[]> GetLevels(byte[] ArrayPixels, int Width, int Height, bool PremultipliedAlpha, float AlphaCoverageReference)
        {
            List<byte[]> ListLevel = new List<byte[]>();
            byte[] ArrayAbove = ArrayPixels;
            int AboveWidth = Width;
            int AboveHeight = Height;
            while (AboveWidth > 1 || AboveHeight > 1)
            {
                int LevelWidth = Math.Max(1, AboveWidth / 2);
                int LevelHeight = Math.Max(1, AboveHeight / 2);
                byte[] ArrayLevel = new byte[LevelWidth * LevelHeight * 4];
                for (int Y = 0; Y < LevelHeight; Y++)
                {
                    for (int X = 0; X < LevelWidth; X++)
                    {
                        AddTexel(ArrayAbove, AboveWidth, AboveHeight, ArrayLevel, (Y * LevelWidth + X) * 4, X * 2, Y * 2, PremultipliedAlpha);
                    }
                }

                ListLevel.Add(ArrayLevel);
                ArrayAbove = ArrayLevel;
                AboveWidth = LevelWidth;
                AboveHeight = LevelHeight;
            }

            if (AlphaCoverageReference > 0f)
            {
                int ReferenceAlpha = Convert.ToInt32(AlphaCoverageReference * 255f);
                int CoveredTexels = 0;
                for (int P = 3; P < ArrayPixels.Length; P += 4)
                {
                    if (ArrayPixels[P] >= ReferenceAlpha)
                    {
                        CoveredTexels++;
                    }
                }

                // When every texel passes, every mean of them passes too, and the alpha stays as it is.
                float Coverage = CoveredTexels / Convert.ToSingle(Width * Height);
                if (CoveredTexels > 0 && CoveredTexels < Width * Height)
                {
                    foreach (byte[] ScaledLevel in ListLevel)
                    {
                        KeepCoverage(ScaledLevel, ReferenceAlpha, Coverage, PremultipliedAlpha);
                    }
                }
            }

            return ListLevel;
        }

        // Scales the level's alpha so the share of its texels at or above ReferenceAlpha is as close as the level allows to Coverage. The
        // texels at or above a threshold alpha land at or above the reference, and the others below it.
        static void KeepCoverage(byte[] ArrayLevel, int ReferenceAlpha, float Coverage, bool PremultipliedAlpha)
        {
            int[] ArrayTexelsByAlpha = new int[256];
            for (int P = 3; P < ArrayLevel.Length; P += 4)
            {
                ArrayTexelsByAlpha[ArrayLevel[P]]++;
            }

            float TargetTexels = Coverage * (ArrayLevel.Length / 4);
            int Threshold = 1;
            int TexelsAbove = 0;
            for (int A = 255; A > 0; A--)
            {
                int TexelsAtOrAbove = TexelsAbove + ArrayTexelsByAlpha[A];
                if (TexelsAtOrAbove >= TargetTexels)
                {
                    Threshold = A;
                    if (TexelsAtOrAbove - TargetTexels > TargetTexels - TexelsAbove)
                    {
                        Threshold = A + 1;
                    }
                    break;
                }

                TexelsAbove = TexelsAtOrAbove;
            }

            if (Threshold == ReferenceAlpha)
            {
                return;
            }

            for (int P = 0; P < ArrayLevel.Length; P += 4)
            {
                int Alpha = Math.Min(255, ArrayLevel[P + 3] * ReferenceAlpha / Threshold);
                ArrayLevel[P + 3] = Convert.ToByte(Alpha);
                if (PremultipliedAlpha)
                {
                    ArrayLevel[P] = Convert.ToByte(Math.Min(Alpha, ArrayLevel[P] * ReferenceAlpha / Threshold));
                    ArrayLevel[P + 1] = Convert.ToByte(Math.Min(Alpha, ArrayLevel[P + 1] * ReferenceAlpha / Threshold));
                    ArrayLevel[P + 2] = Convert.ToByte(Math.Min(Alpha, ArrayLevel[P + 2] * ReferenceAlpha / Threshold));
                }
            }
        }

        // Writes at Target the mean of the 2 by 2 texels of the level above whose first corner is at AboveX, AboveY.
        static void AddTexel(byte[] ArrayAbove, int AboveWidth, int AboveHeight, byte[] ArrayLevel, int Target, int AboveX, int AboveY, bool PremultipliedAlpha)
        {
            int Red = 0;
            int Green = 0;
            int Blue = 0;
            int Alpha = 0;
            int WeightedRed = 0;
            int WeightedGreen = 0;
            int WeightedBlue = 0;
            for (int Y = 0; Y < 2; Y++)
            {
                for (int X = 0; X < 2; X++)
                {
                    int Source = (Math.Min(AboveHeight - 1, AboveY + Y) * AboveWidth + Math.Min(AboveWidth - 1, AboveX + X)) * 4;
                    int SourceAlpha = ArrayAbove[Source + 3];
                    Red += ArrayAbove[Source];
                    Green += ArrayAbove[Source + 1];
                    Blue += ArrayAbove[Source + 2];
                    Alpha += SourceAlpha;
                    WeightedRed += ArrayAbove[Source] * SourceAlpha;
                    WeightedGreen += ArrayAbove[Source + 1] * SourceAlpha;
                    WeightedBlue += ArrayAbove[Source + 2] * SourceAlpha;
                }
            }

            if (PremultipliedAlpha || Alpha == 0)
            {
                ArrayLevel[Target] = Convert.ToByte((Red + 2) / 4);
                ArrayLevel[Target + 1] = Convert.ToByte((Green + 2) / 4);
                ArrayLevel[Target + 2] = Convert.ToByte((Blue + 2) / 4);
            }
            else
            {
                ArrayLevel[Target] = Convert.ToByte((WeightedRed + Alpha / 2) / Alpha);
                ArrayLevel[Target + 1] = Convert.ToByte((WeightedGreen + Alpha / 2) / Alpha);
                ArrayLevel[Target + 2] = Convert.ToByte((WeightedBlue + Alpha / 2) / Alpha);
            }

            ArrayLevel[Target + 3] = Convert.ToByte((Alpha + 2) / 4);
        }
    }
}
