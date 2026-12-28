using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An attack against a creature the spell affects was lost to its flat check: the spell acts on the attacker, as scarves that hold its weapon.
    public sealed class SpellStopsAttackRequirement : LifeSimRequirement
    {
        public SpellStopsAttackRequirement()
            : this(null)
        {
        }

        public SpellStopsAttackRequirement(LifeSimCharacterParams Params)
            : base(SpellStopsAttackRequirementName, Params)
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
            SpellStopsAttackRequirement NewRequirement = new SpellStopsAttackRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
