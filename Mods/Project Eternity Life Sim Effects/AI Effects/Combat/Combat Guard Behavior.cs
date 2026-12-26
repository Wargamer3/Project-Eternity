using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature hurt or outnumbered keeps its guard up in front of a hostile that can reach it, between two blows of its own.
    /// </summary>
    public sealed class CombatGuardBehavior : CombatInstinctBehavior
    {
        private const string Name = "Combat Guard";
        private const int BaseWeight = 28;

        public CombatGuardBehavior()
            : base(Name, BaseWeight)
        {
        }

        public override AIBehavior Copy()
        {
            CombatGuardBehavior Clone = new CombatGuardBehavior();
            CopyTo(Clone);
            return Clone;
        }

        protected override int GetAISeverity()
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (!Encounter.CanGuard(Owner) || SituationAI.HasJustChosen(Owner, Name))
            {
                return 0;
            }

            PlayerCharacter NearestHostile = Encounter.Fight.NearestHostile(Owner);
            if (NearestHostile == null || Encounter.GetAIStrikeWeapon(NearestHostile, Owner) == null)
            {
                return 0;
            }

            return SituationAI.GetDanger(Owner);
        }

        protected override void AddAISteps(List<AutomatedAction> ListSteps)
        {
            ListSteps.Add(new CombatGuardStep(Params.Owner, Params.Owner.Combat.CombatEncounter));
        }
    }

    public sealed class CombatGuardStep : CombatTurnStep
    {
        public CombatGuardStep(PlayerCharacter Owner, OverworldEncounter Encounter)
            : base("Guard", Owner, Encounter)
        {
        }

        protected override bool UseTurnAction()
        {
            return Encounter.StartGuard(Owner);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatGuardStep(Owner, Encounter);
        }
    }
}
