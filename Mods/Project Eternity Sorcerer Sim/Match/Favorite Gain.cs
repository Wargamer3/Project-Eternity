namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// What a favorite creature gets from one match it was played in.
    /// </summary>
    public sealed class FavoriteGain
    {
        public const int PlayedPoints = 1;
        public const int StandingPoints = 1;
        public const int VictoryPoints = 1;

        public readonly FavoriteCreature PlayedFavorite;
        // It still held a land for its sorcerer when the match ended.
        public readonly bool IsStanding;
        public readonly bool IsVictory;

        public FavoriteGain(FavoriteCreature PlayedFavorite, bool IsStanding, bool IsVictory)
        {
            this.PlayedFavorite = PlayedFavorite;
            this.IsStanding = IsStanding;
            this.IsVictory = IsVictory;
        }

        public int GetPoints()
        {
            int Points = PlayedPoints;
            if (IsStanding)
            {
                Points += StandingPoints;
            }

            if (IsVictory)
            {
                Points += VictoryPoints;
            }

            return Points;
        }

        public void Give()
        {
            PlayedFavorite.Age++;
            PlayedFavorite.EarnedPoints += GetPoints();
        }
    }
}
