using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CardsAvailableToDrawRequirement : SorcererStreetRequirement
    {

        public enum DrawCounts { Fixed, Hand }

        private byte _NumberOfCards = (byte)0;
        private DrawCounts _DrawCount = DrawCounts.Fixed;

        public CardsAvailableToDrawRequirement()
            : this(null)
        {
        }

        public CardsAvailableToDrawRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Cards Available To Draw", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _NumberOfCards = BR.ReadByte();
            _DrawCount = (DrawCounts)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_NumberOfCards);
            BW.Write((byte)_DrawCount);
        }

        public override bool CanActivatePassive()
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            Player DrawingPlayer = SpellContext.Target;
            if (DrawingPlayer.ListCardInDeck.Count > 0)
            {
                return true;
            }

            int RequiredCardCount = _NumberOfCards;
            if (_DrawCount == DrawCounts.Hand)
            {
                RequiredCardCount = 0;
                foreach (Card CardInHand in DrawingPlayer.ListCardInHand)
                {
                    if (CardInHand != SpellContext.CastingCard)
                    {
                        RequiredCardCount++;
                    }
                }
            }
            return DrawingPlayer.ListRemainingCardInDeck.Count >= RequiredCardCount;
        }

        public override BaseSkillRequirement Copy()
        {
            CardsAvailableToDrawRequirement NewRequirement = new CardsAvailableToDrawRequirement(Params);
            NewRequirement.CopyMembers(this);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CardsAvailableToDrawRequirement CopyRequirement = (CardsAvailableToDrawRequirement)Copy;
            _NumberOfCards = CopyRequirement._NumberOfCards;
            _DrawCount = CopyRequirement._DrawCount;
        }

        #region Properties

        [Category("Requirement"),
        Description("Minimum cards that must be drawable."),
        DefaultValue((byte)0)]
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

        [Category("Requirement"),
        Description("Use a fixed count or the hand excluding the casting card."),
        DefaultValue(DrawCounts.Fixed)]
        public DrawCounts DrawCount
        {
            get
            {
                return _DrawCount;
            }
            set
            {
                _DrawCount = value;
            }
        }

        #endregion
    }
}
