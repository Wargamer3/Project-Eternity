using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Spends an action on the save of a condition that allows it, against the DC of the effect that gave it, such as retching to lower sickened.
    public sealed class EncounterRecoverFromConditionEffect : ActionEffect
    {
        public EncounterRecoverFromConditionEffect()
            : base("Encounter Recover From Condition")
        {
        }

        // A basic action can be used as part of an activity, so the encounter says what it costs now.
        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;
            return Encounter != null && ManeuverUser.Combat.ActionsLeft >= Encounter.GetActionCost(ManeuverUser, Capability) && new RecoverFromConditionManeuver().CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, ManeuverUser, Capability, new RecoverFromConditionManeuver(), Encounter.GetActionCost(ManeuverUser, Capability)));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            EncounterManeuverAI.QueueAIManeuver(Params, new RecoverFromConditionManeuver(), Params.Owner.Combat.CombatEncounter.GetActionCost(Params.Owner, Capability));
        }

        public override bool PreviewForAI()
        {
            return EncounterManeuverAI.PreviewAIManeuver(Params, new RecoverFromConditionManeuver());
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterRecoverFromConditionEffect();
        }
    }
}
