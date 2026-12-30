using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells that attempt to counteract what moves a creature without crossing the space between, as a teleportation: those that last on the creature, and the zones it would
    // leave or come into. Some also attempt to counteract a summoning into their zone.
    public static class PlanarBars
    {
        // Destination: in the frame of the chunk of the creature.
        public static bool StopsTeleport(Skirmish Fight, PlayerCharacter Creature, Vector3 Destination, ActiveSpell TeleportSpell)
        {
            foreach (ActiveSpell AffectingSpell in Creature.ActiveSpells.GetAffectingSpells())
            {
                if (AffectingSpell.BarsTeleports && AffectingSpell.ListZone.Count == 0 && Stops(Fight, AffectingSpell, TeleportSpell))
                {
                    return true;
                }
            }

            float LargerSpace = SpellDamageArea.GetLargerSpaceUnits(Creature);
            foreach (SpellZone SealedZone in Fight.GetSpellZones())
            {
                bool CrossesEdge = SealedZone.Covers(Creature) != SealedZone.ContainsSpaceAt(Destination, CombatFrame.FrameOf(Creature), LargerSpace);
                if (SealedZone.SourceSpell.BarsTeleports && CrossesEdge && Stops(Fight, SealedZone.SourceSpell, TeleportSpell))
                {
                    return true;
                }
            }

            return false;
        }

        // Place: in the frame given.
        public static bool StopsSummoning(Skirmish Fight, Vector3 Place, MapInfo Frame, ActiveSpell SummoningSpell)
        {
            foreach (SpellZone SealedZone in Fight.GetSpellZones())
            {
                if (SealedZone.SourceSpell.BarsSummonings && SealedZone.ContainsPoint(Place, Frame) && Stops(Fight, SealedZone.SourceSpell, SummoningSpell))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Stops(Skirmish Fight, ActiveSpell BarringSpell, ActiveSpell StoppedSpell)
        {
            return SpellGlobes.Stops(Fight, BarringSpell, StoppedSpell.CastSpell.Name, StoppedSpell.CastRank, StoppedSpell.DifficultyClass);
        }
    }
}
