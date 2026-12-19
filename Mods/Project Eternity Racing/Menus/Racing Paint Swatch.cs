using System.Globalization;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A paint of a palette, as the original's FIPaints lists: its swatch, a 32 pixel square of a sheet of swatches, and the paint it gives a craft,
    /// which keeps its decal: its color, its metallic look, its second color for two tones, and its custom texture. The colors are the original
    /// materials' linear colors raised to 1 / 2.2. A palette's paints are numbered fields of an ini section, such as Picture0 and Color0.
    /// </summary>
    public class RacingPaintSwatch
    {
        private const string MenuFolder = "Racing/Menus/";
        private const int SwatchSize = 32;

        public readonly Texture2D sprSheet;
        public readonly Rectangle SwatchSource;
        public readonly Color BaseColor;
        public readonly bool IsMetallic;
        public readonly float MetallicMultiplier;
        public readonly float MetallicExponent;
        public readonly bool IsTwoTone;
        public readonly Color BaseColor2;
        public readonly float TwoToneExponent;
        public readonly string CustomTexturePath;
        public readonly float CustomTextureScale;

        public RacingPaintSwatch(ContentManager Content, Dictionary<string, string> DicPaintValueByField, int PaintIndex)
        {
            sprSheet = Content.Load<Texture2D>(MenuFolder + DicPaintValueByField["Picture" + PaintIndex]);
            string[] ArrayCoordinate = DicPaintValueByField["Coordinates" + PaintIndex].Split(',');
            SwatchSource = new Rectangle(int.Parse(ArrayCoordinate[0]), int.Parse(ArrayCoordinate[1]), SwatchSize, SwatchSize);
            BaseColor = ReadColor(DicPaintValueByField["Color" + PaintIndex]);
            IsMetallic = bool.Parse(DicPaintValueByField["Metallic" + PaintIndex]);
            MetallicMultiplier = ReadFloat(DicPaintValueByField["MetallicMultiplier" + PaintIndex]);
            MetallicExponent = ReadFloat(DicPaintValueByField["MetallicExponent" + PaintIndex]);
            IsTwoTone = bool.Parse(DicPaintValueByField["TwoTone" + PaintIndex]);
            BaseColor2 = ReadColor(DicPaintValueByField["SecondColor" + PaintIndex]);
            TwoToneExponent = ReadFloat(DicPaintValueByField["TwoToneExponent" + PaintIndex]);
            CustomTexturePath = DicPaintValueByField["Texture" + PaintIndex];
            CustomTextureScale = ReadFloat(DicPaintValueByField["TextureScale" + PaintIndex]);
        }

        public void ApplyTo(ShipPaint Paint)
        {
            Paint.BaseColor = System.Drawing.Color.FromArgb(BaseColor.A, BaseColor.R, BaseColor.G, BaseColor.B);
            Paint.IsMetallic = IsMetallic;
            Paint.MetallicMultiplier = MetallicMultiplier;
            Paint.MetallicExponent = MetallicExponent;
            Paint.IsTwoTone = IsTwoTone;
            Paint.BaseColor2 = System.Drawing.Color.FromArgb(BaseColor2.A, BaseColor2.R, BaseColor2.G, BaseColor2.B);
            Paint.TwoToneExponent = TwoToneExponent;
            Paint.CustomTexturePath = CustomTexturePath;
            Paint.CustomTextureScale = CustomTextureScale;
        }

        /// <summary>
        /// The paint a craft wears is the palette's when their colors, looks and textures are the same.
        /// </summary>
        public bool IsWornBy(ShipPaint Paint)
        {
            if (Paint.GetBaseColor() != BaseColor || Paint.IsMetallic != IsMetallic || Paint.IsTwoTone != IsTwoTone || Paint.CustomTexturePath != CustomTexturePath)
            {
                return false;
            }

            return !IsTwoTone || Paint.GetBaseColor2() == BaseColor2;
        }

        private static Color ReadColor(string Value)
        {
            string[] ArrayColorByte = Value.Split(',');
            return new Color(int.Parse(ArrayColorByte[0]), int.Parse(ArrayColorByte[1]), int.Parse(ArrayColorByte[2]));
        }

        private static float ReadFloat(string Value)
        {
            return float.Parse(Value, CultureInfo.InvariantCulture);
        }
    }
}
