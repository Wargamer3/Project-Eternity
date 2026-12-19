using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class BeforeStrikeRollRequirement : LifeSimRequirement
    {
        public BeforeStrikeRollRequirement()
            : this(null)
        {
        }

        public BeforeStrikeRollRequirement(LifeSimCharacterParams Params)
            : base(BeforeStrikeRollRequirementName, Params)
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
            BeforeStrikeRollRequirement NewRequirement = new BeforeStrikeRollRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
