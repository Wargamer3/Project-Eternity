using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character completed the last action of its turn, before the turn ends: it alone is asked.
    public sealed class CompletesLastActionRequirement : LifeSimRequirement
    {
        public CompletesLastActionRequirement()
            : this(null)
        {
        }

        public CompletesLastActionRequirement(LifeSimCharacterParams Params)
            : base(CompletesLastActionRequirementName, Params)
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
            CompletesLastActionRequirement NewRequirement = new CompletesLastActionRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
