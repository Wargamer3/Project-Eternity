using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// In an action fight, runs out of the area of a hostile spell or breath that is about to go off, by the shortest way.
    /// </summary>
    public sealed class CombatLeaveAreaBehavior : CombatTurnBehavior
    {
        public CombatLeaveAreaBehavior()
            : base("Combat Leave Area", 700)
        {
        }

        public override AIBehavior Copy()
        {
            CombatLeaveAreaBehavior Clone = new CombatLeaveAreaBehavior();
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
            if (!Encounter.RealTime || !Encounter.CanUseStride(Owner))
            {
                return ListSteps;
            }

            ActionAreaWarning Danger = Encounter.Action.GetDanger(Owner);
            if (Danger == null)
            {
                return ListSteps;
            }

            Vector3 Exit;
            if (SafePlaceAI.FindExit(Owner, Danger.GetArea(), out Exit))
            {
                ListSteps.Add(new CombatStrideStep(Owner, Encounter, Exit));
            }

            return ListSteps;
        }
    }
}
