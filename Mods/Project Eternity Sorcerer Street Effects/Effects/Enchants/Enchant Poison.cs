using ProjectEternity.Core.Item;
using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // The creature loses 30% of its maximum HP at the end of battle.
    public sealed class EnchantPoisonEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Poison";

        private string _BattleAnimation = string.Empty;

        public EnchantPoisonEffect()
            : base(Name, false)
        {
        }

        public EnchantPoisonEffect(SorcererStreetBattleParams Params)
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

            long PoisonGoldEstimate = 0;

            if (!Params.Map.GetGlobalCreatureAbilities().DisableEndBattleAbilities)
            {
                PoisonGoldEstimate = ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, -ExpectedCreatureState.MaxHP * 3 / 10, 0);
            }
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, PoisonGoldEstimate);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext);
            SorcererStreetBattleEndRequirement PoisonRequirement = new SorcererStreetBattleEndRequirement(Params);
            PoisonRequirement.RunsWhenDefeatedOrSuppressed = true;
            Target.Enchant = EnchantHelper.CreateEnchant(Name, PoisonRequirement, new PoisonDamageEffect(Params, _BattleAnimation), IconHolder.Icons.sprCreaturePoison);
            const string PoisonMessage = "Afflicted with \"Poison\"";

            if (LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                Params.GlobalContext.AbilityPlayback.QueueAnimation(new BattleCreatureMessage(LocalContext.OpponentCreature, PoisonMessage));
            }

            return PoisonMessage;
        }

        protected override BaseEffect DoCopy()
        {
            EnchantPoisonEffect NewEffect = new EnchantPoisonEffect(Params);

            NewEffect._BattleAnimation = _BattleAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantPoisonEffect SourceEffect = (EnchantPoisonEffect)Copy;

            _BattleAnimation = SourceEffect._BattleAnimation;
        }

        #region Properties

        [Category("Animation")]
        [Description("The animation played on the poisoned creature each time it takes poison damage at the end of a battle. Leave empty to play none.")]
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

    public sealed class PoisonDamageEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Poison Damage";

        private string BattleAnimation;

        public PoisonDamageEffect()
            : this(null)
        {
        }

        public PoisonDamageEffect(SorcererStreetBattleParams Params)
            : this(Params, string.Empty)
        {
        }

        public PoisonDamageEffect(SorcererStreetBattleParams Params, string BattleAnimation)
            : base(Name, false, Params)
        {
            this.BattleAnimation = BattleAnimation;
        }

        protected override void Load(BinaryReader BR)
        {
            BattleAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(BattleAnimation);
        }

        public override bool CanActivate()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            if (!Context.CanUseEndBattleEffects)
            {
                return false;
            }

            return Context.SelfCreature.Creature.CurrentHP > 0;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo Victim = LocalContext.SelfCreature;
            CreatureCard Creature = Victim.Creature;
            int Damage = (int)((long)Creature.MaxHP * 3 / 10);
            if (Damage == 0)
            {
                return null;
            }

            Creature.CurrentHP = Math.Max(0, Creature.CurrentHP - Damage);
            if (BattleAnimation.Length > 0)
            {
                Params.GlobalContext.AbilityPlayback.QueueAnimation(new CreatureAbilityAnimation(Victim, BattleAnimation));
            }

            if (Victim.FinalHP <= 0)
            {
                Params.RemoveDeadBattleCreaturesFromBoard();
            }

            return "Poison Damage";
        }

        protected override BaseEffect DoCopy()
        {
            return new PoisonDamageEffect(Params, BattleAnimation);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PoisonDamageEffect SourceEffect = (PoisonDamageEffect)Copy;

            BattleAnimation = SourceEffect.BattleAnimation;
        }
    }
}
