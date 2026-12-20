using System.IO;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hide: a secret Stealth check to become hidden from the other combatants the user has cover against or is concealed from (EncounterHide).
    public sealed class EncounterHideEffect : ActionEffect
    {
        public const string Name = "Encounter Hide";

        public EncounterHideEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Creature = Params.Owner;
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;

            return Encounter != null && Encounter.CanAct(Creature) && Creature.Combat.ActionsLeft >= Encounter.GetActionCost(Creature, Capability) && EncounterHide.CanHide(Encounter.Fight, Creature);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Creature = Params.Owner;
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            EncounterHide.Use(Encounter, Creature, Capability, Encounter.GetActionCost(Creature, Capability), RandomHelper.Next(20) + 1);
        }

        // The AI Hides from the combatants it has cover against or is concealed from.
        public override void ActivateAutomatedAction()
        {
            PlayerCharacter Creature = Params.Owner;
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            Creature.Orders.ListCurrentAIObjectiveStep.Add(new CombatHideStep(Creature, Encounter, Capability, Encounter.GetActionCost(Creature, Capability)));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterHideEffect();
        }
    }
}
