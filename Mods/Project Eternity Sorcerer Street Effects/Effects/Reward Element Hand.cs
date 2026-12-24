using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The spell user gains gold with a creature of each element in hand, or draws cards.
    /// </summary>
    public sealed class RewardElementHandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Reward Element Hand";

        private int _Gold = 500;
        private int _DrawnCards = 2;

        public RewardElementHandEffect()
            : this(null)
        {
        }

        public RewardElementHandEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Gold = BR.ReadInt32();
            _DrawnCards = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Gold);
            BW.Write(_DrawnCards);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }


            if (HoldsEveryElement(SpellContext.SpellUser))
            {
                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(_Gold);
            }
            else
            {
                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(_DrawnCards * SpellBoardValue.GetExpectedDrawValue(SpellContext.SpellUser.ListRemainingCardInDeck));
            }

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player SpellUser = LocalContext.SpellContext.SpellUser;
            if (!HoldsEveryElement(SpellUser))
            {
                SpellUser.DrawCards(Params, _DrawnCards);
                return "Drew " + _DrawnCards + " Cards";
            }

            SpellUser.Gold += _Gold;
            Params.Map.UpdateTotalMagic();
            return "Acquired " + _Gold + "G";
        }

        private static bool HoldsEveryElement(Player SpellUser)
        {
            foreach (CreatureCard.ElementalAffinity RequiredElement in SymbolMarket.Elements)
            {
                if (!HoldsElement(SpellUser, RequiredElement))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool HoldsElement(Player SpellUser, CreatureCard.ElementalAffinity RequiredElement)
        {
            for (int C = 0; C < SpellUser.ListCardInHand.Count; C++)
            {
                CreatureCard HandCreature = SpellUser.GetCreatureInHand(C);
                if (HandCreature != null
                    && Array.IndexOf(HandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity, RequiredElement) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        protected override BaseEffect DoCopy()
        {
            RewardElementHandEffect NewEffect = new RewardElementHandEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RewardElementHandEffect Source = (RewardElementHandEffect)Copy;
            _Gold = Source._Gold;
            _DrawnCards = Source._DrawnCards;
        }

        #region Properties

        [Category("Effects")]
        [Description("The gold gained with a creature of each element.")]
        [DefaultValue(500)]
        public int Gold
        {
            get
            {
                return _Gold;
            }
            set
            {
                _Gold = value;
            }
        }

        [Category("Effects")]
        [Description("The number of cards drawn otherwise.")]
        [DefaultValue(2)]
        public int DrawnCards
        {
            get
            {
                return _DrawnCards;
            }
            set
            {
                _DrawnCards = value;
            }
        }

        #endregion
    }
}
