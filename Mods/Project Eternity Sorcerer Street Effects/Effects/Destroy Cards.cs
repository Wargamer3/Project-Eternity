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
        public static string Name = "Sorcerer Street Destroy Cards";

        private const byte HasCountFlag = 0x80;
        private const byte HasBattleAnimationFlag = 0x40;


        private Targets _Target;
        private CardDestroyTypes _CardDestroyType;
        private CardTypes _CardType;
        private CardLocations _CardLocation;
        private bool _RedrawCards;
        private byte _NumberOfCards;
        private Operators.LogicOperators _LogicOperator;
        private int _MagicCost;

        private string _BattleAnimation = string.Empty;
        public enum Targets { Self, Opponent }
        public enum CardDestroyTypes { All, Random, Specific, SameAsDefeated, DuplicateGlobal, SelectedCopiesGlobal }
        public enum CardTypes { All, Creature, Item, Armor, Weapon, Scroll, Tool, Spell }
        public enum CardLocations { Hand, Book, Both }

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
            byte Header = BR.ReadByte();
            bool HasCount = (Header & HasCountFlag) != 0;
            _Target = (Targets)(Header & ~(HasCountFlag | HasBattleAnimationFlag));
            _CardDestroyType = (CardDestroyTypes)BR.ReadByte();
            _CardType = (CardTypes)BR.ReadByte();
            _CardLocation = (CardLocations)BR.ReadByte();
            _RedrawCards = BR.ReadBoolean();

            _NumberOfCards = 1;
            if (HasCount)
            {
                _NumberOfCards = BR.ReadByte();
            }
            if (_CardDestroyType == CardDestroyTypes.Random || _CardDestroyType == CardDestroyTypes.All)
            {
                _LogicOperator = (Operators.LogicOperators)BR.ReadByte();
                _MagicCost = BR.ReadInt32();
            }
            BattleAnimation = string.Empty;
            if ((Header & HasBattleAnimationFlag) != 0)
            {
                BattleAnimation = BR.ReadString();
            }
        }

        protected override void Save(BinaryWriter BW)
        {
            bool HasBattleAnimation = !string.IsNullOrWhiteSpace(BattleAnimation);
            byte Header = (byte)((byte)_Target | HasCountFlag);
            if (HasBattleAnimation)
            {
                Header |= HasBattleAnimationFlag;
            }
            BW.Write(Header);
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
            if (HasBattleAnimation)
            {
                BW.Write(BattleAnimation);
            }
        }

        public override bool CanActivate()
        {
            return true;
        }


        public override bool PreviewForAI()
        {
            AISpellResourcesEstimates ResourceEstimates = Params.AISpellPreview.ResourceEstimates;

            SpellActivationContext SpellContext = ResourceEstimates.SpellContext;
            if (_CardDestroyType == CardDestroyTypes.SelectedCopiesGlobal || _CardDestroyType == CardDestroyTypes.DuplicateGlobal)
            {
                return PreviewGlobalCardDestruction(SpellContext, ResourceEstimates);
            }

            long EstimatedCardValueChange = EstimateCardValueChange(SpellContext, ResourceEstimates.TargetHandSize, out bool CardValueEstimated);
            if (!CardValueEstimated)
            {
                return false;
            }

            ResourceEstimates.AddCardValueToSpellScore(EstimatedCardValueChange, out bool CardValueAdded);

            return CardValueAdded;
        }

        private long EstimateCardValueChange(SpellActivationContext SpellContext, int HandSizeAfterPayment, out bool UseReturnedResult)
        {
            UseReturnedResult = false;
            if (_RedrawCards)
            {
                if (_CardLocation != CardLocations.Hand || _CardDestroyType != CardDestroyTypes.All)
                {
                    return 0;
                }

                long ExistingValue = 0;
                int CardCount = 0;

                foreach (Card Card in SpellContext.Target.ListCardInHand)
                {
                    if (Card != SpellContext.CastingCard && IsEligibleCardToDestroy(Card))
                    {
                        ExistingValue += SpellBoardValue.GetCardValueForAI(Card);
                        CardCount++;
                    }
                }

                List<Card> ListBook = SpellContext.Target.ListRemainingCardInDeck;

                if (ListBook.Count == 0)
                {
                    ListBook = SpellContext.Target.ListCardInDeck;
                }

                UseReturnedResult = true;

                return (SpellBoardValue.GetExpectedDrawValue(ListBook) - ExistingValue / Math.Max(1, CardCount)) * Math.Min(CardCount, HandSizeAfterPayment);
            }

            if (_CardDestroyType == CardDestroyTypes.Specific)
            {
                if (SpellContext.SelectedCard == null)
                {
                    return 0;
                }

                long SelectedCardValueChange = -SpellBoardValue.GetCardValueForAI(SpellContext.SelectedCard);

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
                if (TargetCard != SpellContext.CastingCard && IsEligibleCardToDestroy(TargetCard))
                {
                    EstimatedCardValueChange -= SpellBoardValue.GetCardValueForAI(TargetCard);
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
                        OwnerLoss += GetCopiesValue(Owner.ListCardInHand, SpellContext.CastingCard, SpellContext.SelectedCard);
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
                if (!Spell.CanActivateEffectsOnTarget(Owner.Effects) || (Owner.Enchant != null && Owner.GetCurrentAbilities(
                    SorcererStreetBattleContext.EffectActivationPhases.Enchant).NeutralizeNextSpell))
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

        private static long GetCopiesValue(List<Card> ListCard, Card CastingCard, Card SelectedCard)
        {
            long Value = 0;
            foreach (Card ActiveCard in ListCard)
            {
                if (ActiveCard != CastingCard && ActiveCard.CardType == SelectedCard.CardType && ActiveCard.Path == SelectedCard.Path)
                {
                    Value += SpellBoardValue.GetCardValueForAI(ActiveCard);
                }
            }
            return Value;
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

                foreach (Card Card in ActivePlayer.ListCardInHand)
                {
                    if (Card != SpellContext.CastingCard)
                    {
                        DicCardCount.TryGetValue(Card.Path, out int Count);
                        DicCardCount[Card.Path] = Count + 1;
                    }
                }
            }

            long Value = 0;
            foreach (Player ActivePlayer in Params.Map.ListPlayer)
            {
                if (ActivePlayer.OnlinePlayerType == OnlinePlayerBase.PlayerTypeNA)
                {
                    continue;
                }

                foreach (Card Card in ActivePlayer.ListCardInHand)
                {
                    if (Card == SpellContext.CastingCard || DicCardCount[Card.Path] < 2)
                    {
                        continue;
                    }

                    if (ActivePlayer.TeamIndex == SpellContext.SpellUser.TeamIndex)
                    {
                        Value -= SpellBoardValue.GetCardValueForAI(Card);
                    }
                    else
                    {
                        Value += SpellBoardValue.GetCardValueForAI(Card);
                    }
                }
            }
            return Value;
        }

        protected override string DoExecuteEffect()
        {
            // If a card appears more than once across all players' hands, destroy every copy in hand.
            if (_CardDestroyType == CardDestroyTypes.DuplicateGlobal)
            {
                return "Destroy " + DestroyDuplicateHandCards() + " Cards";
            }

            BattleCreatureInfo TargetCreature = LocalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                TargetCreature = LocalContext.OpponentCreature;
            }

            Player TargetPlayer = TargetCreature.Owner;
            // The target picker supplies the card to destroy or the card whose copies are destroyed.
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
            List<Card> ListSourceCard = TargetPlayer.ListCardInHand;
            if (_CardLocation != CardLocations.Hand)
            {
                ListSourceCard = TargetPlayer.ListRemainingCardInDeck;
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

            List<Card> ListCardToDestroy = ListEligibleCard;
            if (_CardDestroyType == CardDestroyTypes.Random)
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
            foreach (Card DestroyedCard in ListCardToDestroy)
            {
                if (_CardLocation != CardLocations.Book && TargetPlayer.ListCardInHand.Remove(DestroyedCard))
                {
                    HandCardsDestroyed++;
                }
                if (_CardLocation != CardLocations.Hand)
                {
                    TargetPlayer.ListRemainingCardInDeck.Remove(DestroyedCard);
                }
            }

            if (_RedrawCards && HandCardsDestroyed > 0)
            {
                TargetPlayer.DrawCards(Params, HandCardsDestroyed);
            }
            if (ListCardToDestroy.Count > 0 && LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle && !string.IsNullOrWhiteSpace(BattleAnimation))
            {
                Params.GlobalContext.QueueBattleAnimation(TargetCreature, BattleAnimation, ListCardToDestroy[0]);
            }
            return "Destroy " + ListCardToDestroy.Count + " Cards";
        }

        private string DestroySelectedCard(Player TargetPlayer)
        {
            SpellActivationContext SpellTargets = LocalContext.RequireSelection();
            Player SelectedCardOwner = SpellTargets.Target;
            Card SelectedCard = SpellTargets.SelectedCard;
            bool IsHandCard = SpellTargets.Location == SpellActivationContext.CardLocations.Hand;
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
                if ((_CardLocation == CardLocations.Hand && !IsHandCard) || (_CardLocation == CardLocations.Book && SpellTargets.Location != SpellActivationContext.CardLocations.Book))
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
                Card CastingCard = SpellTargets.CastingCard;
                foreach (Player ActivePlayer in Params.Map.ListPlayer)
                {
                    if (ActivePlayer.Inventory == null)
                    {
                        continue;
                    }
                    if (_CardLocation != CardLocations.Book)
                    {
                        ActivePlayer.ListCardInHand.RemoveAll(Card => Card != CastingCard && Card.CardType == SelectedCard.CardType && Card.Path == SelectedCard.Path);
                    }
                    if (_CardLocation != CardLocations.Hand)
                    {
                        ActivePlayer.ListRemainingCardInDeck.RemoveAll(Card => Card != CastingCard && Card.CardType == SelectedCard.CardType && Card.Path == SelectedCard.Path);
                    }
                }
            }
            return "Destroy " + SelectedCard.Name;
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
                foreach (Card ActiveCard in ActivePlayer.ListCardInHand)
                {
                    DicCardCount.TryGetValue(ActiveCard.Path, out int CardCount);
                    DicCardCount[ActiveCard.Path] = CardCount + 1;
                }
            }

            int CardsDestroyed = 0;
            foreach (Player ActivePlayer in Params.Map.ListPlayer)
            {
                if (ActivePlayer.OnlinePlayerType == OnlinePlayerBase.PlayerTypeNA)
                {
                    continue;
                }
                for (int CardIndex = ActivePlayer.ListCardInHand.Count - 1; CardIndex >= 0; CardIndex--)
                {
                    if (DicCardCount[ActivePlayer.ListCardInHand[CardIndex].Path] > 1)
                    {
                        ActivePlayer.ListCardInHand.RemoveAt(CardIndex);
                        CardsDestroyed++;
                    }
                }
            }
            return CardsDestroyed;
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

        [Category("Effect"), Description("Battle animation played with the first discarded card.")]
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
