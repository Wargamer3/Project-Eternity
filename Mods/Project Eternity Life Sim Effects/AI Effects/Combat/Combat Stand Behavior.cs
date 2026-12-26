using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Has a prone creature stand up before anything else on its turn: prone, it can't move and attacks worse. Even a creature forced to flee stands first.
    /// </summary>
    public sealed class CombatStandBehavior : CombatTurnBehavior
    {
        public CombatStandBehavior()
            : base("Combat Stand", 1100)
        {
        }

        public override AIBehavior Copy()
        {
            CombatStandBehavior Clone = new CombatStandBehavior();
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
            if (!Owner.Combat.Prone || !Encounter.CanAct(Owner))
            {
                return ListSteps;
            }

            // One that also moves is worth it when what it would attack is out of its reach.
            PlayerCharacter AITarget = GetAITarget();
            bool NeedsToMove = AITarget != null && !IsInStrikeRange(AITarget);
            CharacterCapability StandCapability = null;
            float LongestMoveUnits = -1f;
            foreach (CharacterCapability EncounterCapability in Encounter.GetCapabilitiesInEncounter(Owner))
            {
                EncounterCapability.Init(Params);
                AIActionPreview StandPreview = GetAIPreview(EncounterCapability, Owner);
                if (!StandPreview.StandsUp || !CanActivate(EncounterCapability))
                {
                    continue;
                }

                float MoveUnits = StandPreview.ExpectedMoveUnits;
                if (!NeedsToMove)
                {
                    MoveUnits = -MoveUnits;
                }

                bool IsCheaper = StandCapability != null && MoveUnits == LongestMoveUnits && EncounterCapability.ActionCost < StandCapability.ActionCost;
                if (StandCapability == null || MoveUnits > LongestMoveUnits || IsCheaper)
                {
                    StandCapability = EncounterCapability;
                    LongestMoveUnits = MoveUnits;
                }
            }

            if (StandCapability != null)
            {
                ListSteps.Add(new CombatCapabilityStep(Owner, Encounter, StandCapability, null, null));
            }

            return ListSteps;
        }

        private static bool CanActivate(CharacterCapability EncounterCapability)
        {
            foreach (ActionEffect ActiveEffect in EncounterCapability.ListActionEffect)
            {
                if (ActiveEffect.CanActivate(EncounterCapability))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
