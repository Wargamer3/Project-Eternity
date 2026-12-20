using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // The enchanted creature takes 30% of the damage it deals to its opponent with a normal attack.
    public sealed class EnchantConfusionEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Confusion";

        public EnchantConfusionEffect()
            : base(Name, false)
        {
        }

        public EnchantConfusionEffect(SorcererStreetBattleParams Params)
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

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext);
            SelfDamageAfterHitEffect Penalty = new SelfDamageAfterHitEffect(Params)
            {
                Percent = 30,
                UntilEnchantRemoved = true
            };

            Target.Enchant = EnchantHelper.CreatePassiveEnchant(Name, Penalty, IconHolder.Icons.sprCreatureBulimia);

            SelfDamageAfterHitEffect.SetSelfDamageAfterHitModifier(Target, LocalContext.EffectActivationPhase, Penalty.Percent, Target.Enchant);

            if (LocalContext.InvaderCreature != null)
            {
                SelfDamageAfterHitEffect.SetSelfDamageAfterHitModifier(Target, SorcererStreetBattleContext.EffectActivationPhases.Battle, Penalty.Percent, Target.Enchant);
            }

            return "Afflicted with \"Confusion\"";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantConfusionEffect NewEffect = new EnchantConfusionEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
