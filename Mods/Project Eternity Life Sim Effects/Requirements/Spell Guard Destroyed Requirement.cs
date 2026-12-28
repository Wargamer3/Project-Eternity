using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The guardian the spell made was destroyed, as a gem that shatters: the spell acts on the creature whose blow did it, before it ends.
    public sealed class SpellGuardDestroyedRequirement : LifeSimRequirement
    {
        public SpellGuardDestroyedRequirement()
            : this(null)
        {
        }

        public SpellGuardDestroyedRequirement(LifeSimCharacterParams Params)
            : base(SpellGuardDestroyedRequirementName, Params)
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
            SpellGuardDestroyedRequirement NewRequirement = new SpellGuardDestroyedRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
