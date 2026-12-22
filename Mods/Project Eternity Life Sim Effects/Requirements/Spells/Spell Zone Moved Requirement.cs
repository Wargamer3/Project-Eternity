using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the spell user moved the spell's zone (Spell Zone Move), run once for the creatures it passed over or stopped on, with one roll of its damage.
    public sealed class SpellZoneMovedRequirement : LifeSimRequirement
    {
        public SpellZoneMovedRequirement()
            : this(null)
        {
        }

        public SpellZoneMovedRequirement(LifeSimCharacterParams Params)
            : base(SpellZoneMovedRequirementName, Params)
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
            SpellZoneMovedRequirement NewRequirement = new SpellZoneMovedRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
