using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent has a harmful condition that lasts some rounds and that nothing made last longer yet, as one the Spell Prolongs Condition effect can act on.
    public sealed class OpponentTimedConditionRequirement : LifeSimRequirement
    {
        public OpponentTimedConditionRequirement()
            : this(null)
        {
        }

        public OpponentTimedConditionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Timed Condition", Params)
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
            return SpellProlongedConditionFollowUp.GetWorstCondition(Params.BattleContext.Opponent) != null;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentTimedConditionRequirement NewRequirement = new OpponentTimedConditionRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
