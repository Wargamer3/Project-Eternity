using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // Destroys a single card at random from hand of target creature's owner at Battle End
    public sealed class EnchantBulimiaEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Bulimia";

        private string _BattleAnimation = string.Empty;

        public EnchantBulimiaEffect()
            : base(Name, false)
        {
        }

        public EnchantBulimiaEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BattleAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BattleAnimation);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            Player HandReader = ExpectedCreatureState.Owner;
            if (Params.AIEffectPreview.SpellContext != null)
            {
                HandReader = Params.AIEffectPreview.SpellContext.SpellUser;
            }

            long CardValue = SpellBoardValue.GetExpectedHandCardValueForAI(ExpectedCreatureState.Owner, HandReader);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, -Math.Min(CardValue, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, 20, 0)));
            return true;
        }


        protected override string DoExecuteSorcererStreetEffect()
        {
            DestroyCardsEffect Discard = new DestroyCardsEffect(Params)
            {
                CardDestroyType = DestroyCardsEffect.CardDestroyTypes.Random,
                CardLocation = DestroyCardsEffect.CardLocations.Hand,
                NumberOfCards = 1,
                BattleAnimation = _BattleAnimation,
                Target = DestroyCardsEffect.Targets.Self
            };

            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext);
            Enchant Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetAfterBattleRecoveryRequirement(Params), Discard, IconHolder.Icons.sprCreatureBulimia);
            Enchant.Skill.CurrentSkillLevel.ListActivation[0].ListRequirement.Add(new SorcererStreetIsDefendingRequirement(Params));
            Target.Enchant = Enchant;
            return "Bulimia";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantBulimiaEffect NewEffect = new EnchantBulimiaEffect(Params);

            NewEffect._BattleAnimation = _BattleAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantBulimiaEffect SourceEffect = (EnchantBulimiaEffect)Copy;

            _BattleAnimation = SourceEffect._BattleAnimation;
        }

        #region Properties

        [Category("Animation")]
        [Description("The animation that shows the card discarded by Bulimia after a battle. Leave empty to play none.")]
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
