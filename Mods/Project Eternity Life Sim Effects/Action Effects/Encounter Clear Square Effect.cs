using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An Interact action that clears one 5-foot square of a spell's zone adjacent to the owner, as the rocks strewn on the ground (SpellZoneClearing).
    public sealed class EncounterClearSquareEffect : ActionEffect
    {
        public EncounterClearSquareEffect()
            : base("Encounter Clear Square")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ClearingCreature = Params.Owner;
            OverworldEncounter Encounter = ClearingCreature.Combat.CombatEncounter;
            return Encounter != null && ClearingCreature.Combat.ActionsLeft >= Encounter.GetActionCost(ClearingCreature, Capability)
                && SpellZoneClearing.GetInteractTargets(Encounter.Fight, ClearingCreature).Count > 0;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter ClearingCreature = Params.Owner;
            OverworldEncounter Encounter = ClearingCreature.Combat.CombatEncounter;
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterClearSquare(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, ClearingCreature, Capability, Encounter.GetActionCost(ClearingCreature, Capability)));
        }

        // The AI walks through difficult terrain instead of clearing it.
        public override void ActivateAutomatedAction()
        {
        }

        public override bool PreviewForAI()
        {
            return false;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterClearSquareEffect();
        }
    }
}
