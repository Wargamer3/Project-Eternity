using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The training, read from the content's training file: the training menu's title, its series in the menu's order, the original's
    /// 00_Training_Select with the cups Training1 to Training3, and the tutorials their events play, FITutorialProfile.
    /// The Training header names each series' section, numbered from 0 until a number is missing; a series names its events' sections,
    /// an event its tutorial's, and a tutorial its actions' and its loading scene's, Loading followed by the scene's name.
    /// </summary>
    public class RacingTrainingCatalog
    {
        private const string TrainingIniPath = "Content/Racing/Racing Training.ini";
        private const string LoadingScenePrefix = "Loading ";

        public readonly string Title;
        public readonly List<RacingTrainingSeries> ListSeries;
        public readonly Dictionary<string, RacingTutorial> DicTutorialByKey;
        public readonly Dictionary<string, RacingTrainingLoadingScene> DicLoadingSceneByKey;

        public RacingTrainingCatalog()
        {
            IniFile TrainingIni = IniFile.ReadFromFile(TrainingIniPath);
            Dictionary<string, string> DicTrainingValueByField = TrainingIni.ReadHeader("Training");
            Title = DicTrainingValueByField["Title"];

            ListSeries = new List<RacingTrainingSeries>();
            DicTutorialByKey = new Dictionary<string, RacingTutorial>();
            DicLoadingSceneByKey = new Dictionary<string, RacingTrainingLoadingScene>();
            for (int S = 0; DicTrainingValueByField.ContainsKey("Series" + S); ++S)
            {
                RacingTrainingSeries NewSeries = new RacingTrainingSeries(DicTrainingValueByField["Series" + S], TrainingIni);
                ListSeries.Add(NewSeries);
                foreach (RacingCareerEvent SeriesEvent in NewSeries.ListEvent)
                {
                    AddTutorial(SeriesEvent.TutorialKey, TrainingIni);
                }
            }
        }

        private void AddTutorial(string TutorialKey, IniFile TrainingIni)
        {
            if (DicTutorialByKey.ContainsKey(TutorialKey))
            {
                return;
            }

            RacingTutorial NewTutorial = new RacingTutorial(TutorialKey, TrainingIni);
            DicTutorialByKey.Add(TutorialKey, NewTutorial);
            if (!DicLoadingSceneByKey.ContainsKey(NewTutorial.LoadingSceneKey))
            {
                DicLoadingSceneByKey.Add(NewTutorial.LoadingSceneKey, new RacingTrainingLoadingScene(TrainingIni.ReadHeader(LoadingScenePrefix + NewTutorial.LoadingSceneKey)));
            }
        }
    }
}
