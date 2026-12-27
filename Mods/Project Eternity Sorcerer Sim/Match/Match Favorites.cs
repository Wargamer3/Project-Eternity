using System.Collections.Generic;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The favorite creatures a sorcerer played in one match. A creature that fell is gone from the board, so they are noted as the turns end.
    /// </summary>
    public sealed class MatchFavorites
    {
        private readonly Sorcerer MatchSorcerer;
        private readonly List<FavoriteCreature> ListPlayedFavorite;

        public MatchFavorites(Sorcerer MatchSorcerer)
        {
            this.MatchSorcerer = MatchSorcerer;
            ListPlayedFavorite = new List<FavoriteCreature>();
        }

        public void RememberPlayed(SorcererStreetMap Board)
        {
            foreach (FavoriteCreature BookFavorite in MatchSorcerer.GetBookFavorites())
            {
                if (!ListPlayedFavorite.Contains(BookFavorite) && (IsStanding(BookFavorite, Board.ListSummonedCreature) || IsInvading(BookFavorite, Board.GlobalSorcererStreetBattleContext)))
                {
                    ListPlayedFavorite.Add(BookFavorite);
                }
            }
        }

        // Once the match is over.
        public List<FavoriteGain> GetGains(SorcererStreetMap Board, SorcererMatchPlayer MatchPlayer)
        {
            RememberPlayed(Board);
            bool IsVictory = Board.GetMatchWinner().TeamIndex == MatchPlayer.TeamIndex;
            List<FavoriteGain> ListGain = new List<FavoriteGain>(ListPlayedFavorite.Count);
            foreach (FavoriteCreature PlayedFavorite in ListPlayedFavorite)
            {
                ListGain.Add(new FavoriteGain(PlayedFavorite, IsStanding(PlayedFavorite, MatchPlayer.ListSummonedCreature), IsVictory));
            }

            return ListGain;
        }

        private static bool IsStanding(FavoriteCreature BookFavorite, List<TerrainSorcererStreet> ListTerritory)
        {
            foreach (TerrainSorcererStreet OccupiedTerritory in ListTerritory)
            {
                if (IsCardOf(BookFavorite, OccupiedTerritory.DefendingCreature))
                {
                    return true;
                }
            }

            return false;
        }

        // The battle of a turn is still known when the turn ends. An invader that lost never held a land.
        private static bool IsInvading(FavoriteCreature BookFavorite, SorcererStreetBattleContext Battle)
        {
            return Battle.InvaderCreature != null && IsCardOf(BookFavorite, Battle.InvaderCreature.Creature);
        }

        // There is only one favorite of each kind.
        private static bool IsCardOf(FavoriteCreature BookFavorite, CreatureCard BoardCreature)
        {
            return BoardCreature is FavoriteCreatureCard && BoardCreature.Path == BookFavorite.CardPath;
        }
    }
}
