using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Cave dressing set against the rock under the pointer. A rock face piece turns its up axis to the face's normal, so it lies on a
    // floor, juts out of a wall and hangs upside down from a ceiling. A hanging piece stays level and hangs its top from the point.
    // Both keep the heading the editor turned them to. A panel stands on a floor with its heading, and elsewhere lies flat against the
    // rock, its carved face turned out.
    internal static class RockMount
    {
        // How deep a rock face piece sinks into the face, as a share of its height, so an uneven base does not float.
        const float BaseSink = .08f;
        // Normals steeper than this count as a floor for a hanging piece, which then stands on it.
        const float FloorNormal = .5f;

        // How far a panel stands off the rock, so the two do not flicker through each other.
        const float PanelGap = .5f;

        internal static bool IsRockRule(PlaceRule Rule)
        {
            return Rule == PlaceRule.RockFace || Rule == PlaceRule.RockHanging || Rule == PlaceRule.RockPanel;
        }

        internal static bool IsRockPiece(FurnitureItem Piece)
        {
            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            return Card != null && IsRockRule(Card.Rule);
        }

        // Point is where the pointer met the rock, in the piece's frame. SurfaceNormal is the rock's normal in the render frame, Y up.
        internal static void Fit(FurnitureItem Piece, Vector3 Point, Vector3 SurfaceNormal)
        {
            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            if (Card == null || SurfaceNormal.LengthSquared() < .0001f)
            {
                return;
            }

            Vector3 RenderNormal = Vector3.Normalize(SurfaceNormal);
            if (Card.Rule == PlaceRule.RockFace)
            {
                FitToFace(Piece, Point, RenderNormal);
            }
            else if (Card.Rule == PlaceRule.RockHanging)
            {
                HangFrom(Piece, Point, RenderNormal);
            }
            else if (Card.Rule == PlaceRule.RockPanel)
            {
                LayPanel(Piece, Point, RenderNormal);
            }
        }

        static void FitToFace(FurnitureItem Piece, Vector3 Point, Vector3 RenderNormal)
        {
            // The tilt turns the model's up axis by roll around Z, then pitch around X, before the heading turns it around Y.
            Vector3 LocalNormal = Vector3.TransformNormal(RenderNormal, Matrix.CreateRotationY(Piece.Angle));
            float Roll = MathF.Asin(MathHelper.Clamp(-LocalNormal.X, -1f, 1f));
            float Pitch = MathF.Atan2(LocalNormal.Z, LocalNormal.Y);

            // The tilt pivots on the piece's center, so the base sits half a height from it along the normal.
            Vector3 Normal = new Vector3(RenderNormal.X, RenderNormal.Z, RenderNormal.Y);
            float Rise = Piece.Height * (.5f - BaseSink);
            Piece.Position = Point + Normal * Rise - Vector3.UnitZ * (Piece.Height * .5f);
            Piece.Pitch = Pitch;
            Piece.Roll = Roll;
        }

        static void LayPanel(FurnitureItem Piece, Vector3 Point, Vector3 RenderNormal)
        {
            if (RenderNormal.Y > FloorNormal)
            {
                Piece.Pitch = 0f;
                Piece.Roll = 0f;
                Piece.Position = Point;
                return;
            }

            // The carved face looks down the model's -X axis. The roll tips that axis up or down to the face's slope, then the heading
            // turns it out of the rock.
            Piece.Pitch = 0f;
            Piece.Roll = MathF.Asin(MathHelper.Clamp(-RenderNormal.Y, -1f, 1f));
            Piece.Angle = MathF.Atan2(-RenderNormal.Z, -RenderNormal.X);

            // The tilt pivots on the piece's center, which sits on the rock, off it by half the panel's thickness.
            Vector3 Normal = new Vector3(RenderNormal.X, RenderNormal.Z, RenderNormal.Y);
            float Standoff = MathF.Min(Piece.Width, Piece.Length) * .5f + PanelGap;
            Piece.Position = Point + Normal * Standoff - Vector3.UnitZ * (Piece.Height * .5f);
        }

        static void HangFrom(FurnitureItem Piece, Vector3 Point, Vector3 RenderNormal)
        {
            Piece.Pitch = 0f;
            Piece.Roll = 0f;
            if (RenderNormal.Y > FloorNormal)
            {
                Piece.Position = Point;
                return;
            }

            // Off a wall, the piece hangs clear of the rock by half its footprint.
            Vector2 Away = new Vector2(RenderNormal.X, RenderNormal.Z);
            if (Away.LengthSquared() > .0001f)
            {
                Away = Vector2.Normalize(Away) * (MathF.Max(Piece.Width, Piece.Length) * .5f);
            }
            Piece.Position = new Vector3(Point.X + Away.X, Point.Y + Away.Y, Point.Z - Piece.Height);
        }
    }
}
