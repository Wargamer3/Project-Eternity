using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The 5-foot squares of a zone placed on the field, for one a creature clears square by square, or that acts on each square a creature moves into. A square is
    // part of the zone when its middle is in the area and nothing cleared it. Its points are in the frame of the area.
    public sealed class SpellZoneSquares
    {
        private const float SideFeet = 5f;
        // How deep a creature stands in a square before it counts as moving into it: one that walks past its corner doesn't.
        private const float EnteredDepthFeet = 1f;
        // How high the zone reaches when its area says nothing of it, as a line of rubble.
        private const float LineHeightFeet = 5f;

        public readonly SpellZoneSquareRules Rules;
        // The corner the squares are counted from, and the directions they are counted in.
        private Vector3 Corner;
        private readonly Vector3 Forward;
        private readonly Vector3 Side;
        private readonly List<Point> ListClearedSquare;
        // The square each creature of the fight stands in, inside the zone or out of it: a zone that grows onto a creature isn't one it moved into.
        private readonly Dictionary<PlayerCharacter, Point> DicSquareByCreature;

        public SpellZoneSquares(SpellZoneSquareRules Rules, SpellDamageArea Area)
        {
            // Areas placed by one cast count their squares from the first one.
            SpellDamageArea FirstPiece = Area.GetPieces()[0];
            this.Rules = Rules;
            ListClearedSquare = new List<Point>();
            DicSquareByCreature = new Dictionary<PlayerCharacter, Point>();
            float HalfSide = PracticeMath.ToUnits(SideFeet) * .5f;
            Forward = Vector3.UnitX;
            Side = Vector3.UnitY;
            switch (FirstPiece.Shape)
            {
                case SpellDamageArea.Shapes.Cube:
                    Corner = FirstPiece.Origin - (Forward + Side) * FirstPiece.Size;
                    break;

                case SpellDamageArea.Shapes.Line:
                    Forward = FirstPiece.Direction;
                    Side = new Vector3(-Forward.Y, Forward.X, 0f);
                    Corner = FirstPiece.Origin - Side * FirstPiece.HalfWidth;
                    break;

                default:
                    // The area is centered on a creature, whose space is a square.
                    Corner = FirstPiece.Origin - (Forward + Side) * HalfSide;
                    break;
            }
        }

        public void MoveBy(Vector3 Offset)
        {
            Corner += Offset;
        }

        public Point GetSquare(Vector3 Position)
        {
            Vector3 Offset = Position - Corner;
            float SideUnits = PracticeMath.ToUnits(SideFeet);
            return new Point(Convert.ToInt32(MathF.Floor(Vector3.Dot(Offset, Forward) / SideUnits)), Convert.ToInt32(MathF.Floor(Vector3.Dot(Offset, Side) / SideUnits)));
        }

        // The middle of the square, at the height of the area.
        public Vector3 GetCenter(Point Square)
        {
            float SideUnits = PracticeMath.ToUnits(SideFeet);
            return Corner + Forward * ((Square.X + .5f) * SideUnits) + Side * ((Square.Y + .5f) * SideUnits);
        }

        // The corners of the square in order around it, for its outline.
        public List<Vector3> GetCorners(Point Square)
        {
            Vector3 Center = GetCenter(Square);
            Vector3 ForwardHalf = Forward * (PracticeMath.ToUnits(SideFeet) * .5f);
            Vector3 SideHalf = Side * (PracticeMath.ToUnits(SideFeet) * .5f);
            List<Vector3> ListCorner = new List<Vector3>();
            ListCorner.Add(Center - ForwardHalf - SideHalf);
            ListCorner.Add(Center + ForwardHalf - SideHalf);
            ListCorner.Add(Center + ForwardHalf + SideHalf);
            ListCorner.Add(Center - ForwardHalf + SideHalf);
            return ListCorner;
        }

        // True when the square is still part of the zone. A middle at the edge of the area, as 10 feet from the middle of a 10-foot burst, is in it.
        public bool HasSquare(SpellDamageArea Area, Point Square)
        {
            foreach (SpellDamageArea AreaPiece in Area.GetPieces())
            {
                if (HasSquareInPiece(AreaPiece, Square))
                {
                    return true;
                }
            }

            return false;
        }

        // The middle of the square is taken at the height of the piece: the areas one cast places can stand at different heights.
        private bool HasSquareInPiece(SpellDamageArea AreaPiece, Point Square)
        {
            Vector3 SquareCenter = GetCenter(Square);
            SquareCenter.Z = AreaPiece.Origin.Z;
            return !ListClearedSquare.Contains(Square) && AreaPiece.Contains(Vector3.Lerp(SquareCenter, AreaPiece.Origin, .01f));
        }

        public bool Contains(SpellDamageArea Area, Vector3 Position)
        {
            foreach (SpellDamageArea AreaPiece in Area.GetPieces())
            {
                float HeightUnits = AreaPiece.Size;
                if (AreaPiece.Shape == SpellDamageArea.Shapes.Line)
                {
                    HeightUnits = PracticeMath.ToUnits(LineHeightFeet);
                }

                if (Math.Abs(Position.Z - AreaPiece.Origin.Z) <= HeightUnits && HasSquareInPiece(AreaPiece, GetSquare(Position)))
                {
                    return true;
                }
            }

            return false;
        }

        // The squares of the area nothing cleared.
        public List<Point> GetSquares(SpellDamageArea Area)
        {
            List<Point> ListSquare = new List<Point>();
            foreach (SpellDamageArea AreaPiece in Area.GetPieces())
            {
                AddPieceSquares(ListSquare, AreaPiece);
            }

            return ListSquare;
        }

        private void AddPieceSquares(List<Point> ListSquare, SpellDamageArea AreaPiece)
        {
            Point OriginSquare = GetSquare(AreaPiece.Origin);
            int Reach = Convert.ToInt32(MathF.Ceiling(AreaPiece.Size / PracticeMath.ToUnits(SideFeet))) + 1;
            for (int X = OriginSquare.X - Reach; X <= OriginSquare.X + Reach; X++)
            {
                for (int Y = OriginSquare.Y - Reach; Y <= OriginSquare.Y + Reach; Y++)
                {
                    Point Square = new Point(X, Y);
                    if (HasSquareInPiece(AreaPiece, Square) && !ListSquare.Contains(Square))
                    {
                        ListSquare.Add(Square);
                    }
                }
            }
        }

        public void ClearSquare(Point Square)
        {
            ListClearedSquare.Add(Square);
        }

        // Clears the squares of each piece of the area the square is in.
        public void ClearAreaAt(SpellDamageArea Area, Point Square)
        {
            foreach (SpellDamageArea AreaPiece in Area.GetPieces())
            {
                if (AreaPiece.Contains(Vector3.Lerp(GetCenter(Square), AreaPiece.Origin, .01f)))
                {
                    List<Point> ListPieceSquare = new List<Point>();
                    AddPieceSquares(ListPieceSquare, AreaPiece);
                    ListClearedSquare.AddRange(ListPieceSquare);
                }
            }
        }

        public bool HasCreature(PlayerCharacter Creature)
        {
            return DicSquareByCreature.ContainsKey(Creature);
        }

        public Point GetSquareOf(PlayerCharacter Creature)
        {
            return DicSquareByCreature[Creature];
        }

        public void PlaceCreature(PlayerCharacter Creature, Point Square)
        {
            DicSquareByCreature[Creature] = Square;
        }

        // True when the position is far enough inside its square for a creature there to have moved into it.
        public bool IsWellInside(Vector3 Position)
        {
            float SideUnits = PracticeMath.ToUnits(SideFeet);
            Vector3 Offset = Position - GetCenter(GetSquare(Position));
            float OffCenter = Math.Max(Math.Abs(Vector3.Dot(Offset, Forward)), Math.Abs(Vector3.Dot(Offset, Side)));
            return SideUnits * .5f - OffCenter >= PracticeMath.ToUnits(EnteredDepthFeet);
        }

        // True when the square is the creature's own or one beside it. The position is in the frame of the area.
        public bool IsWithinReach(Point Square, Vector3 Position, float SpaceRadiusUnits)
        {
            float ReachUnits = PracticeMath.ToUnits(SideFeet) + SpaceRadiusUnits + .01f;
            Vector3 Offset = Position - GetCenter(Square);
            return Math.Abs(Vector3.Dot(Offset, Forward)) <= ReachUnits && Math.Abs(Vector3.Dot(Offset, Side)) <= ReachUnits;
        }
    }
}
