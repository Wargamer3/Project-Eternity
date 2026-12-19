using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class SleeperHoldEffect : ActionEffect
    {
        public SleeperHoldEffect()
            : base("Sleeper Hold")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new SleeperHoldRules();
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
            return new SleeperHoldEffect();
        }

        private sealed class SleeperHoldRules : EncounterManeuver
        {
            internal SleeperHoldRules()
                : base(true)
            {
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                OverworldEncounter Encounter = Character.Combat.CombatEncounter;
                if (Encounter == null || Character.Combat.IsRestrained())
                {
                    return false;
                }
                foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
                {
                    if (Combatant.Combat.IsHeldBy(Character) && Encounter.Fight.Relations.IsHostile(Character, Combatant))
                    {
                        return true;
                    }
                }
                return false;
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return Target.Combat.IsHeldBy(Character);
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                StrikeDegree Degree = AthleticsManeuverRules.GetGrappleDegree(Character, Target, null, Natural, 0);
                if (Target.Level > Character.Level)
                {
                    Degree = PracticeMath.Worsen(Degree);
                }

                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Sleeper Hold").AddText(" on ").AddCombatant(Target).AddText(": ").AddDegree(Degree).AddText("."));
                if (Degree == StrikeDegree.CriticalSuccess)
                {
                    Target.Combat.TakeCondition(new RollCondition
                    {
                        Name = "Unconscious",
                        Value = 4,
                        Status = "AC,Perception,Reflex",
                        Circumstance = "AC",
                        CircumstanceValue = 2,
                        Flag = "Off-guard",
                        PreventsActions = true,
                        EndsOnDamage = true,
                        Clock = "SourceEnd",
                        Rounds = 10,
                    }, Target);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" is ").AddCondition("unconscious").AddText(" for 1 minute."));
                }
                else if (Degree == StrikeDegree.Success)
                {
                    Target.Combat.TakeCondition(new RollCondition
                    {
                        Name = "Clumsy",
                        Status = "DEX,AC,Reflex",
                        Clock = "SourceEnd",
                        Rounds = 1,
                    }, Target);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" is ").AddCondition("clumsy 1").AddText(" until the end of their next turn."));
                }
                else
                {
                    AthleticsManeuverRules.ApplyGrappleFailure(Character, Target, Degree);
                }
            }
        }
    }
}
