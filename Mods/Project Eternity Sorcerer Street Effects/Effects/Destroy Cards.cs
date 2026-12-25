using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Skill;

using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DestroyCardsEffect : SorcererStreetEffect
    {
        public enum Targets { Self, Opponent, SpellUser }

        public enum CardDestroyTypes { All, Random, Specific, SameAsDefeated, DuplicateGlobal, SelectedCopiesGlobal, OpponentItemGlobal, MostExpensive }

        public enum CardTypes { All, Creature, Item, Armor, Weapon, Scroll, Tool, Spell, NonCreature, EnchantmentSpell }

        public enum CardLocations { Hand, Book, Both }

        public static string Name = "Sorcerer Street Destroy Cards";



        private Targets _Target;
        private CardDestroyTypes _CardDestroyType;
        private CardTypes _CardType;
        private CardLocations _CardLocation;
        private bool _RedrawCards;
        private byte _NumberOfCards;
        private Operators.LogicOperators _LogicOperator;
        private int _MagicCost;

        private string _BattleAnimation = string.Empty;

        public DestroyCardsEffect()
            : base(Name, false)
        {
            _LogicOperator = Operators.LogicOperators.GreaterOrEqual;
            _NumberOfCards = 1;
        }

        public DestroyCardsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _LogicOperator = Operators.LogicOperators.GreaterOrEqual;
            _NumberOfCards = 1;
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _CardDestroyType = (CardDestroyTypes)BR.ReadByte();
            _CardType = (CardTypes)BR.ReadByte();
            _CardLocation = (CardLocations)BR.ReadByte();
            _RedrawCards = BR.ReadBoolean();

            _NumberOfCards = BR.ReadByte();
            if (_CardDestroyType == CardDestroyTypes.Random || _CardDestroyType == CardDestroyTypes.All)
            {
                _LogicOperator = (Operators.LogicOperators)BR.ReadByte();
                _MagicCost = BR.ReadInt32();
            }
            BattleAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_CardDestroyType);
            BW.Write((byte)_CardType);
            BW.Write((byte)_CardLocation);
            BW.Write(_RedrawCards);

            BW.Write(_NumberOfCards);
            if (_CardDestroyType == CardDestroyTypes.Random || _CardDestroyType == CardDestroyTypes.All)
            {
                BW.Write((byte)_LogicOperator);
                BW.Write(_MagicCost);
            }
            BW.Write(BattleAnimation);
        }

        public override bool CanActivate()
        {
            return _CardDestroyType != CardDestroyTypes.OpponentItemGlobal || Params.Map != null;
        }


        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            AISpellResourcesEstimates ResourceEstimates = Params.AIEffectPreview.ResourceEstimates;

            SpellActivationContext SpellContext = ResourceEstimates.SpellContext;
            if (_CardDestroyType == CardDestroyTypes.SelectedCopiesGlobal || _CardDestroyType == CardDestroyTypes.DuplicateGlobal)
            {
                return PreviewGlobalCardDestruction(SpellContext, ResourceEstimates);
            }

            if (_Target == Targets.SpellUser)
            {
                ResourceEstimates.AddBoardGoldEstimate(-GetSpellUserLossForAI(SpellContext));
                return true;
            }

            long EstimatedCardValueChange = EstimateCardValueChange(SpellContext, ResourceEstimates.TargetHandSize, out bool CardValueEstimated);
            if (!CardValueEstimated)
            {
                return false;
            }

            ResourceEstimates.AddCardValueToSpellScore(EstimatedCardValueChange, out bool CardValueAdded);

            return CardValueAdded;
        }

        private long GetSpellUserLossForAI(SpellActivationContext SpellContext)
        {
            long CardLossGoldEstimate = 0;
            foreach (Card HandCard in SpellContext.SpellUser.ListCardInHand)
            {
                if (HandCard != SpellContext.CastingCard && IsEligibleCardToDestroy(HandCard))
                {
                    CardLossGoldEstimate += SpellBoardValue.GetCardValueForAI(HandCard);
                }
            }

            return CardLossGoldEstimate;
        }

        private long EstimateCardValueChange(SpellActivationContext SpellContext, int HandSizeAfterPayment, out bool UseReturnedResult)
        {
            UseReturnedResult = false;
            if (_RedrawCards)
            {
                if (_CardLocation == CardLocations.Hand && _CardDestroyType == CardDestroyTypes.Specific)
                {
                    if (SpellContext.SelectedCard == null)
                    {
                        return 0;
                    }

                    UseReturnedResult = true;
                    return SpellBoardValue.GetExpectedDrawValue(GetDrawBook(SpellContext.Target)) - SpellBoardValue.GetSelectedCardValueForAI(SpellContext);
                }

                if (_CardLocation != CardLocations.Hand || _CardDestroyType != CardDestroyTypes.All)
                {
                    return 0;
                }

                long ExistingValue = 0;
                int CardCount = 0;

                foreach (Card HandCard in SpellContext.Target.ListCardInHand)
                {
                    if (HandCard != SpellContext.CastingCard && IsEligibleHandCardAI(HandCard, SpellContext))
                    {
                        ExistingValue += SpellBoardValue.GetHandCardValueForAI(HandCard, SpellContext.Target, SpellContext.SpellUser);
                        CardCount++;
                    }
                }

                UseReturnedResult = true;

                return (SpellBoardValue.GetExpectedDrawValue(GetDrawBook(SpellContext.Target)) - ExistingValue / Math.Max(1, CardCount)) * Math.Min(CardCount, HandSizeAfterPayment);
            }

            if (_CardDestroyType == CardDestroyTypes.Specific)
            {
                if (SpellContext.SelectedCard == null)
                {
                    return 0;
                }

                long SelectedCardValueChange = -SpellBoardValue.GetSelectedCardValueForAI(SpellContext);

                if (SpellContext.Location == SpellActivationContext.CardLocations.Book)
                {
                    SelectedCardValueChange /= 2;
                }
                UseReturnedResult = true;

                return SelectedCardValueChange;
            }

            if (_CardLocation != CardLocations.Hand || (_CardDestroyType != CardDestroyTypes.All && _CardDestroyType != CardDestroyTypes.Random))
            {
                return 0;
            }

            long EstimatedCardValueChange = 0;
            int EligibleCount = 0;

            foreach (Card TargetCard in SpellContext.Target.ListCardInHand)
            {
                if (TargetCard != SpellContext.CastingCard && IsEligibleHandCardAI(TargetCard, SpellContext))
                {
                    EstimatedCardValueChange -= SpellBoardValue.GetHandCardValueForAI(TargetCard, SpellContext.Target, SpellContext.SpellUser);
                    EligibleCount++;
                }
            }
            if (_CardDestroyType == CardDestroyTypes.Random && EligibleCount > _NumberOfCards)
            {
                EstimatedCardValueChange = EstimatedCardValueChange * _NumberOfCards / EligibleCount;
            }

            UseReturnedResult = true;

            return EstimatedCardValueChange;
        }

        private static List<Card> GetDrawBook(Player CardOwner)
        {
            if (CardOwner.ListRemainingCardInDeck.Count == 0)
            {
                return CardOwner.ListCardInDeck;
            }

            return CardOwner.ListRemainingCardInDeck;
        }

        private bool PreviewGlobalCardDestruction(SpellActivationContext SpellContext, AISpellResourcesEstimates ResourceEstimates)
        {
            long EstimatedGoldValue = 0;
            if (_CardDestroyType == CardDestroyTypes.SelectedCopiesGlobal && SpellContext.SelectedCard != null)
            {
                foreach (Player Owner in Params.Map.ListPlayer)
                {
                    if (Owner.Inventory == null)
                    {
                        continue;
                    }

                    long OwnerLoss = 0;
                    if (_CardLocation != CardLocations.Book)
                    {
                        OwnerLoss += GetCopiesValue(GetKnownHandCardsAI(Owner, SpellContext.SpellUser), SpellContext.CastingCard, SpellContext.SelectedCard);
                    }
                    if (_CardLocation != CardLocations.Hand)
                    {
                        OwnerLoss += GetCopiesValue(Owner.ListRemainingCardInDeck, SpellContext.CastingCard, SpellContext.SelectedCard) / 3;
                    }
                    if (Owner.TeamIndex == SpellContext.SpellUser.TeamIndex)
                    {
                        EstimatedGoldValue -= OwnerLoss;
                    }
                    else
                    {
                        EstimatedGoldValue += OwnerLoss;
                    }
                }

                ResourceEstimates.AddBoardGoldEstimate(EstimatedGoldValue);
                return true;
            }

            if (_CardDestroyType != CardDestroyTypes.DuplicateGlobal)
            {
                return false;
            }

            ManualSkill Spell = SpellContext.HandSpell.ListSpell[0];
            foreach (int PlayerIndex in Params.Map.GetOccupiedPlayerIndexes())
            {
                Player Owner = Params.Map.ListPlayer[PlayerIndex];
                if (!Spell.CanActivateEffectsOnTarget(Owner.Effects) || EnchantHelper.NeutralizesSpell(Owner, Spell))
                {
                    continue;
                }
                if (SpellContext.Target == Owner)
                {
                    EstimatedGoldValue = GetDuplicateHandValue(SpellContext);
                }
                break;
            }
            ResourceEstimates.AddBoardGoldEstimate(EstimatedGoldValue);
            return true;
        }

        private static List<Card> GetKnownHandCardsAI(Player HandOwner, Player SpellUser)
        {
            List<Card> ListKnownCard = new List<Card>();
            foreach (Card HandCard in HandOwner.ListCardInHand)
            {
                if (!SpellBoardValue.IsUnknownToAI(HandCard, HandOwner, SpellUser))
                {
                    ListKnownCard.Add(HandCard);
                }
            }

            return ListKnownCard;
        }

        private static long GetCopiesValue(List<Card> ListCardToCompare, Card CastingCard, Card SelectedCard)
        {
            long MatchingCardGoldEstimate = 0;
            foreach (Card CardToCompare in ListCardToCompare)
            {
                if (CardToCompare != CastingCard && CardToCompare.CardType == SelectedCard.CardType && CardToCompare.Path == SelectedCard.Path)
                {
                    MatchingCardGoldEstimate += SpellBoardValue.GetCardValueForAI(CardToCompare);
                }
            }
            return MatchingCardGoldEstimate;
        }

        private long GetDuplicateHandValue(SpellActivationContext SpellContext)
        {
            Dictionary<string, int> DicCardCount = new Dictionary<string, int>();
            foreach (Player ActivePlayer in Params.Map.ListPlayer)
            {
                if (ActivePlayer.OnlinePlayerType == OnlinePlayerBase.PlayerTypeNA)
                {
                    continue;
                }

                foreach (Card HandCard in GetKnownHandCardsAI(ActivePlayer, SpellContext.SpellUser))
                {
                    if (HandCard != SpellContext.CastingCard)
                    {
                        DicCardCount.TryGetValue(HandCard.Path, out int Count);
                        DicCardCount[HandCard.Path] = Count + 1;
                    }
                }
            }

            long DuplicateCardGoldEstimate = 0;
            foreach (Player ActivePlayer in Params.Map.ListPlayer)
            {
                if (ActivePlayer.OnlinePlayerType == OnlinePlayerBase.PlayerTypeNA)
                {
                    continue;
                }

                foreach (Card HandCard in GetKnownHandCardsAI(ActivePlayer, SpellContext.SpellUser))
                {
                    if (HandCard == SpellContext.CastingCard || DicCardCount[HandCard.Path] < 2)
                    {
                        continue;
                    }

                    if (ActivePlayer.TeamIndex == SpellContext.SpellUser.TeamIndex)
                    {
                        DuplicateCardGoldEstimate -= SpellBoardValue.GetCardValueForAI(HandCard);
                    }
                    else
                    {
                        DuplicateCardGoldEstimate += SpellBoardValue.GetCardValueForAI(HandCard);
                    }
                }
            }
            return DuplicateCardGoldEstimate;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            // If a card appears more than once across all players' hands, destroy every copy in hand.
            if (_CardDestroyType == CardDestroyTypes.DuplicateGlobal)
            {
                return "Destroy " + DestroyDuplicateHandCards() + " Cards";
            }

            if (_CardDestroyType == CardDestroyTypes.OpponentItemGlobal)
            {
                Card UsedItem = LocalContext.OpponentCreature.Item;
                if (UsedItem == null)
                {
                    return null;
                }

                DestroyCopies(UsedItem, null);
                return "Destroy " + UsedItem.Name;
            }

            BattleCreatureInfo TargetCreature = LocalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                TargetCreature = LocalContext.OpponentCreature;
            }

            Player TargetPlayer = TargetCreature.Owner;
            if (_Target == Targets.SpellUser)
            {
                TargetPlayer = LocalContext.SpellContext.SpellUser;
            }

            if (_CardDestroyType == CardDestroyTypes.Specific || _CardDestroyType == CardDestroyTypes.SelectedCopiesGlobal)
            {
                return DestroySelectedCard(TargetPlayer);
            }


            CreatureCard DefeatedCreature = null;
            if (LocalContext.OpponentCreature != null)
            {
                DefeatedCreature = LocalContext.OpponentCreature.Creature;
            }

            List<Card> ListEligibleCard = new List<Card>();
            List<Card> ListSourceCard = new List<Card>();
            if (_CardLocation != CardLocations.Book)
            {
                ListSourceCard.AddRange(TargetPlayer.ListCardInHand);
            }

            if (_CardLocation != CardLocations.Hand)
            {
                ListSourceCard.AddRange(TargetPlayer.ListRemainingCardInDeck);
            }

            foreach (Card CardToDestroy in ListSourceCard)
            {
                if (_CardDestroyType == CardDestroyTypes.SameAsDefeated && (DefeatedCreature == null || CardToDestroy.CardType != DefeatedCreature.CardType
                    || CardToDestroy.Path != DefeatedCreature.Path))
                {
                    continue;
                }
                if (IsEligibleCardToDestroy(CardToDestroy))
                {
                    ListEligibleCard.Add(CardToDestroy);
                }
            }

            if (_CardDestroyType == CardDestroyTypes.MostExpensive)
            {
                KeepMostExpensiveCards(ListEligibleCard);
            }

            List<Card> ListCardToDestroy = ListEligibleCard;
            if (_CardDestroyType == CardDestroyTypes.Random || _CardDestroyType == CardDestroyTypes.MostExpensive)
            {
                ListCardToDestroy = new List<Card>();
                while (ListCardToDestroy.Count < _NumberOfCards && ListEligibleCard.Count > 0)
                {
                    int CardIndex = RandomHelper.Next(ListEligibleCard.Count);
                    ListCardToDestroy.Add(ListEligibleCard[CardIndex]);
                    ListEligibleCard.RemoveAt(CardIndex);
                }
            }

            int HandCardsDestroyed = 0;
            foreach (Card CardToDestroy in ListCardToDestroy)
            {
                if (_CardLocation != CardLocations.Book && TargetPlayer.ListCardInHand.Remove(CardToDestroy))
                {
                    HandCardsDestroyed++;
                }
                if (_CardLocation != CardLocations.Hand)
                {
                    TargetPlayer.ListRemainingCardInDeck.Remove(CardToDestroy);
                }
            }

            if (_RedrawCards && HandCardsDestroyed > 0)
            {
                TargetPlayer.DrawCards(Params, HandCardsDestroyed);
            }
            if (ListCardToDestroy.Count > 0 && LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle && !string.IsNullOrWhiteSpace(BattleAnimation))
            {
                Params.GlobalContext.AbilityPlayback.QueueAnimation(new CreatureAbilityAnimation(TargetCreature, BattleAnimation, ListCardToDestroy[0]));
            }
            if (ListCardToDestroy.Count == 0)
            {
                return "No card in hand to destroy";
            }

            if (ListCardToDestroy.Count == 1)
            {
                return "Destroy Card";
            }

            return "Destroy " + ListCardToDestroy.Count + " Cards";
        }

        private static void KeepMostExpensiveCards(List<Card> ListCard)
        {
            int HighestCost = 0;
            foreach (Card EligibleCard in ListCard)
            {
                HighestCost = Math.Max(HighestCost, EligibleCard.MagicCost);
            }

            for (int C = ListCard.Count - 1; C >= 0; C--)
            {
                if (ListCard[C].MagicCost < HighestCost)
                {
                    ListCard.RemoveAt(C);
                }
            }
        }

        private string DestroySelectedCard(Player TargetPlayer)
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            Player SelectedCardOwner = TargetSpellContext.Target;
            Card SelectedCard = TargetSpellContext.SelectedCard;
            bool IsHandCard = TargetSpellContext.Location == SpellActivationContext.CardLocations.Hand;
            List<Card> ListSourceCard = SelectedCardOwner.ListRemainingCardInDeck;

            if (IsHandCard)
            {
                ListSourceCard = SelectedCardOwner.ListCardInHand;
            }
            if (SelectedCard == null || !ListSourceCard.Contains(SelectedCard))
            {
                return null;
            }

            if (_CardDestroyType == CardDestroyTypes.Specific)
            {
                if (SelectedCardOwner != TargetPlayer)
                {
                    return null;
                }
                if ((_CardLocation == CardLocations.Hand && !IsHandCard) || (_CardLocation == CardLocations.Book && TargetSpellContext.Location != SpellActivationContext.CardLocations.Book))
                {
                    return null;
                }
                ListSourceCard.Remove(SelectedCard);
                if (_RedrawCards && IsHandCard)
                {
                    SelectedCardOwner.DrawCards(Params, 1);
                }
            }
            else
            {
                DestroyCopies(SelectedCard, TargetSpellContext.CastingCard);
            }
            return "Destroy " + SelectedCard.Name;
        }

        private void DestroyCopies(Card SourceCard, Card CastingCard)
        {
            foreach (Player CardOwner in Params.Map.ListPlayer)
            {
                if (CardOwner.Inventory == null)
                {
                    continue;
                }
                if (_CardLocation != CardLocations.Book)
                {
                    RemoveCopies(CardOwner.ListCardInHand, SourceCard, CastingCard);
                }
                if (_CardLocation != CardLocations.Hand)
                {
                    RemoveCopies(CardOwner.ListRemainingCardInDeck, SourceCard, CastingCard);
                }
            }
        }

        private static void RemoveCopies(List<Card> ListCard, Card SourceCard, Card CastingCard)
        {
            for (int C = ListCard.Count - 1; C >= 0; C--)
            {
                if (ListCard[C] != CastingCard && ListCard[C].CardType == SourceCard.CardType && ListCard[C].Path == SourceCard.Path)
                {
                    ListCard.RemoveAt(C);
                }
            }
        }

        private int DestroyDuplicateHandCards()
        {
            Dictionary<string, int> DicCardCount = new Dictionary<string, int>();
            foreach (Player ActivePlayer in Params.Map.ListPlayer)
            {
                if (ActivePlayer.OnlinePlayerType == OnlinePlayerBase.PlayerTypeNA)
                {
                    continue;
                }
                foreach (Card HandCard in ActivePlayer.ListCardInHand)
                {
                    DicCardCount.TryGetValue(HandCard.Path, out int CardCount);
                    DicCardCount[HandCard.Path] = CardCount + 1;
                }
            }

            int CardsDestroyed = 0;
            foreach (Player ActivePlayer in Params.Map.ListPlayer)
            {
                if (ActivePlayer.OnlinePlayerType == OnlinePlayerBase.PlayerTypeNA)
                {
                    continue;
                }
                for (int C = ActivePlayer.ListCardInHand.Count - 1; C >= 0; C--)
                {
                    if (DicCardCount[ActivePlayer.ListCardInHand[C].Path] > 1)
                    {
                        ActivePlayer.ListCardInHand.RemoveAt(C);
                        CardsDestroyed++;
                    }
                }
            }
            return CardsDestroyed;
        }

        /// <summary>
        /// The computer does not know the cost of a hidden card.
        /// </summary>
        private bool IsEligibleHandCardAI(Card HandCard, SpellActivationContext SpellContext)
        {
            if (_MagicCost > 0 && SpellBoardValue.IsUnknownToAI(HandCard, SpellContext.Target, SpellContext.SpellUser))
            {
                return false;
            }

            return IsEligibleCardToDestroy(HandCard);
        }

        private bool IsEligibleCardToDestroy(Card CardToDestroy)
        {
            if (_MagicCost > 0 && !Operators.CompareValue(_LogicOperator, CardToDestroy.MagicCost, _MagicCost))
            {
                return false;
            }

            switch (_CardType)
            {
                case CardTypes.All:
                    return true;

                case CardTypes.Creature:
                    return CardToDestroy is CreatureCard;

                case CardTypes.Item:
                    return CardToDestroy is ItemCard;

                case CardTypes.Spell:
                    return CardToDestroy is SpellCard;

                case CardTypes.EnchantmentSpell:
                    return CardToDestroy.IsSpellOfType(SpellCard.SpellTypes.SingleEnchant) || CardToDestroy.IsSpellOfType(SpellCard.SpellTypes.MultiEnchant);

                case CardTypes.NonCreature:
                    return !(CardToDestroy is CreatureCard);

                case CardTypes.Armor:
                    return CardToDestroy is ItemCard Armor && Armor.ItemType == ItemCard.ItemTypes.Armor;

                case CardTypes.Weapon:
                    return CardToDestroy is ItemCard Weapon && Weapon.ItemType == ItemCard.ItemTypes.Weapon;

                case CardTypes.Scroll:
                    return CardToDestroy is ItemCard Scroll && Scroll.ItemType == ItemCard.ItemTypes.Scrolls;

                case CardTypes.Tool:
                    return CardToDestroy is ItemCard Tool && Tool.ItemType == ItemCard.ItemTypes.Tools;

                default:
                    return false;
            }
        }

        protected override BaseEffect DoCopy()
        {
            DestroyCardsEffect NewEffect = new DestroyCardsEffect(Params);

            NewEffect._Target = _Target;
            NewEffect._CardDestroyType = _CardDestroyType;
            NewEffect._CardType = _CardType;
            NewEffect._CardLocation = _CardLocation;
            NewEffect._RedrawCards = _RedrawCards;
            NewEffect._NumberOfCards = _NumberOfCards;
            NewEffect._LogicOperator = _LogicOperator;
            NewEffect._MagicCost = _MagicCost;
            NewEffect.BattleAnimation = BattleAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DestroyCardsEffect NewEffect = (DestroyCardsEffect)Copy;

            _Target = NewEffect._Target;
            _CardDestroyType = NewEffect._CardDestroyType;
            _CardType = NewEffect._CardType;
            _CardLocation = NewEffect._CardLocation;
            _RedrawCards = NewEffect._RedrawCards;
            _NumberOfCards = NewEffect._NumberOfCards;
            _LogicOperator = NewEffect._LogicOperator;
            _MagicCost = NewEffect._MagicCost;
            BattleAnimation = NewEffect.BattleAnimation;
        }

        #region Properties

        [CategoryAttribute("Default"),
        DescriptionAttribute("The Target."),
        DefaultValueAttribute(0)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [CategoryAttribute("Default"),
        DescriptionAttribute("How to destroy cards."),
        DefaultValueAttribute(0)]
        public CardDestroyTypes CardDestroyType
        {
            get
            {
                return _CardDestroyType;
            }
            set
            {
                _CardDestroyType = value;
            }
        }

        [CategoryAttribute("Default"),
        DescriptionAttribute("Where the cards to destroy are."),
        DefaultValueAttribute(0)]
        public CardLocations CardLocation
        {
            get
            {
                return _CardLocation;
            }
            set
            {
                _CardLocation = value;
            }
        }

        [Category("Default")]
        [Description("The kind of card that can be destroyed.")]
        [DefaultValue(CardTypes.All)]
        public CardTypes CardType
        {
            get
            {
                return _CardType;
            }
            set
            {
                _CardType = value;
            }
        }

        [CategoryAttribute("Default"),
        DescriptionAttribute("Replace destroyed cards."),
        DefaultValueAttribute(0)]
        public bool RedrawCards
        {
            get
            {
                return _RedrawCards;
            }
            set
            {
                _RedrawCards = value;
            }
        }

        [CategoryAttribute("Default"),
        DescriptionAttribute("Number of cards to destroy if not using All."),
        DefaultValueAttribute(0)]
        public byte NumberOfCards
        {
            get
            {
                return _NumberOfCards;
            }
            set
            {
                _NumberOfCards = value;
            }
        }

        [CategoryAttribute("Destruction Limit"),
        DescriptionAttribute("Limit of the magical cost of the card."),
        DefaultValueAttribute(0)]
        public int MagicCost
        {
            get
            {
                return _MagicCost;
            }
            set
            {
                _MagicCost = value;
            }
        }

        [CategoryAttribute("Destruction Limit"),
        DescriptionAttribute("How to interpret the magic cost."),
        DefaultValueAttribute("")]
        public Operators.LogicOperators LogicOperator
        {
            get
            {
                return _LogicOperator;
            }
            set
            {
                _LogicOperator = value;
            }
        }

        [Category("Effect")]
        [Description("Battle animation played with the first discarded card.")]
        [DefaultValue("")]
        public string BattleAnimation
        {
            get
            {
                return _BattleAnimation;
            }
            set
            {
                _BattleAnimation = value;
            }
        }

        #endregion
    }
}
