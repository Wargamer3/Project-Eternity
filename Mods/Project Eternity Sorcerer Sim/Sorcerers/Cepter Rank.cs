using System;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// How well known a sorcerer is among the Cepters. It only grows, with the opponents they beat.
    /// </summary>
    public static class CepterRank
    {
        public enum Ranks { Novice, Apprentice, Adept, Expert, Master }

        // Beating an opponent again counts more each time, because they come back with a better book, up to this many points.
        private const int MostDuelPoints = 3;
        // For the first victory on a board that has its own champion.
        public const int ChampionPoints = 2;

        private static readonly int[] ArrayNeededPoints = new int[] { 0, 2, 5, 9, 14 };

        public static Ranks GetRank(int RankPoints)
        {
            Ranks ReachedRank = Ranks.Novice;
            foreach (Ranks PossibleRank in Enum.GetValues<Ranks>())
            {
                if (RankPoints >= GetNeededPoints(PossibleRank))
                {
                    ReachedRank = PossibleRank;
                }
            }

            return ReachedRank;
        }

        public static int GetNeededPoints(Ranks Rank)
        {
            return ArrayNeededPoints[Convert.ToInt32(Rank)];
        }

        // DefeatCount: how many times the opponent had already lost to the sorcerer.
        public static int GetDuelPoints(int DefeatCount)
        {
            return Math.Min(DefeatCount + 1, MostDuelPoints);
        }
    }
}
