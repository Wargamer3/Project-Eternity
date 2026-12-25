using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Several ascents with the held target, a Strike at the top of each. After the last hit the user brings the target crashing down.
    /// A miss, a lost hold or a blocked path ends the ascents and both creatures fall.
    /// </summary>
    public sealed class EncounterRisingStrikes : EncounterSequence
    {
        public enum Stages
        {
            BeginAscent,
            WaitForAnswer,
            Rise,
            WaitForRise,
            MakeStrike,
            WaitForStrike,
            WaitForReturnBesideTarget,
            WaitForCrash,
            WaitForReturnToStart,
            WaitForFall,
        }

        private readonly GentleLandingProtection SafeLanding;
        private readonly string ActivityName;
        private readonly int RiseFeet;
        private readonly int RiseCount;
        private readonly Skirmish Fight;
        private readonly PlayerCharacter ManeuverUser;
        private readonly PlayerCharacter Target;
        private readonly EncounterPairedMovement Movement;
        private readonly Vector3 Ascent;
        private Stages Stage;
        private int AscentNumber;
        private int Natural;
        private Weapon Attack;
        private EncounterDecision ContinueDecision;
        private EncounterStrike AscentStrike;

        public EncounterRisingStrikes(Skirmish Fight, PlayerCharacter ManeuverUser, PlayerCharacter Target, EncounterPairedMovement Movement, string ActivityName, int RiseFeet,
            int RiseCount, int Natural)
        {
            this.Fight = Fight;
            this.ManeuverUser = ManeuverUser;
            this.Target = Target;
            this.Movement = Movement;
            this.ActivityName = ActivityName;
            this.RiseFeet = RiseFeet;
            this.RiseCount = RiseCount;
            Ascent = Vector3.UnitZ * PracticeMath.ToUnits(RiseFeet);
            SafeLanding = new GentleLandingProtection();
            this.Natural = Natural;
            AscentNumber = 1;
            Stage = Stages.BeginAscent;
        }

        public override void PlayStages()
        {
            // Every stage either goes to another stage or returns because it waits.
            while (!IsComplete)
            {
                switch (Stage)
                {
                    case Stages.BeginAscent:
                        BeginAscent();
                        break;

                    case Stages.WaitForAnswer:
                        if (!ContinueDecision.Answered)
                        {
                            return;
                        }

                        if (ContinueDecision.Accepted)
                        {
                            Natural = RandomHelper.Next(20) + 1;
                            Stage = Stages.Rise;
                        }
                        else
                        {
                            LandEarly(new CombatLogLine().AddCombatant(ManeuverUser).AddText(" ends ").AddAction(ActivityName).AddText("'s ascent."));
                        }
                        break;

                    case Stages.Rise:
                        if (Movement.MoveBy(Ascent, .30f))
                        {
                            Stage = Stages.WaitForRise;
                        }
                        else
                        {
                            LandEarly(new CombatLogLine().AddAction(ActivityName).AddText("'s ascent is blocked."));
                        }
                        break;

                    case Stages.WaitForRise:
                        if (Movement.SegmentInProgress)
                        {
                            return;
                        }

                        if (Movement.SegmentReachedDestination)
                        {
                            Stage = Stages.MakeStrike;
                        }
                        else
                        {
                            LandEarly(new CombatLogLine().AddAction(ActivityName).AddText("'s ascent is blocked."));
                        }
                        break;

                    case Stages.MakeStrike:
                        MakeStrike();
                        break;

                    case Stages.WaitForStrike:
                        if (AscentStrike != null && !AscentStrike.IsComplete)
                        {
                            return;
                        }

                        ContinueAfterStrike();
                        break;

                    case Stages.WaitForReturnBesideTarget:
                        if (Movement.SegmentInProgress)
                        {
                            return;
                        }

                        if (Movement.Land(SafeLanding))
                        {
                            Stage = Stages.WaitForCrash;
                        }
                        else
                        {
                            EndRise();
                        }
                        break;

                    case Stages.WaitForCrash:
                        if (Movement.LandingInProgress)
                        {
                            return;
                        }

                        if (Movement.Landed)
                        {
                            int Impact = Fight.Strikes.ApplyWeaponImpact(ManeuverUser, Target, Attack);
                            ManeuverUser.Combat.Prone = false;
                            Fight.Report(new CombatLogLine().AddCombatant(ManeuverUser).AddText(" brings ").AddCombatant(Target).AddText(" crashing down for ").AddNumber(Impact).AddText(" impact damage, plus the fall."));
                        }

                        EndRise();
                        break;

                    case Stages.WaitForReturnToStart:
                        if (Movement.SegmentInProgress)
                        {
                            return;
                        }

                        Fall();
                        break;

                    case Stages.WaitForFall:
                        if (Movement.LandingInProgress)
                        {
                            return;
                        }

                        EndRise();
                        break;
                }
            }
        }

        private void BeginAscent()
        {
            if (!Target.Combat.IsHeldBy(ManeuverUser))
            {
                Fall();
            }
            else if (AscentNumber == 1)
            {
                Stage = Stages.Rise;
            }
            else if (!Movement.CanMoveBy(Ascent))
            {
                LandEarly(new CombatLogLine().AddAction(ActivityName).AddText("'s next ascent is blocked."));
            }
            else
            {
                ContinueDecision = ManeuverUser.Combat.CombatEncounter.AskEncounterDecision(ManeuverUser, ActivityName + ": continue the ascent?", "Rise " + RiseFeet + " feet and Strike", "End the ascent");
                Stage = Stages.WaitForAnswer;
            }
        }

        private void MakeStrike()
        {
            Attack = RisingStrikesManeuver.GetReachableAttack(ManeuverUser, Target);
            if (Attack == null || !Target.Combat.IsHeldBy(ManeuverUser))
            {
                Target.Combat.ReleaseGrapple(ManeuverUser);
                Fight.LastResult = ManeuverUser.Name + " loses its hold and both creatures fall.";
                Fall();
                return;
            }

            AscentStrike = Fight.Strikes.StartSubordinateStrike(ManeuverUser, Target, Attack, Natural, ActivityName, null, false);
            Stage = Stages.WaitForStrike;
        }

        private void ContinueAfterStrike()
        {
            if (AscentStrike == null || !AscentStrike.Context.Roll.Hit)
            {
                Target.Combat.ReleaseGrapple(ManeuverUser);
                Fight.ReportOutcome(new CombatLogLine().AddAction(ActivityName).AddText(" ends and both creatures fall."));
                Fall();
            }
            else if (Target.CurrentHP <= 0 || ManeuverUser.CurrentHP <= 0)
            {
                Fight.ReportOutcome(new CombatLogLine().AddAction(ActivityName).AddText("'s ascent ends."));
                Fall();
            }
            else if (AscentNumber == RiseCount)
            {
                Movement.ReturnBesidePartner(.35f, PracticeMath.ToUnits(5f));
                Stage = Stages.WaitForReturnBesideTarget;
            }
            else
            {
                AscentNumber++;
                Stage = Stages.BeginAscent;
            }
        }

        // Brings both creatures back above where they started before they fall.
        private void LandEarly(CombatLogLine Result)
        {
            Fight.Report(Result);
            Movement.ReturnToStart(.35f);
            Stage = Stages.WaitForReturnToStart;
        }

        private void Fall()
        {
            if (Movement.Land())
            {
                Stage = Stages.WaitForFall;
            }
            else
            {
                EndRise();
            }
        }

        private void EndRise()
        {
            Movement.Release();
            IsComplete = true;
        }
    }
}
