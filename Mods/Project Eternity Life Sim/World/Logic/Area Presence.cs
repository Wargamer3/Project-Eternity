using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a simulated person stands this frame: the chunk, the world ground point and the floor.
    sealed class PresenceSpot
    {
        internal readonly MapInfo Chunk;
        internal readonly Vector2 WorldPoint;
        internal readonly int Floor;

        internal PresenceSpot(MapInfo Chunk, PlayerCharacter Person)
        {
            this.Chunk = Chunk;
            Vector3 Shift = ChunkOrigin.Shift(Chunk);
            WorldPoint = new Vector2(Person.Position.X + Shift.X, Person.Position.Y + Shift.Z);
            Floor = ActionPanelLifeCursor.FloorUnder(Chunk, Person.Position);
        }
    }

    // Who stands in each logic area. Every simulated frame compares the people of the simulated chunks with the last frame and
    // fires Leave area, then Enter area, for each change. After the admin closes, one frame takes the new state without firing.
    sealed class AreaPresence
    {
        readonly Dictionary<WorldArea, HashSet<PlayerCharacter>> DicPeopleByArea;
        readonly Dictionary<PlayerCharacter, PresenceSpot> DicSpotByPerson;
        readonly List<PlayerCharacter> ListLeaving;
        readonly List<PlayerCharacter> ListEntering;

        public AreaPresence()
        {
            DicPeopleByArea = new Dictionary<WorldArea, HashSet<PlayerCharacter>>();
            DicSpotByPerson = new Dictionary<PlayerCharacter, PresenceSpot>();
            ListLeaving = new List<PlayerCharacter>();
            ListEntering = new List<PlayerCharacter>();
        }

        public void Clear()
        {
            DicPeopleByArea.Clear();
        }

        public void ForgetChunk(MapInfo SleepingChunk)
        {
            foreach (HashSet<PlayerCharacter> SetInside in DicPeopleByArea.Values)
            {
                foreach (PlayerCharacter SleepingPerson in SleepingChunk.People)
                {
                    SetInside.Remove(SleepingPerson);
                }
            }
        }

        public void Update(WorldLogic Logic, List<MapInfo> ListUpdatedMap, HashSet<MapInfo> SetSimulatedChunk, bool FiresEvents)
        {
            if (Logic.ListArea.Count == 0)
            {
                return;
            }
            DicSpotByPerson.Clear();
            foreach (MapInfo SimulatedChunk in ListUpdatedMap)
            {
                if (SetSimulatedChunk.Contains(SimulatedChunk) && SimulatedChunk.People != null)
                {
                    foreach (PlayerCharacter Person in SimulatedChunk.People)
                    {
                        DicSpotByPerson[Person] = new PresenceSpot(SimulatedChunk, Person);
                    }
                }
            }

            foreach (WorldArea WatchedArea in Logic.ListArea)
            {
                HashSet<PlayerCharacter> SetInside;
                if (!DicPeopleByArea.TryGetValue(WatchedArea, out SetInside))
                {
                    SetInside = new HashSet<PlayerCharacter>();
                    DicPeopleByArea.Add(WatchedArea, SetInside);
                }
                ListLeaving.Clear();
                ListEntering.Clear();
                foreach (PlayerCharacter InsidePerson in SetInside)
                {
                    PresenceSpot Spot;
                    if (!DicSpotByPerson.TryGetValue(InsidePerson, out Spot) || !WatchedArea.Contains(Spot.WorldPoint, Spot.Floor))
                    {
                        ListLeaving.Add(InsidePerson);
                    }
                }
                foreach (KeyValuePair<PlayerCharacter, PresenceSpot> SimulatedPerson in DicSpotByPerson)
                {
                    if (!SetInside.Contains(SimulatedPerson.Key) && WatchedArea.Contains(SimulatedPerson.Value.WorldPoint, SimulatedPerson.Value.Floor))
                    {
                        ListEntering.Add(SimulatedPerson.Key);
                    }
                }
                foreach (PlayerCharacter LeavingPerson in ListLeaving)
                {
                    SetInside.Remove(LeavingPerson);
                    if (!FiresEvents)
                    {
                        continue;
                    }
                    MapInfo LastChunk = null;
                    PresenceSpot Spot;
                    if (DicSpotByPerson.TryGetValue(LeavingPerson, out Spot))
                    {
                        LastChunk = Spot.Chunk;
                    }
                    Logic.FireEvent(WorldLogic.EventLeaveArea, LeavingPerson, WatchedArea, LastChunk);
                }
                foreach (PlayerCharacter EnteringPerson in ListEntering)
                {
                    SetInside.Add(EnteringPerson);
                    if (!FiresEvents)
                    {
                        continue;
                    }
                    Logic.FireEvent(WorldLogic.EventEnterArea, EnteringPerson, WatchedArea, DicSpotByPerson[EnteringPerson].Chunk);
                }
            }
        }
    }
}
