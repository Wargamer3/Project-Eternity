using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature the spell lets cross spaces (Spell Crosses Spaces) has passed through the space of an enemy: its skills add what the spell deals and gives that enemy.
    public sealed class SpellSpaceCrossedRequirement : LifeSimRequirement
    {
        public SpellSpaceCrossedRequirement()
            : this(null)
        {
        }

        public SpellSpaceCrossedRequirement(LifeSimCharacterParams Params)
            : base(SpellSpaceCrossedRequirementName, Params)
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
            SpellSpaceCrossedRequirement NewRequirement = new SpellSpaceCrossedRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
