using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The smaller levels of the pictures cut out at full opacity (a frame's code A7F). The game draws such a picture from its only level, so a
    /// far trunk stays whole; the engine's levels are means, whose thin shapes no longer reach the reference and vanish. Here a texel of a
    /// smaller level is solid as soon as one it covers is: the filter only passes the points between solid texels, which takes back the half
    /// texel this adds on each side. That closes the holes smaller than a texel, so the least covered ones are then opened again wherever more
    /// passes than in the full picture: a trunk keeps its width and foliage its density at any distance.
    /// </summary>
    public static class CutoutTextureLevels
    {
        private const float FullOpacityCutoff = 0.9f;
        private const int TexelSize = 4;

        /// <summary>
        /// No alpha reaches it: every texel of the level is the plain mean.
        /// </summary>
        private const int NoReference = 256;
        private const int AlphaByte = 3;

        /// <summary>
        /// The side of the squares of texels that each keep the share of the full picture that passes.
        /// </summary>
        private const int TileSize = 4;

        public static void Fix(Animated3DModel Model, ModelRoot Root)
        {
            Dictionary<Texture2D, int> DicReferenceByTexture = new Dictionary<Texture2D, int>();
            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                MaterialChannel? Channel = ActiveMaterial.FindChannel("BaseColor");
                if (ActiveMaterial.Alpha != AlphaMode.MASK || ActiveMaterial.AlphaCutoff < FullOpacityCutoff || !Channel.HasValue || Channel.Value.Texture == null)
                {
                    continue;
                }

                foreach (ModelTexture ActiveTexture in Model.Textures)
                {
                    if (ActiveTexture.Index == Channel.Value.Texture.LogicalIndex && ActiveTexture.HasTransparency)
                    {
                        DicReferenceByTexture[ActiveTexture.Texture] = (int)Math.Ceiling(ActiveMaterial.AlphaCutoff * byte.MaxValue);
                    }
                }
            }

            foreach (KeyValuePair<Texture2D, int> ActiveReference in DicReferenceByTexture)
            {
                SetLevels(ActiveReference.Key, ActiveReference.Value);
            }
        }

        /// <summary>
        /// The least opacity that a cut-out material draws, or 0 for any other material.
        /// </summary>
        public static int GetReference(Material ActiveMaterial)
        {
            if (ActiveMaterial.Alpha != AlphaMode.MASK || ActiveMaterial.AlphaCutoff < FullOpacityCutoff)
            {
                return 0;
            }

            return (int)Math.Ceiling(ActiveMaterial.AlphaCutoff * byte.MaxValue);
        }

        public static void SetLevels(Texture2D Picture, int Reference)
        {
            byte[] ArrayPixel = new byte[Picture.Width * Picture.Height * TexelSize];
            Picture.GetData(ArrayPixel);
            List<byte[]> ListLevel = GetLevels(ArrayPixel, Picture.Width, Picture.Height, Picture.LevelCount, Reference);
            for (int L = 0; L < ListLevel.Count; ++L)
            {
                Picture.SetData(L + 1, null, ListLevel[L], 0, ListLevel[L].Length);
            }
        }

        /// <summary>
        /// The levels under an RGBA picture's first.
        /// </summary>
        public static List<byte[]> GetLevels(byte[] ArrayFull, int Width, int Height, int LevelCount, int Reference)
        {
            List<byte[]> ListLevel = new List<byte[]>();
            float[] ArrayPassing = GetPassingShare(ArrayFull, Width, Height, Reference);
            byte[] ArraySolid = ArrayFull;
            byte[] ArrayMean = ArrayFull;
            for (int L = 1; L < LevelCount; ++L)
            {
                ArraySolid = GetNextLevel(ArraySolid, Width, Height, Reference);
                ArrayMean = GetNextLevel(ArrayMean, Width, Height, NoReference);
                ArrayPassing = GetNextShare(ArrayPassing, Width, Height);
                Width = Math.Max(1, Width / 2);
                Height = Math.Max(1, Height / 2);
                ListLevel.Add(OpenHoles(ArraySolid, ArrayMean, ArrayPassing, Width, Height, Reference));
            }

            return ListLevel;
        }

        /// <summary>
        /// 1 for each square between four texels that the filter lets pass, the texel being its first corner; the picture repeats.
        /// </summary>
        private static float[] GetPassingShare(byte[] ArrayPixel, int Width, int Height, int Reference)
        {
            float[] ArrayPassing = new float[Width * Height];
            for (int Y = 0; Y < Height; ++Y)
            {
                for (int X = 0; X < Width; ++X)
                {
                    int NextX = (X + 1) % Width;
                    int NextY = (Y + 1) % Height;
                    if (ArrayPixel[(Y * Width + X) * TexelSize + AlphaByte] >= Reference && ArrayPixel[(Y * Width + NextX) * TexelSize + AlphaByte] >= Reference
                        && ArrayPixel[(NextY * Width + X) * TexelSize + AlphaByte] >= Reference && ArrayPixel[(NextY * Width + NextX) * TexelSize + AlphaByte] >= Reference)
                    {
                        ArrayPassing[Y * Width + X] = 1f;
                    }
                }
            }

            return ArrayPassing;
        }

        private static float[] GetNextShare(float[] ArrayAbove, int Width, int Height)
        {
            int LevelWidth = Math.Max(1, Width / 2);
            int LevelHeight = Math.Max(1, Height / 2);
            float[] ArrayShare = new float[LevelWidth * LevelHeight];
            for (int Y = 0; Y < LevelHeight; ++Y)
            {
                for (int X = 0; X < LevelWidth; ++X)
                {
                    int Right = Math.Min(Width - 1, X * 2 + 1);
                    int Below = Math.Min(Height - 1, Y * 2 + 1);
                    ArrayShare[Y * LevelWidth + X] = (ArrayAbove[Y * 2 * Width + X * 2] + ArrayAbove[Y * 2 * Width + Right] + ArrayAbove[Below * Width + X * 2]
                        + ArrayAbove[Below * Width + Right]) / 4f;
                }
            }

            return ArrayShare;
        }

        /// <summary>
        /// The solid level with its least covered texels put back to their mean, as long as their square of texels passes more than its share of the
        /// full picture.
        /// </summary>
        private static byte[] OpenHoles(byte[] ArraySolid, byte[] ArrayMean, float[] ArrayFullShare, int Width, int Height, int Reference)
        {
            byte[] ArrayLevel = (byte[])ArraySolid.Clone();
            float[] ArrayPassing = GetPassingShare(ArraySolid, Width, Height, Reference);
            int TileColumns = (Width + TileSize - 1) / TileSize;
            float[] ArrayExcess = new float[TileColumns * ((Height + TileSize - 1) / TileSize)];
            List<int> ListTexel = new List<int>();
            List<int> ListOrder = new List<int>();
            for (int T = 0; T < ArrayPassing.Length; ++T)
            {
                ArrayExcess[GetTile(T, Width, TileColumns)] += ArrayPassing[T] - ArrayFullShare[T];
                int MeanAlpha = ArrayMean[T * TexelSize + AlphaByte];
                if (ArraySolid[T * TexelSize + AlphaByte] >= Reference && MeanAlpha < Reference)
                {
                    ListTexel.Add(T);
                    ListOrder.Add(MeanAlpha * ArrayPassing.Length + T);
                }
            }

            int[] ArrayTexel = ListTexel.ToArray();
            Array.Sort(ListOrder.ToArray(), ArrayTexel);
            int[] ArraySquare = new int[4];
            foreach (int Texel in ArrayTexel)
            {
                int X = Texel % Width;
                int Y = Texel / Width;
                int LeftX = (X + Width - 1) % Width;
                int AboveY = (Y + Height - 1) % Height;
                ArraySquare[0] = Texel;
                ArraySquare[1] = Y * Width + LeftX;
                ArraySquare[2] = AboveY * Width + X;
                ArraySquare[3] = AboveY * Width + LeftX;
                float LostShare = 0f;
                foreach (int Square in ArraySquare)
                {
                    LostShare += ArrayPassing[Square];
                }

                if (LostShare == 0f || ArrayExcess[GetTile(Texel, Width, TileColumns)] < LostShare)
                {
                    continue;
                }

                foreach (int Square in ArraySquare)
                {
                    ArrayExcess[GetTile(Square, Width, TileColumns)] -= ArrayPassing[Square];
                    ArrayPassing[Square] = 0f;
                }

                Array.Copy(ArrayMean, Texel * TexelSize, ArrayLevel, Texel * TexelSize, TexelSize);
            }

            return ArrayLevel;
        }

        private static int GetTile(int Texel, int Width, int TileColumns)
        {
            return Texel / Width / TileSize * TileColumns + Texel % Width / TileSize;
        }

        /// <summary>
        /// The level half the size of an RGBA one: each texel is the mean of those of the two by two above that reach the reference, or of all four
        /// when none does.
        /// </summary>
        public static byte[] GetNextLevel(byte[] ArrayAbove, int Width, int Height, int Reference)
        {
            int LevelWidth = Math.Max(1, Width / 2);
            int LevelHeight = Math.Max(1, Height / 2);
            byte[] ArrayLevel = new byte[LevelWidth * LevelHeight * TexelSize];
            int[] ArraySolid = new int[TexelSize];
            int[] ArrayEvery = new int[TexelSize];
            for (int Y = 0; Y < LevelHeight; ++Y)
            {
                for (int X = 0; X < LevelWidth; ++X)
                {
                    int SolidCount = 0;
                    Array.Clear(ArraySolid, 0, TexelSize);
                    Array.Clear(ArrayEvery, 0, TexelSize);
                    for (int J = 0; J < 2; ++J)
                    {
                        for (int I = 0; I < 2; ++I)
                        {
                            int Source = (Math.Min(Height - 1, Y * 2 + J) * Width + Math.Min(Width - 1, X * 2 + I)) * TexelSize;
                            bool IsSolid = ArrayAbove[Source + AlphaByte] >= Reference;
                            if (IsSolid)
                            {
                                ++SolidCount;
                            }

                            for (int C = 0; C < TexelSize; ++C)
                            {
                                ArrayEvery[C] += ArrayAbove[Source + C];
                                if (IsSolid)
                                {
                                    ArraySolid[C] += ArrayAbove[Source + C];
                                }
                            }
                        }
                    }

                    int Target = (Y * LevelWidth + X) * TexelSize;
                    for (int C = 0; C < TexelSize; ++C)
                    {
                        if (SolidCount > 0)
                        {
                            ArrayLevel[Target + C] = (byte)(ArraySolid[C] / SolidCount);
                        }
                        else
                        {
                            ArrayLevel[Target + C] = (byte)(ArrayEvery[C] / 4);
                        }
                    }
                }
            }

            return ArrayLevel;
        }
    }
}
