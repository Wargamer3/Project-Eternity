using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Point Out: shows a creature the user detects to the allies who see the user and have it undetected (EncounterPointOut). One line per creature.
    public sealed class EncounterPointOutEffect : ActionEffect
    {
        public const string Name = "Encounter Point Out";

        public EncounterPointOutEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;

            return Encounter != null && Encounter.CanAct(User) && User.Combat.ActionsLeft >= Encounter.GetActionCost(User, Capability) && EncounterPointOut.GetTargets(Encounter.Fight, User).Count > 0;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;
            int ActionCost = Encounter.GetActionCost(User, Capability);
            List<ActionPanel> ListTargetChoice = new List<ActionPanel>();
            foreach (PlayerCharacter PointedCreature in EncounterPointOut.GetTargets(Encounter.Fight, User))
            {
                ListTargetChoice.Add(new ActionPanelOverworldEncounterPointOut(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, User, Capability, PointedCreature,
                    ActionCost));
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, User, Capability.Name + "    Choose a creature to point out", ListTargetChoice));
        }

        // The AI points out the target of the activation.
        public override void ActivateAutomatedAction()
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            User.Orders.ListCurrentAIObjectiveStep.Add(new CombatPointOutStep(User, Encounter, Capability, Encounter.GetActionCost(User, Capability), Params.ActivationContext.Target));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterPointOutEffect();
        }
    }
}
