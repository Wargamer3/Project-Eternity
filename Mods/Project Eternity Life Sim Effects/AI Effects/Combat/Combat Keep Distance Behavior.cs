using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Backs off from a hostile that comes close, then shoots or casts from there: it doesn't back off twice in a row. For those who fight from afar.
    /// </summary>
    public sealed class CombatKeepDistanceBehavior : CombatTurnBehavior
    {
        private const string Name = "Combat Keep Distance";
        private const float CloseFeet = 15f;
        private const float BackOffFeet = 25f;

        public CombatKeepDistanceBehavior()
            : base(Name, 44)
        {
        }

        public override AIBehavior Copy()
        {
            CombatKeepDistanceBehavior Clone = new CombatKeepDistanceBehavior();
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
            CombatTactics.Postures Posture = Owner.Combat.Tactics.Posture;
            bool IsFree = Posture != CombatTactics.Postures.HoldPosition && Posture != CombatTactics.Postures.Charge && Posture != CombatTactics.Postures.Retreat;
            if (!IsFree || !Encounter.CanUseStride(Owner) || HasJustBackedOff(Encounter.Fight, Owner))
            {
                return ListSteps;
            }

            PlayerCharacter NearestHostile = Encounter.Fight.NearestHostile(Owner);
            if (NearestHostile == null || CombatFrame.Distance(Owner, NearestHostile) > PracticeMath.ToUnits(CloseFeet))
            {
                return ListSteps;
            }

            Vector3 Place;
            if (SafePlaceAI.FindPlaceAway(Owner, NearestHostile, PracticeMath.ToUnits(BackOffFeet), out Place))
            {
                ListSteps.Add(new CombatStrideStep(Owner, Encounter, Place));
            }

            return ListSteps;
        }

        // The last thing it chose to do.
        private static bool HasJustBackedOff(Skirmish Fight, PlayerCharacter Owner)
        {
            for (int D = Fight.Record.ListAIDecision.Count - 1; D >= 0; D--)
            {
                FightAIDecisionRecord PastDecision = Fight.Record.ListAIDecision[D];
                if (PastDecision.Decider == Owner)
                {
                    return PastDecision.Decision.ChosenBehaviorName == Name;
                }
            }

            return false;
        }
    }
}
