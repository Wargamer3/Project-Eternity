using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A story screen of the career, one of the original's FI_UI_StoryScreens scenes: its title, the picture its header shows and the icon beside its
    /// text, both in the menus folder, whether the icon is drawn in the rounded box (the StyledBox's Box_Mat) or as it is, its paragraphs, and its
    /// objective and reward lines, each empty when the screen has none, and whether closing it plays the credits, as the world champion's story,
    /// StoryScreen_14, ends the career with them.
    /// </summary>
    public class RacingCareerStory
    {
        public readonly string Key;
        public readonly string Title;
        public readonly string PictureName;
        public readonly string IconName;
        public readonly bool IsIconInBox;
        public readonly bool OpensCredits;
        public readonly List<string> ListBody;
        public readonly string Objective;
        public readonly string Reward;

        public RacingCareerStory(string Key, Dictionary<string, string> DicStoryValueByField)
        {
            this.Key = Key;
            Title = DicStoryValueByField["Title"];
            PictureName = DicStoryValueByField["Picture"];
            IconName = DicStoryValueByField["Icon"];
            IsIconInBox = DicStoryValueByField["IconInBox"] == "1";
            OpensCredits = DicStoryValueByField.ContainsKey("OpensCredits") && DicStoryValueByField["OpensCredits"] == "1";
            ListBody = new List<string>();
            for (int B = 0; DicStoryValueByField.ContainsKey("Body" + B); ++B)
            {
                ListBody.Add(DicStoryValueByField["Body" + B]);
            }

            Objective = string.Empty;
            if (DicStoryValueByField.ContainsKey("Objective"))
            {
                Objective = DicStoryValueByField["Objective"];
            }

            Reward = string.Empty;
            if (DicStoryValueByField.ContainsKey("Reward"))
            {
                Reward = DicStoryValueByField["Reward"];
            }
        }
    }
}
