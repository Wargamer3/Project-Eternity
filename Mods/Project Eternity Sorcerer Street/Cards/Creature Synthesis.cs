using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A creature with Synthesis changes when the right kind of card is discarded to pay for it.
    /// </summary>
    public static class CreatureSynthesis
    {
        public const string RequirementName = "Sorcerer Street On Discard";

        public static bool IsTriggered(SorcererStreetMap Map, Player Summoner, CreatureCard HandCreature, List<Card> ListDiscardedCard)
        {
            if (!HandCreature.HasSynthesis())
            {
                return false;
            }

            SetDiscardContext(Map, Summoner, HandCreature, ListDiscardedCard);
            return HandCreature.GetAvailableActivation(RequirementName).Count > 0;
        }

        /// <summary>
        /// The cards of the choice that trigger the Synthesis when they are discarded with the ones already chosen.
        /// </summary>
        public static List<Card> GetTriggeringCards(SorcererStreetMap Map, Player Summoner, CreatureCard HandCreature, List<Card> ListDiscardedCard, List<Card> ListCardChoice)
        {
            List<Card> ListTriggeringCard = new List<Card>();
            foreach (Card CardChoice in ListCardChoice)
            {
                List<Card> ListPossibleDiscard = new List<Card>(ListDiscardedCard);
                ListPossibleDiscard.Add(CardChoice);
                if (IsTriggered(Map, Summoner, HandCreature, ListPossibleDiscard))
                {
                    ListTriggeringCard.Add(CardChoice);
                }
            }

            return ListTriggeringCard;
        }

        /// <summary>
        /// The creature that goes to the board or to battle, the card of the hand itself when its Synthesis is not triggered.
        /// </summary>
        public static CreatureCard GetSummonedCreature(SorcererStreetMap Map, Player Summoner, CreatureCard HandCreature, List<Card> ListDiscardedCard)
        {
            if (!IsTriggered(Map, Summoner, HandCreature, ListDiscardedCard))
            {
                return HandCreature;
            }

            CreatureCard SynthesizedCreature = HandCreature.CopyForHand(Map.SorcererStreetParams);
            SetDiscardContext(Map, Summoner, SynthesizedCreature, ListDiscardedCard);
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            Context.SkillActivation.ActivateSkill(SynthesizedCreature.GetAvailableActivation(RequirementName));
            return Context.SelfCreature.Creature;
        }

        private static void SetDiscardContext(SorcererStreetMap Map, Player Summoner, CreatureCard PaidCreature, List<Card> ListDiscardedCard)
        {
            SpellActivationContext DiscardContext = new SpellActivationContext(Summoner);
            DiscardContext.CastingCard = PaidCreature;
            DiscardContext.ListDiscardedCard = ListDiscardedCard;
            int SummonerIndex = Map.ListPlayer.IndexOf(Summoner);
            Map.GlobalSorcererStreetBattleContext.SetMapEffectTarget(Map, PaidCreature, SummonerIndex, null, PaidCreature, SummonerIndex);
            Map.GlobalSorcererStreetBattleContext.SpellContext = DiscardContext;
            Map.GlobalPlayerContext.SetPlayer(SummonerIndex, Summoner);
        }
    }
}
