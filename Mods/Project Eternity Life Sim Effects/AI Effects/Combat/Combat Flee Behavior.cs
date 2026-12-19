using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The turn of a creature its fleeing condition forces: each action Strides away from the creature that gave it the condition, or from the nearest hostile
    /// when that creature is gone. A creature that cannot Stride wastes its actions.
    /// </summary>
    public sealed class CombatFleeBehavior : CombatTurnBehavior
    {
        public const string Name = "Combat Flee";

        public CombatFleeBehavior()
            : base(Name, 1000)
        {
        }

        public override AIBehavior Copy()
        {
            CombatFleeBehavior Clone = new CombatFleeBehavior();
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
            if (ConditionRules.GetForcedBehaviorName(Owner) != Name || !Encounter.CanUseStride(Owner))
            {
                return ListSteps;
            }

            PlayerCharacter Threat = ConditionRules.GetForcingCondition(Owner).OriginCreature;
            if (Threat == null || Threat.CurrentHP <= 0 || !Encounter.Fight.Bodies.Contains(Threat))
            {
                Threat = Encounter.Fight.NearestHostile(Owner);
            }

            if (Threat == null)
            {
                return ListSteps;
            }

            float Distance = CombatFrame.Distance(Owner, Threat);
            ListSteps.Add(new CombatStrideStep(Owner, Encounter, FightStand.Point(Owner, CombatFrame.PositionSeenBy(Owner, Threat), Distance + PracticeMath.StrideUnits(Owner))));
            return ListSteps;
        }
    }
}
