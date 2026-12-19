using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One scene of FI_UI_Credits, read from the credits file: its labels and pictures and its names interpolation, which fades all of them in,
    /// holds them and fades them out, then ends and opens the next scene. The fade's four keys are the scene's: linear to full from the first
    /// to the second, held to the third, then down to nothing on the third and fourth keys' stored flat tangents.
    /// </summary>
    public class RacingCreditsScene
    {
        public readonly string Name;
        public readonly float Length;
        public readonly RacingMenuCurve OpacityCurve;
        public readonly List<RacingCreditsLabel> ListLabel;
        public readonly List<RacingCreditsImage> ListImage;

        public RacingCreditsScene(ContentManager Content, Dictionary<string, string> DicSceneValueByField)
        {
            Name = DicSceneValueByField["Name"];
            Length = ReadFloat(DicSceneValueByField["Length"]);
            OpacityCurve = new RacingMenuCurve()
                .AddLinearKey(ReadFloat(DicSceneValueByField["FadeKey0Time"]), 0f)
                .AddLinearKey(ReadFloat(DicSceneValueByField["FadeKey1Time"]), 1f)
                .AddUserKey(ReadFloat(DicSceneValueByField["FadeKey2Time"]), 1f, 0f)
                .AddUserKey(ReadFloat(DicSceneValueByField["FadeKey3Time"]), 0f, 0f);

            ListLabel = new List<RacingCreditsLabel>();
            int LabelCount = int.Parse(DicSceneValueByField["LabelCount"], CultureInfo.InvariantCulture);
            for (int L = 0; L < LabelCount; L++)
            {
                ListLabel.Add(new RacingCreditsLabel(DicSceneValueByField, L));
            }

            ListImage = new List<RacingCreditsImage>();
            int ImageCount = int.Parse(DicSceneValueByField["ImageCount"], CultureInfo.InvariantCulture);
            for (int I = 0; I < ImageCount; I++)
            {
                ListImage.Add(new RacingCreditsImage(Content, DicSceneValueByField, I));
            }
        }

        private static float ReadFloat(string Value)
        {
            return float.Parse(Value, CultureInfo.InvariantCulture);
        }
    }
}
