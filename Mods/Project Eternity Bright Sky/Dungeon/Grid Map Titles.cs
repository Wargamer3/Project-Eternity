using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The titles of the maps by their numbers (map1.cfg, GetMapTitle).
    /// </summary>
    public class GridMapTitles
    {
        private const int TitleArgument = 1;

        private readonly List<string> ListTitle;

        public GridMapTitles(List<string> ListLoadError)
        {
            ListTitle = new List<string>();
            string FilePath = BrightSky2Content.DataPath + BrightSky2Content.MapTitlesPath;
            if (!File.Exists(FilePath))
            {
                ListLoadError.Add("Missing " + FilePath);
                return;
            }

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(LatinText.Encoding.GetString(File.ReadAllBytes(FilePath))))
            {
                if (ActiveStatement.Tag == "MAP_NAME")
                {
                    ListTitle.Add(ActiveStatement.GetText(TitleArgument));
                }
            }
        }

        public string GetTitle(int MapNumber)
        {
            if (MapNumber < 0 || MapNumber >= ListTitle.Count)
            {
                return string.Empty;
            }

            return ListTitle[MapNumber];
        }
    }
}
