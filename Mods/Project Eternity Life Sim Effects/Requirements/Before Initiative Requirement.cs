using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment before initiative is rolled, once for each other combatant: the opponent.
    public sealed class BeforeInitiativeRequirement : LifeSimRequirement
    {
        public BeforeInitiativeRequirement()
            : this(null)
        {
        }

        public BeforeInitiativeRequirement(LifeSimCharacterParams Params)
            : base(BeforeInitiativeRequirementName, Params)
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
            BeforeInitiativeRequirement NewRequirement = new BeforeInitiativeRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
