using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strides of the character can cross thin air to reach the ground on the other side. The Passive Temporary Stride Support effect lets them cross water. Runs at the
    // Refresh Passive Bonuses moment.
    public sealed class PassiveStridesOverAirEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Strides Over Air";

        public PassiveStridesOverAirEffect()
            : base(Name, false)
        {
        }

        public PassiveStridesOverAirEffect(LifeSimCharacterParams Params)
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

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.StridesOverAir = true;
            return "Strides over air";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStridesOverAirEffect NewEffect = new PassiveStridesOverAirEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
