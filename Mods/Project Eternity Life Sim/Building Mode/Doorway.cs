using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An opening people walk through in a piece of a building, in the frame of its structure.
    public class Doorway
    {
        // How high above the foot of the piece something must stand to leave a doorway under it.
        private const float HeadRoom = 1.8f * PracticeMath.UnitsPerMeter;
        private const float LowestStep = 12f;

        public readonly BuildingItem Piece;
        public readonly Vector2 Middle;
        // Along the wall, and through it.
        public readonly Vector2 Side;
        public readonly Vector2 Normal;
        public readonly float HalfWidth;
        public readonly float Bottom;
        public readonly float Top;
        // Half the thickness of the piece around it.
        public readonly float HalfDepth;

        private Doorway(BuildingItem Piece, Vector2 Side, Vector2 Normal, float HalfDepth, float From, float To, float Top)
        {
            this.Piece = Piece;
            this.Side = Side;
            this.Normal = Normal;
            this.HalfDepth = HalfDepth;
            this.Top = Top;
            Middle = new Vector2(Piece.Position.X, Piece.Position.Y) + Side * ((From + To) * 0.5f);
            HalfWidth = (To - From) * 0.5f;
            Bottom = Piece.Position.Z;
        }

        // The openings of a door piece: the gaps between its solid parts, or the whole piece when it has none.
        public static List<Doorway> GetDoorways(BuildingItem Piece)
        {
            Vector2 Side = new Vector2(MathF.Cos(Piece.Angle), MathF.Sin(Piece.Angle));
            Vector2 Normal = new Vector2(-Side.Y, Side.X);
            float HalfLength = Piece.Width * 0.5f;
            float HalfDepth = Piece.Length * 0.5f;
            if (Piece.Length > Piece.Width)
            {
                Vector2 Turned = Side;
                Side = Normal;
                Normal = Turned;
                HalfLength = Piece.Length * 0.5f;
                HalfDepth = Piece.Width * 0.5f;
            }

            List<Doorway> ListDoorway = new List<Doorway>();
            float PieceTop = Piece.Position.Z + Piece.Height;
            List<Vector2> ListSolidSpan = GetSolidSpans(Piece, Side);
            if (ListSolidSpan.Count == 0)
            {
                ListDoorway.Add(new Doorway(Piece, Side, Normal, HalfDepth, -HalfLength, HalfLength, PieceTop));
                return ListDoorway;
            }

            // Only a gap between two solid parts is a doorway: past the ends of the wall, the piece just stops.
            float Covered = ListSolidSpan[0].Y;
            foreach (Vector2 SolidSpan in ListSolidSpan)
            {
                if (SolidSpan.X - Covered >= PhysicsManager.CharacterRadius * 2f)
                {
                    ListDoorway.Add(new Doorway(Piece, Side, Normal, HalfDepth, Covered, SolidSpan.X, GetTop(Piece, Side, Covered, SolidSpan.X, PieceTop)));
                }
                Covered = Math.Max(Covered, SolidSpan.Y);
            }

            return ListDoorway;
        }

        // Where a line of sight goes through the opening. False when it passes beside it.
        public bool IsCrossed(Vector3 From, Vector3 Way, float Reach)
        {
            const float Margin = 2f;
            float Closing = Way.X * Normal.X + Way.Y * Normal.Y;
            if (Math.Abs(Closing) < 0.0001f)
            {
                return false;
            }

            float Distance = Vector2.Dot(Middle - new Vector2(From.X, From.Y), Normal) / Closing;
            if (Distance < 0f || Distance > Reach)
            {
                return false;
            }

            Vector3 Point = From + Way * Distance;
            float Along = Vector2.Dot(new Vector2(Point.X, Point.Y) - Middle, Side);
            return Math.Abs(Along) <= HalfWidth + Margin && Point.Z >= Bottom - Margin && Point.Z <= Top + Margin;
        }

        // What its solid parts take of the wall at the height of a person, from one end to the other.
        private static List<Vector2> GetSolidSpans(BuildingItem Piece, Vector2 Side)
        {
            List<Vector2> ListSolidSpan = new List<Vector2>();
            foreach (BoxVolume Solid in Piece.ModelSolids())
            {
                if (Solid.Position.Z < Piece.Position.Z + HeadRoom && Solid.Position.Z + Solid.Height > Piece.Position.Z + LowestStep)
                {
                    ListSolidSpan.Add(GetSpan(Piece, Solid, Side));
                }
            }

            ListSolidSpan.Sort(CompareStarts);
            return ListSolidSpan;
        }

        private static float GetTop(BuildingItem Piece, Vector2 Side, float From, float To, float PieceTop)
        {
            float Top = PieceTop;
            foreach (BoxVolume Solid in Piece.ModelSolids())
            {
                Vector2 SolidSpan = GetSpan(Piece, Solid, Side);
                if (Solid.Position.Z >= Piece.Position.Z + HeadRoom && SolidSpan.X < To && SolidSpan.Y > From)
                {
                    Top = Math.Min(Top, Solid.Position.Z);
                }
            }

            return Top;
        }

        private static Vector2 GetSpan(BuildingItem Piece, BoxVolume Solid, Vector2 Side)
        {
            float Middle = Vector2.Dot(new Vector2(Solid.Position.X - Piece.Position.X, Solid.Position.Y - Piece.Position.Y), Side);
            float Reach = BoxVolume.ReachOn(Solid, Side.X, Side.Y);
            return new Vector2(Middle - Reach, Middle + Reach);
        }

        private static int CompareStarts(Vector2 First, Vector2 Second)
        {
            return First.X.CompareTo(Second.X);
        }
    }
}
