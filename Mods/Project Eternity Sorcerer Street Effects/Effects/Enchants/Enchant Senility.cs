using System;
using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Target creature is destroyed at Battle End.
    public sealed class EnchantSenilityEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Senility";

        private string _BattleAnimation = string.Empty;

        public EnchantSenilityEffect()
            : base(Name, false)
        {
        }

        public EnchantSenilityEffect(SorcererStreetBattleParams Params)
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

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, -ExpectedCreatureState.HP, -ExpectedCreatureState.ST));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext);
            if (Target.CurrentHP <= 0 || (LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle && Target != LocalContext.DefenderCreature.Creature))
            {
                return "Cannot Add Senility";
            }

            SenilityDeathEffect DeathEffect = new SenilityDeathEffect(Params, Params.GlobalContext.BattleNumber, _BattleAnimation);
            Texture2D Icon = IconHolder.Icons.sprCreatureSenility;
            SorcererStreetBattleEndRequirement SenilityRequirement = new SorcererStreetBattleEndRequirement(Params);
            SenilityRequirement.RunsWhenDefeatedOrSuppressed = true;
            Target.Enchant = EnchantHelper.CreateEnchant(Name, SenilityRequirement, DeathEffect, Icon);
            return "Senility";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantSenilityEffect NewEffect = new EnchantSenilityEffect(Params);

            NewEffect._BattleAnimation = _BattleAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantSenilityEffect SourceEffect = (EnchantSenilityEffect)Copy;

            _BattleAnimation = SourceEffect._BattleAnimation;
        }

        #region Properties

        [Category("Animation")]
        [Description("The animation played on the creature when Senility destroys it at the end of a battle. Leave empty to play none.")]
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

    public sealed class SenilityDeathEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Senility Death";
        private int BattleNumberWhenApplied;
        private string BattleAnimation;

        public SenilityDeathEffect()
            : this(null)
        {
        }

        public SenilityDeathEffect(SorcererStreetBattleParams Params)
            : this(Params, 0, string.Empty)
        {
        }

        public SenilityDeathEffect(SorcererStreetBattleParams Params, int BattleNumberWhenApplied, string BattleAnimation)
            : base(Name, false, Params)
        {
            this.BattleNumberWhenApplied = BattleNumberWhenApplied;
            this.BattleAnimation = BattleAnimation;
        }

        protected override void Load(BinaryReader BR)
        {
            BattleNumberWhenApplied = BR.ReadInt32();
            BattleAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(BattleNumberWhenApplied);
            BW.Write(BattleAnimation);
        }

        public override bool CanActivate()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            BattleCreatureInfo Defender = Context.DefenderCreature;
            if (Context.SelfCreature != Defender || !Context.CanUseEndBattleEffects || Defender.FinalHP <= 0 || Context.BattleNumber <= BattleNumberWhenApplied)
            {
                return false;
            }

            return !Defender.Creature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Battle);
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo Defender = LocalContext.SelfCreature;
            Defender.Creature.CurrentHP = 0;
            Defender.LandHP = 0;
            Defender.BonusHP = 0;
            if (BattleAnimation.Length > 0)
            {
                Params.GlobalContext.AbilityPlayback.QueueAnimation(new CreatureAbilityAnimation(Defender, BattleAnimation));
            }

            Params.RemoveDeadBattleCreaturesFromBoard();
            return "Senility Death";
        }

        protected override BaseEffect DoCopy()
        {
            return new SenilityDeathEffect(Params, BattleNumberWhenApplied, BattleAnimation);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SenilityDeathEffect Effect = (SenilityDeathEffect)Copy;
            BattleNumberWhenApplied = Effect.BattleNumberWhenApplied;
            BattleAnimation = Effect.BattleAnimation;
        }
    }
}
