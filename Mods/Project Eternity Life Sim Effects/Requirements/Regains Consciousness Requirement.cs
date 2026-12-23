using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature that was dying wakes up: every creature of the fight is asked, the waking one first, the waking creature its opponent and the triggering creature.
    public sealed class RegainsConsciousnessRequirement : LifeSimRequirement
    {
        public RegainsConsciousnessRequirement()
            : this(null)
        {
        }

        public RegainsConsciousnessRequirement(LifeSimCharacterParams Params)
            : base(RegainsConsciousnessRequirementName, Params)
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
            RegainsConsciousnessRequirement NewRequirement = new RegainsConsciousnessRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
