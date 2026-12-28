using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature ended a condition of the spell with the actions that end it, as one that kills the bird haunting it: the spell acts on it then.
    public sealed class SpellConditionWorkedOffRequirement : LifeSimRequirement
    {
        public SpellConditionWorkedOffRequirement()
            : this(null)
        {
        }

        public SpellConditionWorkedOffRequirement(LifeSimCharacterParams Params)
            : base(SpellConditionWorkedOffRequirementName, Params)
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
            SpellConditionWorkedOffRequirement NewRequirement = new SpellConditionWorkedOffRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
