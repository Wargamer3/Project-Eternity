using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A label of a credits scene, read from the credits file: its text, its style and its box on the 1280 by 720 screen.
    /// A Title is a role in FIMenuTextStyle, half the regular font's cells, glowing purple. A Name is a person in FISubHeading, 0.7 of the regular
    /// font's cells, white. The Legal notice is in the engine's default text style, its SmallFont at its own size, white, wrapped in the box.
    /// The text is left aligned or centred in the box, and centred on the box's height.
    /// </summary>
    public class RacingCreditsLabel
    {
        public enum Styles { Title, Name, Legal }

        public enum Alignments { Left, Center }

        public readonly string Text;
        public readonly Styles Style;
        public readonly Alignments Alignment;
        public readonly float Left;
        public readonly float Top;
        public readonly float Width;
        public readonly float Height;

        public RacingCreditsLabel(Dictionary<string, string> DicSceneValueByField, int LabelIndex)
        {
            string Prefix = "Label" + LabelIndex;
            Text = DicSceneValueByField[Prefix + "Text"];
            Style = Enum.Parse<Styles>(DicSceneValueByField[Prefix + "Style"]);
            Alignment = Enum.Parse<Alignments>(DicSceneValueByField[Prefix + "Alignment"]);
            Left = ReadFloat(DicSceneValueByField[Prefix + "Left"]);
            Top = ReadFloat(DicSceneValueByField[Prefix + "Top"]);
            Width = ReadFloat(DicSceneValueByField[Prefix + "Width"]);
            Height = ReadFloat(DicSceneValueByField[Prefix + "Height"]);
        }

        private static float ReadFloat(string Value)
        {
            return float.Parse(Value, CultureInfo.InvariantCulture);
        }
    }
}
