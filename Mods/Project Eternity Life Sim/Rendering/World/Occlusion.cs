using System;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Foot and trunk disks for the terrain shader. The screen depth pass is gone.
    public static class Occlusion
    {
        public const int Capacity = 24;

        public static readonly Vector4[] Contacts;
        public static int Count;

        const int FootSlots = 8;
        const int TrunkSlots = 16;
        const int TrunksPerBlock = 32;
        static readonly ConditionalWeakTable<List<ScatterSpot>, TrunkBounds> TrunkBoundsByScatter;

        static readonly Vector4[] FootHold;
        static readonly float[] FootRank;
        static readonly bool[] FootUsed;
        static int FootHoldCount;

        static readonly Vector4[] TrunkHold;
        static readonly float[] TrunkRank;
        static int TrunkHoldCount;
        static int FarthestTrunk;

        static readonly Vector4[] Pair;

        sealed class TrunkBounds
        {
            public readonly int SpotCount;
            public readonly Vector4[] ArrayBounds;
            public readonly Vector4[] ArrayTrunks;

            public TrunkBounds(List<ScatterSpot> ListSpots)
            {
                SpotCount = ListSpots.Count;
                List<Vector4> ListTrunks = new List<Vector4>();
                foreach (ScatterSpot PlantedSpot in ListSpots)
                {
                    float Reach = ForestScatter.TrunkReach(PlantedSpot);
                    if (Reach > 0.01f)
                    {
                        ListTrunks.Add(new Vector4(PlantedSpot.Position.X, PlantedSpot.Position.Z, PlantedSpot.Position.Y, Reach));
                    }
                }
                ArrayTrunks = ListTrunks.ToArray();
                ArrayBounds = new Vector4[(ArrayTrunks.Length + TrunksPerBlock - 1) / TrunksPerBlock];
                for (int B = 0; B < ArrayBounds.Length; B++)
                {
                    int First = B * TrunksPerBlock;
                    int End = Math.Min(First + TrunksPerBlock, ArrayTrunks.Length);
                    Vector4 Trunk = ArrayTrunks[First];
                    Vector4 Bounds = new Vector4(Trunk.X, Trunk.Z, Trunk.X, Trunk.Z);
                    for (int T = First + 1; T < End; T++)
                    {
                        Trunk = ArrayTrunks[T];
                        Bounds.X = Math.Min(Bounds.X, Trunk.X);
                        Bounds.Y = Math.Min(Bounds.Y, Trunk.Z);
                        Bounds.Z = Math.Max(Bounds.Z, Trunk.X);
                        Bounds.W = Math.Max(Bounds.W, Trunk.Z);
                    }
                    ArrayBounds[B] = Bounds;
                }
            }
        }

        static Occlusion()
        {
            Contacts = new Vector4[Capacity];
            FootHold = new Vector4[32];
            FootRank = new float[32];
            FootUsed = new bool[32];
            TrunkHold = new Vector4[TrunkSlots];
            TrunkRank = new float[TrunkSlots];
            Pair = new Vector4[2];
            TrunkBoundsByScatter = new ConditionalWeakTable<List<ScatterSpot>, TrunkBounds>();
        }


        public static void Gather(NavMapGameManager World, Vector3 Eye)
        {
            Count = 0;
            FootHoldCount = 0;
            TrunkHoldCount = 0;
            FarthestTrunk = 0;
            for (int C = 0; C < Contacts.Length; C++)
            {
                Contacts[C] = Vector4.Zero;
            }

            if (World == null || World.UpdatedMaps == null)
            {
                return;
            }

            IList<MapInfo> ListMaps = World.UpdatedMaps;
            for (int M = 0; M < ListMaps.Count; M++)
            {
                MapInfo Info = ListMaps[M];
                if (Info == null || Info.MapMapContainer == null)
                {
                    continue;
                }

                Vector3 Shift = ChunkOrigin.Near(Info);
                if (Info.People != null)
                {
                    for (int P = 0; P < Info.People.Count; P++)
                    {
                        ConsiderPerson(Info.People[P], Info, Shift, Eye);
                    }
                }

                if (Info.Scatter != null && Info.Scatter.Count > 0)
                {
                    GatherTrunks(Info.Scatter, Shift, Eye);
                }
            }

            int Feet;
            if (FootHoldCount < FootSlots)
            {
                Feet = FootHoldCount;
            }
            else
            {
                Feet = FootSlots;
            }
            for (int N = 0; N < Feet; N++)
            {
                int Best = -1;
                for (int F = 0; F < FootHoldCount; F++)
                {
                    if (FootUsed[F])
                    {
                        continue;
                    }

                    if (Best < 0 || FootRank[F] < FootRank[Best])
                    {
                        Best = F;
                    }
                }

                if (Best < 0 || Count >= Capacity)
                {
                    break;
                }

                FootUsed[Best] = true;
                Contacts[Count] = FootHold[Best];
                Count++;
            }

            int Trunks = TrunkHoldCount;
            if (Count + Trunks > Capacity)
            {
                Trunks = Capacity - Count;
            }

            for (int T = 0; T < Trunks; T++)
            {
                Contacts[Count] = TrunkHold[T];
                Count++;
            }
        }

        static void GatherTrunks(List<ScatterSpot> ListSpots, Vector3 Shift, Vector3 Eye)
        {
            // Planting publishes a new list. Excavation removes entries and changes the block boundaries.
            if (!TrunkBoundsByScatter.TryGetValue(ListSpots, out TrunkBounds Blocks) || Blocks.SpotCount != ListSpots.Count)
            {
                Blocks = new TrunkBounds(ListSpots);
                TrunkBoundsByScatter.AddOrUpdate(ListSpots, Blocks);
            }

            for (int B = 0; B < Blocks.ArrayBounds.Length; B++)
            {
                if (TrunkHoldCount == TrunkSlots)
                {
                    Vector4 Bounds = Blocks.ArrayBounds[B];
                    float DX = MathHelper.Clamp(Eye.X, Bounds.X + Shift.X, Bounds.Z + Shift.X) - Eye.X;
                    float DZ = MathHelper.Clamp(Eye.Z, Bounds.Y + Shift.Z, Bounds.W + Shift.Z) - Eye.Z;
                    if (DX * DX + DZ * DZ >= TrunkRank[FarthestTrunk])
                    {
                        continue;
                    }
                }

                int First = B * TrunksPerBlock;
                int End = Math.Min(First + TrunksPerBlock, Blocks.ArrayTrunks.Length);
                for (int T = First; T < End; T++)
                {
                    Vector4 Trunk = Blocks.ArrayTrunks[T];
                    Trunk.X += Shift.X;
                    Trunk.Y += Shift.Y;
                    Trunk.Z += Shift.Z;
                    float DX = Trunk.X - Eye.X;
                    float DZ = Trunk.Z - Eye.Z;
                    float DistanceSquared = DX * DX + DZ * DZ;
                    if (TrunkHoldCount < TrunkSlots || DistanceSquared < TrunkRank[FarthestTrunk])
                    {
                        KeepTrunk(Trunk, DistanceSquared);
                    }
                }
            }
        }

        static void ConsiderPerson(PlayerCharacter Who, MapInfo Info, Vector3 Shift, Vector3 Eye)
        {
            if (Who == null || Who.Movement.DungeonPose || Who.Animation.BodyModel == null)
            {
                return;
            }

            if (Who.SharedMapContex == null || Who.SharedMapContex.CurrentMapInfo != Info)
            {
                return;
            }

            if (Who.Life != null && Who.Life.Away != null && Who.Life.Away.Busy)
            {
                return;
            }

            int Written = FootPlant.CollectSoles(Who, Shift, Pair, 0, Pair.Length);
            for (int P = 0; P < Written; P++)
            {
                Vector3 Flat = new Vector3(Pair[P].X, 0f, Pair[P].Z) - new Vector3(Eye.X, 0f, Eye.Z);
                KeepFoot(Pair[P], Flat.LengthSquared());
            }
        }

        static void KeepFoot(Vector4 At, float Rank)
        {
            if (FootHoldCount < FootHold.Length)
            {
                FootUsed[FootHoldCount] = false;
                FootHold[FootHoldCount] = At;
                FootRank[FootHoldCount] = Rank;
                FootHoldCount++;
                return;
            }

            int Worst = 0;
            for (int F = 1; F < FootHold.Length; F++)
            {
                if (FootRank[F] > FootRank[Worst])
                {
                    Worst = F;
                }
            }

            if (Rank < FootRank[Worst])
            {
                FootUsed[Worst] = false;
                FootHold[Worst] = At;
                FootRank[Worst] = Rank;
            }
        }

        static void KeepTrunk(Vector4 At, float Rank)
        {
            if (TrunkHoldCount < TrunkHold.Length)
            {
                TrunkHold[TrunkHoldCount] = At;
                TrunkRank[TrunkHoldCount] = Rank;
                if (Rank > TrunkRank[FarthestTrunk])
                {
                    FarthestTrunk = TrunkHoldCount;
                }
                TrunkHoldCount++;
                return;
            }

            TrunkHold[FarthestTrunk] = At;
            TrunkRank[FarthestTrunk] = Rank;
            FarthestTrunk = 0;
            for (int T = 1; T < TrunkHold.Length; T++)
            {
                if (TrunkRank[T] > TrunkRank[FarthestTrunk])
                {
                    FarthestTrunk = T;
                }
            }
        }
    }
}
