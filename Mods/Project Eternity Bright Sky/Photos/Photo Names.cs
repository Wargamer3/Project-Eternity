namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The name a photo goes by (GetPhotoName): its idea's, else the person's, the monster's or the place's.
    /// </summary>
    public class PhotoNames
    {
        private readonly InventionTables Tables;
        private readonly DarkCloud2Townspeople Townspeople;
        private readonly GridMapTitles MapTitles;
        private readonly BrightSky2Screen Screen;

        public PhotoNames(InventionTables Tables, DarkCloud2Townspeople Townspeople, GridMapTitles MapTitles, BrightSky2Screen Screen)
        {
            this.Tables = Tables;
            this.Townspeople = Townspeople;
            this.MapTitles = MapTitles;
            this.Screen = Screen;
        }

        public string GetName(Photo NamedPhoto)
        {
            PhotoIdea Idea = Tables.GetIdea(NamedPhoto.Subject.IdeaNumber);
            if (Idea != null)
            {
                return Idea.Name;
            }

            string PersonName = Townspeople.GetName(NamedPhoto.Subject.PersonNumber);
            if (PersonName != string.Empty)
            {
                return PersonName;
            }

            if (NamedPhoto.Subject.MonsterNumber != Photo.NoSubject)
            {
                return Screen.GetFormName(NamedPhoto.Subject.MonsterNumber);
            }

            return MapTitles.GetTitle(NamedPhoto.MapNumber);
        }
    }
}
