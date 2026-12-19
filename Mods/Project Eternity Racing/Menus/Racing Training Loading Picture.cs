using System.Collections.Generic;
using System.Globalization;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A picture of a tutorial's loading scene, in the rounded box of its material (Box_Mat): its name in the menus' pictures folder and
    /// its faces on the 1280 by 720 screen.
    /// </summary>
    public class RacingTrainingLoadingPicture
    {
        public readonly string PicturePath;
        public readonly float Left;
        public readonly float Top;
        public readonly float Right;
        public readonly float Bottom;

        public RacingTrainingLoadingPicture(Dictionary<string, string> DicSceneValueByField, int PictureIndex)
        {
            string Prefix = "Picture" + PictureIndex;
            PicturePath = DicSceneValueByField[Prefix];
            Left = ReadFloat(DicSceneValueByField[Prefix + "Left"]);
            Top = ReadFloat(DicSceneValueByField[Prefix + "Top"]);
            Right = ReadFloat(DicSceneValueByField[Prefix + "Right"]);
            Bottom = ReadFloat(DicSceneValueByField[Prefix + "Bottom"]);
        }

        private static float ReadFloat(string Value)
        {
            return float.Parse(Value, CultureInfo.InvariantCulture);
        }
    }
}
