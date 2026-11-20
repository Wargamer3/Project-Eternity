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

        static readonly Vector4[] FootHold;
        static readonly float[] FootRank;
        static readonly bool[] FootUsed;
        static int FootHoldCount;

        static readonly Vector4[] TrunkHold;
        static readonly float[] TrunkRank;
        static int TrunkHoldCount;

        static readonly Vector4[] Pair;

        static Occlusion()
        {
            Contacts = new Vector4[Capacity];
            FootHold = new Vector4[32];
            FootRank = new float[32];
            FootUsed = new bool[32];
            TrunkHold = new Vector4[TrunkSlots];
            TrunkRank = new float[TrunkSlots];
            Pair = new Vector4[2];
        }


        public static void Gather(NavMapGameManager World, Vector3 Eye)
        {
            Count = 0;
            FootHoldCount = 0;
            TrunkHoldCount = 0;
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

                if (Info.Scatter == null)
                {
                    continue;
                }

                for (int S = 0; S < Info.Scatter.Count; S++)
                {
                    ScatterSpot Spot = Info.Scatter[S];
                    float Reach = ForestScatter.TrunkReach(Spot);
                    if (Reach <= 0.01f)
                    {
                        continue;
                    }

                    Vector3 At = new Vector3(Spot.Position.X + Shift.X, Spot.Position.Z + Shift.Y, Spot.Position.Y + Shift.Z);
                    Vector3 Flat = At - Eye;
                    Flat.Y = 0f;
                    KeepTrunk(new Vector4(At, Reach), Flat.LengthSquared());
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
                TrunkHoldCount++;
                return;
            }

            int Worst = 0;
            for (int T = 1; T < TrunkHold.Length; T++)
            {
                if (TrunkRank[T] > TrunkRank[Worst])
                {
                    Worst = T;
                }
            }

            if (Rank < TrunkRank[Worst])
            {
                TrunkHold[Worst] = At;
                TrunkRank[Worst] = Rank;
            }
        }
    }
}
