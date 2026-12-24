using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Whether a card of the battle has a rarity.
    /// </summary>
    public sealed class CardRarityRequirement : SorcererStreetRequirement
    {
        public enum Targets { SelfCreature, OpponentItem }

        private Targets _Target = Targets.SelfCreature;
        private Card.CardRarities _Rarity = Card.CardRarities.Normal;
        private bool _HasRarity = true;

        public CardRarityRequirement()
            : this(null)
        {
        }

        public CardRarityRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Card Rarity", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _Rarity = (Card.CardRarities)BR.ReadByte();
            _HasRarity = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_Rarity);
            BW.Write(_HasRarity);
        }

        public override bool CanActivatePassive()
        {
            Card TargetCard = Params.GlobalContext.SelfCreature.Creature;
            if (_Target == Targets.OpponentItem)
            {
                TargetCard = Params.GlobalContext.OpponentCreature.Item;
            }

            if (TargetCard == null)
            {
                return false;
            }

            return (TargetCard.Rarity == _Rarity) == _HasRarity;
        }

        public override BaseSkillRequirement Copy()
        {
            CardRarityRequirement NewRequirement = new CardRarityRequirement(Params);
            NewRequirement.CopyMembers(this);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CardRarityRequirement Source = (CardRarityRequirement)Copy;
            _Target = Source._Target;
            _Rarity = Source._Rarity;
            _HasRarity = Source._HasRarity;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The card whose rarity is read.")]
        [DefaultValue(Targets.SelfCreature)]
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

        [Category("Requirement")]
        [Description("The rarity to look for.")]
        [DefaultValue(Card.CardRarities.Normal)]
        public Card.CardRarities Rarity
        {
            get
            {
                return _Rarity;
            }
            set
            {
                _Rarity = value;
            }
        }

        [Category("Requirement")]
        [Description("Whether the card must have the rarity, or must have another one.")]
        [DefaultValue(true)]
        public bool HasRarity
        {
            get
            {
                return _HasRarity;
            }
            set
            {
                _HasRarity = value;
            }
        }

        #endregion
    }
}
