using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How far a spell takes its user outside an encounter, gathered from the effects of its Spell Cast moment, such as to a town within 100 miles.
    public sealed class SpellTravel
    {
        // What its user goes in by, and comes out of near the town.
        public enum Passages : byte { None, Tree, Fire }

        private const float RoundsPerHour = 600f;
        // How near its user stands to what it goes in by, and to what it comes out of.
        private const float PassageReachFeet = 15f;
        private const float BesideFeet = 4f;
        // How many chunks around the middle of the town it looks for something to come out of.
        private const int PassageRings = 3;

        // 0 when the spell does not travel.
        public int MaxDistanceFeet;
        public Passages Passage;
        // How far it goes in a round, in feet. 0 for a spell that arrives at once.
        public int SpeedFeet;
        // It goes that many times as fast as its user flies. 0 for a spell that flies nobody.
        public int FlightMultiplier;
        // The time it takes besides, in hours.
        public double Hours;

        public bool IsRequested()
        {
            return MaxDistanceFeet > 0;
        }

        public void Clear()
        {
            MaxDistanceFeet = 0;
            Passage = Passages.None;
            SpeedFeet = 0;
            FlightMultiplier = 0;
            Hours = 0d;
        }

        // True when its user has what the journey starts from: a tree or a fire beside it, or wings.
        public bool CanSetOut(PlayerCharacter Traveler)
        {
            if (FlightMultiplier > 0 && Traveler.Combat.OwnFlySpeedFeet == 0)
            {
                return false;
            }

            if (Passage == Passages.None)
            {
                return true;
            }

            float ReachUnits = PracticeMath.ToUnits(PassageReachFeet);
            MapInfo TravelerChunk = Traveler.SharedMapContex.CurrentMapInfo;
            foreach (MapInfo Chunk in ChunkCross.ChunksNear(TravelerChunk, Traveler.Position, ReachUnits))
            {
                Vector3 LocalPosition = ChunkOrigin.Rebase(Traveler.Position, TravelerChunk, Chunk);
                Vector3 Entrance;
                if (FindPassage(Chunk, new Vector2(LocalPosition.X, LocalPosition.Y), ReachUnits, out Entrance))
                {
                    return true;
                }
            }

            return false;
        }

        private bool FindPassage(MapInfo Chunk, Vector2 LocalPoint, float DistanceUnits, out Vector3 Place)
        {
            if (Passage == Passages.Tree)
            {
                return WorldPassages.FindTree(Chunk, LocalPoint, DistanceUnits, out Place);
            }

            return WorldPassages.FindFire(Chunk, LocalPoint, DistanceUnits, out Place);
        }

        // How long the journey to the town takes, in hours.
        public double GetHours(PlayerCharacter Traveler, TownRecord DestinationTown)
        {
            int RoundFeet = SpeedFeet + FlightMultiplier * Traveler.Combat.OwnFlySpeedFeet;
            float WorldX;
            float WorldZ;
            if (RoundFeet <= 0 || !RideGuide.WorldOf(Traveler, out WorldX, out WorldZ))
            {
                return Hours;
            }

            float DistanceFeet = Vector2.Distance(new Vector2(WorldX, WorldZ), new Vector2(DestinationTown.X, DestinationTown.Z)) / PracticeMath.ToUnits(1f);
            return Hours + DistanceFeet / (RoundFeet * RoundsPerHour);
        }

        // Where the travelers arrive: in the middle of the town, or beside the nearest tree or fire to it.
        public MapInfo GetArrival(TownRecord DestinationTown, out Vector3 Feet)
        {
            Vector2 TownMiddle = new Vector2(DestinationTown.X, DestinationTown.Z);
            MapInfo TownChunk = ArenaGround.GetChunkAt(TownMiddle, out Feet);
            if (Passage == Passages.None)
            {
                return TownChunk;
            }

            float ChunkSize = WorldStream.Slot.ChunkSize;
            for (int R = 0; R <= PassageRings; R++)
            {
                for (int X = -R; X <= R; X++)
                {
                    for (int Y = -R; Y <= R; Y++)
                    {
                        bool IsOnRing = X == -R || X == R || Y == -R || Y == R;
                        Vector3 ChunkFeet;
                        Vector3 Exit;
                        if (!IsOnRing)
                        {
                            continue;
                        }

                        MapInfo Chunk = ArenaGround.GetChunkAt(TownMiddle + new Vector2(X, Y) * ChunkSize, out ChunkFeet);
                        if (FindPassage(Chunk, new Vector2(ChunkSize * .5f), ChunkSize, out Exit))
                        {
                            return GetBeside(Chunk, Exit, TownMiddle, out Feet);
                        }
                    }
                }
            }

            return TownChunk;
        }

        // Exit: in the frame of the chunk. The travelers stand on its side toward the town.
        private MapInfo GetBeside(MapInfo Chunk, Vector3 Exit, Vector2 TownMiddle, out Vector3 Feet)
        {
            Vector3 WorldExit = ArenaGround.GetWorldPosition(Chunk, Exit);
            Vector2 ExitPoint = new Vector2(WorldExit.X, WorldExit.Y);
            Vector2 Toward = TownMiddle - ExitPoint;
            // One stands before a fire already.
            if (Passage == Passages.Tree && Toward.LengthSquared() > 1f)
            {
                Toward.Normalize();
                ExitPoint += Toward * PracticeMath.ToUnits(BesideFeet);
            }

            return ArenaGround.GetChunkAt(ExitPoint, out Feet);
        }
    }
}
