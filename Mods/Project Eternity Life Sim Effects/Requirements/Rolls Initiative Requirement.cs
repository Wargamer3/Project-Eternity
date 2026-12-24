using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character rolls initiative, before the first turn of the fight.
    public sealed class RollsInitiativeRequirement : LifeSimRequirement
    {
        public RollsInitiativeRequirement()
            : this(null)
        {
        }

        public RollsInitiativeRequirement(LifeSimCharacterParams Params)
            : base(RollsInitiativeRequirementName, Params)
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
            RollsInitiativeRequirement NewRequirement = new RollsInitiativeRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
