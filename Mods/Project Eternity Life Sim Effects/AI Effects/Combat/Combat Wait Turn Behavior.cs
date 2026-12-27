using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// In a real-time fight, leaves a hostile to those who already stand in front of it, and goes around them until a place is free (ActionTeam). One that can fight from afar has no
    /// need of a place. Nothing in a fight in turns.
    /// </summary>
    public sealed class CombatWaitTurnBehavior : CombatTurnBehavior
    {
        public CombatWaitTurnBehavior()
            : base("Combat Wait Turn", 41)
        {
        }

        public override AIBehavior Copy()
        {
            CombatWaitTurnBehavior Clone = new CombatWaitTurnBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!IsInEncounter() || !Params.Owner.Combat.CombatEncounter.RealTime || Params.Owner.Combat.Tactics.Posture != CombatTactics.Postures.Free)
            {
                return ListSteps;
            }

            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            PlayerCharacter AITarget = GetAITarget();
            if (AITarget == null || FightsFromAfar(Owner) || Encounter.Action.Team.HasPlace(Owner, AITarget))
            {
                return ListSteps;
            }

            ListSteps.Add(new CombatWaitTurnStep(Owner, Encounter, AITarget));
            return ListSteps;
        }

        private static bool FightsFromAfar(PlayerCharacter Owner)
        {
            return Owner.Combat.HasSlotSpellcastingSource() || ActionShot.GetWeapon(Owner) != null;
        }
    }

    public sealed class CombatWaitTurnStep : CombatTurnStep
    {
        private readonly PlayerCharacter Target;

        public CombatWaitTurnStep(PlayerCharacter Owner, OverworldEncounter Encounter, PlayerCharacter Target)
            : base("Wait Turn", Owner, Encounter)
        {
            this.Target = Target;
        }

        protected override bool UseTurnAction()
        {
            Encounter.Action.GetBrain(Owner).OrderWait(Target);
            return true;
        }

        protected override AutomatedAction Copy()
        {
            return new CombatWaitTurnStep(Owner, Encounter, Target);
        }
    }
}
