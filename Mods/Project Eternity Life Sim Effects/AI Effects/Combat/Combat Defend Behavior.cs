using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Under the Defensive posture, raises the owner's shield while no hostile is within reach of its strike.
    /// </summary>
    public sealed class CombatDefendBehavior : CombatTurnBehavior
    {
        public CombatDefendBehavior()
            : base("Combat Defend", 30)
        {
        }

        public override AIBehavior Copy()
        {
            CombatDefendBehavior Clone = new CombatDefendBehavior();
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
            if (Owner.Combat.Tactics.Posture != CombatTactics.Postures.Defensive || !Owner.Combat.HasShield || Owner.Combat.RaisedShield
                || !Encounter.CanAct(Owner) || Owner.Combat.ActionsLeft <= 0)
            {
                return ListSteps;
            }

            PlayerCharacter AITarget = GetAITarget();
            if (AITarget != null && IsInStrikeRange(AITarget))
            {
                return ListSteps;
            }

            ListSteps.Add(new CombatRaiseShieldStep(Owner, Encounter));
            return ListSteps;
        }
    }

    public sealed class CombatRaiseShieldStep : CombatTurnStep
    {
        public CombatRaiseShieldStep(PlayerCharacter Owner, OverworldEncounter Encounter)
            : base("Raise Shield", Owner, Encounter)
        {
        }

        protected override bool UseTurnAction()
        {
            return Encounter.TryRaiseShield(Owner);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatRaiseShieldStep(Owner, Encounter);
        }
    }
}
