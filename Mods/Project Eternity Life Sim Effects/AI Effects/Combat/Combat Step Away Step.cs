using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Steps straight away from a hostile with the Step capability the AI chose, as far as the Step goes.
    /// </summary>
    public sealed class CombatStepAwayStep : CombatTurnStep
    {
        const float StepShare = 0.9f;

        private readonly CharacterCapability StepCapability;
        private readonly EncounterStep Step;
        private readonly int ActionCost;
        private readonly PlayerCharacter Threat;

        public CombatStepAwayStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability StepCapability, EncounterStep Step, int ActionCost, PlayerCharacter Threat)
            : base("Step", Owner, Encounter)
        {
            this.StepCapability = StepCapability;
            this.Step = Step;
            this.ActionCost = ActionCost;
            this.Threat = Threat;
        }

        protected override bool UseTurnAction()
        {
            // A little short of the full Step, so the planned path stays within its budget.
            float Distance = CombatFrame.Distance(Owner, Threat) + PracticeMath.ToUnits(Step.GetDistance(Owner)) * StepShare;
            return Encounter.UseStep(Owner, StepCapability, Step, FightStand.Point(Owner, CombatFrame.PositionSeenBy(Owner, Threat), Distance), ActionCost);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatStepAwayStep(Owner, Encounter, StepCapability, Step, ActionCost, Threat);
        }
    }
}
