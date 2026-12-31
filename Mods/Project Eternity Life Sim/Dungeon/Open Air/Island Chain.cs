using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The islands of a dungeon floor in the open sky, and the bridges that lead from one to the next. The same floor always gets the same ones.
    public sealed class IslandChain
    {
        // In cells.
        const float SmallestReach = 10f;
        const float LargestReach = 18f;
        const int ShortestGap = 6;
        const int LongestGap = 13;
        // Between two islands no bridge joins, and between a bridge and an island it passes by.
        const float ClearGap = 5f;
        const float BridgeClearance = 3f;
        const int EdgeGap = 4;
        // How far aside of the last one an island hangs, as a share of the smaller reach.
        const float AsideShare = 0.6f;
        const int MostIslands = 11;
        const int IslandAttempts = 900;
        // Out of this many new islands, one starts from an island picked at random instead of the last one.
        const int BranchEvery = 3;
        // More bridges than it takes to get everywhere, so that people can go around in circles.
        const int MostShortcuts = 3;
        // In meters: how much higher or lower than the last one an island hangs, and how far from the floor's own level.
        const float LargestStep = 2.4f;
        const float LargestLift = 7f;
        // An end of a bridge lies this far inside the rim.
        const float LandingReach = 1.6f;
        const int SeedShift = 9511;
        // One island at least is this wide, for the greatest place of the floor. Out of this many new islands, one is as wide until there is one.
        const float WideReach = 17f;
        const int WideEvery = 2;

        public readonly List<SkyIsland> ListIsland;
        public readonly List<SkyBridge> ListBridge;
        readonly int Width;
        readonly int Height;

        // Arrival is the cell people come to from the floor above, or negative on the first floor.
        public IslandChain(DungeonFloor Floor, Point Arrival)
        {
            Width = Floor.Width;
            Height = Floor.Height;
            ListIsland = new List<SkyIsland>();
            ListBridge = new List<SkyBridge>();
            Random Dice = new Random(Floor.VisualHash(SeedShift, 0));
            ListIsland.Add(CreateFirstIsland(Arrival, Dice));
            for (int A = 0; A < IslandAttempts && ListIsland.Count < MostIslands; A++)
            {
                AddIsland(Dice);
            }

            AddShortcuts();
        }

        // Of a floor that is dug already.
        public static IslandChain GetChain(DungeonFloor Floor)
        {
            Point Arrival = new Point(-1, -1);
            if (Floor.Index > 0)
            {
                Arrival = new Point(Floor.UpX, Floor.UpY);
            }

            return new IslandChain(Floor, Arrival);
        }

        SkyIsland CreateFirstIsland(Point Arrival, Random Dice)
        {
            float Reach = MathHelper.Lerp(SmallestReach, LargestReach, 0.4f);
            float Margin = EdgeGap + SkyIsland.GetFarthestReach(Reach);
            Vector2 Center = new Vector2(Dice.Next(Width), Dice.Next(Height));
            if (Arrival.X >= 0)
            {
                Center = new Vector2(Arrival.X + 0.5f, Arrival.Y + 0.5f);
            }

            return new SkyIsland(Vector2.Clamp(Center, new Vector2(Margin), new Vector2(Width, Height) - new Vector2(Margin)), Reach, 0f, Dice.Next());
        }

        // Hangs one more beside another, straight across a gap, where nothing is in the way.
        void AddIsland(Random Dice)
        {
            SkyIsland LastIsland = ListIsland[ListIsland.Count - 1];
            if (Dice.Next(BranchEvery) == 0)
            {
                LastIsland = ListIsland[Dice.Next(ListIsland.Count)];
            }

            DungeonSides.Sides NextSide = Enum.GetValues<DungeonSides.Sides>()[Dice.Next(DungeonSides.SideCount)];
            Vector2 Outward = DungeonSides.GetOutward(NextSide).ToVector2();
            float Reach = MathHelper.Lerp(SmallestReach, LargestReach, Dice.NextSingle());
            if (GetWidestIsland().Reach < WideReach && Dice.Next(WideEvery) == 0)
            {
                Reach = WideReach;
            }

            float Gap = Dice.Next(ShortestGap, LongestGap + 1);
            float Aside = (Dice.NextSingle() * 2f - 1f) * AsideShare * MathF.Min(Reach, LastIsland.Reach);
            Vector2 Center = LastIsland.Center + Outward * (LastIsland.Reach + Gap + Reach) + new Vector2(Outward.Y, Outward.X) * Aside;
            float Lift = MathHelper.Clamp(LastIsland.Lift + (Dice.NextSingle() * 2f - 1f) * LargestStep, -LargestLift, LargestLift);
            SkyIsland NewIsland = new SkyIsland(Center, Reach, Lift, Dice.Next());
            if (!IsFree(NewIsland, LastIsland))
            {
                return;
            }

            SkyBridge NewBridge = CreateBridge(LastIsland, NewIsland);
            if (NewBridge != null && IsFree(NewBridge) && !IsCrossed(NewIsland))
            {
                ListIsland.Add(NewIsland);
                ListBridge.Add(NewBridge);
            }
        }

        bool IsFree(SkyIsland NewIsland, SkyIsland LastIsland)
        {
            float Margin = EdgeGap + SkyIsland.GetFarthestReach(NewIsland.Reach);
            if (NewIsland.Center.X < Margin || NewIsland.Center.Y < Margin || NewIsland.Center.X > Width - Margin || NewIsland.Center.Y > Height - Margin)
            {
                return false;
            }

            foreach (SkyIsland OtherIsland in ListIsland)
            {
                float FreeDistance = SkyIsland.GetFarthestReach(NewIsland.Reach) + SkyIsland.GetFarthestReach(OtherIsland.Reach) + ClearGap;
                if (OtherIsland != LastIsland && Vector2.Distance(NewIsland.Center, OtherIsland.Center) < FreeDistance)
                {
                    return false;
                }
            }

            return true;
        }

        // Whether a bridge that is there already would touch the island.
        bool IsCrossed(SkyIsland NewIsland)
        {
            foreach (SkyBridge OtherBridge in ListBridge)
            {
                if (Passes(OtherBridge, NewIsland))
                {
                    return true;
                }
            }

            return false;
        }

        bool IsFree(SkyBridge NewBridge)
        {
            foreach (SkyIsland OtherIsland in ListIsland)
            {
                if (OtherIsland != NewBridge.First && OtherIsland != NewBridge.Second && Passes(NewBridge, OtherIsland))
                {
                    return false;
                }
            }

            Rectangle Surroundings = NewBridge.Cells;
            Surroundings.Inflate(Convert.ToInt32(BridgeClearance), Convert.ToInt32(BridgeClearance));
            foreach (SkyBridge OtherBridge in ListBridge)
            {
                if (Surroundings.Intersects(OtherBridge.Cells))
                {
                    return false;
                }
            }

            return true;
        }

        static bool Passes(SkyBridge Bridge, SkyIsland Island)
        {
            Vector2 Nearest = Vector2.Clamp(Island.Center, Bridge.Cells.Location.ToVector2(), new Vector2(Bridge.Cells.Right, Bridge.Cells.Bottom));
            return Island.GetInside(Nearest) > -BridgeClearance;
        }

        // The straight bridge between two islands that face each other, or null.
        static SkyBridge CreateBridge(SkyIsland One, SkyIsland Other)
        {
            Vector2 Between = Other.Center - One.Center;
            bool GoesAlongX = MathF.Abs(Between.X) > MathF.Abs(Between.Y);
            SkyIsland First = One;
            SkyIsland Second = Other;
            if ((GoesAlongX && Between.X < 0f) || (!GoesAlongX && Between.Y < 0f))
            {
                First = Other;
                Second = One;
            }

            // The larger of the two leaves more room beside its own middle.
            Vector2 Middle = Vector2.Lerp(First.Center, Second.Center, First.Reach / (First.Reach + Second.Reach));
            float Lane = Middle.Y;
            float Start = First.Center.X;
            float End = Second.Center.X;
            if (!GoesAlongX)
            {
                Lane = Middle.X;
                Start = First.Center.Y;
                End = Second.Center.Y;
            }

            int LaneCell = Convert.ToInt32(MathF.Round(Lane - SkyBridge.Width * 0.5f));
            int FirstCell = Convert.ToInt32(MathF.Floor(Start));
            while (FirstCell < End && IsLanding(First, FirstCell + 1, LaneCell, GoesAlongX))
            {
                FirstCell++;
            }

            int LastCell = Convert.ToInt32(MathF.Floor(End));
            while (LastCell > Start && IsLanding(Second, LastCell - 1, LaneCell, GoesAlongX))
            {
                LastCell--;
            }

            // Two islands that touch have no bridge, nor two that don't face each other.
            if (LastCell - FirstCell < ShortestGap - 2 || !IsLanding(First, FirstCell, LaneCell, GoesAlongX) || !IsLanding(Second, LastCell, LaneCell, GoesAlongX))
            {
                return null;
            }

            Rectangle Cells = new Rectangle(FirstCell, LaneCell, LastCell - FirstCell + 1, SkyBridge.Width);
            if (!GoesAlongX)
            {
                Cells = new Rectangle(LaneCell, FirstCell, SkyBridge.Width, LastCell - FirstCell + 1);
            }

            return new SkyBridge(First, Second, Cells, GoesAlongX);
        }

        // Whether the bridge's whole width stands on the island at this cell along it.
        static bool IsLanding(SkyIsland Island, int Cell, int LaneCell, bool GoesAlongX)
        {
            for (int S = 0; S <= SkyBridge.Width; S++)
            {
                Vector2 Point = new Vector2(Cell + 0.5f, LaneCell + S);
                if (!GoesAlongX)
                {
                    Point = new Vector2(LaneCell + S, Cell + 0.5f);
                }

                if (Island.GetInside(Point) < LandingReach)
                {
                    return false;
                }
            }

            return true;
        }

        void AddShortcuts()
        {
            int ShortcutCount = 0;
            for (int F = 0; F < ListIsland.Count && ShortcutCount < MostShortcuts; F++)
            {
                for (int S = F + 1; S < ListIsland.Count && ShortcutCount < MostShortcuts; S++)
                {
                    if (AreJoined(ListIsland[F], ListIsland[S]))
                    {
                        continue;
                    }

                    SkyBridge Shortcut = CreateBridge(ListIsland[F], ListIsland[S]);
                    if (Shortcut != null && Shortcut.GetLength() <= LongestGap + LandingReach * 2f + 2f && IsFree(Shortcut))
                    {
                        ListBridge.Add(Shortcut);
                        ShortcutCount++;
                    }
                }
            }
        }

        bool AreJoined(SkyIsland One, SkyIsland Other)
        {
            foreach (SkyBridge Bridge in ListBridge)
            {
                if ((Bridge.First == One && Bridge.Second == Other) || (Bridge.First == Other && Bridge.Second == One))
                {
                    return true;
                }
            }

            return false;
        }

        // Besides the first one, where people arrive, unless there is no other.
        public SkyIsland GetWidestIsland()
        {
            SkyIsland WidestIsland = ListIsland[ListIsland.Count - 1];
            for (int I = 1; I < ListIsland.Count; I++)
            {
                if (ListIsland[I].Reach > WidestIsland.Reach)
                {
                    WidestIsland = ListIsland[I];
                }
            }

            return WidestIsland;
        }

        // The one the point is in or the nearest to. Inside is how far inside its rim, under 0 past it.
        public SkyIsland GetNearestIsland(Vector2 Point, out float Inside)
        {
            SkyIsland NearestIsland = ListIsland[0];
            Inside = float.MinValue;
            foreach (SkyIsland NearIsland in ListIsland)
            {
                float IslandInside = NearIsland.GetInside(Point);
                if (IslandInside > Inside)
                {
                    Inside = IslandInside;
                    NearestIsland = NearIsland;
                }
            }

            return NearestIsland;
        }

        // Null where none passes.
        public SkyBridge GetBridge(Vector2 Point)
        {
            foreach (SkyBridge Bridge in ListBridge)
            {
                if (Bridge.Contains(Point))
                {
                    return Bridge;
                }
            }

            return null;
        }
    }
}
