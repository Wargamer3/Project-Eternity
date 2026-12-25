using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character ends its turn in a fight. The opponent is the character itself.
    public sealed class EndsTurnRequirement : LifeSimRequirement
    {
        public EndsTurnRequirement()
            : this(null)
        {
        }

        public EndsTurnRequirement(LifeSimCharacterParams Params)
            : base(EndsTurnRequirementName, Params)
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
            EndsTurnRequirement NewRequirement = new EndsTurnRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
