namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How one statistic of a companion follows its master, such as a familiar's AC equal to its master's or its Stealth equal to its level plus 3.
    public sealed class MasterStatistic
    {
        public enum Sources { MasterValue, Level }

        public readonly Sources Source;
        public readonly int LevelBonus;
        public readonly bool UsesSpellcastingAttribute;

        public MasterStatistic(Sources Source, int LevelBonus, bool UsesSpellcastingAttribute)
        {
            this.Source = Source;
            this.LevelBonus = LevelBonus;
            this.UsesSpellcastingAttribute = UsesSpellcastingAttribute;
        }
    }
}
