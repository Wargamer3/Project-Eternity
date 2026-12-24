using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An architectural module owns its four edge profiles. 0 joins walkable
    // surfaces, 1 joins solids, 2 joins a surface to a wall. Masks rotate sockets.
    public static class DungeonModules
    {
        public const int Count = 64;
        public static readonly string[] Floors;

        static DungeonModules()
        {
            Floors = new string[]
            {
                "Dungeon Floor 1.glb",
                "Dungon Floor 2.glb",
                "Dungeon Floor 3.glb"
            };
        }

        public static bool Walkable(int Id)
        {
            return Id < 48;
        }
        public static int Edge(int Id, int Side)
        {
            bool Other = ((Id % 16) & (1 << Side)) != 0;
            bool Self = Walkable(Id);
            if (Self == Other)
            {
                if (Self)
                {
                    return 0;
                }
                else
                {
                    return 1;
                }
            }
            else
            {
                return 2;
            }
        }
        public static string Model(DungeonCell Cell, int Id)
        {
            if (!Walkable(Id))
            {
                return "Dungeon Wall 1.glb";
            }
        
            if (Cell.Role == DungeonRole.Step)
            {
                return "Dungeon Half Stair.glb";
            }
        
            if (Cell.Role == DungeonRole.StairUp || Cell.Role == DungeonRole.StairDown)
            {
                return "Dungeon Stairs 1.glb";
            }
        
            if (Cell.Role == DungeonRole.Door)
            {
                return "Dungeon Doorway 1.glb";
            }
        
            return Floors[Id / 16];
        }
        public static bool Allows(DungeonCell Cell)
        {
            return Cell.ModuleId >= 0 && Cell.ModuleId < Count && Walkable(Cell.ModuleId) == Cell.Walkable() && Cell.Model == Model(Cell, Cell.ModuleId) && Cell.North == Edge(Cell.ModuleId, 0)
                && Cell.East == Edge(Cell.ModuleId, 1) && Cell.South == Edge(Cell.ModuleId, 2) && Cell.West == Edge(Cell.ModuleId, 3);
        }
    }

    public sealed class DungeonWfc
    {
        private readonly struct CellEntropy
        {
            public readonly int Cell;
            public readonly ulong Mask;

            public CellEntropy(int Cell, ulong Mask)
            {
                this.Cell = Cell;
                this.Mask = Mask;
            }
        }

        private readonly struct DomainChange
        {
            public readonly int Cell;
            public readonly ulong Before;

            public DomainChange(int Cell, ulong Before)
            {
                this.Cell = Cell;
                this.Before = Before;
            }
        }

        private readonly struct DomainDecision
        {
            public readonly int Cell;
            public readonly ulong Remaining;
            public readonly int Mark;

            public DomainDecision(int Cell, ulong Remaining, int Mark)
            {
                this.Cell = Cell;
                this.Remaining = Remaining;
                this.Mark = Mark;
            }
        }
        public const int BacktrackLimit = 256;
        readonly DungeonFloor Floor;
        readonly Random Random;
        readonly ulong[] Domains;
        readonly DungeonRole[] Roles;
        readonly ulong[,] Compatible;
        readonly Queue<int> Pending;
        readonly PriorityQueue<CellEntropy, double> Entropy;
        readonly List<DomainChange> Trail;
        readonly Stack<DomainDecision> Decisions;
        static readonly int[] DX, DY;
        int Propagations, Backtracks;

        static DungeonWfc()
        {
            DX = new int[]
            {
                0,
                1,
                0,
                -1
            };
            DY = new int[]
            {
                -1,
                0,
                1,
                0
            };
        }

        public DungeonWfc(DungeonFloor Floor, int Seed, bool[] Optional)
        {
            Compatible = new ulong[64, 4];
            Pending = new Queue<int>();
            Entropy = new PriorityQueue<CellEntropy, double>();
            Trail = new List<DomainChange>();
            Decisions = new Stack<DomainDecision>();
            this.Floor = Floor;
            Random = new Random(Seed);
            Domains = new ulong[Floor.Cells.Length];
            Roles = new DungeonRole[Domains.Length];
            for (int A = 0; A < 64; A++)
            {
                for (int C = 0; C < 4; C++)
                {
                    for (int B = 0; B < 64; B++)
                    {
                        if (DungeonModules.Edge(A, C) == DungeonModules.Edge(B, (C + 2) % 4) && (((A % 16) & (1 << C)) != 0) == DungeonModules.Walkable(B)
                            && (((B % 16) & (1 << ((C + 2) % 4))) != 0) == DungeonModules.Walkable(A))
                        {
                            Compatible[A, C] |= 1UL << B;
                        }
                    }
                }
            }
        
            for (int I = 0; I < Domains.Length; I++)
            {
                DungeonCell Cell = Floor.Cells[I];
                Roles[I] = Cell.Role;
                if (Cell.Role == DungeonRole.Empty)
                {
                    continue;
                }
        
                ulong Domain;
                if (Optional[I])
                {
                    Domain = ulong.MaxValue;
                }
                else
 if (Cell.Walkable())
                    {
                        Domain = (1UL << 48) - 1;
                    }
                    else
                    {
                        Domain = ulong.MaxValue << 48;
                    }
                for (int D = 0; D < 4; D++)
                {
                    DungeonCell Next = Floor.At(Cell.X + DX[D], Cell.Y + DY[D]);
                    if (Next != null && Next.Role != DungeonRole.Empty)
                    {
                        continue;
                    }
        
                    for (int J = 0; J < 64; J++)
                    {
                        if ((J % 16 & (1 << D)) != 0)
                        {
                            Domain &= ~(1UL << J);
                        }
                    }
                }
        
                Domains[I] = Domain;
                Pending.Enqueue(I);
            }
        }
        double Weight(int Cell, int Id)
        {
            if (!DungeonModules.Walkable(Id))
            {
                return 1.4;
            }
        
            int Room = Floor.Cells[Cell].RoomId;
            int Theme;
            if (Room >= 0 && Room < Floor.RoomDetails.Count)
            {
                Theme = Floor.RoomDetails[Room].TileStyle;
            }
            else
            {
                Theme = 0;
            }
            if (Id / 16 == Theme)
            {
                return 3.0;
            }
            else
            {
                return 0.6;
            }
        }
        void QueueEntropy(int I)
        {
            ulong Mask = Domains[I];
            if (BitOperations.PopCount(Mask) < 2)
            {
                return;
            }
        
            double Sum = 0, WeightedLog = 0;
            for (ulong B = Mask; B != 0; B &= B - 1)
            {
                double W = Weight(I, BitOperations.TrailingZeroCount(B));
                Sum += W;
                WeightedLog += W * Math.Log(W);
            }
        
            uint Hash = unchecked((uint)(I * 73856093 ^ Floor.VisualSeed));
            Entropy.Enqueue(new CellEntropy(I, Mask), Math.Log(Sum) - WeightedLog / Sum + (Hash % 1000) * 0.00000001);
        }
        void Set(int I, ulong Value)
        {
            if (Domains[I] == Value)
            {
                return;
            }
        
            Trail.Add(new DomainChange(I, Domains[I]));
            Domains[I] = Value;
            Pending.Enqueue(I);
            QueueEntropy(I);
        }
        bool Propagate()
        {
            while (Pending.Count > 0)
            {
                if (++Propagations > Domains.Length * 512)
                {
                    return false;
                }
        
                int I = Pending.Dequeue();
                if (Domains[I] == 0)
                {
                    return false;
                }
        
                DungeonCell Cell = Floor.Cells[I];
                for (int D = 0; D < 4; D++)
                {
                    DungeonCell Next = Floor.At(Cell.X + DX[D], Cell.Y + DY[D]);
                    if (Next == null || Roles[Next.Y * Floor.Width + Next.X] == DungeonRole.Empty)
                    {
                        continue;
                    }
        
                    int J = Next.Y * Floor.Width + Next.X;
                    ulong Allowed = 0;
                    for (ulong B = Domains[I]; B != 0; B &= B - 1)
                    {
                        Allowed |= Compatible[BitOperations.TrailingZeroCount(B), D];
                    }
        
                    ulong Narrow = Domains[J] & Allowed;
                    if (Narrow == 0)
                    {
                        return false;
                    }
        
                    Set(J, Narrow);
                }
            }
        
            return true;
        }
        ulong Pick(int Cell, ulong Options)
        {
            double Sum = 0;
            for (ulong B = Options; B != 0; B &= B - 1)
            {
                Sum += Weight(Cell, BitOperations.TrailingZeroCount(B));
            }
        
            double Chosen = Random.NextDouble() * Sum;
            for (ulong B = Options; B != 0; B &= B - 1)
            {
                int Id = BitOperations.TrailingZeroCount(B);
                Chosen -= Weight(Cell, Id);
                if (Chosen <= 0)
                {
                    return 1UL << Id;
                }
            }
        
            return Options & (~Options + 1);
        }
        bool Recover()
        {
            while (Decisions.Count > 0 && ++Backtracks <= BacktrackLimit)
            {
                DomainDecision D = Decisions.Pop();
                Pending.Clear();
                for (int I = Trail.Count - 1; I >= D.Mark; I--)
                {
                    DomainChange Change = Trail[I];
                    Domains[Change.Cell] = Change.Before;
                    QueueEntropy(Change.Cell);
                }
        
                Trail.RemoveRange(D.Mark, Trail.Count - D.Mark);
                if (D.Remaining == 0)
                {
                    continue;
                }
        
                ulong Choice = Pick(D.Cell, D.Remaining);
                Decisions.Push(new DomainDecision(D.Cell, D.Remaining & ~Choice, Trail.Count));
                Set(D.Cell, Choice);
                return true;
            }
        
            return false;
        }
        public bool Solve(Func<DungeonFloor, bool> Validate)
        {
            if (!Propagate())
            {
                return false;
            }
        
            Trail.Clear();
            for (int I = 0; I < Domains.Length; I++)
            {
                QueueEntropy(I);
            }
        
            int Budget = Domains.Length * 8;
            while (Budget-- > 0)
            {
                if (!Propagate())
                {
                    if (!Recover())
                    {
                        return false;
                    }
        
                    continue;
                }
        
                int Cell = -1;
                while (Entropy.TryDequeue(out CellEntropy Item, out _))
                {
                    if (Domains[Item.Cell] == Item.Mask && BitOperations.PopCount(Item.Mask) > 1)
                    {
                        Cell = Item.Cell;
                        break;
                    }
                }
        
                if (Cell < 0)
                {
                    Apply();
                    if (Validate(Floor))
                    {
                        Floor.WfcBacktracks = Backtracks;
                        Floor.WfcPropagations = Propagations;
                        return true;
                    }
        
                    if (!Recover())
                    {
                        return false;
                    }
        
                    continue;
                }
        
                ulong Picked = Pick(Cell, Domains[Cell]);
                Decisions.Push(new DomainDecision(Cell, Domains[Cell] & ~Picked, Trail.Count));
                Set(Cell, Picked);
            }
        
            return false;
        }
        void Apply()
        {
            for (int I = 0; I < Domains.Length; I++)
            {
                if (Domains[I] == 0)
                {
                    continue;
                }
        
                DungeonCell Cell = Floor.Cells[I];
                Cell.Role = Roles[I];
                int Id = BitOperations.TrailingZeroCount(Domains[I]);
                if (!DungeonModules.Walkable(Id))
                {
                    Cell.Role = DungeonRole.Wall;
                }
        
                Cell.ModuleId = Id;
                Cell.North = DungeonModules.Edge(Id, 0);
                Cell.East = DungeonModules.Edge(Id, 1);
                Cell.South = DungeonModules.Edge(Id, 2);
                Cell.West = DungeonModules.Edge(Id, 3);
                Cell.Model = DungeonModules.Model(Cell, Id);
                Cell.Rotation = (int)(unchecked((uint)(I * 19349663 ^ Floor.VisualSeed)) % 4);
            }
        }
    }
}
