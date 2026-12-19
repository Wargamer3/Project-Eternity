namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A reward of a series, one of the original's FICupProfile prizes (FirstPrize, SecondPrize, ThirdPrize, CombatPrize and FortyPointPrize):
    /// what the player earns for it and what it opens.
    /// </summary>
    public class RacingCareerPrize
    {
        public enum Awards { FirstPlace, SecondPlace, ThirdPlace, CombatChampion, FortyPoints }

        public readonly Awards Award;
        public readonly RacingCareerUnlock Unlock;

        public RacingCareerPrize(Awards Award, RacingCareerUnlock Unlock)
        {
            this.Award = Award;
            this.Unlock = Unlock;
        }
    }
}
