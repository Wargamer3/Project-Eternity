using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature throws one it holds, in the direction and as far as it chooses. It lets go of it once it moved.
    public sealed class EncounterCreatureThrow : EncounterSequence
    {
        private const int StepFeet = 5;

        private readonly Skirmish Fight;
        private readonly PlayerCharacter Thrower;
        private readonly PlayerCharacter ThrownCreature;
        private readonly int DistanceFeet;
        private readonly int DieFaces;
        private readonly int FeetPerDie;
        private bool IsThrown;

        public EncounterCreatureThrow(Skirmish Fight, PlayerCharacter Thrower, PlayerCharacter ThrownCreature, int DistanceFeet, int DieFaces, int FeetPerDie)
        {
            this.Fight = Fight;
            this.Thrower = Thrower;
            this.ThrownCreature = ThrownCreature;
            this.DistanceFeet = DistanceFeet;
            this.DieFaces = DieFaces;
            this.FeetPerDie = FeetPerDie;
        }

        public override void PlayStages()
        {
            OverworldEncounter Encounter = Thrower.Combat.CombatEncounter;
            if (!IsThrown)
            {
                if (Encounter.HasPendingDisplacement())
                {
                    return;
                }

                IsThrown = true;
                int MaximumSteps = DistanceFeet / StepFeet;
                if (MaximumSteps <= 0 || ThrownCreature.CurrentHP <= 0)
                {
                    IsComplete = true;
                    return;
                }

                Encounter.OfferDirectedCombatPush(Thrower, ThrownCreature, MaximumSteps, PracticeMath.ToUnits(StepFeet), new ThrowLandingRule(Thrower, DistanceFeet, DieFaces, FeetPerDie));
            }

            IsComplete = !Encounter.HasPendingDisplacement() && !Encounter.IsBeingMoved(ThrownCreature);
        }

        private sealed class ThrowLandingRule : CombatPushRule
        {
            private const int StepFeet = 5;

            private readonly PlayerCharacter Thrower;
            private readonly int DistanceFeet;
            private readonly int DieFaces;
            private readonly int FeetPerDie;

            public ThrowLandingRule(PlayerCharacter Thrower, int DistanceFeet, int DieFaces, int FeetPerDie)
            {
                this.Thrower = Thrower;
                this.DistanceFeet = DistanceFeet;
                this.DieFaces = DieFaces;
                this.FeetPerDie = FeetPerDie;
            }

            public override void ApplyPushResult(Skirmish Fight, CombatPushResult Result)
            {
                int MovedFeet = Result.MovedSteps * StepFeet;
                if (MovedFeet == 0)
                {
                    Fight.ReportOutcome(new CombatLogLine().AddText("The throw is blocked."));
                    return;
                }

                Result.Target.Combat.ReleaseGrapple(Thrower);
                // A wall stops it with all the strength of the throw.
                int DamageFeet = MovedFeet;
                if (Result.HitSolid && Result.MovedSteps >= 2)
                {
                    DamageFeet = DistanceFeet;
                }

                int Damage = Thrower.STR;
                for (int D = 0; D < DamageFeet / FeetPerDie; D++)
                {
                    Damage += RandomHelper.Next(DieFaces) + 1;
                }

                if (Damage > 0)
                {
                    LifeSimCombatOperations.ApplyDamage(Result.Target, "Bludgeoning", Damage);
                }

                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Thrower).AddText(" throws ").AddCombatant(Result.Target).AddText(" ").AddNumber(MovedFeet).AddText(" feet."));
            }
        }
    }
}
