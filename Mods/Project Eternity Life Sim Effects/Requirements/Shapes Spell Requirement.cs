using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment an action that shapes the next spell of its user, as to reach farther, adds to that spell as if it were part of it. What the effects of a spell can do, it can
    // do then. Runs after the skills of the spell.
    public sealed class ShapesSpellRequirement : LifeSimRequirement
    {
        public ShapesSpellRequirement()
            : this(null)
        {
        }

        public ShapesSpellRequirement(LifeSimCharacterParams Params)
            : base(ShapesSpellRequirementName, Params)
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
            ShapesSpellRequirement NewRequirement = new ShapesSpellRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
