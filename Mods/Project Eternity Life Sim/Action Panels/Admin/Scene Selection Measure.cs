using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The size of the selection and the distance between its last two picked pieces, as text for the Selection dialog and as
    // dimension lines over the view. One piece is measured along its own box; several along a world-aligned box around them all.
    sealed class SceneSelectionMeasure
    {
        public bool Shown;
        public readonly List<string> ListLines;
        // The measured box's corners in world render coordinates, in the order BoundingBox.GetCorners gives them.
        readonly Vector3[] ArrayBox;
        readonly Vector3[] ArrayPieceCorners;
        bool HasBox;
        bool HasDistance;
        Vector3 FromCenter;
        Vector3 ToCenter;

        public SceneSelectionMeasure()
        {
            ListLines = new List<string>();
            ArrayBox = new Vector3[BoundingBox.CornerCount];
            ArrayPieceCorners = new Vector3[BoundingBox.CornerCount];
        }

        static string GetMeters(float Units)
        {
            return (Units / PracticeMath.UnitsPerMeter).ToString("0.00");
        }

        public void Refresh(SceneGroup Group)
        {
            ListLines.Clear();
            HasBox = false;
            HasDistance = false;
            if (Group.DicSelected.Count == 0 || Group.Copies != null)
            {
                return;
            }

            HasBox = true;
            if (Group.DicSelected.Count == 1)
            {
                PlacedPiece Piece = Group.Reference;
                SceneGroup.GetPieceCorners(Piece, Group.DicSelected[Piece], ArrayBox);
                ListLines.Add("Size  " + GetMeters(GetWidth()) + " x " + GetMeters(GetDepth()) + " x " + GetMeters(GetHeight()) + " m");
                ListLines.Add("(width x depth x height along the piece)");
            }
            else
            {
                MeasureGroup(Group);
            }
            for (int C = 0; C < ArrayBox.Length; C++)
            {
                ArrayBox[C] = WorldAnchor.Absolute(ArrayBox[C]);
            }
        }

        void MeasureGroup(SceneGroup Group)
        {
            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in Group.DicSelected)
            {
                SceneGroup.GetPieceCorners(Entry.Key, Entry.Value, ArrayPieceCorners);
                foreach (Vector3 Corner in ArrayPieceCorners)
                {
                    Minimum = Vector3.Min(Minimum, Corner);
                    Maximum = Vector3.Max(Maximum, Corner);
                }
            }
            new BoundingBox(Minimum, Maximum).GetCorners(ArrayBox);
            ListLines.Add(Group.DicSelected.Count + " pieces in " + GetMeters(GetWidth()) + " x " + GetMeters(GetDepth()) + " x " + GetMeters(GetHeight()) + " m");
            ListLines.Add("(world X x Z x height)");

            PlacedPiece Previous = Group.GetPreviousPick();
            PlacedPiece Reference = Group.Reference;
            SceneGroup.GetPieceCorners(Previous, Group.DicSelected[Previous], ArrayPieceCorners);
            BoundingBox PreviousBox = BoundingBox.CreateFromPoints(ArrayPieceCorners);
            SceneGroup.GetPieceCorners(Reference, Group.DicSelected[Reference], ArrayPieceCorners);
            BoundingBox ReferenceBox = BoundingBox.CreateFromPoints(ArrayPieceCorners);
            FromCenter = (PreviousBox.Min + PreviousBox.Max) * .5f;
            ToCenter = (ReferenceBox.Min + ReferenceBox.Max) * .5f;
            Vector3 Between = ToCenter - FromCenter;
            float Horizontal = new Vector2(Between.X, Between.Z).Length();
            Vector3 Gap = Vector3.Max(Vector3.Zero, Vector3.Max(PreviousBox.Min - ReferenceBox.Max, ReferenceBox.Min - PreviousBox.Max));
            ListLines.Add("Last two picks: " + SceneHierarchy.GetPieceName(Previous) + " to " + SceneHierarchy.GetPieceName(Reference));
            ListLines.Add("Centers " + GetMeters(Between.Length()) + " m apart (" + GetMeters(Horizontal) + " across, " + GetMeters(Math.Abs(Between.Y)) + " up)");
            ListLines.Add("Gap between their boxes " + GetMeters(Gap.Length()) + " m");
            FromCenter = WorldAnchor.Absolute(FromCenter);
            ToCenter = WorldAnchor.Absolute(ToCenter);
            HasDistance = true;
        }

        float GetWidth()
        {
            return Vector3.Distance(ArrayBox[2], ArrayBox[3]);
        }

        float GetDepth()
        {
            return Vector3.Distance(ArrayBox[2], ArrayBox[6]);
        }

        float GetHeight()
        {
            return Vector3.Distance(ArrayBox[2], ArrayBox[1]);
        }

        // The box's twelve edges with the width, depth and height written on three of them, and the line between the last two
        // picked pieces with its length.
        public void Draw(CustomSpriteBatch Batch, EditorRing Ring)
        {
            if (!Shown || !HasBox)
            {
                return;
            }

            Color Ink = Color.Orange;
            for (int C = 0; C < 4; C++)
            {
                Ring.DrawSegment(Batch, ArrayBox[C], ArrayBox[(C + 1) % 4], Ink);
                Ring.DrawSegment(Batch, ArrayBox[C + 4], ArrayBox[(C + 1) % 4 + 4], Ink);
                Ring.DrawSegment(Batch, ArrayBox[C], ArrayBox[C + 4], Ink);
            }
            Ring.DrawLabel(Batch, (ArrayBox[2] + ArrayBox[3]) * .5f, GetMeters(GetWidth()) + " m", Ink);
            Ring.DrawLabel(Batch, (ArrayBox[2] + ArrayBox[6]) * .5f, GetMeters(GetDepth()) + " m", Ink);
            Ring.DrawLabel(Batch, (ArrayBox[2] + ArrayBox[1]) * .5f, GetMeters(GetHeight()) + " m", Ink);
            if (HasDistance)
            {
                Ring.DrawSegment(Batch, FromCenter, ToCenter, Color.Cyan);
                Ring.DrawLabel(Batch, (FromCenter + ToCenter) * .5f, GetMeters(Vector3.Distance(FromCenter, ToCenter)) + " m", Color.Cyan);
            }
        }
    }
}
