using ProjectEternity.Core;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character that would die of a failed recovery check rolls the check again and keeps the new result. Runs at the Would Die moment, after the Death From Recovery
    // Check requirement.
    public sealed class RerollsRecoveryCheckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Rerolls Recovery Check";

        public RerollsRecoveryCheckEffect()
            : base(Name, false)
        {
        }

        public RerollsRecoveryCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CreatureDeath TriggeringDeath = Params.SpellCastContext.Trigger.Death;
            PlayerCharacter Self = Params.BattleContext.Self;
            Self.Combat.DyingValue = TriggeringDeath.DyingValueBeforeCheck;
            string Outcome = FightRoll.RollRecoveryCheck(Self, RandomHelper.Next(20) + 1);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Self).AddText(" rolls the recovery check again. ").AddText(Outcome));
            if (Self.Combat.DyingValue < FightRoll.GetMaximumDying(Self))
            {
                TriggeringDeath.IsPrevented = true;
                TriggeringDeath.KeepsDyingValue = true;
            }

            return "Rolls again";
        }

        protected override BaseEffect DoCopy()
        {
            return new RerollsRecoveryCheckEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
