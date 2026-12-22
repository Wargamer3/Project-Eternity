using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Has a prone creature stand up before anything else on its turn: prone, it can't move and attacks worse. Even a creature forced to flee stands first.
    /// </summary>
    public sealed class CombatStandBehavior : CombatTurnBehavior
    {
        public CombatStandBehavior()
            : base("Combat Stand", 1100)
        {
        }

        public override AIBehavior Copy()
        {
            CombatStandBehavior Clone = new CombatStandBehavior();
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
            if (!Owner.Combat.Prone || !Encounter.CanAct(Owner))
            {
                return ListSteps;
            }

            foreach (CharacterCapability EncounterCapability in Encounter.GetCapabilitiesInEncounter(Owner))
            {
                EncounterCapability.Init(Params);
                bool StandsUp = GetAIPreview(EncounterCapability, Owner).StandsUp;
                foreach (ActionEffect ActiveEffect in EncounterCapability.ListActionEffect)
                {
                    if (StandsUp && ActiveEffect.CanActivate(EncounterCapability))
                    {
                        ListSteps.Add(new CombatCapabilityStep(Owner, Encounter, EncounterCapability, null, null));
                        return ListSteps;
                    }
                }
            }

            return ListSteps;
        }
    }
}
