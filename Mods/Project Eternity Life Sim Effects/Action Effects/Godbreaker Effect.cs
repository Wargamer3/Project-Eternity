using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class GodbreakerEffect : ActionEffect
    {
        private GodbreakerManeuver Rule;

        public GodbreakerEffect()
            : base("Godbreaker")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            if (Rule == null)
            {
                Rule = new GodbreakerManeuver();
            }

            return Rule;
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;

            return ManeuverUser.Combat.CombatEncounter != null && ManeuverUser.Combat.ActionsLeft >= Capability.ActionCost && CreateManeuver().CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Params.Owner.Combat.CombatEncounter, Params.Owner, Capability, CreateManeuver(), Capability.ActionCost));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            EncounterManeuverAI.QueueAIManeuver(Params, CreateManeuver(), Params.Owner.Combat.CombatEncounter.GetActionCost(Params.Owner, Capability));
        }

        public override bool PreviewForAI()
        {
            return EncounterManeuverAI.PreviewAIManeuver(Params, CreateManeuver());
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new GodbreakerEffect();
        }
    }

    internal sealed class GodbreakerManeuver : EncounterManeuver
    {
        private static readonly Vector3 Ascent;

        static GodbreakerManeuver()
        {
            Ascent = Vector3.UnitZ * PracticeMath.ToUnits(20f);
        }

        internal GodbreakerManeuver()
            : base(true, true)
        {
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.IsRestrained() && Character.Combat.CombatEncounter != null
                && UnarmedStrikeActionEffect.GetManeuverAttack(Character) != null;
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            Weapon Attack = GetReachableAttack(Character, Target);
            return Attack != null && Target.Combat.IsHeldBy(Character) && Character.Combat.CombatEncounter.CanBeginPairedMovement(Character, Target, Ascent);
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            EncounterPairedMovement Movement = Character.Combat.CombatEncounter.BeginPairedMovement(Character, Target, Ascent);
            if (Movement == null)
            {
                Fight.LastResult = "Godbreaker's ascent is blocked.";
                return;
            }

            Fight.StartSequence(new GodbreakerAscents(Fight, Character, Target, Movement, Ascent, Natural), Character);
        }

        public static Weapon GetReachableAttack(PlayerCharacter Character, PlayerCharacter Target)
        {
            Weapon Attack = UnarmedStrikeActionEffect.GetManeuverAttack(Character);
            if (Attack != null && CombatFrame.Distance(Character, Target) <= PracticeMath.WeaponReach(Attack) + PracticeMath.ToUnits(Character.Combat.ReachBonusFeet))
            {
                return Attack;
            }
            return null;
        }
    }

    /// <summary>
    /// Up to three ascents with the held target, a Strike at the top of each. After the third hit the user brings the target crashing down.
    /// A miss, a lost hold or a blocked path ends the ascents and both creatures fall.
    /// </summary>
    public sealed class GodbreakerAscents : EncounterSequence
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

        private const int AscentCount = 3;
        private static readonly JumpLandingProtection SafeLanding;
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

        static GodbreakerAscents()
        {
            SafeLanding = new GodbreakerLanding();
        }

        public GodbreakerAscents(Skirmish Fight, PlayerCharacter ManeuverUser, PlayerCharacter Target, EncounterPairedMovement Movement, Vector3 Ascent, int Natural)
        {
            this.Fight = Fight;
            this.ManeuverUser = ManeuverUser;
            this.Target = Target;
            this.Movement = Movement;
            this.Ascent = Ascent;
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
                            LandEarly(new CombatLogLine().AddCombatant(ManeuverUser).AddText(" ends ").AddAction("Godbreaker").AddText("'s ascent."));
                        }
                        break;

                    case Stages.Rise:
                        if (Movement.MoveBy(Ascent, .30f))
                        {
                            Stage = Stages.WaitForRise;
                        }
                        else
                        {
                            LandEarly(new CombatLogLine().AddAction("Godbreaker").AddText("'s ascent is blocked."));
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
                            LandEarly(new CombatLogLine().AddAction("Godbreaker").AddText("'s ascent is blocked."));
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
                            EndGodbreaker();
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

                        EndGodbreaker();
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

                        EndGodbreaker();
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
                LandEarly(new CombatLogLine().AddAction("Godbreaker").AddText("'s next ascent is blocked."));
            }
            else
            {
                ContinueDecision = ManeuverUser.Combat.CombatEncounter.AskEncounterDecision(ManeuverUser, "Godbreaker: continue the ascent?", "Rise 20 feet and Strike", "End the ascent");
                Stage = Stages.WaitForAnswer;
            }
        }

        private void MakeStrike()
        {
            Attack = GodbreakerManeuver.GetReachableAttack(ManeuverUser, Target);
            if (Attack == null || !Target.Combat.IsHeldBy(ManeuverUser))
            {
                Target.Combat.ReleaseGrapple(ManeuverUser);
                Fight.LastResult = "Godbreaker loses its hold and both creatures fall.";
                Fall();
                return;
            }

            AscentStrike = Fight.Strikes.StartSubordinateStrike(ManeuverUser, Target, Attack, Natural, "Godbreaker", null, false, true);
            Stage = Stages.WaitForStrike;
        }

        private void ContinueAfterStrike()
        {
            if (AscentStrike == null || !AscentStrike.Context.Roll.Hit)
            {
                Target.Combat.ReleaseGrapple(ManeuverUser);
                Fight.ReportOutcome(new CombatLogLine().AddAction("Godbreaker").AddText(" ends and both creatures fall."));
                Fall();
            }
            else if (Target.CurrentHP <= 0 || ManeuverUser.CurrentHP <= 0)
            {
                Fight.ReportOutcome(new CombatLogLine().AddAction("Godbreaker").AddText("'s ascent ends."));
                Fall();
            }
            else if (AscentNumber == AscentCount)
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
                EndGodbreaker();
            }
        }

        private void EndGodbreaker()
        {
            Movement.Release();
            IsComplete = true;
        }
    }

    internal sealed class GodbreakerLanding : JumpLandingProtection
    {
        public override bool ProtectsLanding(float FallFeet, float JumpHeightFeet)
        {
            return true;
        }
    }
}
