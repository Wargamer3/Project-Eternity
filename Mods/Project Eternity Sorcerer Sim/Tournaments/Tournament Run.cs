using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.LifeSimScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// A sorcerer going through a tournament. Losing or leaving a match ends it for them.
    /// </summary>
    public sealed class TournamentRun : MatchRun
    {
        public enum Obstacles { None, Rank, Hours, Book, Money }

        private const int RoundRankPoints = 1;
        private const int TitleRankPoints = 2;

        private readonly NavMapGameManager MapManager;
        private readonly PlayerOverseer Fighter;
        public readonly Sorcerer FightingSorcerer;
        public readonly Tournament PlayedTournament;
        public readonly TournamentRecord Record;

        public TournamentRun(NavMapGameManager MapManager, PlayerOverseer Fighter, Sorcerer FightingSorcerer, Tournament PlayedTournament)
        {
            this.MapManager = MapManager;
            this.Fighter = Fighter;
            this.FightingSorcerer = FightingSorcerer;
            this.PlayedTournament = PlayedTournament;
            Record = FightingSorcerer.GetTournamentRecord(PlayedTournament);
        }

        // What stops them from playing the next match.
        public Obstacles GetObstacle()
        {
            if (FightingSorcerer.GetBookCardCount() != CardBook.PlayableCardCount)
            {
                return Obstacles.Book;
            }

            if (Record.IsEntered)
            {
                return Obstacles.None;
            }

            if (FightingSorcerer.GetRank() < PlayedTournament.NeededRank)
            {
                return Obstacles.Rank;
            }

            if (GetWaitingHours() > 0)
            {
                return Obstacles.Hours;
            }

            if (FightingSorcerer.Money < PlayedTournament.Fee)
            {
                return Obstacles.Money;
            }

            return Obstacles.None;
        }

        // 0 when a tournament can start.
        public int GetWaitingHours()
        {
            return Convert.ToInt32(Math.Ceiling(Math.Max(0d, Record.NextPlayedHours - FightingSorcerer.PlayedHours)));
        }

        public TournamentRound GetNextRound()
        {
            return PlayedTournament.ListRound[Record.WonRoundCount];
        }

        // The world is on top again before the panel opens the board.
        public void StartNextRound()
        {
            if (!Record.IsEntered)
            {
                FightingSorcerer.PayMoney(PlayedTournament.Fee);
                Record.IsEntered = true;
            }

            FightingSorcerer.Save();
            TournamentRound NextRound = GetNextRound();
            MatchSetup Setup = new MatchSetup(NextRound.BoardPath, NextRound.GetBookPath(Record.TitleCount));
            Fighter.ActionHolder.AddToPanelListAndSelect(new ActionPanelPlayMatch(Fighter, MapManager, Fighter.ActionHolder, FightingSorcerer, Setup, this));
        }

        public override void Win()
        {
            Record.WonRoundCount++;
            FightingSorcerer.GainRankPoints(RoundRankPoints);
            if (Record.WonRoundCount < PlayedTournament.ListRound.Count)
            {
                MapManager.PushScreen(new TournamentScreen(this, Fighter));
                return;
            }

            Record.EndTournament(FightingSorcerer.PlayedHours + PlayedTournament.ReturnHours);
            Record.TitleCount++;
            FightingSorcerer.GainRankPoints(TitleRankPoints);
            FightingSorcerer.EarnMoney(PlayedTournament.PrizeMoney);
            FightingSorcerer.Body.Logs.AddLog("You win the " + PlayedTournament.Name + "!");
            string Title = "You win the " + PlayedTournament.Name + " and " + PlayedTournament.PrizeMoney + " cr";
            MapManager.PushScreen(new WonCardScreen(Title, "the prizes of the tournament", GetPrizeCards(), FightingSorcerer, Fighter));
        }

        public override void Lose()
        {
            Record.EndTournament(FightingSorcerer.PlayedHours + PlayedTournament.ReturnHours);
            FightingSorcerer.Save();
            FightingSorcerer.Body.Logs.AddLog("You are out of the " + PlayedTournament.Name + ". The next one starts in " + PlayedTournament.ReturnHours + " hours.");
        }

        public override void Leave()
        {
            Lose();
        }

        private List<Card> GetPrizeCards()
        {
            List<Card> ListPrizeCard = new List<Card>();
            foreach (string PrizeCardPath in PlayedTournament.ListPrizeCardPath)
            {
                ListPrizeCard.Add(Card.LoadCard(PrizeCardPath, null, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget));
            }

            return ListPrizeCard;
        }
    }
}
