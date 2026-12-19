using System.Collections.Generic;
using System.Globalization;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The tips a tutorial's loading screen shows, one of the original's FI_UI_LoadingScreens scenes 01_Flight to 14_Velocity, read from the
    /// training file: its panels' pictures and labels, at the places the scene's widgets resolve to on the 1280 by 720 screen, docked labels
    /// where the editor docked them.
    /// </summary>
    public class RacingTrainingLoadingScene
    {
        public readonly List<RacingTrainingLoadingPicture> ListPicture;
        public readonly List<RacingTrainingLoadingLabel> ListLabel;

        public RacingTrainingLoadingScene(Dictionary<string, string> DicSceneValueByField)
        {
            ListPicture = new List<RacingTrainingLoadingPicture>();
            int PictureCount = int.Parse(DicSceneValueByField["PictureCount"], CultureInfo.InvariantCulture);
            for (int P = 0; P < PictureCount; ++P)
            {
                ListPicture.Add(new RacingTrainingLoadingPicture(DicSceneValueByField, P));
            }

            ListLabel = new List<RacingTrainingLoadingLabel>();
            int LabelCount = int.Parse(DicSceneValueByField["LabelCount"], CultureInfo.InvariantCulture);
            for (int L = 0; L < LabelCount; ++L)
            {
                ListLabel.Add(new RacingTrainingLoadingLabel(DicSceneValueByField, L));
            }
        }
    }
}
