using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground a creature can burrow into: open earth, sand or snow, not rock, water, the floor of a building nor that of a dungeon.
    public static class DiggableGround
    {
        private const float CeilingClearance = PracticeMath.UnitsPerMeter;

        // The point is in the frame of the creature's chunk.
        public static bool IsAt(PlayerCharacter Creature, Vector3 Point)
        {
            MapInfo Frame = CombatFrame.FrameOf(Creature);
            if (Math.Abs(CombatFrame.GetStandingHeight(Frame, Point) - Point.Z) > PhysicsManager.CharacterStepHeight)
            {
                return false;
            }

            // Without a world, as in a practice, the ground is open earth.
            if (Creature.SharedMapContex.RootMapContainer == null)
            {
                return true;
            }

            Vector3 ChunkShift = ChunkOrigin.Shift(Frame);
            float WorldX = Point.X + ChunkShift.X;
            float WorldZ = Point.Y + ChunkShift.Z;
            if (WorldStream.DungeonPlaces.GetPlaceAt(new Vector2(WorldX, WorldZ)) != null || WeatherDraw.IsUnderBuildingAt(WorldX, WorldZ, Point.Z + CeilingClearance))
            {
                return false;
            }

            SurfaceKind Ground = SurfaceData.At(WorldX, WorldZ, Point.Z).Kind;
            return Ground != SurfaceKind.Rock && Ground != SurfaceKind.Water;
        }
    }
}
