using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //A creature used as an item gives its abilities to the holder.
    public sealed class UseSupportAbilitiesEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Use Support Abilities";

        public UseSupportAbilitiesEffect()
            : base(Name, false)
        {
        }

        public UseSupportAbilitiesEffect(SorcererStreetBattleParams Params)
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
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).UsesSupportAbilities = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new UseSupportAbilitiesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
