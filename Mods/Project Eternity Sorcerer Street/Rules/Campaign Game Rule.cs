using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CampaignGameInfo : GameModeInfo
    {
        public const string ModeName = "Campaign";
        public const string ModeDescription = "Story chapters. The opponents and the scenes come from the chapter.";

        public CampaignGameInfo(bool IsUnlocked, Texture2D sprPreview)
            : base(ModeName, ModeDescription, CategoryPVE, IsUnlocked, sprPreview)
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
                return new CampaignGameRule(ModeName, null);
            }
            else
            {
                return new CampaignGameRule(ModeName, (SorcererStreetMap)Map);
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

    class CampaignGameRule : IGameRule
    {
        private readonly string ModeName;
        private readonly SorcererStreetMap Owner;

        public string Name
        {
            get
            {
                return ModeName;
            }
        }

        public CampaignGameRule(string ModeName, SorcererStreetMap Owner)
        {
            this.ModeName = ModeName;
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

        public static void OpenMatchOverPhase(SorcererStreetMap Owner, Player Winner)
        {
            Owner.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelMatchOverPhase(Owner, Winner));
        }

        public static void ShowMatchOutcome(SorcererStreetMap Owner, Player Winner)
        {
            Player StoryPlayer = Owner.GetStoryPlayer();
            List<BookCovers.Cover> ListPreviouslyUnlockedCover = BookCoverUnlocks.GetUnlockedBookCovers(StoryPlayer);
            if (HasHumanPlayer(Owner.DicTeam[Winner.TeamIndex]))
            {
                RecordCompletedChapter(Owner);
            }

            List<BookCovers.Cover> ListAcquiredBookCover = new List<BookCovers.Cover>();
            foreach (BookCovers.Cover UnlockedCover in BookCoverUnlocks.GetUnlockedBookCovers(StoryPlayer))
            {
                if (!ListPreviouslyUnlockedCover.Contains(UnlockedCover))
                {
                    ListAcquiredBookCover.Add(UnlockedCover);
                }
            }

            MatchResults.GiveGainsAndShowResults(Owner, Winner, ListAcquiredBookCover);
        }

        public static void PlayClosingScenes(SorcererStreetMap Owner, Player Winner)
        {
            if (HasHumanPlayer(Owner.DicTeam[Winner.TeamIndex]))
            {
                Owner.UpdateMapEvent(BattleMap.EventTypeGameOver, 0);
            }

            if (!Owner.IsClosingCinematicPlaying())
            {
                Owner.LeaveMatch();
            }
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
            foreach (Player StoryPlayer in Owner.ListAllPlayer)
            {
                if (StoryPlayer.IsPlayerControlled && !StoryPlayer.Records.DicCampaignLevelInformation.ContainsKey(Owner.BattleMapPath))
                {
                    StoryPlayer.Records.DicCampaignLevelInformation.Add(Owner.BattleMapPath, new CampaignRecord(Owner.BattleMapPath, 0));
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

        public void OnManualVictory(int EXP, uint Money)
        {
            Owner.FinishMatch(Owner.GetStoryPlayer());
        }

        public void OnManualDefeat(int EXP, uint Money)
        {
            Owner.FinishMatch(GetStoryOpponent());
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
            for (int P = 0; P < Room.ListRoomPlayer.Count; ++P)
            {
                if (Room.ListRoomPlayer[P] != null && Room.ListRoomPlayer[P].OnlinePlayerType == OnlinePlayerBase.PlayerTypeBot)
                {
                    Room.ListRoomPlayer[P] = null;
                }
            }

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
