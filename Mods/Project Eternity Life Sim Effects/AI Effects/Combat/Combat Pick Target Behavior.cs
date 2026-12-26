using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Chooses which hostile the owner goes after until it falls, instead of the nearest one. The order of a leader comes first.
    /// </summary>
    public abstract class CombatPickTargetBehavior : CombatTurnBehavior
    {
        protected CombatPickTargetBehavior(string BehaviorName)
            : base(BehaviorName, 60)
        {
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!IsInEncounter() || GetAIFocusTarget() != null)
            {
                return ListSteps;
            }

            PlayerCharacter Owner = Params.Owner;
            Skirmish Fight = Owner.Combat.CombatEncounter.Fight;
            PlayerCharacter NearestHostile = Fight.NearestHostile(Owner);
            PlayerCharacter BestTarget = null;
            float BestWorth = 0f;
            foreach (PlayerCharacter Hostile in Fight.Bodies)
            {
                if (Hostile.CurrentHP <= 0 || !Fight.Relations.IsHostile(Owner, Hostile) || !EncounterAwareness.CanTarget(Fight, Owner, Hostile))
                {
                    continue;
                }

                float Worth = GetAIWorth(Hostile) - CombatFrame.Distance(Owner, Hostile) / PracticeMath.ToUnits(1f);
                if (BestTarget == null || Worth > BestWorth)
                {
                    BestTarget = Hostile;
                    BestWorth = Worth;
                }
            }

            // The nearest one is its target anyway.
            if (BestTarget != null && BestTarget != NearestHostile)
            {
                ListSteps.Add(new CombatPickTargetStep(Owner, BestTarget));
            }

            return ListSteps;
        }

        // How much the owner wants this hostile, in feet it would walk for it.
        protected abstract float GetAIWorth(PlayerCharacter Hostile);
    }
}
