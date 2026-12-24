using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The territory cannot be invaded by a creature that moves from another land.
    /// </summary>
    public sealed class MovedInvaderProtectionEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Moved Invader Protection";

        public MovedInvaderProtectionEffect()
            : this(null)
        {
        }

        public MovedInvaderProtectionEffect(SorcererStreetBattleParams Params)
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
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).MovedInvaderProtection = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new MovedInvaderProtectionEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
