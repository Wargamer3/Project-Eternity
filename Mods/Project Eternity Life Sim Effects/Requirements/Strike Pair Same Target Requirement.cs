using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the two Strikes of the pair were made against the same target.
    public sealed class StrikePairSameTargetRequirement : LifeSimRequirement
    {
        public StrikePairSameTargetRequirement()
            : this(null)
        {
        }

        public StrikePairSameTargetRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Pair Same Target", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Opponent == Params.StrikePairContext.SecondTarget;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikePairSameTargetRequirement NewRequirement = new StrikePairSameTargetRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
