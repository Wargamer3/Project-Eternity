using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Under the Defensive posture, raises the owner's shield while no hostile is within reach of its strike: the shield it holds or one a spell gives it, or casts a
    /// spell that gives it one when it has none, as a shield of force.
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
            if (Owner.Combat.Tactics.Posture != CombatTactics.Postures.Defensive || Owner.Combat.RaisedShield || !Encounter.CanAct(Owner) || Owner.Combat.ActionsLeft <= 0)
            {
                return ListSteps;
            }

            PlayerCharacter AITarget = GetAITarget();
            if (AITarget != null && IsInStrikeRange(AITarget))
            {
                return ListSteps;
            }

            if (Owner.Combat.HasShield || Owner.ActiveSpells.GetSpellShieldSpell() != null)
            {
                ListSteps.Add(new CombatRaiseShieldStep(Owner, Encounter));
                return ListSteps;
            }

            foreach (CharacterCapability EncounterCapability in Owner.GetEncounterCapabilities())
            {
                if (Owner.Combat.ActionsLeft < Owner.Combat.GetDiscountedActionCost(EncounterCapability))
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                if (GetAIPreview(EncounterCapability, Owner).GivesShield)
                {
                    ListSteps.Add(new CombatCapabilityStep(Owner, Encounter, EncounterCapability, Owner, null));
                    return ListSteps;
                }
            }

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
