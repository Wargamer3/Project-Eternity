using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The space a spell affects: a sphere around a point, a cone or a line from its origin toward a direction, a cube centered on a point, or several of them one cast
    // placed, as two bursts, which count as one area: a creature where they overlap is in it once.
    // Its points are in the frame of one chunk; a creature in another chunk is moved into that frame to be checked.
    public sealed class SpellDamageArea
    {
        public enum Shapes : byte { Sphere, Cone, Line, Cube, Several }

        // Half the angle of a cone: it covers a quarter of the circle around its origin.
        private const float ConeHalfAngleCosine = .7071f;
        // Half the space of a Medium creature, which an area holds or not by its middle.
        private const float MediumRadiusFeet = 2.5f;

        // The chunk whose frame the points are in. Null outside the world, as in a practice fight.
        public readonly MapInfo Frame;
        public readonly Shapes Shape;
        public readonly Vector3 Origin;
        // Horizontal and of length 1. Unused by a sphere and a cube.
        public readonly Vector3 Direction;
        // The radius of a sphere, the length of a cone or a line, or half the side of a cube.
        public readonly float Size;
        // How far from its middle a line reaches a creature.
        public readonly float HalfWidth;
        // A sphere or a cube that moved covers all it passed over, from where its center was.
        public readonly bool IsSwept;
        public readonly Vector3 SweptFrom;
        // The areas of a cast that places several, all in the same frame. Empty for an area in one piece.
        private readonly List<SpellDamageArea> ListPlacedArea;

        public SpellDamageArea(MapInfo Frame, Vector3 Center, float Radius)
            : this(Frame, Shapes.Sphere, Center, Vector3.UnitX, Radius, 0f)
        {
        }

        public SpellDamageArea(MapInfo Frame, Shapes Shape, Vector3 Origin, Vector3 Direction, float Size, float HalfWidth)
            : this(Frame, Shape, Origin, Direction, Size, HalfWidth, false, Vector3.Zero)
        {
        }

        // Several areas placed by one cast, in the frame of the first. The origin is the middle of theirs, and the size reaches the farthest of them.
        public SpellDamageArea(List<SpellDamageArea> ListPlacedArea)
        {
            this.ListPlacedArea = new List<SpellDamageArea>();
            Frame = ListPlacedArea[0].Frame;
            Shape = Shapes.Several;
            Direction = Vector3.UnitX;
            foreach (SpellDamageArea PlacedArea in ListPlacedArea)
            {
                SpellDamageArea FramedArea = PlacedArea.InFrame(Frame);
                this.ListPlacedArea.Add(FramedArea);
                Origin += FramedArea.Origin / ListPlacedArea.Count;
            }

            foreach (SpellDamageArea FramedArea in this.ListPlacedArea)
            {
                Size = Math.Max(Size, Vector3.Distance(Origin, FramedArea.Origin) + FramedArea.Size);
            }
        }

        private SpellDamageArea(MapInfo Frame, Shapes Shape, Vector3 Origin, Vector3 Direction, float Size, float HalfWidth, bool IsSwept, Vector3 SweptFrom)
        {
            ListPlacedArea = new List<SpellDamageArea>();
            this.IsSwept = IsSwept;
            this.SweptFrom = SweptFrom;
            this.Frame = Frame;
            this.Shape = Shape;
            this.Origin = Origin;
            this.Size = Size;
            this.HalfWidth = HalfWidth;
            Direction.Z = 0f;
            if (Direction.LengthSquared() < .0001f)
            {
                Direction = Vector3.UnitX;
            }

            this.Direction = Vector3.Normalize(Direction);
        }

        // The areas it is made of: those one cast placed, or only itself.
        public List<SpellDamageArea> GetPieces()
        {
            List<SpellDamageArea> ListPiece = new List<SpellDamageArea>(ListPlacedArea);
            if (ListPiece.Count == 0)
            {
                ListPiece.Add(this);
            }

            return ListPiece;
        }

        // The piece the position, in the area's frame, lies in, or the one whose origin is the nearest to it.
        public SpellDamageArea GetPieceAt(Vector3 Position)
        {
            if (Shape != Shapes.Several)
            {
                return this;
            }

            SpellDamageArea NearestPiece = ListPlacedArea[0];
            foreach (SpellDamageArea PlacedArea in ListPlacedArea)
            {
                if (PlacedArea.Contains(Position))
                {
                    return PlacedArea;
                }

                if (Vector3.Distance(PlacedArea.Origin, Position) < Vector3.Distance(NearestPiece.Origin, Position))
                {
                    NearestPiece = PlacedArea;
                }
            }

            return NearestPiece;
        }

        // True when two spheres or two cubes share some of their space. Those that only touch don't.
        public bool Overlaps(SpellDamageArea OtherArea)
        {
            SpellDamageArea FramedArea = OtherArea.InFrame(Frame);
            Vector3 Offset = FramedArea.Origin - Origin;
            float ReachUnits = Size + FramedArea.Size - .01f;
            if (Shape == Shapes.Cube)
            {
                return Math.Abs(Offset.X) < ReachUnits && Math.Abs(Offset.Y) < ReachUnits && Math.Abs(Offset.Z) < ReachUnits;
            }

            return Offset.Length() < ReachUnits;
        }

        // Where the center of this cube goes so it sits flush against the cubes it nearly touches or slightly overlaps, by the distance at most, with their sides lined up
        // when they nearly are: no gap is left between them to walk through. Its own center when it has none that near.
        public Vector3 GetFlushOrigin(List<SpellDamageArea> ListNeighbourArea, float SnapUnits)
        {
            Vector3 FlushOrigin = Origin;
            foreach (SpellDamageArea NeighbourArea in ListNeighbourArea)
            {
                SpellDamageArea FramedArea = NeighbourArea.InFrame(Frame);
                Vector3 Offset = FlushOrigin - FramedArea.Origin;
                // Less than what counts as an overlap, so rounding never opens a gap.
                float TouchingUnits = Size + FramedArea.Size - .005f;
                bool IsNear = Math.Abs(Offset.X) <= TouchingUnits + SnapUnits && Math.Abs(Offset.Y) <= TouchingUnits + SnapUnits && Math.Abs(Offset.Z) <= TouchingUnits;
                bool IsBeside = Math.Abs(Offset.X) >= TouchingUnits - SnapUnits || Math.Abs(Offset.Y) >= TouchingUnits - SnapUnits;
                if (IsNear && IsBeside)
                {
                    FlushOrigin.X = FramedArea.Origin.X + GetFlushOffset(Offset.X, TouchingUnits, SnapUnits);
                    FlushOrigin.Y = FramedArea.Origin.Y + GetFlushOffset(Offset.Y, TouchingUnits, SnapUnits);
                }
            }

            return FlushOrigin;
        }

        // Along one side: lined up with the neighbour, touching it, or left as it is when it is far from both.
        private static float GetFlushOffset(float Offset, float TouchingUnits, float SnapUnits)
        {
            if (Math.Abs(Offset) <= SnapUnits)
            {
                return 0f;
            }

            if (Math.Abs(Math.Abs(Offset) - TouchingUnits) <= SnapUnits)
            {
                return Math.Sign(Offset) * TouchingUnits;
            }

            return Offset;
        }

        // True when the two hold the same space around their origin.
        public bool HasFormOf(SpellDamageArea OtherArea)
        {
            if (Shape != OtherArea.Shape || Direction != OtherArea.Direction || Size != OtherArea.Size || HalfWidth != OtherArea.HalfWidth || IsSwept != OtherArea.IsSwept)
            {
                return false;
            }

            if ((IsSwept && SweptFrom - Origin != OtherArea.SweptFrom - OtherArea.Origin) || ListPlacedArea.Count != OtherArea.ListPlacedArea.Count)
            {
                return false;
            }

            for (int A = 0; A < ListPlacedArea.Count; A++)
            {
                SpellDamageArea PlacedArea = ListPlacedArea[A];
                SpellDamageArea OtherPlacedArea = OtherArea.ListPlacedArea[A];
                if (PlacedArea.Origin - Origin != OtherPlacedArea.Origin - OtherArea.Origin || !PlacedArea.HasFormOf(OtherPlacedArea))
                {
                    return false;
                }
            }

            return true;
        }

        // The same area at another size.
        public SpellDamageArea CreateWithSize(float OtherSize)
        {
            if (Shape == Shapes.Several)
            {
                List<SpellDamageArea> ListResizedArea = new List<SpellDamageArea>();
                foreach (SpellDamageArea PlacedArea in ListPlacedArea)
                {
                    ListResizedArea.Add(PlacedArea.CreateWithSize(OtherSize));
                }

                return new SpellDamageArea(ListResizedArea);
            }

            return new SpellDamageArea(Frame, Shape, Origin, Direction, OtherSize, HalfWidth, IsSwept, SweptFrom);
        }

        // The same line, with the space it starts from in it.
        public SpellDamageArea CreateFromBeneath(float SpaceRadiusUnits)
        {
            return new SpellDamageArea(Frame, Shape, Origin - Direction * SpaceRadiusUnits, Direction, Size + SpaceRadiusUnits, HalfWidth);
        }

        // The same area somewhere else.
        public SpellDamageArea CreateMoved(Vector3 Offset)
        {
            if (Shape == Shapes.Several)
            {
                List<SpellDamageArea> ListMovedArea = new List<SpellDamageArea>();
                foreach (SpellDamageArea PlacedArea in ListPlacedArea)
                {
                    ListMovedArea.Add(PlacedArea.CreateMoved(Offset));
                }

                return new SpellDamageArea(ListMovedArea);
            }

            return new SpellDamageArea(Frame, Shape, Origin + Offset, Direction, Size, HalfWidth);
        }

        // All the area passed over as it moved here in a straight line from where its center was, in its frame.
        public SpellDamageArea CreateSwept(Vector3 PreviousOrigin)
        {
            if (Shape == Shapes.Several)
            {
                List<SpellDamageArea> ListSweptArea = new List<SpellDamageArea>();
                foreach (SpellDamageArea PlacedArea in ListPlacedArea)
                {
                    ListSweptArea.Add(PlacedArea.CreateSwept(PlacedArea.Origin - Origin + PreviousOrigin));
                }

                return new SpellDamageArea(ListSweptArea);
            }

            return new SpellDamageArea(Frame, Shape, Origin, Origin - PreviousOrigin, Size, HalfWidth, true, PreviousOrigin);
        }

        // The same area in the frame of another chunk.
        public SpellDamageArea InFrame(MapInfo OtherFrame)
        {
            if (OtherFrame == Frame || OtherFrame == null || Frame == null)
            {
                return this;
            }

            if (Shape == Shapes.Several)
            {
                List<SpellDamageArea> ListFramedArea = new List<SpellDamageArea>();
                foreach (SpellDamageArea PlacedArea in ListPlacedArea)
                {
                    ListFramedArea.Add(PlacedArea.InFrame(OtherFrame));
                }

                return new SpellDamageArea(ListFramedArea);
            }

            return new SpellDamageArea(OtherFrame, Shape, ChunkOrigin.Rebase(Origin, Frame, OtherFrame), Direction, Size, HalfWidth, IsSwept,
                ChunkOrigin.Rebase(SweptFrom, Frame, OtherFrame));
        }

        // True when part of the space of the creature is in the area, whichever chunk it stands in: a larger creature is caught farther from its middle than a Medium one.
        public bool Contains(PlayerCharacter Creature)
        {
            return ContainsSpaceAt(CombatFrame.PositionIn(Creature, Frame), GetLargerSpaceUnits(Creature));
        }

        // How much farther from its middle than a Medium one the space of the creature reaches.
        public static float GetLargerSpaceUnits(PlayerCharacter Creature)
        {
            return Math.Max(0f, Creature.CreatureSize.GetSpaceRadiusUnits() - PracticeMath.ToUnits(MediumRadiusFeet));
        }

        // True when the point, in the area's frame, lies in it.
        public bool Contains(Vector3 Position)
        {
            return ContainsSpaceAt(Position, 0f);
        }

        // True when a creature whose middle is on the point, in the area's frame, would be in the area. LargerSpaceUnits: GetLargerSpaceUnits.
        public bool ContainsSpaceAt(Vector3 Position, float LargerSpaceUnits)
        {
            if (Shape == Shapes.Several)
            {
                foreach (SpellDamageArea PlacedArea in ListPlacedArea)
                {
                    if (PlacedArea.ContainsSpaceAt(Position, LargerSpaceUnits))
                    {
                        return true;
                    }
                }

                return false;
            }

            if (IsSwept)
            {
                return ContainsAlongTheWay(Position, Size + LargerSpaceUnits);
            }

            Vector3 Offset = Position - Origin;
            Vector3 FlatOffset = new Vector3(Offset.X, Offset.Y, 0f);
            switch (Shape)
            {
                case Shapes.Cone:
                    float ConeDistance = Offset.Length();
                    if (ConeDistance <= .001f || ConeDistance > Size + LargerSpaceUnits || FlatOffset.LengthSquared() <= .000001f)
                    {
                        return false;
                    }

                    // Past the side of the cone, how far the point is from it.
                    float Ahead = Vector3.Dot(FlatOffset, Direction);
                    float Aside = (FlatOffset - Direction * Ahead).Length();
                    bool IsBetweenSides = Vector3.Dot(Vector3.Normalize(FlatOffset), Direction) >= ConeHalfAngleCosine;
                    return IsBetweenSides || (Aside - Ahead) * ConeHalfAngleCosine < LargerSpaceUnits;

                case Shapes.Line:
                    float Along = Vector3.Dot(FlatOffset, Direction);
                    return Along > 0f && Along <= Size + LargerSpaceUnits && (FlatOffset - Direction * Along).Length() <= HalfWidth + LargerSpaceUnits;

                case Shapes.Cube:
                    float ReachUnits = Size + LargerSpaceUnits;
                    return Math.Abs(Offset.X) <= ReachUnits && Math.Abs(Offset.Y) <= ReachUnits && Math.Abs(Offset.Z) <= ReachUnits;
            }

            return Offset.Length() <= Size + LargerSpaceUnits;
        }

        // True when the area passed over the point: near enough to the line its center followed for a sphere, or in the cube at some moment of its move.
        private bool ContainsAlongTheWay(Vector3 Position, float ReachUnits)
        {
            Vector3 Way = Origin - SweptFrom;
            Vector3 Offset = Position - SweptFrom;
            if (Shape == Shapes.Sphere)
            {
                float Progress = 0f;
                if (Way.LengthSquared() > .0001f)
                {
                    Progress = MathHelper.Clamp(Vector3.Dot(Offset, Way) / Way.LengthSquared(), 0f, 1f);
                }

                return (Offset - Way * Progress).Length() <= ReachUnits;
            }

            float Entry = 0f;
            float Exit = 1f;
            return ClipToSide(Offset.X, Way.X, ReachUnits, ref Entry, ref Exit) && ClipToSide(Offset.Y, Way.Y, ReachUnits, ref Entry, ref Exit)
                && ClipToSide(Offset.Z, Way.Z, ReachUnits, ref Entry, ref Exit);
        }

        // Keeps the part of the move, between its entry and its exit, during which the point is between the two sides of the cube along one axis. False when none is left.
        private static bool ClipToSide(float PointOffset, float WayLength, float ReachUnits, ref float Entry, ref float Exit)
        {
            if (Math.Abs(WayLength) < .0001f)
            {
                return Math.Abs(PointOffset) <= ReachUnits;
            }

            float First = (PointOffset - ReachUnits) / WayLength;
            float Second = (PointOffset + ReachUnits) / WayLength;
            Entry = Math.Max(Entry, Math.Min(First, Second));
            Exit = Math.Min(Exit, Math.Max(First, Second));
            return Entry <= Exit;
        }

        // The horizontal direction that leaves the area the fastest from where the creature stands.
        public Vector3 GetExitDirection(PlayerCharacter Creature)
        {
            return GetExitDirection(CombatFrame.PositionIn(Creature, Frame));
        }

        // The horizontal direction that leaves the area the fastest from the position, in the area's frame: sideways for a line, away from the origin otherwise.
        public Vector3 GetExitDirection(Vector3 Position)
        {
            if (Shape == Shapes.Several)
            {
                return GetPieceAt(Position).GetExitDirection(Position);
            }

            Vector3 FlatOffset = Position - Origin;
            FlatOffset.Z = 0f;
            if (Shape == Shapes.Line)
            {
                FlatOffset -= Direction * Vector3.Dot(FlatOffset, Direction);
                if (FlatOffset.LengthSquared() < .001f)
                {
                    return new Vector3(-Direction.Y, Direction.X, 0f);
                }
            }

            if (FlatOffset.LengthSquared() < .001f)
            {
                return Direction;
            }

            return Vector3.Normalize(FlatOffset);
        }
    }
}
