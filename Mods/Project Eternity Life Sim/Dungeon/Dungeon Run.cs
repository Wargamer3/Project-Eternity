using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum DungeonPersonKind { Monster, Explorer, Captive, }

    public class DungeonSpawn
    {
        public int X;
        public int Y;
        public DungeonPersonKind Kind;
        public string Name;
        public int HP = 12;
        public int Purse;
        public string Drop;
        public bool Paid;
        public bool Freed;
        // Whether it carries a key of the floor.
        public bool HoldsKey;
        public LifeSkill Trade;
        public PlayerCharacter Body;
    }

    public class DungeonRun
    {
        public int GenerationVersion = DungeonGenerator.Version;
        // What the generated floors are like. Each room of a drawn one has its own theme.
        public DungeonStyle Style;
        public int Seed = 1;
        readonly Dictionary<int, PreparedFloor> Prepared;
        const int GeneratedFloorCount = 8;
        public int FloorCount = GeneratedFloorCount;
        public int Width;
        public int Height;
        public int Wing;
        // The floors when they are drawn by hand. Null for those the seed gives. SetDrawing changes them.
        public DungeonDrawing Drawing;
        public readonly Dictionary<int, DungeonFloor> Floors;
        public DungeonParty Party;
        sealed class PreparedFloor
        {
            public DungeonStyle Style;
            public int Seed, Width, Height, Count, X, Y;
            public System.Threading.Tasks.Task<DungeonFloor> Job;
        }

        public DungeonRun()
        {
            Prepared = new Dictionary<int, PreparedFloor>();
            Floors = new Dictionary<int, DungeonFloor>();
            Party = new DungeonParty();
            ChooseLayout(Seed);
        }

        public bool IsPrepared(int Index)
        {
            return Prepared.TryGetValue(Index, out PreparedFloor P) && P.Job.IsCompletedSuccessfully;
        }

        public DungeonFloor Visit(int Index)
        {
            if (Index < 0 || Index >= FloorCount)
            {
                return null;
            }

            DungeonFloor Floor;
            if (Floors.TryGetValue(Index, out Floor))
            {
                PrepareNext(Floor);
                return Floor;
            }

            if (Drawing != null)
            {
                Floor = new DungeonDrawnBuilder(Drawing.ListFloor[Index], Index, Seed).Build(Wing);
                Floors[Index] = Floor;
                return Floor;
            }

            int LinkX = -1;
            int LinkY = -1;
            if (Index > 0)
            {
                DungeonFloor Below = Visit(Index - 1);
                LinkX = Below.DownX;
                LinkY = Below.DownY;
            }

            if (Prepared.TryGetValue(Index, out PreparedFloor Pending) && Pending.Style == Style && Pending.Seed == Seed && Pending.Width == Width && Pending.Height == Height
                && Pending.Count == FloorCount && Pending.X == LinkX && Pending.Y == LinkY)
            {
                Prepared.Remove(Index); Floor = Pending.Job.GetAwaiter().GetResult();
            }
            else
            {
                Prepared.Remove(Index);
                Floor = DungeonGenerator.Build(Style, Seed, Index, FloorCount, Width, Height, LinkX, LinkY);
            }
            DungeonDress.Fill(Floor, Seed + Index * 13, Wing);
            // Water comes out of the walls of the halls.
            if (Floor.GetLand() == null)
            {
                new DungeonFountainRooms(Floor, Floor.VisualSeed).SetFountains();
            }

            new DungeonLocksmith(Floor, Floor.VisualSeed).Close();
            Floors[Index] = Floor;
            PrepareNext(Floor);
            return Floor;
        }

        void PrepareNext(DungeonFloor Floor)
        {
            int Next = Floor.Index + 1;
            if (Drawing != null || Next >= FloorCount || Floors.ContainsKey(Next) || Prepared.Count > 0 || Floor.DownX < 0)
            {
                return;
            }
        
            PreparedFloor P = new PreparedFloor
            { Style = Style, Seed = Seed, Width = Width, Height = Height, Count = FloorCount, X = Floor.DownX, Y = Floor.DownY };
            // Worker owns only a CPU layout snapshot. Characters, loot and GPU resources stay on the main thread.
            P.Job = System.Threading.Tasks.Task.Run(() => DungeonGenerator.Build(P.Style, P.Seed, Next, P.Count, P.Width, P.Height, P.X, P.Y));
            Prepared[Next] = P;
        }

        // The dungeon becomes the drawn one, or for null the one its seed gives. The floors that are still drawn the same stay as people left them.
        public void SetDrawing(DungeonDrawing NewDrawing)
        {
            foreach (int FloorIndex in new List<int>(Floors.Keys))
            {
                if (Drawing == null || NewDrawing == null || !NewDrawing.HasSameFloor(Drawing, FloorIndex))
                {
                    Floors.Remove(FloorIndex);
                }
            }

            Prepared.Clear();
            Drawing = NewDrawing;
            FloorCount = GeneratedFloorCount;
            if (Drawing != null)
            {
                FloorCount = Drawing.ListFloor.Count;
            }
        }

        public void ChooseLayout(int NewSeed)
        {
            ChooseLayout(DungeonStyle.GetUsualStyle(), NewSeed);
        }

        // The style says how large the floors are.
        public void ChooseLayout(DungeonStyle NewStyle, int NewSeed)
        {
            Style = NewStyle;
            Seed = NewSeed;
            Width = Style.FloorWidth;
            Height = Style.FloorHeight;
        }

        public void Regenerate(DungeonStyle NewStyle, int NewSeed)
        {
            Prepared.Clear();
            Floors.Clear();
            ChooseLayout(NewStyle, NewSeed);
            GenerationVersion = DungeonGenerator.Version;
        }
    }
}
