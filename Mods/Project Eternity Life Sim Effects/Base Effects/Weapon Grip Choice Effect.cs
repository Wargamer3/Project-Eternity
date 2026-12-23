using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The holder of the weapon chooses to hold it in one hand or in both, as a bastard sword.
    public sealed class WeaponGripChoiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Weapon Grip Choice";

        public WeaponGripChoiceEffect()
            : base(Name, false)
        {
        }

        public WeaponGripChoiceEffect(LifeSimCharacterParams Params)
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
            Params.WeaponPropertiesContext.Weapon.HasGripChoice = true;

            return "Held in one or two hands";
        }

        protected override BaseEffect DoCopy()
        {
            return new WeaponGripChoiceEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
