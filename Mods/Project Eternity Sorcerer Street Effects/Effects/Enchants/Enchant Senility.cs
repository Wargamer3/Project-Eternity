using System;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Target creature is destroyed at Battle End.
    public sealed class EnchantSenilityEffect : SorcererStreetCreatureEffect
    {
        public static string Name = "Sorcerer Street Enchant Senility";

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
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, -ExpectedCreatureState.HP, -ExpectedCreatureState.ST));
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext);
            if (Target.CurrentHP <= 0 || (LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle && Target != LocalContext.DefenderCreature.Creature))
            {
                return "Cannot Add Senility";
            }

            // A newly applied Senility enchant starts taking effect in the next battle.
            SenilityDeathEffect DeathEffect = new SenilityDeathEffect(Params, Params.GlobalContext.BattleNumber);
            Texture2D Icon = IconHolder.Icons.sprCreatureSenility;
            Target.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetBattleEndRequirement(Params), DeathEffect, Icon);
            return "Senility";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantSenilityEffect NewEffect = new EnchantSenilityEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }

    }

    public sealed class SenilityDeathEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Senility Death";
        private int BattleNumberWhenApplied;

        public SenilityDeathEffect()
            : this(null)
        {
        }

        public SenilityDeathEffect(SorcererStreetBattleParams Params)
            : this(Params, 0)
        {
        }

        public SenilityDeathEffect(SorcererStreetBattleParams Params, int BattleNumberWhenApplied)
            : base(Name, false, Params)
        {
            this.BattleNumberWhenApplied = BattleNumberWhenApplied;
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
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

        protected override string DoExecuteEffect()
        {
            BattleCreatureInfo Defender = LocalContext.SelfCreature;
            Defender.Creature.CurrentHP = 0;
            Defender.LandHP = 0;
            Defender.BonusHP = 0;
            Params.GlobalContext.QueueBattleAnimation(Defender, "Sorcerer Street/Senility Death Ability 3D");
            ActionPanelBattleDefenderDefeatedPhase.DestroyDeadCreatures(Params.Map);
            return "Senility Death";
        }

        protected override BaseEffect DoCopy()
        {
            return new SenilityDeathEffect(Params, BattleNumberWhenApplied);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SenilityDeathEffect Effect = (SenilityDeathEffect)Copy;
            BattleNumberWhenApplied = Effect.BattleNumberWhenApplied;
        }
    }
}
