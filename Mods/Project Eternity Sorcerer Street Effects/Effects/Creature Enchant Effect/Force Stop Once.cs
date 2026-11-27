using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ForceStopOnceEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Force Stop Once";

        public ForceStopOnceEffect()
            : base(Name, false)
        {
        }

        public ForceStopOnceEffect(SorcererStreetBattleParams Params)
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
            CardAbilities Abilities = LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            Abilities.ForceStop = true;
            Abilities.ForceStopOnce = true;
            return "Force Stop Once";
        }

        protected override BaseEffect DoCopy()
        {
            return new ForceStopOnceEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
