using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character starts its turn in a fight. The opponent is the character itself.
    public sealed class StartsTurnRequirement : LifeSimRequirement
    {
        public StartsTurnRequirement()
            : this(null)
        {
        }

        public StartsTurnRequirement(LifeSimCharacterParams Params)
            : base(StartsTurnRequirementName, Params)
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
            StartsTurnRequirement NewRequirement = new StartsTurnRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
