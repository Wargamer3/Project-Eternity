using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class BeforeStrikeDamageRequirement : LifeSimRequirement
    {
        public BeforeStrikeDamageRequirement()
            : this(null)
        {
        }

        public BeforeStrikeDamageRequirement(LifeSimCharacterParams Params)
            : base(BeforeStrikeDamageRequirementName, Params)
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
            BeforeStrikeDamageRequirement NewRequirement = new BeforeStrikeDamageRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
