using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Hide the owner's Hide queued, against the combatants it has cover against or is concealed from.
    public sealed class CombatHideStep : CombatTurnStep
    {
        private readonly CharacterCapability HideCapability;
        private readonly int ActionCost;

        public CombatHideStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability HideCapability, int ActionCost)
            : base("Hide", Owner, Encounter)
        {
            this.HideCapability = HideCapability;
            this.ActionCost = ActionCost;
        }

        protected override bool UseTurnAction()
        {
            return EncounterHide.Use(Encounter, Owner, HideCapability, ActionCost, RandomHelper.Next(20) + 1);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatHideStep(Owner, Encounter, HideCapability, ActionCost);
        }
    }

    // A Point Out of the creature the owner's Point Out queued.
    public sealed class CombatPointOutStep : CombatTurnStep
    {
        private readonly CharacterCapability PointOutCapability;
        private readonly int ActionCost;
        private readonly PlayerCharacter PointedCreature;

        public CombatPointOutStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability PointOutCapability, int ActionCost, PlayerCharacter PointedCreature)
            : base("PointOut", Owner, Encounter)
        {
            this.PointOutCapability = PointOutCapability;
            this.ActionCost = ActionCost;
            this.PointedCreature = PointedCreature;
        }

        protected override bool UseTurnAction()
        {
            return EncounterPointOut.Use(Encounter, Owner, PointOutCapability, ActionCost, PointedCreature);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatPointOutStep(Owner, Encounter, PointOutCapability, ActionCost, PointedCreature);
        }
    }

    // A Sneak toward the destination, as far as half the owner's Speed takes it.
    public sealed class CombatSneakStep : CombatTurnStep
    {
        private readonly CharacterCapability SneakCapability;
        private readonly Vector3 Destination;

        public CombatSneakStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability SneakCapability, Vector3 Destination)
            : base("Sneak", Owner, Encounter)
        {
            this.SneakCapability = SneakCapability;
            this.Destination = Destination;
        }

        protected override bool UseTurnAction()
        {
            return Encounter.UseSneak(Owner, SneakCapability, Destination, Encounter.GetActionCost(Owner, SneakCapability));
        }

        protected override AutomatedAction Copy()
        {
            return new CombatSneakStep(Owner, Encounter, SneakCapability, Destination);
        }
    }
}
