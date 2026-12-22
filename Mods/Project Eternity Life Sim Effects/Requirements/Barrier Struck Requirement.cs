using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature Strikes a section of the barrier the spell raised (BarrierStrike), hit or miss: the spell acts on that creature, the opponent, as a wall of
    // mirrors that makes it feel its own blow.
    public sealed class BarrierStruckRequirement : LifeSimRequirement
    {
        public BarrierStruckRequirement()
            : this(null)
        {
        }

        public BarrierStruckRequirement(LifeSimCharacterParams Params)
            : base(BarrierStruckRequirementName, Params)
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
            BarrierStruckRequirement NewRequirement = new BarrierStruckRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
