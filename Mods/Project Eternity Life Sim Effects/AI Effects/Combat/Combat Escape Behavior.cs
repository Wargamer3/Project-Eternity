using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Escapes from what holds the owner, the way the most likely to succeed. A restrained creature can do nothing better. One that is only held does it when what it would attack
    /// is out of its reach, or to retreat.
    /// </summary>
    public sealed class CombatEscapeBehavior : CombatTurnBehavior
    {
        // Before standing up and the orders of its leader, which need it free.
        private const int RestrainedWeight = 1200;

        public CombatEscapeBehavior()
            : base("Combat Escape", 25)
        {
        }

        public override AIBehavior Copy()
        {
            CombatEscapeBehavior Clone = new CombatEscapeBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            base.UpdatePrecondition(Event, Map);
            if (EligibilityWeight > 0 && Params.Owner.Combat.IsRestrained())
            {
                EligibilityWeight = RestrainedWeight;
            }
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
            if (!Encounter.CanAct(Owner) || !EscapeRules.IsHeld(Owner) || !NeedsToMoveAI())
            {
                return ListSteps;
            }

            List<PlayerCharacter> ListObstacle = EscapeRules.GetObstacles(Encounter.Fight, Owner);
            CombatCapabilityStep BestEscape = null;
            int BestPercent = 0;
            foreach (CharacterCapability EncounterCapability in Encounter.GetCapabilitiesInEncounter(Owner))
            {
                EncounterCapability.Init(Params);
                if (Owner.Combat.ActionsLeft < Owner.Combat.GetDiscountedActionCost(EncounterCapability))
                {
                    continue;
                }

                foreach (PlayerCharacter Obstacle in ListObstacle)
                {
                    int EscapePercent = GetAIPreview(EncounterCapability, Obstacle).ExpectedEscapePercent;
                    if (EscapePercent > BestPercent)
                    {
                        BestPercent = EscapePercent;
                        BestEscape = new CombatCapabilityStep(Owner, Encounter, EncounterCapability, Obstacle, null);
                    }
                }
            }

            if (BestEscape != null)
            {
                ListSteps.Add(BestEscape);
            }

            return ListSteps;
        }

        private bool NeedsToMoveAI()
        {
            PlayerCharacter Owner = Params.Owner;
            if (Owner.Combat.IsRestrained() || Owner.Combat.Tactics.Posture == CombatTactics.Postures.Retreat)
            {
                return true;
            }

            PlayerCharacter AITarget = GetAITarget();
            return AITarget != null && !IsInStrikeRange(AITarget);
        }
    }
}
