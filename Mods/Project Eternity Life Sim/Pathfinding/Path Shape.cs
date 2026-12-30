using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One thing the shared mesh is made from, in the space of the world: ground, a solid, a ladder or a trunk, with the area where it counts. Two readings of a place are compared
    /// shape by shape, so that only the tiles around the ones that came, went or moved are baked again.
    /// </summary>
    public readonly struct PathShape : IEquatable<PathShape>
    {
        private enum Kinds { Ground, Solid, Ladder, Trunk, Cut }

        public readonly Vector2 Lowest;
        public readonly Vector2 Highest;
        private readonly Kinds Kind;
        // How the ground is walked on, or how the ladder is climbed.
        private readonly int Use;
        private readonly Vector3 First;
        private readonly Vector3 Second;
        private readonly Vector3 Third;
        // Null for anything but a trunk.
        private readonly TreeTrunkCollider Collider;
        // Null for anything but a cut around such an area.
        private readonly SpellDamageArea BarredArea;

        public PathShape(NavTriangle Triangle, Vector3 Shift)
        {
            Kind = Kinds.Ground;
            Use = Convert.ToInt32(Triangle.Area);
            First = Triangle.A + Shift;
            Second = Triangle.B + Shift;
            Third = Triangle.C + Shift;
            Collider = null;
            BarredArea = null;
            Vector3 LowestCorner = Vector3.Min(Vector3.Min(First, Second), Third);
            Vector3 HighestCorner = Vector3.Max(Vector3.Max(First, Second), Third);
            Lowest = new Vector2(LowestCorner.X, LowestCorner.Y);
            Highest = new Vector2(HighestCorner.X, HighestCorner.Y);
        }

        public PathShape(BoxVolume Solid, Vector3 Shift)
        {
            Kind = Kinds.Solid;
            Use = 0;
            First = Solid.Position + Shift;
            Second = new Vector3(Solid.Width, Solid.Length, Solid.Height);
            Third = new Vector3(Solid.Angle, Solid.Pitch, Solid.Roll);
            Collider = null;
            BarredArea = null;
            Vector2 Center = new Vector2(First.X, First.Y);
            Vector2 Reach = new Vector2(new Vector2(Solid.Width, Solid.Length).Length() * .5f + PhysicsManager.CharacterRadius);
            Lowest = Center - Reach;
            Highest = Center + Reach;
        }

        public PathShape(NavOffMeshLink Link, Vector3 Shift)
        {
            Kind = Kinds.Ladder;
            Use = Convert.ToInt32(Link.Kind);
            First = Link.Start + Shift;
            Second = Link.End + Shift;
            Third = Vector3.Zero;
            Collider = null;
            BarredArea = null;
            Vector2 Start = new Vector2(First.X, First.Y);
            Vector2 End = new Vector2(Second.X, Second.Y);
            Lowest = Vector2.Min(Start, End);
            Highest = Vector2.Max(Start, End);
        }

        // Where a route takes ground away. Under a ceiling, what it takes can go farther, as a wide board that only reaches there.
        public PathShape(NavCut Cut, Vector3 Shift)
        {
            Kind = Kinds.Cut;
            Use = 0;
            Collider = null;
            BarredArea = Cut.BarredArea;
            Vector3 Middle = Cut.Center;
            float Reach = Cut.Radius;
            Third = Vector3.Zero;
            if (BarredArea != null)
            {
                Middle = BarredArea.Origin;
                Reach = BarredArea.Size + BarredArea.HalfWidth;
            }
            else if (Cut.IsUnderCeiling)
            {
                Middle = Cut.Ceiling.Position;
                Reach = new Vector2(Cut.Ceiling.Width, Cut.Ceiling.Length).Length() * .5f;
                Third = new Vector3(Cut.Ceiling.Width, Cut.Ceiling.Length, Cut.Ceiling.Angle);
            }
            else if (Reach <= 0f)
            {
                Reach = NavCut.DefaultRadius;
            }

            First = Middle + Shift;
            Second = new Vector3(Reach);
            Lowest = new Vector2(First.X - Reach, First.Y - Reach);
            Highest = new Vector2(First.X + Reach, First.Y + Reach);
        }

        // The trunk is already in the space of the world.
        internal PathShape(TreeTrunk Trunk)
        {
            Kind = Kinds.Trunk;
            Use = 0;
            First = Trunk.Position;
            Second = new Vector3(Trunk.Scale);
            Third = Vector3.Zero;
            Collider = Trunk.Collider;
            BarredArea = null;
            BoundingBox Bounds = Trunk.Bounds();
            Vector2 Reach = new Vector2(TreeTrunk.WalkingClearance);
            Lowest = new Vector2(Bounds.Min.X, Bounds.Min.Z) - Reach;
            Highest = new Vector2(Bounds.Max.X, Bounds.Max.Z) + Reach;
        }

        // The shapes that are in one of the readings only. One that moved is there twice, where it was and where it is now.
        public static List<PathShape> GetDifferences(List<PathShape> ListBefore, List<PathShape> ListAfter)
        {
            Dictionary<PathShape, int> DicCountByShape = new Dictionary<PathShape, int>();
            foreach (PathShape EarlierShape in ListBefore)
            {
                int Count;
                DicCountByShape.TryGetValue(EarlierShape, out Count);
                DicCountByShape[EarlierShape] = Count - 1;
            }

            foreach (PathShape LaterShape in ListAfter)
            {
                int Count;
                DicCountByShape.TryGetValue(LaterShape, out Count);
                DicCountByShape[LaterShape] = Count + 1;
            }

            List<PathShape> ListDifferent = new List<PathShape>();
            foreach (KeyValuePair<PathShape, int> CountedShape in DicCountByShape)
            {
                if (CountedShape.Value != 0)
                {
                    ListDifferent.Add(CountedShape.Key);
                }
            }

            return ListDifferent;
        }

        public bool IsCut()
        {
            return Kind == Kinds.Cut;
        }

        public bool Equals(PathShape Other)
        {
            return Kind == Other.Kind && Use == Other.Use && First == Other.First && Second == Other.Second && Third == Other.Third && Collider == Other.Collider && HasSameBarredArea(Other);
        }

        // The area is made again for each route: two that hold the same space are the same one.
        private bool HasSameBarredArea(PathShape Other)
        {
            if (BarredArea == null || Other.BarredArea == null)
            {
                return BarredArea == Other.BarredArea;
            }

            return BarredArea.HasFormOf(Other.BarredArea);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Kind, First, Second, Third);
        }
    }
}
