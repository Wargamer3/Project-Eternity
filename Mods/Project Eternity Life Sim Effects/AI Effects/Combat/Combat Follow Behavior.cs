using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Under the Follow posture, strides back beside the followed character once the owner is too far from it.
    /// </summary>
    public sealed class CombatFollowBehavior : CombatTurnBehavior
    {
        public CombatFollowBehavior()
            : base("Combat Follow", 60)
        {
        }

        public override AIBehavior Copy()
        {
            CombatFollowBehavior Clone = new CombatFollowBehavior();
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
            CombatTactics Tactics = Owner.Combat.Tactics;
            if (Tactics.Posture != CombatTactics.Postures.Follow || !IsFollowing() || !Encounter.CanUseStride(Owner))
            {
                return ListSteps;
            }

            Vector3 LeaderPosition = CombatFrame.PositionSeenBy(Owner, Tactics.FollowedCharacter);
            if (Vector3.Distance(Owner.Position, LeaderPosition) <= Tactics.GetFollowDistance())
            {
                return ListSteps;
            }

            ListSteps.Add(new CombatStrideStep(Owner, Encounter, FightStand.Point(Owner, LeaderPosition, Tactics.GetFollowDistance() * 0.5f)));
            return ListSteps;
        }
    }
}
