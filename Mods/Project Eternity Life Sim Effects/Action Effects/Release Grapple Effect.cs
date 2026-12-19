using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class ReleaseGrappleEffect : ActionEffect
    {
        public ReleaseGrappleEffect()
            : base("Release Grapple")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new ReleaseRules();
        }

        /// <summary>
        /// A basic action can be used as part of an activity, so the encounter says what it costs now.
        /// </summary>
        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;

            return Encounter != null && ManeuverUser.Combat.ActionsLeft >= Encounter.GetActionCost(ManeuverUser, Capability) && CreateManeuver().CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, ManeuverUser, Capability, CreateManeuver(), Encounter.GetActionCost(ManeuverUser, Capability)));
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
            return new ReleaseGrappleEffect();
        }

        private sealed class ReleaseRules : EncounterManeuver
        {
            public ReleaseRules()
                : base(true)
            {
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                OverworldEncounter Encounter = Character.Combat.CombatEncounter;
                if (Encounter == null)
                {
                    return false;
                }
                foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
                {
                    if (Combatant.Combat.IsHeldBy(Character))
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
                Target.Combat.ReleaseGrapple(Character);
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" releases ").AddCombatant(Target).AddText("."));
            }
        }
    }
}
