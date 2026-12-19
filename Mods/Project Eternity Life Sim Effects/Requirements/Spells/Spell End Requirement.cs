using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the spell ends for a creature it affects: its skills add what the spell deals and gives that creature then, such as the crush of ground it still holds.
    public sealed class SpellEndRequirement : LifeSimRequirement
    {
        public SpellEndRequirement()
            : this(null)
        {
        }

        public SpellEndRequirement(LifeSimCharacterParams Params)
            : base(SpellEndRequirementName, Params)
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
            SpellEndRequirement NewRequirement = new SpellEndRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
