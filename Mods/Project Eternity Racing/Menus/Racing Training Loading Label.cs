using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A label of a tutorial's loading scene: its text, with FIButtons markups, its style, and its top left corner and width on the 1280 by
    /// 720 screen. Every style aligns its text to the top left of the label. A Heading is FILabelButtonHeading, title_wide at three quarters of
    /// its cells. A Body is FIComboVerySmall, the regular font at 0.33 of its cells, wrapped in the label's width. A Button is FILabelArial14,
    /// the regular font at 0.4 of its cells on one line, and an Explanation is FILabelRightJustifed, the same text wrapped in the label's width.
    /// </summary>
    public class RacingTrainingLoadingLabel
    {
        public enum Styles { Heading, Body, Button, Explanation }

        public readonly string Text;
        public readonly Styles Style;
        public readonly float Left;
        public readonly float Top;
        public readonly float Width;

        public RacingTrainingLoadingLabel(Dictionary<string, string> DicSceneValueByField, int LabelIndex)
        {
            string Prefix = "Label" + LabelIndex;
            Text = DicSceneValueByField[Prefix + "Text"];
            Style = Enum.Parse<Styles>(DicSceneValueByField[Prefix + "Style"]);
            Left = ReadFloat(DicSceneValueByField[Prefix + "Left"]);
            Top = ReadFloat(DicSceneValueByField[Prefix + "Top"]);
            Width = ReadFloat(DicSceneValueByField[Prefix + "Width"]);
        }

        private static float ReadFloat(string Value)
        {
            return float.Parse(Value, CultureInfo.InvariantCulture);
        }
    }
}
