using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Shares a floor between its themes: the first one takes the larger part, around the stairs of the floor above, and the others the rest beside it.
    public sealed class DungeonPartition
    {
        // Out of a hundred, how much of the length of the floor the first part takes.
        const int FirstShare = 56;
        // Two or three parts: the first one has a hall to each half of the line between it and the others.
        const int MostParts = 3;
        const int HalvesOfLine = 2;

        public readonly List<Rectangle> ListPlace;
        // Whether the first part and the others share the width of the floor, rather than its height.
        readonly bool IsAcross;
        // Whether the first part is on the left of the others, or above them.
        readonly bool IsFirstLeast;

        // Link is the cell under the stairs of the floor above, or negative on the first floor.
        public DungeonPartition(int Width, int Height, int PartCount, Point Link, Random Dice)
        {
            ListPlace = new List<Rectangle>();
            if (PartCount == 1)
            {
                ListPlace.Add(new Rectangle(0, 0, Width, Height));
                return;
            }

            IsAcross = Dice.Next(2) == 0;
            IsFirstLeast = Dice.Next(2) == 0;
            if (Link.X >= 0 && IsAcross)
            {
                IsFirstLeast = Link.X < Width / 2;
            }
            else if (Link.X >= 0)
            {
                IsFirstLeast = Link.Y < Height / 2;
            }

            int Length = Height;
            int Breadth = Width;
            if (IsAcross)
            {
                Length = Width;
                Breadth = Height;
            }

            int FirstLength = Length * FirstShare / 100;
            int FirstStart = Length - FirstLength;
            int OtherStart = 0;
            if (IsFirstLeast)
            {
                FirstStart = 0;
                OtherStart = FirstLength;
            }

            ListPlace.Add(GetPlace(FirstStart, FirstLength, 0, Breadth));
            int OtherCount = PartCount - 1;
            int OtherBreadth = Breadth / OtherCount;
            for (int O = 0; O < OtherCount; O++)
            {
                ListPlace.Add(GetPlace(OtherStart, Length - FirstLength, OtherBreadth * O, OtherBreadth));
            }

            // People leave by the part that is the furthest from where they arrive.
            if (Link.X >= 0 && OtherCount > 1 && GetWalk(Link, ListPlace[1]) > GetWalk(Link, ListPlace[OtherCount]))
            {
                Rectangle FurthestPlace = ListPlace[1];
                ListPlace[1] = ListPlace[OtherCount];
                ListPlace[OtherCount] = FurthestPlace;
            }
        }

        static int GetWalk(Point Link, Rectangle Place)
        {
            return DungeonGenerator.GetWalkLength(Link, Place.Center);
        }

        Rectangle GetPlace(int Start, int Length, int Side, int Breadth)
        {
            if (IsAcross)
            {
                return new Rectangle(Start, Side, Length, Breadth);
            }

            return new Rectangle(Side, Start, Breadth, Length);
        }

        // The halls between the parts, which come in the order of the places.
        public List<DungeonJoint> CreateJoints(List<DungeonPart> ListPart)
        {
            List<DungeonJoint> ListJoint = new List<DungeonJoint>();
            if (ListPart.Count == 1)
            {
                return ListJoint;
            }

            Point Outward = new Point(0, 1);
            Point Sideward = new Point(1, 0);
            Rectangle FirstPlace = ListPlace[0];
            int LineLength = FirstPlace.Width / HalvesOfLine;
            if (IsAcross)
            {
                Outward = new Point(1, 0);
                Sideward = new Point(0, 1);
                LineLength = FirstPlace.Height / HalvesOfLine;
            }

            if (!IsFirstLeast)
            {
                Outward = new Point(-Outward.X, -Outward.Y);
            }

            for (int H = 0; H < HalvesOfLine; H++)
            {
                int LineStart = LineLength * H;
                foreach (DungeonPart OtherPart in ListPart)
                {
                    int Middle = LineStart + LineLength / 2;
                    bool IsBeside = Middle >= OtherPart.Place.Top && Middle < OtherPart.Place.Bottom;
                    if (!IsAcross)
                    {
                        IsBeside = Middle >= OtherPart.Place.Left && Middle < OtherPart.Place.Right;
                    }

                    if (OtherPart != ListPart[0] && IsBeside)
                    {
                        ListJoint.Add(new DungeonJoint(ListPart[0], OtherPart, Outward, LineStart, LineStart + LineLength));
                    }
                }
            }

            if (ListPart.Count == MostParts)
            {
                DungeonPart LeastPart = ListPart[1];
                DungeonPart GreatestPart = ListPart[2];
                if (LeastPart.Place.X + LeastPart.Place.Y > GreatestPart.Place.X + GreatestPart.Place.Y)
                {
                    LeastPart = ListPart[2];
                    GreatestPart = ListPart[1];
                }

                int OtherStart = LeastPart.Place.Left;
                int OtherEnd = LeastPart.Place.Right;
                if (!IsAcross)
                {
                    OtherStart = LeastPart.Place.Top;
                    OtherEnd = LeastPart.Place.Bottom;
                }

                ListJoint.Add(new DungeonJoint(LeastPart, GreatestPart, Sideward, OtherStart, OtherEnd));
            }

            return ListJoint;
        }
    }
}
