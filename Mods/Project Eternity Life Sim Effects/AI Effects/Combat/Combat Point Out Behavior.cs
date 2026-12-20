using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Shows a hostile the owner detects to the allies that can't detect it, before acting against it: they learn its space (EncounterPointOut).
    /// </summary>
    public sealed class CombatPointOutBehavior : CombatTurnBehavior
    {
        public CombatPointOutBehavior()
            : base("Combat Point Out", 42)
        {
        }

        public override AIBehavior Copy()
        {
            CombatPointOutBehavior Clone = new CombatPointOutBehavior();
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
            if (!Encounter.CanAct(Owner) || Owner.Combat.ActionsLeft <= 0 || Owner.Combat.Tactics.Posture == CombatTactics.Postures.Retreat)
            {
                return ListSteps;
            }

            CharacterCapability PointOutCapability = GetAICapability(EncounterPointOutEffect.Name);
            if (PointOutCapability == null)
            {
                return ListSteps;
            }

            foreach (PlayerCharacter PointedCreature in EncounterPointOut.GetTargets(Encounter.Fight, Owner))
            {
                if (Encounter.Fight.Relations.IsHostile(Owner, PointedCreature))
                {
                    ListSteps.Add(new CombatCapabilityStep(Owner, Encounter, PointOutCapability, PointedCreature, null));
                    return ListSteps;
                }
            }

            return ListSteps;
        }
    }
}
