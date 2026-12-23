using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A moment of a lasting spell: a Strike of its user hit a creature, the opponent, and its user Dismisses it as a free action, as flames that leave a staff.
    public sealed class SpellDismissedOnHitRequirement : LifeSimRequirement
    {
        public SpellDismissedOnHitRequirement()
            : this(null)
        {
        }

        public SpellDismissedOnHitRequirement(LifeSimCharacterParams Params)
            : base(SpellDismissedOnHitRequirementName, Params)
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
            SpellDismissedOnHitRequirement NewRequirement = new SpellDismissedOnHitRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
