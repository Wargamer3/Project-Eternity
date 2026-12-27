using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// In a real-time fight, a creature with a weapon to shoot and another to strike goes in front of the hostile while there is a place for it there (ActionTeam), and leaves the
    /// shooting to those who come after it. Nothing in a fight in turns.
    /// </summary>
    public sealed class CombatTakeFrontBehavior : CombatTurnBehavior
    {
        public CombatTakeFrontBehavior()
            : base("Combat Take Front", 44)
        {
        }

        public override AIBehavior Copy()
        {
            CombatTakeFrontBehavior Clone = new CombatTakeFrontBehavior();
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
            Weapon CloseWeapon = ActionMoveset.GetWeapon(Owner);
            if (AITarget == null || !Encounter.CanUseStride(Owner) || ActionShot.GetWeapon(Owner) == null || CloseWeapon == Owner.Combat.UnarmedAttack)
            {
                return ListSteps;
            }

            if (!ActionArc.IsWithinReach(Owner, AITarget, CloseWeapon) && Encounter.Action.Team.HasPlace(Owner, AITarget))
            {
                ListSteps.Add(new CombatTakeFrontStep(Owner, Encounter, AITarget));
            }

            return ListSteps;
        }
    }

    public sealed class CombatTakeFrontStep : CombatTurnStep
    {
        private readonly PlayerCharacter Target;

        public CombatTakeFrontStep(PlayerCharacter Owner, OverworldEncounter Encounter, PlayerCharacter Target)
            : base("Take Front", Owner, Encounter)
        {
            this.Target = Target;
        }

        protected override bool UseTurnAction()
        {
            Encounter.Action.GetBrain(Owner).OrderCloseIn(Target);
            return true;
        }

        protected override AutomatedAction Copy()
        {
            return new CombatTakeFrontStep(Owner, Encounter, Target);
        }
    }
}
