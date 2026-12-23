namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // After a spell moved a creature: the conditions and damage the spell gives when the movement stopped short, or only when a solid stopped it,
    // such as the bludgeoning damage of hitting a wall.
    public sealed class SpellMovementStopRule : CombatPushRule
    {
        private readonly PlayerCharacter SpellUser;
        private readonly StrikeRoll Roll;

        public SpellMovementStopRule(PlayerCharacter SpellUser, StrikeRoll Roll)
        {
            this.SpellUser = SpellUser;
            this.Roll = Roll;
        }

        public override void ApplyPushResult(Skirmish Fight, CombatPushResult Result)
        {
            if (Result.MovedSteps >= Result.RequestedSteps)
            {
                return;
            }

            int Damage = 0;
            foreach (DamagePacket StopPacket in Roll.Packets)
            {
                if (AppliesOnStop(StopPacket.When, Result))
                {
                    int ResistedDamage = FightRoll.ApplyResistance(Result.Target, StopPacket.Type, FightRoll.PacketAmount(StopPacket, 0, false), null, 0, 0);
                    Damage += FightRoll.Hurt(Result.Target, ResistedDamage, false, null);
                }
            }

            if (Damage > 0)
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Result.Target).AddText(" crashed into an obstacle for ").AddNumber(Damage).AddText(" damage."));
            }
            else
            {
                Fight.ReportOutcome(new CombatLogLine().AddText("Something stops ").AddCombatant(Result.Target).AddText(" after ").AddNumber(Result.MovedSteps * 5).AddText(" feet."));
            }

            foreach (RollCondition StopCondition in Roll.Conditions)
            {
                if (AppliesOnStop(StopCondition.When, Result))
                {
                    Result.Target.Combat.TakeCondition(StopCondition, SpellUser);
                }
            }
        }

        private static bool AppliesOnStop(string When, CombatPushResult Result)
        {
            return When == SpellForcedMovement.StoppedWhen || (When == SpellForcedMovement.StoppedBySolidWhen && Result.HitSolid);
        }
    }
}
