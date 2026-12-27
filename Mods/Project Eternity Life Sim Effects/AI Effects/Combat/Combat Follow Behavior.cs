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

            Vector3 PlaceBeside = FightStand.Point(Owner, LeaderPosition, Tactics.GetFollowDistance() * 0.5f);
            if (Encounter.RealTime)
            {
                // The one it follows may be around a corner: straight toward it, the place would be in the wall.
                PlaceBeside = FightStand.FreePoint(Owner, Tactics.FollowedCharacter, Tactics.GetFollowDistance() * 0.5f);
            }

            ListSteps.Add(new CombatStrideStep(Owner, Encounter, PlaceBeside));
            return ListSteps;
        }
    }
}
