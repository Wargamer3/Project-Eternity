using System;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class MatchResults
    {
        private const int HighestRecordedMatchCount = 99999;

        public static void GiveGainsAndShowResults(SorcererStreetMap Owner, Player Winner, List<BookCovers.Cover> ListAcquiredBookCover)
        {
            DateTime MatchEndTime = DateTime.Now;
            Owner.RecordRoundTotalMagic();
            Owner.UpdatePlayersRank();
            CardRewardPool RewardPool = new CardRewardPool(Owner.CardSeries);

            List<ActionPanelCardPrizePhase> ListCardPrizePanel = new List<ActionPanelCardPrizePhase>();
            List<ActionPanelRaisedCreatureGrowthPhase> ListCreatureGrowthPanel = new List<ActionPanelRaisedCreatureGrowthPhase>();
            foreach (Player RewardedPlayer in Owner.ListAllPlayer)
            {
                if (RewardedPlayer.TeamIndex < 0 || RewardedPlayer.TeamIndex >= 10)
                {
                    continue;
                }

                int GainedEXP = 0;
                foreach (Player OtherPlayer in Owner.ListAllPlayer)
                {
                    if (OtherPlayer.TeamIndex < 0)
                    {
                        continue;
                    }

                    if (RewardedPlayer.TeamIndex == Winner.TeamIndex && OtherPlayer.TeamIndex == RewardedPlayer.TeamIndex)
                    {
                        GainedEXP += GetVictoryEXP(RewardedPlayer, OtherPlayer);
                    }
                    else if (RewardedPlayer.TeamIndex != Winner.TeamIndex && OtherPlayer.TeamIndex == Winner.TeamIndex)
                    {
                        GainedEXP += GetDefeatEXP(RewardedPlayer, OtherPlayer);
                    }
                }

                RewardedPlayer.EXP += GainedEXP;
                if (RewardedPlayer.TeamIndex == Winner.TeamIndex)
                {
                    RewardedPlayer.Records.CurrentMoney += GetVictoryMoney(RewardedPlayer);
                }
                else
                {
                    RewardedPlayer.Records.CurrentMoney += GetDefeatMoney(RewardedPlayer);
                }

                if (RewardedPlayer.IsPlayerControlled)
                {
                    RewardedPlayer.Records.AddMatchResult(Owner.BattleMapPath, RewardedPlayer.TeamIndex == Winner.TeamIndex);
                    CardBook PlayedBook = RewardedPlayer.Inventory.ActiveBook;
                    PlayedBook.GamesPlayed = Math.Min(PlayedBook.GamesPlayed + 1, HighestRecordedMatchCount);
                    if (RewardedPlayer.TeamIndex == Winner.TeamIndex)
                    {
                        PlayedBook.Wins = Math.Min(PlayedBook.Wins + 1, HighestRecordedMatchCount);
                    }

                    List<RaisedCreature> ListOlderCreature = GrowRaisedCreatures(RewardedPlayer.Inventory);
                    if (ListOlderCreature.Count > 0)
                    {
                        ListCreatureGrowthPanel.Add(new ActionPanelRaisedCreatureGrowthPhase(Owner, RewardedPlayer, ListOlderCreature));
                    }

                    MatchCardReward PlayerCardReward = new MatchCardReward(RewardedPlayer.Inventory, Owner.CardReward, RewardPool, Owner.DicTeam[RewardedPlayer.TeamIndex].Rank);
                    PlayerCardReward.GiveCards();
                    if (PlayerCardReward.ListGivenCard.Count > 0)
                    {
                        ListCardPrizePanel.Add(new ActionPanelCardPrizePhase(Owner, RewardedPlayer, PlayerCardReward.ListGivenCard, PlayerCardReward.ListNewCard));
                    }

                    if (Owner.IsServer)
                    {
                        Owner.OnlineServer.Database.SavePlayerInventory(RewardedPlayer.ConnectionID, RewardedPlayer);
                    }
                    else
                    {
                        RewardedPlayer.SaveLocally();
                    }
                }
            }

            Owner.ListActionMenuChoice.Add(new ActionPanelMatchEndPhase(Owner, Winner));
            for (int P = ListCreatureGrowthPanel.Count - 1; P >= 0; --P)
            {
                Owner.ListActionMenuChoice.Add(ListCreatureGrowthPanel[P]);
            }

            for (int C = ListAcquiredBookCover.Count - 1; C >= 0; --C)
            {
                Owner.ListActionMenuChoice.Add(new ActionPanelBookCoverAcquisitionPhase(Owner, ListAcquiredBookCover[C]));
            }

            for (int P = ListCardPrizePanel.Count - 1; P >= 0; --P)
            {
                Owner.ListActionMenuChoice.Add(ListCardPrizePanel[P]);
            }

            Owner.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelMatchAnalysisPhase(Owner, Winner, MatchEndTime));
        }

        /// <summary>
        /// The raised creatures of the book that was played become one year older, up to the highest age.
        /// </summary>
        private static List<RaisedCreature> GrowRaisedCreatures(SorcererStreetInventory RewardedInventory)
        {
            List<RaisedCreature> ListOlderCreature = new List<RaisedCreature>();
            foreach (CardInfo PlayedCard in RewardedInventory.ActiveBook.ListCard)
            {
                RaisedCreature PlayedCreature = PlayedCard.Card.RaisedCreature;
                if (PlayedCreature != null && PlayedCreature.CanGrowOlder())
                {
                    PlayedCreature.GrowOlder();
                    ListOlderCreature.Add(PlayedCreature);
                }
            }

            return ListOlderCreature;
        }

        public static void EndResults(SorcererStreetMap Owner, Player Winner)
        {
            switch (Owner.GameRule.Name)
            {
                case CampaignGameInfo.ModeName:
                case ArcadeGameInfo.ModeName:
                    CampaignGameRule.PlayClosingScenes(Owner, Winner);
                    break;

                default:
                    Owner.LeaveMatch();
                    break;
            }
        }

        private static int GetVictoryEXP(Player RewardedPlayer, Player OtherPlayer)
        {
            return (int)Math.Ceiling(RewardedPlayer.Level / 10d) * 10 + (RewardedPlayer.Level - OtherPlayer.Level);
        }

        private static int GetDefeatEXP(Player RewardedPlayer, Player OtherPlayer)
        {
            if (OtherPlayer.Level > RewardedPlayer.Level)
            {
                return (int)Math.Ceiling(RewardedPlayer.Level / 10d) * 3 + (int)Math.Ceiling((RewardedPlayer.Level - OtherPlayer.Level + 1) / 10d);
            }
            else
            {
                return Math.Max(0, (int)Math.Ceiling(RewardedPlayer.Level / 10d) * 3 - RewardedPlayer.Level - OtherPlayer.Level + 1);
            }
        }

        private static uint GetVictoryMoney(Player RewardedPlayer)
        {
            return 100u + (uint)(RewardedPlayer.Level - 1) * 10u;
        }

        private static uint GetDefeatMoney(Player RewardedPlayer)
        {
            return 50u + (uint)RewardedPlayer.Level * 5u;
        }
    }
}
