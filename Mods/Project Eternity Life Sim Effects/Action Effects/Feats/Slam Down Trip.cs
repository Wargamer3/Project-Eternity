using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The Trip of Slam Down, made once its Strike hit and dealt damage. It uses the attack penalty of the Strike, and both count toward the penalty after it.
    /// With Crashing Slam the Trip is a critical success without a check, and a two-handed weapon deals its own damage die instead of the d6.
    /// </summary>
    public sealed class SlamDownTrip : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly EncounterStrike SlamStrike;
        private readonly bool AutomaticCriticalTrip;

        public SlamDownTrip(Skirmish Fight, EncounterStrike SlamStrike, bool AutomaticCriticalTrip)
        {
            this.Fight = Fight;
            this.SlamStrike = SlamStrike;
            this.AutomaticCriticalTrip = AutomaticCriticalTrip;
        }

        public override void PlayStages()
        {
            if (!SlamStrike.IsComplete)
            {
                return;
            }

            IsComplete = true;
            PlayerCharacter SlamUser = SlamStrike.Context.Attacker;
            PlayerCharacter Target = SlamStrike.Context.Target;
            StrikeRoll Roll = SlamStrike.Context.Roll;
            if (!Roll.Hit || SlamStrike.DamageDealt <= 0 || Target.CurrentHP <= 0 || !AthleticsManeuverRules.IsWithinSizeLimit(SlamUser, Target))
            {
                return;
            }

            SlamUser.Combat.CountAttack(Target);
            StrikeDegree Degree = StrikeDegree.CriticalSuccess;
            if (!AutomaticCriticalTrip)
            {
                int DC = Target.Combat.GetForcedMovementDefenseDC(SaveDifficulty.GetManeuverDC(Target, "Reflex", "Trip"));
                int Bonus = AthleticsManeuverRules.GetAthleticsModifier(SlamUser, SlamStrike.Context.Attack, RollNames.Trip);
                Degree = LifeSimCombatOperations.RollSkillCheckAgainst(SlamUser, Target, "Athletics", RandomHelper.Next(20) + 1, Bonus, Roll.UntypedPenalty, DC);
            }

            if (Degree == StrikeDegree.CriticalSuccess || Degree == StrikeDegree.Success)
            {
                Target.Combat.KnockProne(SlamUser);
            }
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                LifeSimCombatOperations.ApplyDamage(Target, "Bludgeoning", RandomHelper.Next(GetCriticalTripDieFaces()) + 1);
            }
            else if (Degree == StrikeDegree.CriticalFailure)
            {
                SlamUser.Combat.Prone = true;
            }

            Fight.ReportOutcome(new CombatLogLine().AddAction("Trip").AddText(": ").AddDegree(Degree).AddText("."));
        }

        private int GetCriticalTripDieFaces()
        {
            if (AutomaticCriticalTrip && SlamStrike.Context.Attack.HandType == Weapon.HandTypes.TwoHands)
            {
                return SlamStrike.Context.Roll.DiceFaces;
            }

            return 6;
        }
    }
}
