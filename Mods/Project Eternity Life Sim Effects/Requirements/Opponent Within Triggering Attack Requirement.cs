using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the attack of the Strike that triggered the reaction can reach the creature checked, as one a nimble target sends at its neighbor.
    public sealed class OpponentWithinTriggeringAttackRequirement : LifeSimRequirement
    {
        public OpponentWithinTriggeringAttackRequirement()
            : this(null)
        {
        }

        public OpponentWithinTriggeringAttackRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Within Triggering Attack", Params)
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
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            return Trigger.StrikeWeapon != null && Strike.ReachesWithAttack(Trigger.TriggeringCreature, Params.BattleContext.Opponent, Trigger.StrikeWeapon, Params.TargetedAttackContext.IsRanged);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentWithinTriggeringAttackRequirement NewRequirement = new OpponentWithinTriggeringAttackRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
