using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Gains Condition moment, valid when a foe within the reach of the character gave it the condition, as one that knocks it down.
    public sealed class GainedConditionFromFoeInReachRequirement : LifeSimRequirement
    {
        public GainedConditionFromFoeInReachRequirement()
            : this(null)
        {
        }

        public GainedConditionFromFoeInReachRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Gained Condition From Foe In Reach", Params)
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
            PlayerCharacter Self = Params.BattleContext.Self;
            PlayerCharacter OriginCreature = Params.SpellCastContext.Trigger.GainedCondition.OriginCreature;
            return OriginCreature != null && Params.BattleContext.Fight.Relations.IsHostile(Self, OriginCreature)
                && CombatFrame.Distance(Self, OriginCreature) <= OverworldEncounter.GetMeleeReachUnits(Self, OriginCreature, null);
        }

        public override BaseSkillRequirement Copy()
        {
            GainedConditionFromFoeInReachRequirement NewRequirement = new GainedConditionFromFoeInReachRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
