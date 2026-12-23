using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Thrown and missed, the weapon comes back to the hand that threw it, as a boomerang.
    public sealed class WeaponReturnsAfterMissEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Weapon Returns After Miss";

        public WeaponReturnsAfterMissEffect()
            : base(Name, false)
        {
        }

        public WeaponReturnsAfterMissEffect(LifeSimCharacterParams Params)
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
            Params.WeaponPropertiesContext.Weapon.ReturnsAfterMiss = true;

            return "Returns after a miss";
        }

        protected override BaseEffect DoCopy()
        {
            return new WeaponReturnsAfterMissEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
