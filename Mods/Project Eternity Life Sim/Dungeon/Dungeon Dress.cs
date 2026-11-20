using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DungeonDress
    {
        public static void Fill(DungeonFloor Floor, int Seed)
        {
            Fill(Floor, Seed, 0);
        }

        public static void Fill(DungeonFloor Floor, int Seed, int Wing)
        {
            if (Floor == null || Floor.Populated || Floor.Spawns.Count > 0)
            {
                return;
            }

            if (Floor.GenerationVersion >= DungeonGenerator.Version)
            {
                FillCurrent(Floor, Seed, Wing); Floor.Populated = true; return;
            }
            Random Rng = new Random(Seed);
            int[] ArrayDistance = EntryDistances(Floor);
            List<DungeonCell> ListOpen = new List<DungeonCell>();
            for (int C = 0; C < Floor.Cells.Length; C++)
            {
                DungeonCell Cell = Floor.Cells[C];
                if (Cell.Role == DungeonRole.Floor && ArrayDistance[C] >= 3 && (Floor.DownX < 0 || Math.Abs(Cell.X - Floor.DownX) + Math.Abs(Cell.Y - Floor.DownY) >= 3))
                {
                    ListOpen.Add(Cell);
                }
            }

            List<DungeonCell> ListEncounter = new List<DungeonCell>();
            foreach (Rectangle ActiveRoom in Floor.Rooms)
            {
                if (ActiveRoom.Contains(Floor.EntryX, Floor.EntryY))
                {
                    continue;
                }

                List<DungeonCell> ListCandidates = ListOpen.FindAll(ActiveCell => ArrayDistance[ActiveCell.Y * Floor.Width + ActiveCell.X] >= 6 && ActiveCell.X > ActiveRoom.Left
                    && ActiveCell.X < ActiveRoom.Right - 1 && ActiveCell.Y > ActiveRoom.Top && ActiveCell.Y < ActiveRoom.Bottom - 1);
                if (ListCandidates.Count > ListEncounter.Count)
                {
                    ListEncounter = ListCandidates;
                }
            }

            if (Floor.Rooms.Count == 0)
            {
                ListEncounter = ListOpen.FindAll(ActiveCell => ArrayDistance[ActiveCell.Y * Floor.Width + ActiveCell.X] >= 6);
            }

            Place(Floor, ListEncounter, Rng, DungeonPersonKind.Monster, "Goblin", 3, Wing);
            ListOpen.RemoveAll(ActiveCell => Floor.Spawns.Exists(ActiveSpawn => Math.Abs(ActiveCell.X - ActiveSpawn.X) + Math.Abs(ActiveCell.Y - ActiveSpawn.Y) < 2));
            Place(Floor, ListOpen, Rng, DungeonPersonKind.Explorer, "Wanderer", 1, Wing);
            Place(Floor, ListOpen, Rng, DungeonPersonKind.Captive, "Captive", 1, Wing);
        }

        static void FillCurrent(DungeonFloor Floor, int Seed, int Wing)
        {
            Random Random = new Random(Seed);
            int[] ArrayDistance = EntryDistances(Floor);
            List<DungeonCell> ListOpen = new List<DungeonCell>();
            foreach (DungeonCell Cell in Floor.Cells)
            {
                if (Cell.Role == DungeonRole.Floor && ArrayDistance[Cell.Y * Floor.Width + Cell.X] >= 6 && (Floor.DownX < 0 || Math.Abs(Cell.X - Floor.DownX) + Math.Abs(Cell.Y - Floor.DownY) >= 3))
                {
                    ListOpen.Add(Cell);
                }
            }
        
            for (int R = 0; R < Floor.RoomDetails.Count; R++)
            {
                DungeonRoom Room = Floor.RoomDetails[R];
                List<DungeonCell> ListCandidates = ListOpen.FindAll(Cell => Cell.RoomId == R && Cell.X > Room.Bounds.Left && Cell.X < Room.Bounds.Right - 1 && Cell.Y > Room.Bounds.Top
                    && Cell.Y < Room.Bounds.Bottom - 1);
                if (Room.Purpose == DungeonPurpose.Guard)
                {
                    Place(Floor, ListCandidates, Random, DungeonPersonKind.Monster, "Guard " + R, Math.Clamp(Room.Bounds.Width * Room.Bounds.Height / 36 + Floor.Index / 3, 1, 4), Wing);
                }
                else if (Room.Purpose == DungeonPurpose.Rescue)
                {
                    Place(Floor, ListCandidates, Random, DungeonPersonKind.Captive, "Captive " + R, 1, Wing);
                }
                else if (Room.Purpose == DungeonPurpose.Rest || Room.Purpose == DungeonPurpose.Shrine)
                {
                    Place(Floor, ListCandidates, Random, DungeonPersonKind.Explorer, "Wanderer " + R, 1, Wing);
                }
        
                ListOpen.RemoveAll(Cell => Floor.Spawns.Exists(Spawn => Math.Abs(Cell.X - Spawn.X) + Math.Abs(Cell.Y - Spawn.Y) < 2));
            }
        
            for (int R = 0; R < Floor.RoomDetails.Count; R++)
            {
                if (Floor.RoomDetails[R].Purpose != DungeonPurpose.Treasure)
                {
                    continue;
                }
        
                List<DungeonCell> ListChoices = ListOpen.FindAll(Cell => Cell.RoomId == R && !Cell.Reserved);
                ListChoices.Sort((A, B) => ArrayDistance[B.Y * Floor.Width + B.X].CompareTo(ArrayDistance[A.Y * Floor.Width + A.X]));
                foreach (DungeonCell Cell in ListChoices)
                {
                    string ChestItem = "Herb";
                    if (Floor.Index % 2 == 0)
                    {
                        ChestItem = "Iron Ingot";
                    }
                    DungeonObject Chest = new DungeonObject
                    { X = Cell.X, Y = Cell.Y, Gold = 12 + Floor.Index * 5 + Random.Next(12), Item = ChestItem, Amount = 1 + Floor.Index / 3 };
                    Floor.Objects.Add(Chest);
                    if (DungeonObjects.Traversable(Floor))
                    {
                        break;
                    }
        
                    Floor.Objects.Remove(Chest);
                }
            }
        
            ListOpen.RemoveAll(Cell => Floor.Objects.Exists(O => Math.Abs(Cell.X - O.X) + Math.Abs(Cell.Y - O.Y) < 2));
            if (!Floor.Spawns.Exists(S => S.Kind == DungeonPersonKind.Captive))
            {
                Place(Floor, ListOpen, Random, DungeonPersonKind.Captive, "Captive", 1, Wing);
            }
        
            if (!Floor.Spawns.Exists(S => S.Kind == DungeonPersonKind.Explorer))
            {
                Place(Floor, ListOpen, Random, DungeonPersonKind.Explorer, "Wanderer", 1, Wing);
            }
        }

        static void Place(DungeonFloor Floor, List<DungeonCell> Open, Random Rng, DungeonPersonKind Kind, string Name, int Count, int Wing)
        {
            for (int O = 0; O < Count && Open.Count > 0; O++)
            {
                int Pick = Rng.Next(Open.Count);
                DungeonCell Cell = Open[Pick];
                Open.RemoveAll(ActiveCell => Math.Abs(ActiveCell.X - Cell.X) + Math.Abs(ActiveCell.Y - Cell.Y) < 2);
                DungeonSpawn Spawn = new DungeonSpawn();
                Spawn.X = Cell.X;
                Spawn.Y = Cell.Y;
                Spawn.Kind = Kind;
                Spawn.Name = Name + " " + Floor.Index + " " + O;
                if (Kind == DungeonPersonKind.Monster)
                {
                    if (O % 2 == 0)
                    {
                        Spawn.Model = "Bad Guy 1.glb";
                    }
                    else
                    {
                        Spawn.Model = "Bad Guy 2.glb";
                    }
                }

                Spawn.Body = Spellcast.Unlisted(Spawn.Name);
                if (Kind == DungeonPersonKind.Monster)
                {
                    int PurseAdjustment;

                    if (Wing > 0)
                    {
                        PurseAdjustment = 16;
                    }
                    else
                    {
                        PurseAdjustment = 0;
                    }

                    Spawn.Purse = 8 + Floor.Index + (PurseAdjustment);
                    if ((Floor.Index + O) % 4 == 0)
                    {
                        Spawn.Drop = "Iron Ingot";
                    }

                    if (Wing > 0)
                    {
                        Spawn.Body.MaxHP += 10;
                        Spawn.Body.CurrentHP = Spawn.Body.MaxHP;
                    }
                }
                else if (Kind == DungeonPersonKind.Captive)
                {
                    Spawn.Trade = Trades.ByFloor(Floor.Index, O);
                }

                Spawn.HP = Spawn.Body.CurrentHP;
                Spawn.Body.Position = new Vector3((Cell.X + 0.5f) * DungeonView.Cell, (Cell.Y + 0.5f) * DungeonView.Cell, Cell.Height * DungeonView.Rise);
                Floor.Spawns.Add(Spawn);
            }
        }

        static int[] EntryDistances(DungeonFloor Floor)
        {
            int[] ArrayDistance = new int[Floor.Cells.Length];
            Array.Fill(ArrayDistance, -1);
            Queue<DungeonCell> Pending = new Queue<DungeonCell>();
            DungeonCell Entry = Floor.At(Floor.EntryX, Floor.EntryY);
            if (Entry == null || !Entry.Walkable())
            {
                throw new InvalidOperationException("Cannot populate a dungeon without a walkable entry.");
            }

            Pending.Enqueue(Entry);
            ArrayDistance[Entry.Y * Floor.Width + Entry.X] = 0;
            Point[] ArrayOffsets = { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) };
            while (Pending.Count > 0)
            {
                DungeonCell Current = Pending.Dequeue();
                foreach (Point ActiveOffset in ArrayOffsets)
                {
                    DungeonCell Next = Floor.At(Current.X + ActiveOffset.X, Current.Y + ActiveOffset.Y);
                    if (!DungeonFloor.CanCross(Current, Next) || ArrayDistance[Next.Y * Floor.Width + Next.X] >= 0)
                    {
                        continue;
                    }

                    ArrayDistance[Next.Y * Floor.Width + Next.X] = ArrayDistance[Current.Y * Floor.Width + Current.X] + 1;
                    Pending.Enqueue(Next);
                }
            }

            return ArrayDistance;
        }
    }
}
