using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //In battles on the creature's land, neither creature receives ST from the creatures on adjacent lands.
    public sealed class AdjacentSupportLimitEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Adjacent Support Limit";

        public AdjacentSupportLimitEffect()
            : base(Name, false)
        {
        }

        public AdjacentSupportLimitEffect(SorcererStreetBattleParams Params)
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
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).AdjacentSupportLimit = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new AdjacentSupportLimitEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
