using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell cast on a player's cards: the spell user picks the player, then a card or a card type from that player's hand or book.</summary>
    public sealed class SorcererStreetCardSpellTarget : ManualSkillActivationSorcererStreet
    {
        public enum PlayerTargets { Self, Any, Enemy }

        public enum CardChoices { None, Card, Type }

        public enum CardFilters { All, Item, NonCreature, Spell, Creature }

        public static string Name = "Sorcerer Street Card Spell";

        private PlayerTargets _PlayerTarget;
        private CardChoices _Choice;
        private SpellActivationContext.CardLocations _Location;
        private CardFilters _Filter;
        private int _TopCards;

        public SorcererStreetCardSpellTarget()
            : this(null)
        {
        }

        public SorcererStreetCardSpellTarget(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _PlayerTarget = (PlayerTargets)BR.ReadByte();
            _Choice = (CardChoices)BR.ReadByte();
            _Location = (SpellActivationContext.CardLocations)BR.ReadByte();
            _Filter = (CardFilters)BR.ReadByte();
            _TopCards = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_PlayerTarget);
            BW.Write((byte)_Choice);
            BW.Write((byte)_Location);
            BW.Write((byte)_Filter);
            BW.Write(_TopCards);
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetCardSpellTarget NewTarget = new SorcererStreetCardSpellTarget(Params);
            NewTarget.CopyMembers(this);
            return NewTarget;
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            SorcererStreetCardSpellTarget SourceTarget = (SorcererStreetCardSpellTarget)Copy;
            _PlayerTarget = SourceTarget._PlayerTarget;
            _Choice = SourceTarget._Choice;
            _Location = SourceTarget._Location;
            _Filter = SourceTarget._Filter;
            _TopCards = SourceTarget._TopCards;
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            return GetTargetPlayers(Spell, Params.GlobalSpellContext).Count > 0;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            if (Map.IsOnlineClient || Map.OnlineServer != null)
            {
                return;
            }

            List<Player> ListTargetPlayer = GetTargetPlayers(Spell, SpellContext);
            if (ListTargetPlayer.Count == 0)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellChoiceMessage(Map, SpellContext.SpellUser, SpellContext.CastingCard, "No eligible targets for this spell."));
            }
            else if (_PlayerTarget == PlayerTargets.Self)
            {
                SpellActivationContext PlayerSpellContext = new SpellActivationContext(SpellContext);
                PlayerSpellContext.Target = SpellContext.SpellUser;
                PlayerSpellContext.Location = _Location;
                OpenCardChoice(Spell, PlayerSpellContext);
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCardSpellPlayerChoice(Map, this, Spell, SpellContext, ListTargetPlayer));
            }
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            AISpellPreview Preview = Params.AISpellPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (Player TargetPlayer in GetTargetPlayers(Spell, SpellContext))
            {
                SpellActivationContext PlayerSpellContext = new SpellActivationContext(SpellContext);
                PlayerSpellContext.Target = TargetPlayer;
                PlayerSpellContext.Location = _Location;
                if (_Choice == CardChoices.None)
                {
                    Preview.ListTargetSpellContext.Add(PlayerSpellContext);
                }
                else if (_Choice == CardChoices.Type)
                {
                    foreach (string CardType in GetCardTypes(PlayerSpellContext))
                    {
                        SpellActivationContext CardTypeSpellContext = new SpellActivationContext(PlayerSpellContext);
                        CardTypeSpellContext.SelectedCardType = CardType;
                        Preview.ListTargetSpellContext.Add(CardTypeSpellContext);
                    }
                }
                else
                {
                    foreach (Card EligibleCard in GetEligibleCards(PlayerSpellContext))
                    {
                        SpellActivationContext CardSpellContext = new SpellActivationContext(SpellContext);
                        CardSpellContext.Target = TargetPlayer;
                        CardSpellContext.SelectedCard = EligibleCard;
                        CardSpellContext.Location = _Location;
                        Preview.ListTargetSpellContext.Add(CardSpellContext);
                    }
                }
            }

            Preview.TargetScoring = new AIBestTargetScoring();
            return true;
        }

        // The player is chosen: opens the choice the spell asks for, a card, a card type, or directly the confirmation.
        public void OpenCardChoice(ManualSkill Spell, SpellActivationContext PlayerSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            if (_Choice == CardChoices.None)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCardSpellConfirm(Map, this, Spell, PlayerSpellContext, "Cast on " + PlayerSpellContext.Target.Name + "?"));
            }
            else if (_Choice == CardChoices.Type)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCardSpellCardTypeChoice(Map, this, Spell, PlayerSpellContext, GetCardTypes(PlayerSpellContext)));
            }
            else if (_Location == SpellActivationContext.CardLocations.Book)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCardSpellCardChoice(Map, this, Spell, PlayerSpellContext, GetEligibleCards(PlayerSpellContext), "Choose a card from the top of the book"));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCardSpellCardChoice(Map, this, Spell, PlayerSpellContext, GetEligibleCards(PlayerSpellContext), "Choose a card from the hand"));
            }
        }

        // Every player the spell can be cast on.
        public List<Player> GetTargetPlayers(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            List<Player> ListTargetPlayer = new List<Player>();
            foreach (Player TargetPlayer in Params.Map.ListPlayer)
            {
                SpellActivationContext PlayerSpellContext = new SpellActivationContext(SpellContext);
                PlayerSpellContext.Target = TargetPlayer;
                PlayerSpellContext.Location = _Location;
                if (CanCastOnPlayer(Spell, PlayerSpellContext))
                {
                    ListTargetPlayer.Add(TargetPlayer);
                }
            }

            return ListTargetPlayer;
        }

        // Whether the spell can be cast on the player TargetSpellContext aims at. Aims the spell at that player to ask its requirements and effects.
        public bool CanCastOnPlayer(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            Player SpellUser = TargetSpellContext.SpellUser;
            Player TargetPlayer = TargetSpellContext.Target;
            if (TargetPlayer.Inventory == null || TargetPlayer.TeamIndex < 0)
            {
                return false;
            }

            if (_PlayerTarget == PlayerTargets.Self && TargetPlayer != SpellUser)
            {
                return false;
            }

            if (_PlayerTarget == PlayerTargets.Enemy && TargetPlayer.TeamIndex == SpellUser.TeamIndex)
            {
                return false;
            }

            // A creature on the board can protect every player from single flash spells. A spell that removes enchantments gets through.
            if (TargetSpellContext.SpellType == SpellCard.SpellTypes.SingleFlash && Map.GetGlobalCreatureAbilities().ProtectPlayersFromSingleFlash && !EnchantHelper.RemovesEnchantments(Spell))
            {
                return false;
            }

            if (!MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext) || !MapSpellCast.CanActivateSpellEffects(Map, Spell, TargetSpellContext))
            {
                return false;
            }

            return _Choice == CardChoices.None || GetEligibleCards(TargetSpellContext).Count > 0;
        }

        // The cards of the target player the spell can pick: from the hand, or from the top of the book.
        public List<Card> GetEligibleCards(SpellActivationContext TargetSpellContext)
        {
            Player TargetPlayer = TargetSpellContext.Target;
            SpellCard HandSpell = TargetSpellContext.HandSpell;
            List<Card> ListEligibleCard = new List<Card>();

            // When the spell is cast on its own hand, that hand must hold the spell, its discards and one card to pick.
            if (_Location == SpellActivationContext.CardLocations.Hand && HandSpell != null && TargetPlayer.ListCardInHand.Contains(HandSpell)
                && TargetPlayer.ListCardInHand.Count - 2 < HandSpell.DiscardCost)
            {
                return ListEligibleCard;
            }

            List<Card> ListSearchedCard = TargetPlayer.ListCardInHand;
            int SearchedCardCount = ListSearchedCard.Count;
            if (_Location == SpellActivationContext.CardLocations.Book)
            {
                ListSearchedCard = TargetPlayer.ListRemainingCardInDeck;
                SearchedCardCount = ListSearchedCard.Count;
                if (_TopCards > 0)
                {
                    SearchedCardCount = Math.Min(SearchedCardCount, _TopCards);
                }
            }

            for (int C = 0; C < SearchedCardCount; C++)
            {
                Card SearchedCard = ListSearchedCard[C];
                if (SearchedCard == TargetSpellContext.CastingCard)
                {
                    continue;
                }

                if (_Filter == CardFilters.Item && !(SearchedCard is ItemCard))
                {
                    continue;
                }

                if (_Filter == CardFilters.NonCreature && SearchedCard is CreatureCard)
                {
                    continue;
                }

                if (_Filter == CardFilters.Spell && !(SearchedCard is SpellCard))
                {
                    continue;
                }

                if (_Filter == CardFilters.Creature && !(SearchedCard is CreatureCard))
                {
                    continue;
                }

                ListEligibleCard.Add(SearchedCard);
            }

            return ListEligibleCard;
        }

        // The card types found among the eligible cards, each listed once.
        public List<string> GetCardTypes(SpellActivationContext TargetSpellContext)
        {
            List<string> ListCardType = new List<string>();
            foreach (Card EligibleCard in GetEligibleCards(TargetSpellContext))
            {
                if (!ListCardType.Contains(EligibleCard.CardType))
                {
                    ListCardType.Add(EligibleCard.CardType);
                }
            }

            return ListCardType;
        }

        // A card-type choice carries the type until the cast needs a specific card: the first eligible card of that type. Null when none is left.
        public Card GetCardOfSelectedType(SpellActivationContext TargetSpellContext)
        {
            foreach (Card EligibleCard in GetEligibleCards(TargetSpellContext))
            {
                if (EligibleCard.CardType == TargetSpellContext.SelectedCardType)
                {
                    return EligibleCard;
                }
            }

            return null;
        }

        // Whether the spell can still be cast on the player and on the card or card type the spell user chose.
        public bool CanCastOnChosenCard(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            if (!CanCastOnPlayer(Spell, TargetSpellContext))
            {
                return false;
            }

            if (_Choice == CardChoices.None)
            {
                return true;
            }

            if (TargetSpellContext.SelectedCardType != null)
            {
                return GetCardOfSelectedType(TargetSpellContext) != null;
            }

            return GetEligibleCards(TargetSpellContext).Contains(TargetSpellContext.SelectedCard);
        }

        // The player confirmed the choice: the discards are chosen first when the spell costs any. The chosen card cannot be discarded.
        public void PayDiscardsAndCastSpell(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            int DiscardCost = ActionPanelSpellDiscards.GetDiscardCost(Map, TargetSpellContext.HandSpell);
            List<Card> ListDiscardedCard = new List<Card>(DiscardCost);
            if (DiscardCost == 0)
            {
                CastSpell(Spell, TargetSpellContext, ListDiscardedCard);
                return;
            }

            Card ChosenCard = TargetSpellContext.SelectedCard;
            if (TargetSpellContext.SelectedCardType != null && _Location == SpellActivationContext.CardLocations.Hand)
            {
                ChosenCard = GetCardOfSelectedType(TargetSpellContext);
                if (ChosenCard == null)
                {
                    ActionPanelSpellChoiceMessage.ShowCastFailure(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, "The selected spell target is no longer available.");
                    return;
                }
            }

            Card[] ArrayDiscardChoice = ActionPanelSpellDiscards.GetDiscardChoices(TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, ListDiscardedCard, ChosenCard);
            if (ArrayDiscardChoice.Length < DiscardCost)
            {
                ActionPanelSpellChoiceMessage.ShowCastFailure(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, "Not enough cards to pay the discard cost.");
                return;
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCardSpellDiscards(Map, this, Spell, TargetSpellContext, DiscardCost, ArrayDiscardChoice, ListDiscardedCard, ChosenCard));
        }

        public void CastSpell(ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
        {
            SorcererStreetMap Map = Params.Map;
            CardSpellCast SpellCast = new CardSpellCast(Map, this, Spell, TargetSpellContext, ListDiscardedCard);
            if (!Map.IsServer && SpellCast.SourceAnimationSettings != null)
            {
                if (!CanCastOnChosenCard(Spell, TargetSpellContext))
                {
                    ActionPanelSpellChoiceMessage.ShowCastFailure(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, "The selected spell target is no longer available.");
                    return;
                }

                SpellCast.MakeEffectChoices(Spell);

                SpellAnimationSettings AnimationSettings = SpellCast.GetAnimationSettings().ResolveAssets();
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellOpeningPhase(Map, new SpellAnimationContent(Map, TargetSpellContext.Target, AnimationSettings, SpellCast)));
                return;
            }

            SpellCast.MakeEffectChoices(Spell);
            if (!SpellCast.PayCostsAndApplyEffects())
            {
                SpellCast.ShowCastFailure();
                return;
            }

            SpellCast.ContinueTurnAfterSpell();
        }

        #region Properties

        [Category("Target")]
        [Description("Which players the spell can target.")]
        [DefaultValue(PlayerTargets.Self)]
        public PlayerTargets PlayerTarget
        {
            get
            {
                return _PlayerTarget;
            }
            set
            {
                _PlayerTarget = value;
            }
        }

        [Category("Selection")]
        [Description("Whether to choose a card or a card type.")]
        [DefaultValue(CardChoices.None)]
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

        [Category("Selection")]
        [Description("Where to look for eligible cards.")]
        [DefaultValue(SpellActivationContext.CardLocations.Hand)]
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

        [Category("Selection")]
        [Description("Which card types the spell can target.")]
        [DefaultValue(CardFilters.All)]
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

        [Category("Selection")]
        [Description("Number of cards visible from the top of the book. Zero uses the whole book.")]
        [DefaultValue(0)]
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
