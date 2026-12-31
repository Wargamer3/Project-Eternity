using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A color table, what the cinema calls a LUT: the color each color of the picture becomes. Red goes along a tile of the texture, green down it, and blue from one tile to the next.
    /// A .cube file says it in words; a picture is that texture itself, as wide as the square of its height.
    /// </summary>
    public sealed class SceneColorTable : IDisposable
    {
        private const string CubeExtension = ".cube";
        private const string SizeWord = "LUT_3D_SIZE";

        public readonly Texture2D Texture;
        // How many steps each color has.
        public readonly int Size;

        private SceneColorTable(Texture2D Texture)
        {
            this.Texture = Texture;
            Size = Texture.Height;
        }

        /// <summary>
        /// Reads the table of a file; null when there is no such file, or when it isn't a table.
        /// </summary>
        public static SceneColorTable Read(GraphicsDevice Device, string TablePath)
        {
            if (!File.Exists(TablePath))
            {
                return null;
            }

            if (Path.GetExtension(TablePath).Equals(CubeExtension, StringComparison.OrdinalIgnoreCase))
            {
                return ReadCube(Device, File.ReadAllLines(TablePath));
            }

            Texture2D Picture = Texture2D.FromFile(Device, TablePath);
            if (Picture.Width != Picture.Height * Picture.Height)
            {
                Picture.Dispose();
                return null;
            }

            return new SceneColorTable(Picture);
        }

        // Its colors come one per line, red the fastest, then green, then blue. The lines that start with a word are settings.
        private static SceneColorTable ReadCube(GraphicsDevice Device, string[] ArrayLine)
        {
            int StepCount = 0;
            List<string> ListColorLine = new List<string>();
            foreach (string Line in ArrayLine)
            {
                string Words = Line.Trim();
                if (Words.StartsWith(SizeWord, StringComparison.Ordinal))
                {
                    StepCount = Convert.ToInt32(Words.Substring(SizeWord.Length), CultureInfo.InvariantCulture);
                }
                else if (Words.Length > 0 && (char.IsDigit(Words[0]) || Words[0] == '-' || Words[0] == '.'))
                {
                    ListColorLine.Add(Words);
                }
            }

            if (StepCount < 2 || ListColorLine.Count != StepCount * StepCount * StepCount)
            {
                return null;
            }

            Rgba64[] ArrayColor = new Rgba64[ListColorLine.Count];
            for (int C = 0; C < ListColorLine.Count; C++)
            {
                string[] ArrayValue = ListColorLine[C].Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                int Red = C % StepCount;
                int Green = C / StepCount % StepCount;
                int Blue = C / (StepCount * StepCount);
                ArrayColor[Green * StepCount * StepCount + Blue * StepCount + Red] = new Rgba64(ReadShare(ArrayValue[0]), ReadShare(ArrayValue[1]), ReadShare(ArrayValue[2]), 1);
            }

            Texture2D Picture = new Texture2D(Device, StepCount * StepCount, StepCount, false, SurfaceFormat.Rgba64);
            Picture.SetData(ArrayColor);
            return new SceneColorTable(Picture);
        }

        private static float ReadShare(string Value)
        {
            return Math.Clamp(Convert.ToSingle(Value, CultureInfo.InvariantCulture), 0, 1);
        }

        public void Dispose()
        {
            Texture.Dispose();
        }
    }
}
