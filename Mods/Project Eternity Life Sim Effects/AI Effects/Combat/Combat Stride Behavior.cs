using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Walks to where the owner's strike reaches the hostile its posture picks. It stays put while the owner retreats or plays defensively,
    /// and stays within its leash while it holds a position. While the hostile doesn't observe the owner, as when the owner is invisible or hidden,
    /// it Sneaks there at half Speed to stay unseen.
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

            float StrikeNear;
            float StrikeFar;
            GetStrikeBand(out StrikeNear, out StrikeFar);
            Vector3 Destination = FightStand.Choose(Owner, AITarget, StrikeNear, StrikeFar);
            if (Posture == CombatTactics.Postures.HoldPosition)
            {
                Destination = KeepWithinLeash(Destination);
            }

            // Already standing where it would go, the owner doesn't spend an action on a Stride that goes nowhere.
            if (Vector3.Distance(Destination, Owner.Position) <= 2f * NavMeshLimits.AgentRadius)
            {
                return ListSteps;
            }

            CharacterCapability SneakCapability = GetAICapability(EncounterSneakEffect.Name);
            if (SneakCapability != null && EncounterAwareness.GetDetectionState(Encounter.Fight, AITarget, Owner) != EncounterAwareness.DetectionStates.Observed)
            {
                ListSteps.Add(new CombatSneakStep(Owner, Encounter, SneakCapability, Destination));
                return ListSteps;
            }

            ListSteps.Add(new CombatStrideStep(Owner, Encounter, Destination));
            return ListSteps;
        }

        // The point of the leash around the held place nearest to Destination.
        private Vector3 KeepWithinLeash(Vector3 Destination)
        {
            CombatTactics Tactics = Params.Owner.Combat.Tactics;
            Vector3 HeldPlace = Tactics.GetHeldPlace(Params.Owner.SharedMapContex.CurrentMapInfo);
            Vector3 Offset = Destination - HeldPlace;
            float LeashRadius = Tactics.GetLeashRadius();
            if (Offset.Length() <= LeashRadius)
            {
                return Destination;
            }

            Offset.Normalize();
            return HeldPlace + Offset * LeashRadius;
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
