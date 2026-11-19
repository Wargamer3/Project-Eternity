using System;
using System.ComponentModel;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetCardSpellTarget : SorcererStreetSpellTarget
    {
        public static string Name = "Sorcerer Street Card Spell";

        private CardChoices _Choice;
        private SpellActivationContext.CardLocations _Location;
        private CardFilters _Filter;
        private int _TopCards;
        public enum CardChoices { None, Card, Type }
        public enum CardFilters { All, Item, NonCreature, Spell, Creature }

        public SorcererStreetCardSpellTarget()
            : this(null)
        {
        }

        public SorcererStreetCardSpellTarget(SorcererStreetBattleParams Params)
            : base(Name, Params)
        {
        }


        protected SorcererStreetCardSpellTarget(string Name, SorcererStreetBattleParams Params)
            : base(Name, Params)
        {
        }


        protected override void Load(BinaryReader BR)
        {
            LoadPlayerScope(BR);
            LoadCardSettings(BR);
        }

        public void LoadCardSettings(BinaryReader BR)
        {
            Choice = (CardChoices)BR.ReadByte();
            Location = (SpellActivationContext.CardLocations)BR.ReadByte();
            Filter = (CardFilters)BR.ReadByte();
            TopCards = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)PlayerTarget);
            SaveCardSettings(BW);
        }

        public void SaveCardSettings(BinaryWriter BW)
        {
            BW.Write((byte)Choice);
            BW.Write((byte)Location);
            BW.Write((byte)Filter);
            BW.Write(TopCards);
        }

        public Card[] EligibleCards(Player Target, Card CastingCard)
        {
            if (Location == SpellActivationContext.CardLocations.Hand && Target.ListCardInHand.Contains(CastingCard) && CastingCard is SpellCard Spell
                && Target.ListCardInHand.Count - 2 < Spell.DiscardCost)
            {
                return Array.Empty<Card>();
            }

            List<Card> ListCardToUse = Target.ListCardInHand;
            int CardCount = ListCardToUse.Count;
            if (Location == SpellActivationContext.CardLocations.Book)
            {
                ListCardToUse = Target.ListRemainingCardInDeck;
                CardCount = ListCardToUse.Count;
                if (TopCards > 0)
                {
                    CardCount = Math.Min(CardCount, TopCards);
                }
            }

            List<Card> ListEligibleCard = new List<Card>();

            for (int C = 0; C < CardCount; C++)
            {
                Card CardToSelect = ListCardToUse[C];

                if (CardToSelect != CastingCard && (Filter == CardFilters.All || (Filter == CardFilters.Item && CardToSelect is ItemCard) || (Filter == CardFilters.NonCreature
                    && !(CardToSelect is CreatureCard)) || (Filter == CardFilters.Spell && CardToSelect is SpellCard) || (Filter == CardFilters.Creature && CardToSelect is CreatureCard)))
                {
                    ListEligibleCard.Add(CardToSelect);
                }
            }
            return ListEligibleCard.ToArray();
        }

        protected override bool CanTargetPlayer(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            return base.CanTargetPlayer(Spell) && (Choice == CardChoices.None || PlayerTarget != PlayerTargets.RandomEnemy && EligibleCards(SpellContext.Target, SpellContext.CastingCard).Length > 0);
        }

        public override List<SpellActivationContext> GetSpellTargets(ManualSkill Spell, out bool RandomPlayer)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            RandomPlayer = PlayerTarget == PlayerTargets.RandomEnemy;
            if (RandomPlayer && Choice != CardChoices.None)
            {
                return null;
            }

            List<SpellActivationContext> ListChoice = new List<SpellActivationContext>();
            foreach (Player Target in GetEligiblePlayers(Spell, SpellContext))
            {
                if (Choice == CardChoices.None)
                {
                    ListChoice.Add(new SpellActivationContext(SpellContext, Target, null, Location));
                }
                else if (Choice == CardChoices.Type)
                {
                    SpellActivationContext TargetSpellContext = new SpellActivationContext(SpellContext, Target, null, Location);
                    ListChoice.AddRange(GetCardTypeChoices(TargetSpellContext));
                }
                else
                {
                    foreach (Card ActiveCArd in EligibleCards(Target, SpellContext.CastingCard))
                    {
                        ListChoice.Add(new SpellActivationContext(SpellContext, Target, ActiveCArd, Location));
                    }
                }
            }
            return ListChoice;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            BeginTargetSelection(Spell, new SpellActivationContext(SpellContext, SpellContext.Target, null, Location));
        }

        public override void ChooseTarget(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            ChooseCard(Spell, SpellTargets, this);
        }

        public void ChooseCard(ManualSkill Spell, SpellActivationContext SpellTargets, SorcererStreetSpellTarget SpellTarget)
        {
            if (Choice == CardChoices.None || SpellTargets.SelectedCard != null || SpellTargets.SelectedCardType != null)
            {
                SpellTarget.ConfirmPlayerTarget(Spell, SpellTargets);
                return;
            }

            if (Choice == CardChoices.Type)
            {
                ChooseCardType(Spell, SpellTargets, SpellTarget);
                return;
            }

            string Prompt = "Choose a card from the hand";
            if (Location == SpellActivationContext.CardLocations.Book)
            {
                Prompt = "Choose a card from the top of the book";
            }

            List<SpellActivationContext> ListSpellTargets = new List<SpellActivationContext>();
            foreach (Card TargetCard in EligibleCards(SpellTargets.Target, SpellTargets.CastingCard))
            {
                ListSpellTargets.Add(new SpellActivationContext(SpellTargets, SpellTargets.Target, TargetCard, Location));
            }

            ActionPanelSpellTargetChoice.Show(Params.Map, SpellTargets, SpellTarget, Spell, Prompt, ListSpellTargets, ActionPanelSpellTargetChoice.CardLabels.NameAndType);
        }

        private void ChooseCardType(ManualSkill Spell, SpellActivationContext SpellTargets, SorcererStreetSpellTarget SpellTarget)
        {
            ActionPanelSpellTargetChoice.Show(Params.Map, SpellTargets, SpellTarget, Spell, "Choose a card type", GetCardTypeChoices(SpellTargets));
        }

        private List<SpellActivationContext> GetCardTypeChoices(SpellActivationContext SpellTargets)
        {
            HashSet<string> SetCardType = new HashSet<string>();
            List<SpellActivationContext> ListSpellTargets = new List<SpellActivationContext>();

            foreach (Card EligibleCard in EligibleCards(SpellTargets.Target, SpellTargets.CastingCard))
            {
                if (SetCardType.Add(EligibleCard.CardType))
                {
                    ListSpellTargets.Add(new SpellActivationContext(SpellTargets, Location, EligibleCard.CardType));
                }
            }

            return ListSpellTargets;
        }

        public override SpellActivationContext GetTargetsForCast(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            if (!CanUsePlayerTarget(Spell, SpellTargets))
            {
                return null;
            }

            return GetCardTargetsForCast(SpellTargets);
        }

        public SpellActivationContext GetCardTargetsForCast(SpellActivationContext SpellTargets)
        {
            if (Choice == CardChoices.None)
            {
                return SpellTargets;
            }

            Card[] ArrayEligibleCard = EligibleCards(SpellTargets.Target, SpellTargets.CastingCard);
            if (SpellTargets.SelectedCardType == null)
            {
                if (ContainsCard(SpellTargets.SelectedCard, ArrayEligibleCard))
                {
                    return SpellTargets;
                }

                return null;
            }

            foreach (Card EligibleCard in ArrayEligibleCard)
            {
                if (EligibleCard.CardType == SpellTargets.SelectedCardType)
                {
                    return new SpellActivationContext(SpellTargets, SpellTargets.Target, EligibleCard, SpellTargets.Location);
                }
            }

            return null;
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetCardSpellTarget NewTarget = new SorcererStreetCardSpellTarget(Params);
            NewTarget.CopyMembers(this);
            return NewTarget;
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            SorcererStreetCardSpellTarget Source = (SorcererStreetCardSpellTarget)Copy;
            base.CopyMembers(Copy);
            Choice = Source.Choice;
            Location = Source.Location;
            Filter = Source.Filter;
            TopCards = Source.TopCards;
        }

        #region Properties

        [CategoryAttribute("Selection"),
        DescriptionAttribute("Whether to choose a card or a card type."),
        DefaultValueAttribute(CardChoices.None)]
        public CardChoices Choice
        {
            get
            {
                return _Choice;
            }
            set
            {
                _Choice = value;
            }
        }

        [CategoryAttribute("Selection"),
        DescriptionAttribute("Where to look for eligible cards.")]
        public SpellActivationContext.CardLocations Location
        {
            get
            {
                return _Location;
            }
            set
            {
                _Location = value;
            }
        }

        [CategoryAttribute("Selection"),
        DescriptionAttribute("Which card types the spell can target."),
        DefaultValueAttribute(CardFilters.All)]
        public CardFilters Filter
        {
            get
            {
                return _Filter;
            }
            set
            {
                _Filter = value;
            }
        }

        [CategoryAttribute("Selection"),
        DescriptionAttribute("Number of cards visible from the top of the book. Zero uses the whole book."),
        DefaultValueAttribute(0)]
        public int TopCards
        {
            get
            {
                return _TopCards;
            }
            set
            {
                _TopCards = value;
            }
        }

        #endregion
    }
}
