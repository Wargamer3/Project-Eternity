using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Under the Hold Position posture, strides back to the held place once the owner has left it.
    /// </summary>
    public sealed class CombatHoldBehavior : CombatTurnBehavior
    {
        public CombatHoldBehavior()
            : base("Combat Hold", 60)
        {
        }

        public override AIBehavior Copy()
        {
            CombatHoldBehavior Clone = new CombatHoldBehavior();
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
            if (Owner.Combat.Tactics.Posture != CombatTactics.Postures.HoldPosition || !Encounter.CanUseStride(Owner))
            {
                return ListSteps;
            }

            Vector3 HeldPlace = GetAIAnchor();
            if (Vector3.Distance(Owner.Position, HeldPlace) <= Owner.Combat.Tactics.GetLeashRadius())
            {
                return ListSteps;
            }

            ListSteps.Add(new CombatStrideStep(Owner, Encounter, HeldPlace));
            return ListSteps;
        }
    }
}
