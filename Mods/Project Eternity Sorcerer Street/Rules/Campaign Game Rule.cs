using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A story chapter. The chapter is a map in Maps/Multiplayer/Campaign: its map scripts add the opponents (Add Player) and play the scenes.
    /// The lobby only lists the chapters the player owns as missions, which the unlock system gives.
    /// </summary>
    public class CampaignGameInfo : GameModeInfo
    {
        public const string ModeName = "Campaign";

        public CampaignGameInfo(bool IsUnlocked, Texture2D sprPreview)
            : base(ModeName, "Story chapters. The opponents and the scenes come from the chapter.", CategoryPVE, IsUnlocked, sprPreview)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override void Load(BinaryReader BR)
        {
        }

        public override IGameRule GetRule(BattleMap Map)
        {
            if (Map == null)
            {
                return new CampaignGameRule(null);
            }
            else
            {
                return new CampaignGameRule((SorcererStreetMap)Map);
            }
        }

        public override void OnBotChanged(RoomInformations Room)
        {
            Room.MaxNumberOfBots = 0;
        }

        public override GameModeInfo Copy()
        {
            return new CampaignGameInfo(IsUnlocked, sprPreview);
        }
    }

    /// <summary>
    /// The human players start like in a deathmatch. The chapter's map scripts add the opponents when the game starts.
    /// A win by a team with a human player completes the chapter, which the "Campaign Progression" unlock condition reads.
    /// </summary>
    class CampaignGameRule : IGameRule
    {
        private readonly SorcererStreetMap Owner;

        public string Name => CampaignGameInfo.ModeName;

        public CampaignGameRule(SorcererStreetMap Owner)
        {
            this.Owner = Owner;
        }

        public void Init()
        {
            if (Owner.IsOfflineOrServer)
            {
                foreach (Player StartingPlayer in Owner.ListPlayer)
                {
                    if (StartingPlayer.Inventory == null)
                    {
                        continue;
                    }

                    MatchStartPlacement.PlacePlayer(Owner, StartingPlayer);
                }

                Owner.UpdatePlayersRank();
            }
        }

        /// <summary>A win by the human team completes the chapter and fires Game Over, where the chapter plays its closing scene. The results follow the scene.</summary>
        public static void FinishMatch(SorcererStreetMap Owner, Player Winner)
        {
            if (HasHumanPlayer(Owner.DicTeam[Winner.TeamIndex]))
            {
                RecordCompletedChapter(Owner);
                Owner.UpdateMapEvent(BattleMap.EventTypeGameOver, 0);
            }

            Owner.ShowMatchResults(Winner);
        }

        private static bool HasHumanPlayer(Team WinningTeam)
        {
            foreach (Player TeamPlayer in WinningTeam.ListPlayer)
            {
                if (TeamPlayer.IsPlayerControlled)
                {
                    return true;
                }
            }

            return false;
        }

        private static void RecordCompletedChapter(SorcererStreetMap Owner)
        {
            string FullMapPath = Owner.GetMapType() + "/" + Owner.BattleMapPath;
            foreach (Player StoryPlayer in Owner.ListAllPlayer)
            {
                if (StoryPlayer.IsPlayerControlled && !StoryPlayer.Records.DicCampaignLevelInformation.ContainsKey(FullMapPath))
                {
                    StoryPlayer.Records.DicCampaignLevelInformation.Add(FullMapPath, new CampaignRecord(Owner.BattleMapPath, 0));
                }
            }
        }

        public int GetRemainingResapwn(int PlayerIndex)
        {
            return 0;
        }

        public void OnTurnEnd(int ActivePlayerIndex)
        {
        }

        public void OnNewTurn(int ActivePlayerIndex)
        {
        }

        public void OnSquadDefeated(int AttackerSquadPlayerIndex, Squad AttackerSquad, int DefeatedSquadPlayerIndex, Squad DefeatedSquad)
        {
        }

        /// <summary>A chapter script ends the chapter with the story player's team as the winner. The gains come from the match, not from the script.</summary>
        public void OnManualVictory(int EXP, uint Money)
        {
            FinishMatch(Owner, Owner.GetStoryPlayer());
        }

        /// <summary>A chapter script ends the chapter with the first opponent of the story player as the winner.</summary>
        public void OnManualDefeat(int EXP, uint Money)
        {
            FinishMatch(Owner, GetStoryOpponent());
        }

        private Player GetStoryOpponent()
        {
            int StoryTeamIndex = Owner.GetStoryPlayer().TeamIndex;
            foreach (Player OpposingPlayer in Owner.ListPlayer)
            {
                if (OpposingPlayer.TeamIndex != StoryTeamIndex)
                {
                    return OpposingPlayer;
                }
            }

            return null;
        }

        public void Update(GameTime gameTime)
        {
            if (!Owner.IsEditor)
            {
                if (!Owner.ListPlayer[Owner.ActivePlayerIndex].IsOnline)
                {
                    Owner.ListActionMenuChoice.Last().Update(gameTime);
                }
                else
                {
                    Owner.ListActionMenuChoice.Last().UpdatePassive(gameTime);
                }
            }
        }

        public void BeginDraw(CustomSpriteBatch g)
        {
        }

        public void Draw(CustomSpriteBatch g)
        {
        }

        public List<GameRuleError> Validate(RoomInformations Room)
        {
            Room.ListRoomBot.Clear();

            while (Room.ListRoomPlayer.Count <= Room.MaxNumberOfPlayer)
            {
                Room.ListRoomPlayer.Add(null);
            }

            while (Room.ListRoomPlayer.Count > Room.MaxNumberOfPlayer)
            {
                Room.ListRoomPlayer.RemoveAt(Room.ListRoomPlayer.Count - 1);
            }

            return new List<GameRuleError>();
        }
    }
}
