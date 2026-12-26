using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A sense other than sight an active spell gives the creatures it affects, as tremorsense or the sense of heat. A precise one tells where a creature is as well as sight
    // does; an imprecise one tells the space of a creature that would be undetected, which stays hidden.
    public sealed class ActiveSpellSense
    {
        public readonly int RangeFeet;
        public readonly bool IsPrecise;
        // The traits, separated by |, one of which the creature needs to be sensed. Empty for any creature.
        public readonly string NeededTraitPaths;
        // The groups of armor, separated by |, that also let a creature without the traits be sensed, as metal armor.
        public readonly string NeededArmorGroups;
        // The traits, separated by |, that keep a creature from being sensed, as undead from a sense of warmth.
        public readonly string ExcludedTraitPaths;
        // The immunities, separated by |, that keep a creature from being sensed, as that to bleed damage from a sense of blood.
        public readonly string ExcludedImmunities;
        // Only a creature that touches the ground and moved in its last turn is sensed, as by the vibrations it makes.
        public readonly bool NeedsGroundMovement;

        public ActiveSpellSense(int RangeFeet, bool IsPrecise, string NeededTraitPaths, string NeededArmorGroups, string ExcludedTraitPaths, string ExcludedImmunities,
            bool NeedsGroundMovement)
        {
            this.RangeFeet = RangeFeet;
            this.IsPrecise = IsPrecise;
            this.NeededTraitPaths = NeededTraitPaths;
            this.NeededArmorGroups = NeededArmorGroups;
            this.ExcludedTraitPaths = ExcludedTraitPaths;
            this.ExcludedImmunities = ExcludedImmunities;
            this.NeedsGroundMovement = NeedsGroundMovement;
        }

        public bool Senses(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            if (CombatFrame.Distance(Observer, Creature) > PracticeMath.ToUnits(RangeFeet) || CharacterActiveSpells.HasOneTrait(Creature, ExcludedTraitPaths))
            {
                return false;
            }

            foreach (string ExcludedImmunity in ExcludedImmunities.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Creature.Combat.IsImmune(ExcludedImmunity))
                {
                    return false;
                }
            }

            if (NeedsGroundMovement && (OverworldEncounter.IsHoldingFlight(Creature) || !Creature.Combat.TookMoveAction))
            {
                return false;
            }

            bool NeedsSomething = NeededTraitPaths.Length > 0 || NeededArmorGroups.Length > 0;
            return !NeedsSomething || CharacterActiveSpells.HasOneTrait(Creature, NeededTraitPaths) || WearsNeededArmor(Creature);
        }

        private bool WearsNeededArmor(PlayerCharacter Creature)
        {
            Armor WornArmor = Creature.Combat.WornArmor;
            return WornArmor != null && WornArmor.Group.Length > 0 && Array.IndexOf(NeededArmorGroups.Split('|', StringSplitOptions.TrimEntries), WornArmor.Group) >= 0;
        }
    }
}
