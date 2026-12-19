using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Moving a character across the world at once, such as a teleportation to a town: the chunk at the destination is loaded and woken, the character stops what it was doing
    // and stands on its ground, and its companions in the world come beside it.
    public static class WorldTravel
    {
        private const float BesideFeet = 5f;

        // The towns within the distance of the character, by their record in the town book. Empty when the character is not in the world.
        public static List<TownRecord> GetTownsWithin(PlayerCharacter Traveler, int MaxDistanceFeet)
        {
            List<TownRecord> ListTown = new List<TownRecord>();
            float TravelerX;
            float TravelerZ;
            if (TownLife.Book == null || !RideGuide.WorldOf(Traveler, out TravelerX, out TravelerZ))
            {
                return ListTown;
            }

            foreach (TownRecord WorldTown in TownLife.Book.Towns)
            {
                float DistanceFeet = Vector2.Distance(new Vector2(TravelerX, TravelerZ), new Vector2(WorldTown.X, WorldTown.Z)) / PracticeMath.ToUnits(1f);
                if (DistanceFeet <= MaxDistanceFeet && DistanceFeet > WorldTown.Radius / PracticeMath.ToUnits(1f))
                {
                    ListTown.Add(WorldTown);
                }
            }

            return ListTown;
        }

        public static void TravelTo(NavMapGameManager Manager, PlayerCharacter Traveler, TownRecord DestinationTown)
        {
            Vector3 Feet;
            MapInfo DestinationChunk = ArenaGround.GetChunkAt(new Vector2(DestinationTown.X, DestinationTown.Z), out Feet);
            Manager.AwakeMap(DestinationChunk);
            PlaceTraveler(DestinationChunk, Traveler, Feet);
            float Offset = PracticeMath.ToUnits(BesideFeet);
            foreach (CharacterCompanion OwnCompanion in Traveler.Companions.ListCompanion)
            {
                if (OwnCompanion.Creature != null && OwnCompanion.IsInWorld())
                {
                    PlaceTraveler(DestinationChunk, OwnCompanion.Creature, Feet + new Vector3(Offset, 0f, 0f));
                    Offset += PracticeMath.ToUnits(BesideFeet);
                }
            }

            Traveler.Logs.AddLog("Teleported to " + DestinationTown.Name + ".");
        }

        private static void PlaceTraveler(MapInfo DestinationChunk, PlayerCharacter Traveler, Vector3 Feet)
        {
            while (Traveler.Orders.TopObjective() != null)
            {
                Traveler.Orders.PopTopObjective();
            }

            Traveler.Movement.Seating.Cancel(Traveler);
            Traveler.Orders.ReleaseFurnitureReservations();
            DestinationChunk.Adopt(Traveler);
            Traveler.Movement.SetPosition(Feet);
        }
    }
}
