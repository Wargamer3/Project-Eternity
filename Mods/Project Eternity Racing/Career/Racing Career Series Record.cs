namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The player's best results in a finished series, as the original's profile keeps them for 06_CupSelect (CupRank, CupPoints, CupCP and
    /// CupCPComplete): the best final rank, from 1, the most series points, the most combat points, and whether the player was ever the series'
    /// combat champion.
    /// </summary>
    public class RacingCareerSeriesRecord
    {
        public int BestRank;
        public int BestPoints;
        public int BestCombatPoints;
        public bool WasCombatChampion;

        public RacingCareerSeriesRecord(int BestRank, int BestPoints, int BestCombatPoints, bool WasCombatChampion)
        {
            this.BestRank = BestRank;
            this.BestPoints = BestPoints;
            this.BestCombatPoints = BestCombatPoints;
            this.WasCombatChampion = WasCombatChampion;
        }
    }
}
