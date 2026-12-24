using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature can move to any enemy land whose creature does not match the element of the land.
    /// </summary>
    public sealed class MismatchedCreatureTravelEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Mismatched Creature Travel";

        public MismatchedCreatureTravelEffect()
            : this(null)
        {
        }

        public MismatchedCreatureTravelEffect(SorcererStreetBattleParams Params)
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
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).TravelsToMismatchedCreatures = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new MismatchedCreatureTravelEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
