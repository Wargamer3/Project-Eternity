using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The water a creature is in: that of the world, where it swims at the surface, or the one a spell fills an area with, which goes over its head.
    public static class EncounterWater
    {
        public static bool IsInWater(PlayerCharacter Creature)
        {
            return Creature.Movement.Swimming.Active || Creature.Combat.IsInConjuredWater;
        }

        // Notes who stands in the water of a spell, then who has air and who doesn't.
        public static void Follow(Skirmish Fight)
        {
            List<SpellZone> ListZone = Fight.GetSpellZones();
            foreach (PlayerCharacter Creature in new List<PlayerCharacter>(Fight.Bodies))
            {
                Creature.Combat.IsInConjuredWater = false;
                foreach (SpellZone WaterZone in ListZone)
                {
                    if (WaterZone.IsWater && WaterZone.ContainsPoint(Creature.Position, CombatFrame.FrameOf(Creature)))
                    {
                        Creature.Combat.IsInConjuredWater = true;
                    }
                }

                Creature.Combat.Breath.Follow(Fight, ListZone);
            }
        }
    }
}
