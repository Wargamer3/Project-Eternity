using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the spell user Dismisses the spell, run for each creature it affects before it ends, as a mark that bursts.
    public sealed class SpellDismissRequirement : LifeSimRequirement
    {
        public SpellDismissRequirement()
            : this(null)
        {
        }

        public SpellDismissRequirement(LifeSimCharacterParams Params)
            : base(SpellDismissRequirementName, Params)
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
            SpellDismissRequirement NewRequirement = new SpellDismissRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
