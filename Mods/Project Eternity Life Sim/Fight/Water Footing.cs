using Microsoft.Xna.Framework;
using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature whose feet stay on the water when it stops there, as one that walks on lilies.
    public static class WaterFooting
    {
        // Keeps its body on the surface under its feet. False when it isn't standing on water.
        public static bool Hold(PlayerCharacter Creature, PhysicsManager Physics)
        {
            if (!Creature.Combat.StandsOnWater || Creature.CurrentHP <= 0 || Creature.Combat.Prone || Creature.Movement.Swimming.Active)
            {
                return false;
            }

            Vector3 Surface;
            bool IsTemporary;
            BuildingItem FlimsyFloor;
            MapInfo[] ArrayChunk = new MapInfo[] { CombatFrame.FrameOf(Creature) };
            bool HasSurface = TraversalSurfaces.GetGround(Creature, ArrayChunk, Creature.Position, out Surface, out IsTemporary, out FlimsyFloor);
            if (!HasSurface || !IsTemporary || FlimsyFloor != null || Math.Abs(Creature.Position.Z - Surface.Z) > PhysicsManager.CharacterStepHeight)
            {
                return false;
            }

            Physics.MoveTraversalBody(Creature, Surface);
            Creature.Combat.Fall.Reset(Creature, Surface.Z);
            return true;
        }
    }
}
