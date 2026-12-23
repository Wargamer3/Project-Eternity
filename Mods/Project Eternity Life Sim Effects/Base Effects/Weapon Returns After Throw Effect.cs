using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A weapon thrown flies back to the hand once its Strike is over, hit or miss, as a returning one. It falls in the space of its thrower when no hand is free.
    public sealed class WeaponReturnsAfterThrowEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Weapon Returns After Throw";

        public WeaponReturnsAfterThrowEffect()
            : base(Name, false)
        {
        }

        public WeaponReturnsAfterThrowEffect(LifeSimCharacterParams Params)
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
            Params.WeaponPropertiesContext.Weapon.ReturnsAfterThrow = true;

            return "Returns after a throw";
        }

        protected override BaseEffect DoCopy()
        {
            return new WeaponReturnsAfterThrowEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
