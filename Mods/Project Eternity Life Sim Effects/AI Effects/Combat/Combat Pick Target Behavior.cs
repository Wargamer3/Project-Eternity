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

            // The nearest one is its target anyway.
            PlayerCharacter BestTarget = GetAIBestTarget();
            if (BestTarget != null && BestTarget != Params.Owner.Combat.CombatEncounter.Fight.NearestHostile(Params.Owner))
            {
                ListSteps.Add(new CombatPickTargetStep(Params.Owner, BestTarget));
            }

            return ListSteps;
        }

        // The hostile the owner wants the most, for its worth and how close it is. Null when it can target none.
        protected PlayerCharacter GetAIBestTarget()
        {
            PlayerCharacter Owner = Params.Owner;
            Skirmish Fight = Owner.Combat.CombatEncounter.Fight;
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

            return BestTarget;
        }

        // How much the owner wants this hostile, in feet it would walk for it.
        protected abstract float GetAIWorth(PlayerCharacter Hostile);
    }
}
