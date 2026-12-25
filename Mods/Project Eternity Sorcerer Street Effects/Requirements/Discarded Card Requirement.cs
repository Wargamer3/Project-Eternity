using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The right kind of card was discarded to pay for the creature or the spell.
    /// </summary>
    public sealed class DiscardedCardRequirement : SorcererStreetRequirement
    {
        public enum CardKinds { FireCreature, WaterCreature, EarthCreature, AirCreature, Creature, Item, Spell, SingleFlashSpell, EnchantmentSpell, SameCard }

        private CardKinds _CardKind = CardKinds.Creature;

        public DiscardedCardRequirement()
            : this(null)
        {
        }

        public DiscardedCardRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Discarded Card", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CardKind = (CardKinds)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_CardKind);
        }

        public override bool CanActivatePassive()
        {
            SpellActivationContext DiscardContext = Params.GlobalContext.SpellContext;
            if (DiscardContext == null || DiscardContext.ListDiscardedCard == null)
            {
                return false;
            }

            foreach (Card DiscardedCard in DiscardContext.ListDiscardedCard)
            {
                if (IsRequiredCard(DiscardedCard, DiscardContext.CastingCard))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsRequiredCard(Card DiscardedCard, Card PaidCard)
        {
            switch (_CardKind)
            {
                case CardKinds.FireCreature:
                    return DiscardedCard.HasElement(CreatureCard.ElementalAffinity.Fire);

                case CardKinds.WaterCreature:
                    return DiscardedCard.HasElement(CreatureCard.ElementalAffinity.Water);

                case CardKinds.EarthCreature:
                    return DiscardedCard.HasElement(CreatureCard.ElementalAffinity.Earth);

                case CardKinds.AirCreature:
                    return DiscardedCard.HasElement(CreatureCard.ElementalAffinity.Air);

                case CardKinds.Creature:
                    return DiscardedCard.CardType == CreatureCard.CreatureCardType;

                case CardKinds.Item:
                    return DiscardedCard.CardType == ItemCard.ItemCardType;

                case CardKinds.Spell:
                    return DiscardedCard.CardType == SpellCard.SpellCardType;

                case CardKinds.SingleFlashSpell:
                    return DiscardedCard.IsSpellOfType(SpellCard.SpellTypes.SingleFlash);

                case CardKinds.EnchantmentSpell:
                    return DiscardedCard.IsSpellOfType(SpellCard.SpellTypes.SingleEnchant) || DiscardedCard.IsSpellOfType(SpellCard.SpellTypes.MultiEnchant);

                default:
                    return DiscardedCard.CardType == PaidCard.CardType && DiscardedCard.Path == PaidCard.Path;
            }
        }

        public override BaseSkillRequirement Copy()
        {
            DiscardedCardRequirement NewRequirement = new DiscardedCardRequirement(Params);
            NewRequirement.CopyMembers(this);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            DiscardedCardRequirement Source = (DiscardedCardRequirement)Copy;
            _CardKind = Source._CardKind;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The kind of card that must be discarded.")]
        [DefaultValue(CardKinds.Creature)]
        public CardKinds CardKind
        {
            get
            {
                return _CardKind;
            }
            set
            {
                _CardKind = value;
            }
        }

        #endregion
    }
}
