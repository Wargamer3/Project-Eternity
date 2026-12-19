using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A ruler laid by clicking points of the world, snapped to the corners, edges and centers of the piece under the cursor. Each
    // segment shows its length, and the dialog gives the last segment across and up, its slope and the length of the whole path.
    sealed class MeasureRuler
    {
        public bool Active;
        // The clicked points in world render coordinates, X and Z on the ground and Y up.
        public readonly List<Vector3> ListPoints;
        public readonly List<string> ListLines;
        bool HasHover;
        Vector3 Hover;
        string HoverKind;

        public MeasureRuler()
        {
            ListPoints = new List<Vector3>();
            ListLines = new List<string>();
            HoverKind = string.Empty;
        }

        static string GetMeters(float Units)
        {
            return (Units / PracticeMath.UnitsPerMeter).ToString("0.00") + " m";
        }

        public string Toggle()
        {
            Active = !Active;
            HasHover = false;
            if (Active)
            {
                return "Click points to measure between them. Pieces snap to corners, edges and centers. Escape closes the ruler.";
            }
            return "Ruler closed.";
        }

        public void Clear()
        {
            ListPoints.Clear();
            Refresh();
        }

        public void RemoveLast()
        {
            if (ListPoints.Count > 0)
            {
                ListPoints.RemoveAt(ListPoints.Count - 1);
            }
            Refresh();
        }

        // Follows the cursor with the point a click would add.
        public void SetHover(ChunkSurfaceHit Hit, bool HasHit)
        {
            HasHover = HasHit;
            if (!HasHit)
            {
                return;
            }
            SceneSnapPoints Snap = new SceneSnapPoints(Hit);
            Hover = Snap.Point;
            HoverKind = string.Empty;
            if (Snap.Kind != SceneSnapPoints.Kinds.Surface)
            {
                HoverKind = Snap.Kind.ToString();
            }
        }

        public string AddPoint()
        {
            if (!HasHover)
            {
                return "Nothing under the cursor to measure from.";
            }
            ListPoints.Add(Hover);
            Refresh();
            if (ListPoints.Count == 1)
            {
                return "First point placed. Click the next one.";
            }
            return ListLines[1] + ".";
        }

        void Refresh()
        {
            ListLines.Clear();
            if (ListPoints.Count < 2)
            {
                ListLines.Add(ListPoints.Count + " point placed");
                return;
            }
            float Total = 0f;
            for (int P = 1; P < ListPoints.Count; P++)
            {
                Total += Vector3.Distance(ListPoints[P - 1], ListPoints[P]);
            }
            Vector3 Last = ListPoints[ListPoints.Count - 1] - ListPoints[ListPoints.Count - 2];
            float Across = new Vector2(Last.X, Last.Z).Length();
            float Slope = MathHelper.ToDegrees(MathF.Atan2(Math.Abs(Last.Y), Math.Max(Across, .0001f)));
            ListLines.Add(ListPoints.Count + " points, path " + GetMeters(Total));
            ListLines.Add("Last segment " + GetMeters(Last.Length()));
            ListLines.Add(GetMeters(Across) + " across, " + GetMeters(Last.Y) + " up, slope " + Slope.ToString("0") + " deg");
        }

        // The path with each segment's length, the points, and the segment the next click would add.
        public void Draw(CustomSpriteBatch Batch, EditorRing Ring)
        {
            if (!Active && ListPoints.Count == 0)
            {
                return;
            }
            Color Ink = Color.Yellow;
            for (int P = 0; P < ListPoints.Count; P++)
            {
                Ring.Draw(Batch, ListPoints[P], 3f, Ink);
                if (P > 0)
                {
                    Ring.DrawSegment(Batch, ListPoints[P - 1], ListPoints[P], Ink);
                    Ring.DrawLabel(Batch, (ListPoints[P - 1] + ListPoints[P]) * .5f, GetMeters(Vector3.Distance(ListPoints[P - 1], ListPoints[P])), Ink);
                }
            }
            if (!Active || !HasHover)
            {
                return;
            }
            Ring.Draw(Batch, Hover, 4f, Color.White);
            if (HoverKind.Length > 0)
            {
                Ring.DrawLabel(Batch, Hover, HoverKind, Color.White);
            }
            if (ListPoints.Count > 0)
            {
                Vector3 From = ListPoints[ListPoints.Count - 1];
                Ring.DrawSegment(Batch, From, Hover, Color.LightYellow);
                Ring.DrawLabel(Batch, (From + Hover) * .5f, GetMeters(Vector3.Distance(From, Hover)), Color.LightYellow);
            }
        }
    }
}
