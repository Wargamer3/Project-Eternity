using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a cast reaches a creature, before its save, run for each creature the spell affects, which is the opponent: what the effects give then goes to that
    // creature alone, besides what the Spell Cast moment gives every creature, as metal that also poisons plants. With no defense, it applies without a save.
    public sealed class SpellCreatureReachedRequirement : LifeSimRequirement
    {
        public SpellCreatureReachedRequirement()
            : this(null)
        {
        }

        public SpellCreatureReachedRequirement(LifeSimCharacterParams Params)
            : base(SpellCreatureReachedRequirementName, Params)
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
            SpellCreatureReachedRequirement NewRequirement = new SpellCreatureReachedRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
