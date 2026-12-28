using System;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.LifeSimScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// One match against a Cepter of the world, for a stake. The winner takes the money of the other, and a sorcerer who wins also takes a card of the book they beat.
    /// </summary>
    public sealed class Duel : MatchRun
    {
        private const int OfferedCardCount = 3;

        private readonly NavMapGameManager MapManager;
        private readonly PlayerOverseer Challenger;
        private readonly Sorcerer ChallengedSorcerer;
        public readonly MetCepter Opponent;
        public readonly MatchSetup Setup;

        public Duel(NavMapGameManager MapManager, PlayerOverseer Challenger, Sorcerer ChallengedSorcerer, MetCepter Opponent)
        {
            this.MapManager = MapManager;
            this.Challenger = Challenger;
            this.ChallengedSorcerer = ChallengedSorcerer;
            this.Opponent = Opponent;
            Setup = new MatchSetup(Opponent.Person.BoardPath, Opponent.Person.GetBookPath(Opponent.Record.DefeatCount));
        }

        // A sorcerer who has less than the stake plays for what they have.
        public uint GetRisk()
        {
            return Math.Min(Opponent.Person.Stake, ChallengedSorcerer.Money);
        }

        public bool CanPlay()
        {
            return ChallengedSorcerer.GetBookCardCount() == CardBook.PlayableCardCount;
        }

        // The world is on top again before the panel opens the board.
        public void Start()
        {
            Challenger.ActionHolder.AddToPanelListAndSelect(new ActionPanelPlayMatch(Challenger, MapManager, Challenger.ActionHolder, ChallengedSorcerer, Setup, this));
        }

        public void Refuse()
        {
            if (Opponent.Walker != null)
            {
                Opponent.Walker.EndTalk();
            }
        }

        public override void Win()
        {
            List<Card> ListOfferedCard = GetOfferedCards();
            ChallengedSorcerer.GainRankPoints(CepterRank.GetDuelPoints(Opponent.Record.DefeatCount));
            Opponent.Record.DefeatCount++;
            Opponent.Record.AwayHours = Opponent.Person.ReturnHours;
            ChallengedSorcerer.EarnMoney(Opponent.Person.Stake);
            if (Opponent.Walker != null)
            {
                Opponent.Walker.Say(Opponent.Person.BeatenWords);
                Opponent.Walker.Leave();
            }

            string Title = "You beat " + Opponent.Person.Name + " and win " + Opponent.Person.Stake + " cr";
            MapManager.PushScreen(new WonCardScreen(Title, "the book of " + Opponent.Person.Name, ListOfferedCard, ChallengedSorcerer, Challenger));
            Opponent.Run.WinDuel();
        }

        public override void Lose()
        {
            PayStake(Opponent.Person.WinnerWords);
            Opponent.Run.LoseDuel();
        }

        public override void Leave()
        {
            PayStake(Opponent.Person.ForfeitWords);
            Opponent.Run.LeaveDuel();
        }

        private void PayStake(string Words)
        {
            ChallengedSorcerer.PayMoney(GetRisk());
            if (Opponent.Walker != null)
            {
                Opponent.Walker.Say(Words);
                Opponent.Walker.EndTalk();
            }
        }

        // Different cards of the book that was just beaten.
        private List<Card> GetOfferedCards()
        {
            List<Card> ListBookCard = new List<Card>();
            foreach (CardInfo BookCard in OpponentBook.Load(Setup.OpponentPath).ListCard)
            {
                ListBookCard.Add(BookCard.Card);
            }

            List<Card> ListOfferedCard = new List<Card>(OfferedCardCount);
            while (ListOfferedCard.Count < OfferedCardCount && ListBookCard.Count > 0)
            {
                int CardIndex = RandomHelper.Next(ListBookCard.Count);
                ListOfferedCard.Add(ListBookCard[CardIndex]);
                ListBookCard.RemoveAt(CardIndex);
            }

            return ListOfferedCard;
        }
    }
}
