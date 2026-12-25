using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DungeonObjects
    {
        public const float Radius = 6f;
        public static bool Occupied(DungeonFloor Floor, DungeonCell Cell)
        {
            return Cell != null && Floor.Objects.Exists(O => O.X == Cell.X && O.Y == Cell.Y);
        }
        public static bool CanCross(DungeonFloor Floor, DungeonCell From, DungeonCell To)
        {
            return DungeonFloor.CanCross(From, To) && !Occupied(Floor, To);
        }
        public static bool Fits(DungeonFloor Floor, float X, float Y)
        {
            foreach (DungeonObject BlockingObject in Floor.Objects)
            {
                float DX = X - (BlockingObject.X + 0.5f) * DungeonView.Cell, DY = Y - (BlockingObject.Y + 0.5f) * DungeonView.Cell;
                float Reach = Radius + PhysicsManager.CharacterRadius;
                if (DX * DX + DY * DY < Reach * Reach)
                {
                    return false;
                }
            }
        
            return true;
        }
        // The cells of the chests and of the fountains may be occupied; every other walkable cell must remain reachable.
        public static bool Traversable(DungeonFloor Floor)
        {
            HashSet<int> Blocked = new HashSet<int>();
            foreach (DungeonObject FloorObject in Floor.Objects)
            {
                Blocked.Add(FloorObject.Y * Floor.Width + FloorObject.X);
            }

            foreach (DungeonFountain FloorFountain in Floor.ListFountain)
            {
                Blocked.Add(FloorFountain.Y * Floor.Width + FloorFountain.X);
            }
        
            int Start = Floor.EntryY * Floor.Width + Floor.EntryX;
            HashSet<int> Seen = new HashSet<int>
            { Start };
            Queue<int> Pending = new Queue<int>();
            Pending.Enqueue(Start);
            int[] ArrayDX =
            { 0, 1, 0, -1 }, ArrayDY =
            { -1, 0, 1, 0 };
            while (Pending.Count > 0)
            {
                int I = Pending.Dequeue();
                DungeonCell Cell = Floor.Cells[I];
                for (int D = 0; D < 4; D++)
                {
                    DungeonCell Next = Floor.At(Cell.X + ArrayDX[D], Cell.Y + ArrayDY[D]);
                    if (!DungeonFloor.CanCross(Cell, Next))
                    {
                        continue;
                    }
        
                    int J = Next.Y * Floor.Width + Next.X;
                    if (!Blocked.Contains(J) && Seen.Add(J))
                    {
                        Pending.Enqueue(J);
                    }
                }
            }
        
            for (int I = 0; I < Floor.Cells.Length; I++)
            {
                if (Floor.Cells[I].Walkable() && !Blocked.Contains(I) && !Seen.Contains(I))
                {
                    return false;
                }
            }
        
            return true;
        }
        public static bool Open(DungeonRun Run, string Id, HouseholdState Home, out string Note, DungeonObject Target = null)
        {
            Note = null;
            if (!Run.FloorOf.TryGetValue(Id, out int Level))
            {
                return false;
            }
        
            DungeonFloor Floor = Run.Visit(Level);
            Run.Settle(Id);
            if (!Run.PosX.TryGetValue(Id, out float X) || !Run.PosY.TryGetValue(Id, out float Y))
            {
                return false;
            }
        
            DungeonObject Closest = null;
            float Best = DungeonView.Cell * DungeonView.Cell * 2.25f;
            float Z;
            if (Run.Altitude.TryGetValue(Id, out float H))
            {
                Z = H;
            }
            else
            {
                Z = DungeonRun.GroundAt(Floor, X, Y);
            }
            foreach (DungeonObject FloorObject in Floor.Objects)
            {
                if (Target != null && !object.ReferenceEquals(Target, FloorObject))
                {
                    continue;
                }
        
                Vector3 At = new Vector3((FloorObject.X + 0.5f) * DungeonView.Cell, (FloorObject.Y + 0.5f) * DungeonView.Cell, Floor.At(FloorObject.X, FloorObject.Y).Height * DungeonView.Rise);
                float Distance = Vector2.DistanceSquared(new Vector2(X, Y), new Vector2(At.X, At.Y));
                if (Distance >= Best || Math.Abs(Z - At.Z) > DungeonView.Rise * 0.75f || !DungeonCharacterMind.HasLineOfSight(Floor, new Vector3(X, Y, Z), At))
                {
                    continue;
                }
        
                Closest = FloorObject;
                Best = Distance;
            }
        
            if (Closest == null)
            {
                return false;
            }
        
            if (Closest.Opened)
            {
                Note = "This chest is empty.";
                return true;
            }
        
            if (Home == null)
            {
                Note = "Cannot collect loot without a household.";
                return true;
            }
        
            Note = TakeLoot(Closest, Home, Run.Party.Find(Id).Body);
            return true;
        }

        // Opens the chest and gives what it holds: its gold and its goods to the household, its treasure to the one who opens it. It stays closed
        // when its treasure is too much to carry. Returns what to tell the player.
        public static string TakeLoot(DungeonObject Chest, HouseholdState Home, PlayerCharacter Opener)
        {
            string Found = Chest.Amount + " " + Chest.Item + ".";
            bool HoldsTreasure = DungeonTreasure.IsTreasure(Chest.Item);
            if (HoldsTreasure && !DungeonTreasure.Give(Chest.Item, Opener, out Found))
            {
                return "The chest stays closed. " + Found;
            }

            Home.Funds += Chest.Gold;
            if (!HoldsTreasure && !string.IsNullOrEmpty(Chest.Item) && Chest.Amount > 0)
            {
                Home.Pouch.TryGetValue(Chest.Item, out int Held);
                Home.Pouch[Chest.Item] = Held + Chest.Amount;
            }

            Chest.Opened = true;
            return "Opened chest: " + Chest.Gold + " gold. " + Found;
        }
    }
}
