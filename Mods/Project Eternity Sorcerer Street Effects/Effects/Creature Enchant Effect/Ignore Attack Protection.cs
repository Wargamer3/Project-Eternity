using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class IgnoreAttackProtectionEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Ignore Attack Protection";

        public IgnoreAttackProtectionEffect()
            : this(null)
        {
        }

        public IgnoreAttackProtectionEffect(SorcererStreetBattleParams Params)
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
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).IgnoresAttackProtection = true;
            return "Ignores Neutralization And Reflection";
        }

        protected override BaseEffect DoCopy()
        {
            return new IgnoreAttackProtectionEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
