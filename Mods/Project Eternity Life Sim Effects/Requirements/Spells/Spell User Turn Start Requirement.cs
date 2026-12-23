using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The start of the spell user's turn while the spell lasts, run once for the creatures in the spell's zone, as blossoms that ease the pains of those among them.
    public sealed class SpellUserTurnStartRequirement : LifeSimRequirement
    {
        public SpellUserTurnStartRequirement()
            : this(null)
        {
        }

        public SpellUserTurnStartRequirement(LifeSimCharacterParams Params)
            : base(SpellUserTurnStartRequirementName, Params)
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
            SpellUserTurnStartRequirement NewRequirement = new SpellUserTurnStartRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
