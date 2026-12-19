using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Brings a resident into a running playtest at a clicked point, such as a second patron to compete for the same seat. The
    // resident keeps their own life; the run remembers where they stood, so stopping or restarting it puts them back.
    sealed class PlaytestSpawn
    {
        public readonly List<PlaytestStart> ListPeople;
        public int ChosenIndex;
        public bool Placing;

        public PlaytestSpawn()
        {
            ListPeople = new List<PlaytestStart>();
        }

        // Lists the people of the loaded chunks and the playable residents of the town book, by name.
        public void Refresh()
        {
            ListPeople.Clear();
            HashSet<string> SetSeen = new HashSet<string>();
            foreach (MapInfo Loaded in WorldStream.ByCoord.Values)
            {
                foreach (PlayerCharacter Person in Loaded.People)
                {
                    string Key = PlaytestStart.Key(Person);
                    if (Key.Length > 0 && TownLife.CanPlace(Person) && SetSeen.Add(Key))
                    {
                        PlaytestStart Entry = new PlaytestStart();
                        Entry.PersonKey = Key;
                        Entry.PersonName = Person.Name;
                        ListPeople.Add(Entry);
                    }
                }
            }
            if (TownLife.Book != null)
            {
                foreach (TownPerson Resident in TownLife.Book.People)
                {
                    string Key = "town/" + Resident.Id;
                    if (Resident.Playable && !Resident.Traveling && SetSeen.Add(Key))
                    {
                        PlaytestStart Entry = new PlaytestStart();
                        Entry.PersonKey = Key;
                        Entry.PersonName = Resident.Name;
                        ListPeople.Add(Entry);
                    }
                }
            }
            ListPeople.Sort(ComparePeople);
            if (ChosenIndex >= ListPeople.Count)
            {
                ChosenIndex = 0;
            }
        }

        static int ComparePeople(PlaytestStart Left, PlaytestStart Right)
        {
            return string.Compare(Left.PersonName, Right.PersonName, StringComparison.OrdinalIgnoreCase);
        }

        public string ChangePerson(int Step)
        {
            if (ListPeople.Count == 0)
            {
                Refresh();
            }
            int Count = ListPeople.Count;
            if (Count == 0)
            {
                return "Nobody can be spawned.";
            }
            ChosenIndex = ((ChosenIndex + Step) % Count + Count) % Count;
            return GetPersonLabel() + ".";
        }

        public string GetPersonLabel()
        {
            if (ListPeople.Count == 0)
            {
                return "Choose a resident";
            }
            return "Spawn " + ListPeople[ChosenIndex].PersonName;
        }

        public string BeginPlacing()
        {
            if (ListPeople.Count == 0)
            {
                Refresh();
            }
            if (ListPeople.Count == 0)
            {
                return "Nobody can be spawned.";
            }
            Placing = !Placing;
            if (Placing)
            {
                return "Click a walkable point to place " + ListPeople[ChosenIndex].PersonName + ".";
            }
            return "Spawn cancelled.";
        }

        // Puts the chosen resident at the clicked point with no orders, seat or reservation left from before.
        public string Place(ChunkSurfaceHit Hit, NavMapGameManager Manager, ScenePlaytestBatch Batch)
        {
            string Message = PlaytestEditor.StandingRoom(Hit);
            if (Message.Length > 0)
            {
                return Message;
            }
            PlaytestStart Entry = ListPeople[ChosenIndex];
            Manager.AwakeMap(Hit.Chunk);
            PlayerCharacter Person = Entry.FindPerson(Manager);
            if (Person == null || !TownLife.CanPlace(Person))
            {
                return Entry.PersonName + " cannot be placed now.";
            }
            Placing = false;
            Batch.Remember(Person);
            while (Person.Orders.TopObjective() != null)
            {
                Person.Orders.PopTopObjective();
            }
            if (Person.Movement.Seating.Active)
            {
                Person.Movement.Seating.Cancel(Person);
            }
            Person.Orders.ReleaseFurnitureReservations();
            Hit.Chunk.Adopt(Person);
            Person.Movement.SetPosition(CursorGround.From(Hit.LocalPosition));
            return Entry.PersonName + " joined the playtest. Stopping or restarting it puts them back.";
        }
    }
}
