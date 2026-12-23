using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The holder of the weapon draws the next copy it carries as part of the Strike that throws one, as with shuriken.
    public sealed class WeaponDrawnWithStrikeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Weapon Drawn With Strike";

        public WeaponDrawnWithStrikeEffect()
            : base(Name, false)
        {
        }

        public WeaponDrawnWithStrikeEffect(LifeSimCharacterParams Params)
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
            Params.WeaponPropertiesContext.Weapon.IsDrawnWithStrike = true;

            return "Drawn with the Strike";
        }

        protected override BaseEffect DoCopy()
        {
            return new WeaponDrawnWithStrikeEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
