namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // After a spell moved a creature: the conditions and damage the spell gives when the movement stopped short, or only when a solid stopped it,
    // such as the bludgeoning damage of hitting a wall.
    public sealed class SpellMovementStopRule : CombatPushRule
    {
        private const int StepFeet = 5;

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
                    int StopDamage = FightRoll.PacketAmount(StopPacket, 0, false);
                    if (StopPacket.When == SpellForcedMovement.StoppedBySolidPerFootWhen)
                    {
                        StopDamage *= (Result.RequestedSteps - Result.MovedSteps) * StepFeet;
                    }

                    int ResistedDamage = FightRoll.ApplyResistance(Result.Target, StopPacket.Type, StopDamage, Roll);
                    Damage += FightRoll.Hurt(Result.Target, ResistedDamage, false, null);
                }
            }

            if (Damage > 0)
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Result.Target).AddText(" crashed into an obstacle for ").AddNumber(Damage).AddText(" damage."));
            }
            else if (Result.BlockingCombatant != SpellUser)
            {
                Fight.ReportOutcome(new CombatLogLine().AddText("Something stops ").AddCombatant(Result.Target).AddText(" after ").AddNumber(Result.MovedSteps * StepFeet).AddText(" feet."));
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
            bool NeedsSolid = When == SpellForcedMovement.StoppedBySolidWhen || When == SpellForcedMovement.StoppedBySolidPerFootWhen;
            return When == SpellForcedMovement.StoppedWhen || (NeedsSolid && Result.HitSolid);
        }
    }
}
