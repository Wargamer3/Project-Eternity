using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature that holds the weapon is quickened: it has one more action each turn, which it can only use to Strike with the weapon.
    public sealed class WeaponQuickenedStrikeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Weapon Quickened Strike";

        public WeaponQuickenedStrikeEffect()
            : base(Name, false)
        {
        }

        public WeaponQuickenedStrikeEffect(LifeSimCharacterParams Params)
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
            Params.WeaponPropertiesContext.Weapon.GivesQuickenedStrike = true;

            return "Quickened for its Strikes";
        }

        protected override BaseEffect DoCopy()
        {
            return new WeaponQuickenedStrikeEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
