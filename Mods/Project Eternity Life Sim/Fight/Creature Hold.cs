using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The larger creatures a jumper can use as walls.
    public static class CreatureHold
    {
        // The creature the jumper would hold onto at the point, in the frame of its chunk. Null when none is close enough.
        public static PlayerCharacter GetHeldCreature(Skirmish Fight, PlayerCharacter Jumper, Vector3 Point)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                bool IsLarger = Combatant != Jumper && Combatant.CurrentHP > 0 && Combatant.CreatureSize.GetSize() > Jumper.CreatureSize.GetSize();
                if (IsLarger && IsBeside(Jumper, Point, Combatant))
                {
                    return Combatant;
                }
            }

            return null;
        }

        // Against its side, no higher than a body over its feet for each size above Medium.
        private static bool IsBeside(PlayerCharacter Jumper, Vector3 Point, PlayerCharacter Creature)
        {
            Vector3 Offset = CombatFrame.PositionSeenBy(Jumper, Creature) - Point;
            float Distance = new Vector2(Offset.X, Offset.Y).Length();
            float Adjacent = OverworldEncounter.GetAdjacentDistanceUnits(Jumper, Creature);
            int BodyCount = Math.Max(1, Creature.CreatureSize.GetSize() - CharacterAncestry.CharacterSizes.Medium + 1);
            return Distance <= Adjacent + PhysicsManager.WallReach && Distance >= Adjacent - 1f && -Offset.Z >= 0f && -Offset.Z <= PhysicsManager.CharacterLength * BodyCount;
        }
    }
}
