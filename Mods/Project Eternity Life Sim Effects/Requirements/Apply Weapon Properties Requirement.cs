using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the traits of a weapon are read: their effects give the weapon its properties.
    public sealed class ApplyWeaponPropertiesRequirement : LifeSimRequirement
    {
        public ApplyWeaponPropertiesRequirement()
            : this(null)
        {
        }

        public ApplyWeaponPropertiesRequirement(LifeSimCharacterParams Params)
            : base(ApplyWeaponPropertiesRequirementName, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            ApplyWeaponPropertiesRequirement NewRequirement = new ApplyWeaponPropertiesRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
