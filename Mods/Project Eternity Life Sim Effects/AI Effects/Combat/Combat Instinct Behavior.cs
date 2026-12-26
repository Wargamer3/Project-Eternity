using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a creature does because of the state it is in, without an order: the worse it is, the more the behavior weighs, as hunger does out of a fight.
    /// </summary>
    public abstract class CombatInstinctBehavior : CombatTurnBehavior
    {
        protected CombatInstinctBehavior(string BehaviorName, int PlannedWeight)
            : base(BehaviorName, PlannedWeight)
        {
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            NeedSeverity = 0;
            if (!IsInEncounter() || Params.Owner.Combat.Tactics.Posture != CombatTactics.Postures.Free)
            {
                return ListSteps;
            }

            int Severity = GetAISeverity();
            if (Severity <= 0)
            {
                return ListSteps;
            }

            NeedSeverity = Severity;
            AddAISteps(ListSteps);
            return ListSteps;
        }

        // 0 when the creature has no need of it.
        protected abstract int GetAISeverity();

        protected abstract void AddAISteps(List<AutomatedAction> ListSteps);
    }
}
