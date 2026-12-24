using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Spends an action the owner has no better use for at ending a condition that ends with Interact actions, as a voice that croaks.
    /// </summary>
    public sealed class CombatEndConditionBehavior : CombatTurnBehavior
    {
        public CombatEndConditionBehavior()
            : base("Combat End Condition", 10)
        {
        }

        public override AIBehavior Copy()
        {
            CombatEndConditionBehavior Clone = new CombatEndConditionBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!IsInEncounter())
            {
                return ListSteps;
            }

            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (!Encounter.CanAct(Owner))
            {
                return ListSteps;
            }

            CharacterCapability EndConditionCapability = GetAICapability(EncounterEndConditionEffect.Name);
            if (EndConditionCapability != null)
            {
                ListSteps.Add(new CombatCapabilityStep(Owner, Encounter, EndConditionCapability, Owner, null));
            }

            return ListSteps;
        }
    }
}
