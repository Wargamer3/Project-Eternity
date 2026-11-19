using ProjectEternity.Core.Item;
using System;
using System.IO;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // The creature loses 30% of its maximum HP at the end of battle.
    public sealed class EnchantPoisonEffect : SorcererStreetCreatureEffect
    {
        public static string Name = "Sorcerer Street Enchant Poison";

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
            long Value = 0;

            if (!Params.Map.GetGlobalCreatureAbilities().DisableEndBattleAbilities)
            {
                Value = ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, -ExpectedCreatureState.MaxHP * 3 / 10, 0);
            }
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, Value);
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext);
            Target.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetBattleEndRequirement(Params), new PoisonDamageEffect(Params), IconHolder.Icons.sprCreaturePoison);
            const string PoisonMessage = "Afflicted with \"Poison\"";

            if (LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                SorcererStreetBattleContext Battle = Params.GlobalContext;
                Battle.AbilityPlayback.DrawMessage.Show(PoisonMessage, LocalContext.OpponentCreature == Battle.DefenderCreature);
            }

            return PoisonMessage;
        }

        protected override BaseEffect DoCopy()
        {
            EnchantPoisonEffect NewEffect = new EnchantPoisonEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }

    public sealed class PoisonDamageEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Poison Damage";

        public PoisonDamageEffect()
            : base(Name, false)
        {
        }

        public PoisonDamageEffect(SorcererStreetBattleParams Params)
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
            SorcererStreetBattleContext Context = Params.GlobalContext;
            if (!Context.CanUseEndBattleEffects)
            {
                return false;
            }

            return Context.SelfCreature.Creature.CurrentHP > 0;
        }

        protected override string DoExecuteEffect()
        {
            BattleCreatureInfo Victim = LocalContext.SelfCreature;
            CreatureCard Creature = Victim.Creature;
            int Damage = (int)((long)Creature.MaxHP * 3 / 10);
            if (Damage == 0)
            {
                return null;
            }

            Creature.CurrentHP = Math.Max(0, Creature.CurrentHP - Damage);
            Params.GlobalContext.QueueBattleAnimation(Victim, "Sorcerer Street/Poison Damage Ability 3D");
            if (Victim.FinalHP <= 0)
            {
                ActionPanelBattleDefenderDefeatedPhase.DestroyDeadCreatures(Params.Map);
            }

            return "Poison Damage";
        }

        protected override BaseEffect DoCopy()
        {
            return new PoisonDamageEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
