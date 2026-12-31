namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A line of the quests' notebook: who asked, and for what.
    /// </summary>
    public class VillagerQuestEntry
    {
        public readonly string VillagerName;
        public readonly string Text;

        public VillagerQuestEntry(string VillagerName, string Text)
        {
            this.VillagerName = VillagerName;
            this.Text = Text;
        }
    }
}
