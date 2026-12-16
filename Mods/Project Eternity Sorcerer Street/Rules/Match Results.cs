using System;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Ends a match won by a team: every player receives EXP and money, every human player receives cards for their rank and is saved, then the results screen replaces the board.</summary>
    public static class MatchResults
    {
        public static void GiveGainsAndShowResults(SorcererStreetMap Owner, Player Winner)
        {
            Owner.UpdatePlayersRank();
            CardRewardPool RewardPool = new CardRewardPool();

            List<LobbyVictoryScreen.PlayerGains> ListGains = new List<LobbyVictoryScreen.PlayerGains>();
            foreach (Player RewardedPlayer in Owner.ListAllPlayer)
            {
                LobbyVictoryScreen.PlayerGains NewGains = new LobbyVictoryScreen.PlayerGains();
                ListGains.Add(NewGains);
                if (RewardedPlayer.TeamIndex < 0 || RewardedPlayer.TeamIndex >= 10)
                {
                    continue;
                }

                foreach (Player OtherPlayer in Owner.ListAllPlayer)
                {
                    if (OtherPlayer.TeamIndex < 0)
                    {
                        continue;
                    }

                    if (RewardedPlayer.TeamIndex == Winner.TeamIndex && OtherPlayer.TeamIndex == RewardedPlayer.TeamIndex)
                    {
                        NewGains.EXP += GetVictoryEXP(RewardedPlayer, OtherPlayer);
                    }
                    else if (RewardedPlayer.TeamIndex != Winner.TeamIndex && OtherPlayer.TeamIndex == Winner.TeamIndex)
                    {
                        NewGains.EXP += GetDefeatEXP(RewardedPlayer, OtherPlayer);
                    }
                }

                if (RewardedPlayer.TeamIndex == Winner.TeamIndex)
                {
                    NewGains.Money = GetVictoryMoney(RewardedPlayer);
                }
                else
                {
                    NewGains.Money = GetDefeatMoney(RewardedPlayer);
                }

                RewardedPlayer.EXP += NewGains.EXP;
                RewardedPlayer.Records.CurrentMoney += NewGains.Money;

                if (RewardedPlayer.IsPlayerControlled)
                {
                    //Every human player receives cards for their rank.
                    MatchCardReward PlayerCardReward = new MatchCardReward(RewardedPlayer.Inventory, Owner.CardReward, RewardPool, Owner.DicTeam[RewardedPlayer.TeamIndex].Rank);
                    PlayerCardReward.GiveCards();
                    NewGains.ListCard.AddRange(PlayerCardReward.ListGivenCard);
                    NewGains.ListNewCard.AddRange(PlayerCardReward.ListNewCard);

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

            Owner.PushScreen(new LobbyVictoryScreen(Owner, ListGains, Winner.Name));
            Owner.RemoveScreen(Owner);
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
