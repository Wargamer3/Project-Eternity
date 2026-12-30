using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hands of a creature that reach through an opening of its spell, as if it stood where the other opening is: the zone of the spell.
    public static class FarHand
    {
        private const float ReachFeet = 5f;

        // The point is in the frame of the creature's chunk.
        public static bool Reaches(PlayerCharacter Creature, Vector3 Point)
        {
            foreach (ActiveSpell OwnSpell in Creature.ActiveSpells.GetCastSpells())
            {
                if (!OwnSpell.ReachesFromZone)
                {
                    continue;
                }

                foreach (SpellZone HandZone in OwnSpell.ListZone)
                {
                    Vector3 Center = HandZone.GetArea(CombatFrame.FrameOf(Creature)).Origin;
                    if (Vector3.Distance(Center, Point) <= PracticeMath.ToUnits(ReachFeet + ReachFeet * .5f))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // True once its user left the place where it cast the spell, which closes the openings.
        public static bool IsOutOfPlace(ActiveSpell ReachingSpell)
        {
            if (ReachingSpell.UserPlaceAtCast == null)
            {
                return false;
            }

            PlayerCharacter SpellUser = ReachingSpell.SpellUser;
            return Vector3.Distance(SpellUser.Position, ReachingSpell.UserPlaceAtCast.GetPointFor(SpellUser)) > PracticeMath.ToUnits(ReachFeet * .5f);
        }

        // How far its hands go at most, in feet. 0 for a creature without such a spell.
        public static float GetFarthestFeet(PlayerCharacter Creature)
        {
            float FarthestFeet = 0f;
            foreach (ActiveSpell OwnSpell in Creature.ActiveSpells.GetCastSpells())
            {
                if (OwnSpell.ReachesFromZone)
                {
                    FarthestFeet = System.Math.Max(FarthestFeet, OwnSpell.RangeFeet + ReachFeet);
                }
            }

            return FarthestFeet;
        }

        public static bool Reaches(PlayerCharacter Creature, PlayerCharacter Target)
        {
            return Reaches(Creature, CombatFrame.PositionSeenBy(Creature, Target));
        }
    }
}
