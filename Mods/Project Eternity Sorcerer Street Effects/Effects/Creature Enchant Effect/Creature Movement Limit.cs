using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The creature cannot be moved by its owner.
    public sealed class CreatureMovementLimitEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Creature Movement Limit";

        public CreatureMovementLimitEffect()
            : base(Name, false)
        {
        }

        public CreatureMovementLimitEffect(SorcererStreetBattleParams Params)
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
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).MovementLimit = true;
            return "Creature Movement Limit";
        }

        protected override BaseEffect DoCopy()
        {
            return new CreatureMovementLimitEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
