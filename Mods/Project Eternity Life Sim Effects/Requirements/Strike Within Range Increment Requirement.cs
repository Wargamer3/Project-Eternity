using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the target of a ranged Strike stands within the first range increment of its weapon.
    public sealed class StrikeWithinRangeIncrementRequirement : LifeSimRequirement
    {
        public StrikeWithinRangeIncrementRequirement()
            : this(null)
        {
        }

        public StrikeWithinRangeIncrementRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Within Range Increment", Params)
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
            StrikeRoll Roll = Params.BattleContext.Roll;
            return Roll.IsRanged() && PracticeMath.RangeCircumstancePenalty(Roll.Distance, Roll.Weapon.GetRangeIncrementFeet(), Params.BattleContext.Self.Combat.FarShot, 1) == 0;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWithinRangeIncrementRequirement NewRequirement = new StrikeWithinRangeIncrementRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
