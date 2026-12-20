using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//MHP+20 to target creature (up to a maximum of 100). / Adds Poison.
    public sealed class EnchantMutationEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Mutation";

        public EnchantMutationEffect()
            : base(Name, false)
        {
        }

        public EnchantMutationEffect(SorcererStreetBattleParams Params)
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

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            ExpectedCreatureState.MaxHP = Math.Min(100, ExpectedCreatureState.MaxHP + 20);
            ExpectedCreatureState.HP = Math.Min(ExpectedCreatureState.MaxHP, ExpectedCreatureState.HP + 20);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, -ExpectedCreatureState.MaxHP * 3 / 10, 0));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard Target = LocalContext.SelfCreature.Creature;
            Target.MaxHP = Math.Min(100, Target.MaxHP + 20);
            Target.CurrentHP = Math.Min(Target.MaxHP, Target.CurrentHP + 20);
            SorcererStreetBattleEndRequirement MutationRequirement = new SorcererStreetBattleEndRequirement(Params);
            MutationRequirement.RunsWhenDefeatedOrSuppressed = true;
            Target.Enchant = EnchantHelper.CreateEnchant(Name, MutationRequirement, new PoisonDamageEffect(Params), IconHolder.Icons.sprCreaturePoison);
            return "Mutation";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantMutationEffect NewEffect = new EnchantMutationEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
