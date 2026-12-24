using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Walks to where the owner's strike reaches the hostile its posture picks. It stays put while the owner retreats or plays defensively,
    /// and stays within its leash while it holds a position. While the hostile doesn't observe the owner, as when the owner is invisible or hidden,
    /// it Sneaks there at half Speed to stay unseen. A spell that only moves its user takes the place of the Stride when it gets there and as many Strides as the actions it
    /// takes wouldn't.
    /// </summary>
    public sealed class CombatStrideBehavior : CombatTurnBehavior
    {
        public CombatStrideBehavior()
            : base("Combat Stride", 20)
        {
        }

        public override AIBehavior Copy()
        {
            CombatStrideBehavior Clone = new CombatStrideBehavior();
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
            if (!Encounter.CanUseStride(Owner) || Posture == CombatTactics.Postures.Retreat || Posture == CombatTactics.Postures.Defensive)
            {
                return ListSteps;
            }

            PlayerCharacter AITarget = GetAITarget();
            if (AITarget == null || IsInStrikeRange(AITarget))
            {
                return ListSteps;
            }

            // Already standing where it would go, the owner doesn't spend an action on a Stride that goes nowhere.
            Vector3 Destination = ApproachAI.GetDestination(Owner, AITarget);
            if (ApproachAI.IsAt(Owner, Destination))
            {
                return ListSteps;
            }

            // Nor on one that a spell on it would answer with more damage than the Strike it goes for.
            int AnswerDamage = KnownSpellTriggers.GetAnswerDamage(Encounter.Fight, CreatureAction.CreateMove(Owner, NamedAction.StrideName, CreatureAction.Scopes.Whole));
            if (AnswerDamage > 0 && AnswerDamage >= GetAIStrikeWorth(Encounter, AITarget))
            {
                return ListSteps;
            }

            CharacterCapability SneakCapability = GetAICapability(EncounterSneakEffect.Name);
            if (SneakCapability != null && EncounterAwareness.GetDetectionState(Encounter.Fight, AITarget, Owner) != EncounterAwareness.DetectionStates.Observed)
            {
                ListSteps.Add(new CombatSneakStep(Owner, Encounter, SneakCapability, Destination));
                return ListSteps;
            }

            CharacterCapability MoveSpell = ChooseAIMoveSpell(AITarget, Vector3.Distance(Owner.Position, Destination));
            if (MoveSpell != null)
            {
                ListSteps.Add(new CombatCapabilityStep(Owner, Encounter, MoveSpell, AITarget, null));
                return ListSteps;
            }

            ListSteps.Add(new CombatStrideStep(Owner, Encounter, Destination));
            return ListSteps;
        }

        // The damage of the Strike the owner walks up to its target for. 0 when it has none.
        private int GetAIStrikeWorth(OverworldEncounter Encounter, PlayerCharacter AITarget)
        {
            PlayerCharacter Owner = Params.Owner;
            Weapon ApproachWeapon = Encounter.GetAIApproachWeapon(Owner);
            if (ApproachWeapon == null)
            {
                return 0;
            }

            return StrikeValueAI.GetAIHitDamage(Owner, AITarget, ApproachWeapon, StrikeChoiceAI.GetAIStrikeType(Owner, ApproachWeapon, AITarget));
        }

        // The spell that brings the owner that far with the fewest actions, when as many Strides wouldn't. Null when it has none.
        private CharacterCapability ChooseAIMoveSpell(PlayerCharacter AITarget, float NeededUnits)
        {
            PlayerCharacter Owner = Params.Owner;
            float StrideUnits = PracticeMath.StrideUnits(Owner);
            CharacterCapability BestSpell = null;
            int FewestActions = int.MaxValue;
            if (NeededUnits <= StrideUnits)
            {
                return null;
            }

            foreach (CharacterCapability EncounterCapability in Owner.GetEncounterCapabilities())
            {
                int ActionCost = Owner.Combat.GetDiscountedActionCost(EncounterCapability);
                if (Owner.Combat.ActionsLeft < ActionCost || NeededUnits <= ActionCost * StrideUnits || ActionCost >= FewestActions)
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                if (GetAIPreview(EncounterCapability, AITarget).ExpectedMoveUnits >= NeededUnits)
                {
                    BestSpell = EncounterCapability;
                    FewestActions = ActionCost;
                }
            }

            return BestSpell;
        }
    }

    public sealed class CombatStrideStep : CombatTurnStep
    {
        private readonly Vector3 Destination;

        public CombatStrideStep(PlayerCharacter Owner, OverworldEncounter Encounter, Vector3 Destination)
            : base("Stride", Owner, Encounter)
        {
            this.Destination = Destination;
        }

        protected override bool UseTurnAction()
        {
            return Encounter.TryStride(Owner, Destination);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatStrideStep(Owner, Encounter, Destination);
        }
    }
}
