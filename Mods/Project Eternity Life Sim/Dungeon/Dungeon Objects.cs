using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DungeonObjects
    {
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
