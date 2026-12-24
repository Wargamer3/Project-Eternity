using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Spends an Interact action at ending a condition that ends that way, such as rubbing its eyes to end a spell's blindness. The condition ends once its last
    // Interact action is spent.
    public sealed class EncounterEndConditionEffect : ActionEffect
    {
        public const string Name = "Encounter End Condition";

        public EncounterEndConditionEffect()
            : base(Name)
        {
        }

        // A basic action can be used as part of an activity, so the encounter says what it costs now.
        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;
            return Encounter != null && ManeuverUser.Combat.ActionsLeft >= Encounter.GetActionCost(ManeuverUser, Capability) && new EndConditionManeuver().CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, ManeuverUser, Capability, new EndConditionManeuver(), Encounter.GetActionCost(ManeuverUser, Capability)));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            EncounterManeuverAI.QueueAIManeuver(Params, new EndConditionManeuver(), Params.Owner.Combat.CombatEncounter.GetActionCost(Params.Owner, Capability));
        }

        public override bool PreviewForAI()
        {
            return EncounterManeuverAI.PreviewAIManeuver(Params, new EndConditionManeuver());
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterEndConditionEffect();
        }
    }
}
