using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The lines, dots and labels a diagnostic overlay drew over the view, in absolute render coordinates: X and Z on the ground, Y up.
    sealed class OverlaySketch
    {
        readonly List<Vector3> ListSegmentStarts;
        readonly List<Vector3> ListSegmentEnds;
        readonly List<Color> ListSegmentColors;
        readonly List<Vector3> ListDots;
        readonly List<Color> ListDotColors;
        readonly List<Vector3> ListLabelPoints;
        readonly List<string> ListLabels;
        readonly List<Color> ListLabelColors;
        readonly Vector3[] ArrayCorners;

        public OverlaySketch()
        {
            ListSegmentStarts = new List<Vector3>();
            ListSegmentEnds = new List<Vector3>();
            ListSegmentColors = new List<Color>();
            ListDots = new List<Vector3>();
            ListDotColors = new List<Color>();
            ListLabelPoints = new List<Vector3>();
            ListLabels = new List<string>();
            ListLabelColors = new List<Color>();
            ArrayCorners = new Vector3[8];
        }

        public int DotCount
        {
            get
            {
                return ListDots.Count;
            }
        }

        public void Clear()
        {
            ListSegmentStarts.Clear();
            ListSegmentEnds.Clear();
            ListSegmentColors.Clear();
            ListDots.Clear();
            ListDotColors.Clear();
            ListLabelPoints.Clear();
            ListLabels.Clear();
            ListLabelColors.Clear();
        }

        public void AddSegment(Vector3 From, Vector3 To, Color Tint)
        {
            ListSegmentStarts.Add(From);
            ListSegmentEnds.Add(To);
            ListSegmentColors.Add(Tint);
        }

        public void AddDot(Vector3 Point, Color Tint)
        {
            ListDots.Add(Point);
            ListDotColors.Add(Tint);
        }

        public void AddLabel(Vector3 Point, string Text, Color Tint)
        {
            ListLabelPoints.Add(Point);
            ListLabels.Add(Text);
            ListLabelColors.Add(Tint);
        }

        // The twelve edges of a box of the sim: its position is the footprint centre at its base, width along X, length along Y, turned by
        // its angle about the height. RenderOrigin is where the box's frame starts in render coordinates.
        public void AddBox(BoxVolume Box, Vector3 RenderOrigin, Color Tint)
        {
            float Cos = MathF.Cos(Box.Angle);
            float Sin = MathF.Sin(Box.Angle);
            float HalfWidth = Box.Width * .5f;
            float HalfLength = Box.Length * .5f;
            for (int C = 0; C < 4; C++)
            {
                float AlongX = HalfWidth;
                if (C == 1 || C == 2)
                {
                    AlongX = -HalfWidth;
                }
                float AlongY = HalfLength;
                if (C >= 2)
                {
                    AlongY = -HalfLength;
                }
                float X = Box.Position.X + AlongX * Cos - AlongY * Sin;
                float Y = Box.Position.Y + AlongX * Sin + AlongY * Cos;
                ArrayCorners[C] = RenderOrigin + new Vector3(X, Box.Position.Z, Y);
                ArrayCorners[C + 4] = RenderOrigin + new Vector3(X, Box.Position.Z + Box.Height, Y);
            }
            for (int C = 0; C < 4; C++)
            {
                AddSegment(ArrayCorners[C], ArrayCorners[(C + 1) % 4], Tint);
                AddSegment(ArrayCorners[C + 4], ArrayCorners[(C + 1) % 4 + 4], Tint);
                AddSegment(ArrayCorners[C], ArrayCorners[C + 4], Tint);
            }
        }

        public void Draw(CustomSpriteBatch Batch, EditorRing Ring)
        {
            for (int S = 0; S < ListSegmentStarts.Count; S++)
            {
                Ring.DrawSegment(Batch, ListSegmentStarts[S], ListSegmentEnds[S], ListSegmentColors[S]);
            }
            for (int D = 0; D < ListDots.Count; D++)
            {
                Ring.DrawDot(Batch, ListDots[D], 5, ListDotColors[D]);
            }
            for (int L = 0; L < ListLabels.Count; L++)
            {
                Ring.DrawLabel(Batch, ListLabelPoints[L], ListLabels[L], ListLabelColors[L]);
            }
        }
    }
}
