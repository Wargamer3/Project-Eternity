using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment just before the first Strike of a pair activity of the character, against its first target.
    public sealed class BeforeStrikePairRequirement : LifeSimRequirement
    {
        public BeforeStrikePairRequirement()
            : this(null)
        {
        }

        public BeforeStrikePairRequirement(LifeSimCharacterParams Params)
            : base(BeforeStrikePairRequirementName, Params)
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
            BeforeStrikePairRequirement NewRequirement = new BeforeStrikePairRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
