using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The terrain a creature stands in and whether it is in the wild, as those a ranger hides in or favors. Read from the world again only once the creature moved.
    /// A town, a building and a dungeon aren't natural. Without a world, as in a practice, the ground is open plains.
    /// </summary>
    public sealed class NaturalSurroundings
    {
        public enum Terrains : byte { Aquatic, Arctic, Desert, Forest, Mountain, Plains, Sky, Swamp, Underground }

        private const float CeilingClearance = PracticeMath.UnitsPerMeter;
        private const float ReadAgainFeet = 5f;
        private const float ForestFeet = 50f;
        // The trees within that distance that make a place a forest.
        private const int ForestTrees = 3;

        private readonly PlayerCharacter Creature;
        private readonly List<Terrains> ListGroundTerrain;
        private bool IsWild;
        private bool IsRead;
        private Vector3 ReadPosition;
        private MapInfo ReadFrame;

        public NaturalSurroundings(PlayerCharacter Creature)
        {
            this.Creature = Creature;
            ListGroundTerrain = new List<Terrains>();
        }

        public bool IsNatural()
        {
            ReadAround();
            return IsWild;
        }

        public bool IsIn(Terrains Terrain)
        {
            ReadAround();
            if (IsWild && OverworldEncounter.IsHoldingFlight(Creature))
            {
                return Terrain == Terrains.Sky;
            }

            return ListGroundTerrain.Contains(Terrain);
        }

        private void ReadAround()
        {
            MapInfo Frame = CombatFrame.FrameOf(Creature);
            if (IsRead && Frame == ReadFrame && Vector3.Distance(Creature.Position, ReadPosition) < PracticeMath.ToUnits(ReadAgainFeet))
            {
                return;
            }

            IsRead = true;
            ReadFrame = Frame;
            ReadPosition = Creature.Position;
            IsWild = false;
            ListGroundTerrain.Clear();
            if (Creature.SharedMapContex.RootMapContainer == null)
            {
                IsWild = true;
                ListGroundTerrain.Add(Terrains.Plains);
                return;
            }

            Vector3 ChunkShift = ChunkOrigin.Shift(Frame);
            ReadWorld(Creature.Position.X + ChunkShift.X, Creature.Position.Y + ChunkShift.Z, Creature.Position.Z);
        }

        private void ReadWorld(float WorldX, float WorldZ, float FeetHeight)
        {
            if (WorldStream.DungeonPlaces.GetPlaceAt(new Vector2(WorldX, WorldZ)) != null)
            {
                ListGroundTerrain.Add(Terrains.Underground);
                return;
            }

            float CeilingHeight = FeetHeight + CeilingClearance;
            bool IsInTown = TownLife.Book != null && TownLife.Book.At(WorldX, WorldZ) >= 0;
            if (IsInTown || WeatherDraw.IsUnderBuildingAt(WorldX, WorldZ, CeilingHeight))
            {
                return;
            }

            IsWild = true;
            if (RockCover.IsUnderRockAt(WorldX, WorldZ, CeilingHeight))
            {
                ListGroundTerrain.Add(Terrains.Underground);
                return;
            }

            ReadGround(SurfaceData.At(WorldX, WorldZ, FeetHeight).Kind, ForestScatter.HasTreesAround(WorldX, WorldZ, PracticeMath.ToUnits(ForestFeet), ForestTrees));
        }

        private void ReadGround(SurfaceKind Ground, bool IsForest)
        {
            if (Ground == SurfaceKind.Water)
            {
                ListGroundTerrain.Add(Terrains.Aquatic);
                return;
            }

            if (Ground == SurfaceKind.Snow)
            {
                ListGroundTerrain.Add(Terrains.Arctic);
            }

            if (Ground == SurfaceKind.Rock)
            {
                ListGroundTerrain.Add(Terrains.Mountain);
            }

            if (IsForest)
            {
                ListGroundTerrain.Add(Terrains.Forest);
            }

            if (ListGroundTerrain.Count == 0)
            {
                ListGroundTerrain.Add(Terrains.Plains);
            }
        }
    }
}
