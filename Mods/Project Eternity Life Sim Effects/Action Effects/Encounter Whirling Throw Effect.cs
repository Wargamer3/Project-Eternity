using System;
using System.IO;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterWhirlingThrowEffect : ActionEffect
    {
        public EncounterWhirlingThrowEffect()
            : base("Encounter Whirling Throw")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new WhirlingThrowRules();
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
            return new EncounterWhirlingThrowEffect();
        }

        private sealed class WhirlingThrowRules : EncounterManeuver
        {
            public WhirlingThrowRules()
                : base(true, true)
            {
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained();
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return Target.Combat.IsHeldBy(Character);
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                int SizeDifference = Convert.ToInt32(Target.CreatureSize.GetSize()) - Convert.ToInt32(Character.CreatureSize.GetSize());
                int SizeModifier = Math.Clamp(SizeDifference, -2, 2) * 2;
                int Bonus = Character.Combat.GetAthleticsModifier() + Math.Max(0, -SizeModifier);
                int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(Character, null) + Math.Max(SizeModifier, Character.Combat.CircumstancePenalty("Athletics"));
                int DefensePenalty = Math.Max(Target.Combat.StatusPenalty("Fortitude"), Target.Combat.StatusPenalty("Save"));
                DefensePenalty += Math.Max(Target.Combat.CircumstancePenalty("Fortitude"), Target.Combat.CircumstancePenalty("Save"));
                int DC = Target.Combat.GetForcedMovementDefenseDC(10 + Target.Combat.Fortitude - DefensePenalty);
                StrikeDegree Degree = PracticeMath.Degree(Natural, Bonus, Penalty, DC);
                Character.Combat.StrikesThisTurn++;
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Whirling Throw").AddText(" on ").AddCombatant(Target).AddText(": ").AddDegree(Degree).AddText("."));
                if (Degree == StrikeDegree.CriticalFailure)
                {
                    Target.Combat.ReleaseGrapple(Character);
                }
                else if (Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess)
                {
                    int MaximumSteps = 2 + Character.STR;
                    if (MaximumSteps > 0)
                    {
                        ThrowLandingRule LandingRule = new ThrowLandingRule(Character, Character.STR, MaximumSteps, Degree == StrikeDegree.CriticalSuccess);
                        Character.Combat.CombatEncounter.OfferDirectedCombatPush(Character, Target, MaximumSteps, PracticeMath.ToUnits(5f), LandingRule);
                    }
                }
            }
        }

        private sealed class ThrowLandingRule : CombatPushRule
        {
            private readonly PlayerCharacter Thrower;
            private readonly int StrengthModifier;
            private readonly int MaximumSteps;
            private readonly bool Critical;

            public ThrowLandingRule(PlayerCharacter Thrower, int StrengthModifier, int MaximumSteps, bool Critical)
            {
                this.Thrower = Thrower;
                this.StrengthModifier = StrengthModifier;
                this.MaximumSteps = MaximumSteps;
                this.Critical = Critical;
            }

            public override void ApplyPushResult(Skirmish Fight, CombatPushResult Result)
            {
                if (Result.MovedSteps == 0)
                {
                    Fight.ReportOutcome(new CombatLogLine().AddText("The throw is blocked."));
                    return;
                }

                Result.Target.Combat.ReleaseGrapple(Thrower);
                if (Critical)
                {
                    Result.Target.Combat.Prone = true;
                }

                int DamageSteps = Result.MovedSteps;
                if (Result.HitSolid && Result.MovedSteps >= 2)
                {
                    DamageSteps = MaximumSteps;
                }
                int Damage = StrengthModifier;
                for (int D = 0; D < DamageSteps / 2; D++)
                {
                    Damage += RandomHelper.Next(6) + 1;
                }
                if (Damage > 0)
                {
                    LifeSimCombatOperations.ApplyDamage(Result.Target, "Bludgeoning", Damage);
                }
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Thrower).AddText(" throws ").AddCombatant(Result.Target).AddText(" ").AddNumber(Result.MovedSteps * 5).AddText(" feet."));
            }
        }
    }
}
