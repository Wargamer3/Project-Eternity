using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Spells cannot change the element of the territory.
    /// </summary>
    public sealed class LandElementLockEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Land Element Lock";

        public LandElementLockEffect()
            : this(null)
        {
        }

        public LandElementLockEffect(SorcererStreetBattleParams Params)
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
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).LandElementLock = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new LandElementLockEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
