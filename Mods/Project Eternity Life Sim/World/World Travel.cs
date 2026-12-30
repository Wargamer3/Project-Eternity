using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Moving a character across the world at once, such as a teleportation to a town: the chunk at the destination is loaded and woken, the character stops what it was doing
    // and stands there, and its companions in the world come beside it.
    public static class WorldTravel
    {
        private const float BesideFeet = 5f;
        // How near the others of its party stand to come along with a character.
        private const float FellowFeet = 60f;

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

        // The members of the character's party near enough to come along.
        public static List<PlayerCharacter> GetFellowTravelers(NavMapGameManager Manager, PlayerCharacter Traveler)
        {
            List<PlayerCharacter> ListFellow = new List<PlayerCharacter>();
            foreach (PartyMember ActiveMember in Manager.Home.Party.Roster)
            {
                PlayerCharacter Body = ActiveMember.Body;
                bool CanCome = Body != null && Body != Traveler && !Body.Combat.Dead && Body.Combat.CombatEncounter == null && Body.SharedMapContex.CurrentMapInfo != null;
                if (CanCome && Vector3.Distance(ArenaGround.GetWorldPosition(Body), ArenaGround.GetWorldPosition(Traveler)) <= PracticeMath.ToUnits(FellowFeet))
                {
                    ListFellow.Add(Body);
                }
            }

            return ListFellow;
        }

        // Stands the characters beside the arrival, one after the other.
        public static void BringAlong(MapInfo DestinationChunk, Vector3 Feet, List<PlayerCharacter> ListFellow)
        {
            float Offset = PracticeMath.ToUnits(BesideFeet);
            foreach (PlayerCharacter Fellow in ListFellow)
            {
                PlaceTraveler(DestinationChunk, Fellow, Feet - new Vector3(Offset, 0f, 0f));
                Offset += PracticeMath.ToUnits(BesideFeet);
            }
        }

        // WorldPoint is where the character arrives, its height last.
        public static void TravelTo(NavMapGameManager Manager, PlayerCharacter Traveler, Vector3 WorldPoint)
        {
            Vector3 Feet;
            MapInfo DestinationChunk = GetChunkAt(WorldPoint, out Feet);
            TravelTo(Manager, Traveler, DestinationChunk, Feet);
        }

        // Places the character at the point of the world, its height last, without its companions.
        public static void StandAt(NavMapGameManager Manager, PlayerCharacter Traveler, Vector3 WorldPoint)
        {
            Vector3 Feet;
            MapInfo DestinationChunk = GetChunkAt(WorldPoint, out Feet);
            Manager.AwakeMap(DestinationChunk);
            PlaceTraveler(DestinationChunk, Traveler, Feet);
        }

        // Feet is where the character arrives, in the coordinates of the destination chunk.
        public static void TravelTo(NavMapGameManager Manager, PlayerCharacter Traveler, MapInfo DestinationChunk, Vector3 Feet)
        {
            Manager.AwakeMap(DestinationChunk);
            PlaceTraveler(DestinationChunk, Traveler, Feet);
            float Offset = PracticeMath.ToUnits(BesideFeet);
            foreach (PlayerCharacter OwnCreature in Traveler.Companions.GetCreaturesInWorld())
            {
                PlaceTraveler(DestinationChunk, OwnCreature, Feet + new Vector3(Offset, 0f, 0f));
                Offset += PracticeMath.ToUnits(BesideFeet);
            }
        }

        private static MapInfo GetChunkAt(Vector3 WorldPoint, out Vector3 Feet)
        {
            MapInfo DestinationChunk = ArenaGround.GetChunkAt(new Vector2(WorldPoint.X, WorldPoint.Y), out Feet);
            Feet.Z = WorldPoint.Z;
            return DestinationChunk;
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
