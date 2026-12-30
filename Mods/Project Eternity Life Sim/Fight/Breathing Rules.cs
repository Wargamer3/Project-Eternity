namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which creatures need air, and which breathe water.
    public static class BreathingRules
    {
        private static readonly string[] ArrayBreathlessTrait = new string[] { "Undead", "Construct", "Elemental", "Spirit", "Incorporeal" };
        private static readonly string[] ArrayWaterTrait = new string[] { "Aquatic", "Amphibious", "Water" };

        public static bool NeedsNoAir(PlayerCharacter Creature)
        {
            return HasOneOf(Creature, ArrayBreathlessTrait) || Creature.ActiveSpells.GivesAir();
        }

        // True when the creature can stay under water: it breathes there, or it keeps its head out of it.
        public static bool BreathesInWater(PlayerCharacter Creature)
        {
            return HasOneOf(Creature, ArrayWaterTrait) || Creature.ActiveSpells.GivesWaterBreath();
        }

        private static bool HasOneOf(PlayerCharacter Creature, string[] ArrayTraitName)
        {
            foreach (string TraitName in ArrayTraitName)
            {
                if (Creature.HasCreatureTraitNamed(TraitName))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
