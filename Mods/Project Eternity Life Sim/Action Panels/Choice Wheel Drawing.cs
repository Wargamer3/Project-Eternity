using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Draws a wheel of choices (ChoiceWheel): a slice for each, the aimed one in gold and a little longer than the others, and the stick in the middle.
    public static class ChoiceWheelDrawing
    {
        private const float LargestRadius = 262f;
        private const float SmallestRadius = 170f;
        // The radius of the wheel as a share of the height of the pane.
        private const float HeightShare = .285f;
        private const float HubShare = .34f;
        private const float AimedLift = 14f;
        private const float SliceGap = 9f;
        private const float EdgeWidth = 2f;
        private const int ArcSteps = 16;
        private const int CircleSteps = 48;
        private const int StickSteps = 16;
        private const float StickRadius = 9f;
        private const float MarkSize = 6f;
        private const float MarkSpacing = 14f;
        private const float MarkHeight = 18f;
        private const int LongestLineCount = 3;
        // The room left beside the text in the smallest wheel and in the largest one.
        private const float SmallestTextMargin = 6f;
        private const float LargestTextMargin = 24f;

        private static readonly Color Background = new Color(18, 16, 14, 215);
        private static readonly Color AimedBackground = new Color(150, 112, 50, 240);
        private static readonly Color Edge = new Color(200, 160, 90, 255);
        private static readonly Color DimEdge = new Color(90, 80, 65, 200);
        private static readonly Color MarkColor = new Color(235, 200, 125, 255);
        private static readonly Color DimMarkColor = new Color(120, 110, 95, 255);
        private static readonly Color WaitShade = new Color(0, 0, 0, 150);
        private static readonly Color StickColor = new Color(255, 235, 190, 255);

        public static float GetRadius(int PaneWidth, int PaneHeight)
        {
            float WantedRadius = MathHelper.Clamp(PaneHeight * HeightShare, SmallestRadius, LargestRadius);
            return Math.Min(WantedRadius, Math.Min(PaneWidth, PaneHeight) / 2f - AimedLift);
        }

        public static void Draw(CustomSpriteBatch g, ChoiceWheel Wheel, List<ChoiceWheelSlice> ListSlice, Vector2 Center, float Radius)
        {
            PaneShapes Shapes = new PaneShapes();
            for (int S = 0; S < ListSlice.Count; S++)
            {
                AddSlice(Shapes, ListSlice, S, S == Wheel.GetAimedSlice(), Center, Radius);
            }

            AddHub(Shapes, Wheel.GetStick(), Center, Radius * HubShare - SliceGap);
            Shapes.Draw(g);
            for (int S = 0; S < ListSlice.Count; S++)
            {
                DrawText(g, ListSlice[S], GetTextCenter(ListSlice.Count, S, Center, Radius), GetTextWidth(ListSlice.Count, Radius));
            }
        }

        private static Vector2 GetPoint(Vector2 Center, float Angle, float Distance)
        {
            return Center + new Vector2(MathF.Sin(Angle), -MathF.Cos(Angle)) * Distance;
        }

        private static List<Vector2> GetCircle(Vector2 Center, float Radius, int StepCount)
        {
            List<Vector2> ListPoint = new List<Vector2>();
            for (int S = 0; S < StepCount; S++)
            {
                ListPoint.Add(GetPoint(Center, MathHelper.TwoPi * S / StepCount, Radius));
            }

            return ListPoint;
        }

        // The space between two slices is as wide near the middle as at the edge.
        private static List<Vector2> GetArc(Vector2 Center, float MiddleAngle, float HalfAngle, float Distance)
        {
            float ShownHalfAngle = HalfAngle - MathF.Asin(SliceGap / 2f / Distance);
            List<Vector2> ListPoint = new List<Vector2>();
            for (int S = 0; S <= ArcSteps; S++)
            {
                ListPoint.Add(GetPoint(Center, MiddleAngle + ShownHalfAngle * (2f * S / ArcSteps - 1f), Distance));
            }

            return ListPoint;
        }

        private static void AddSlice(PaneShapes Shapes, List<ChoiceWheelSlice> ListSlice, int Slice, bool IsAimed, Vector2 Center, float Radius)
        {
            ChoiceWheelSlice ShownSlice = ListSlice[Slice];
            float HalfAngle = MathHelper.Pi / ListSlice.Count;
            float MiddleAngle = HalfAngle * 2f * Slice;
            float InnerRadius = Radius * HubShare;
            float OuterRadius = Radius;
            Color FillColor = Background;
            Color LineColor = DimEdge;
            if (!ShownSlice.IsEmpty() && ShownSlice.IsUsable)
            {
                LineColor = Edge;
            }

            if (IsAimed)
            {
                OuterRadius += AimedLift;
                LineColor = Edge;
            }

            if (IsAimed && ShownSlice.IsUsable)
            {
                FillColor = AimedBackground;
            }

            List<Vector2> ListInnerPoint = GetArc(Center, MiddleAngle, HalfAngle, InnerRadius);
            List<Vector2> ListOuterPoint = GetArc(Center, MiddleAngle, HalfAngle, OuterRadius);
            Shapes.AddBand(ListInnerPoint, ListOuterPoint, FillColor);
            if (ShownSlice.WaitShare > 0f)
            {
                List<Vector2> ListWaitPoint = GetArc(Center, MiddleAngle, HalfAngle, MathHelper.Lerp(InnerRadius, OuterRadius, ShownSlice.WaitShare));
                Shapes.AddBand(ListInnerPoint, ListWaitPoint, WaitShade);
            }

            List<Vector2> ListEdgePoint = new List<Vector2>(ListInnerPoint);
            ListOuterPoint.Reverse();
            ListEdgePoint.AddRange(ListOuterPoint);
            Shapes.AddOutline(ListEdgePoint, EdgeWidth, LineColor);
            AddActionMarks(Shapes, ShownSlice, GetTextCenter(ListSlice.Count, Slice, Center, Radius), GetTextWidth(ListSlice.Count, Radius));
        }

        // The stick is where the player holds it: a mark at the edge of the middle once it is pushed all the way.
        private static void AddHub(PaneShapes Shapes, Vector2 Stick, Vector2 Center, float Radius)
        {
            List<Vector2> ListEdgePoint = GetCircle(Center, Radius, CircleSteps);
            Shapes.AddDisc(Center, ListEdgePoint, Background);
            Shapes.AddOutline(ListEdgePoint, EdgeWidth, Edge);
            Vector2 Pushed = Stick;
            if (Pushed.Length() > 1f)
            {
                Pushed.Normalize();
            }

            Vector2 StickCenter = Center + new Vector2(Pushed.X, -Pushed.Y) * (Radius - StickRadius * 2f);
            List<Vector2> ListStickPoint = GetCircle(StickCenter, StickRadius, StickSteps);
            Shapes.AddDisc(StickCenter, ListStickPoint, StickColor);
            Shapes.AddOutline(ListStickPoint, 1f, StickColor);
        }

        private static Vector2 GetTextCenter(int SliceCount, int Slice, Vector2 Center, float Radius)
        {
            return GetPoint(Center, MathHelper.TwoPi * Slice / SliceCount, Radius * (1f + HubShare) / 2f);
        }

        // What fits between the sides of a slice at the height of its text.
        private static int GetTextWidth(int SliceCount, float Radius)
        {
            float MiddleRadius = Radius * (1f + HubShare) / 2f;
            float SliceWidth = 2f * MiddleRadius * MathF.Sin(Math.Min(MathHelper.PiOver2, MathHelper.Pi / SliceCount));
            float TextMargin = MathHelper.Lerp(SmallestTextMargin, LargestTextMargin, MathHelper.Clamp((Radius - SmallestRadius) / (LargestRadius - SmallestRadius), 0f, 1f));
            return Convert.ToInt32(Math.Min(SliceWidth, Radius * (1f - HubShare)) - TextMargin);
        }

        private static List<string> GetLines(ChoiceWheelSlice ShownSlice, int TextWidth)
        {
            List<string> ListLine = new List<string>(TextHelper.FitToWidth(TextHelper.fntShadowFont, ShownSlice.Name, TextWidth));
            if (ListLine.Count > LongestLineCount)
            {
                ListLine.RemoveRange(LongestLineCount, ListLine.Count - LongestLineCount);
            }

            return ListLine;
        }

        // The name in the middle, with the marks of its cost or its note under it.
        private static float GetTextTop(ChoiceWheelSlice ShownSlice, int LineCount, Vector2 TextCenter)
        {
            float Height = LineCount * TextHelper.fntShadowFont.LineSpacing;
            if (ShownSlice.ActionCount > 0)
            {
                Height += MarkHeight;
            }

            if (ShownSlice.Note.Length > 0)
            {
                Height += TextHelper.fntShadowFont.LineSpacing;
            }

            return TextCenter.Y - Height / 2f;
        }

        private static void AddActionMarks(PaneShapes Shapes, ChoiceWheelSlice ShownSlice, Vector2 TextCenter, int TextWidth)
        {
            if (ShownSlice.IsEmpty() || ShownSlice.ActionCount == 0)
            {
                return;
            }

            Color ShownColor = MarkColor;
            if (!ShownSlice.IsUsable)
            {
                ShownColor = DimMarkColor;
            }

            int LineCount = GetLines(ShownSlice, TextWidth).Count;
            float Y = GetTextTop(ShownSlice, LineCount, TextCenter) + LineCount * TextHelper.fntShadowFont.LineSpacing + MarkHeight / 2f;
            float Left = TextCenter.X - (ShownSlice.ActionCount - 1) * MarkSpacing / 2f;
            for (int A = 0; A < ShownSlice.ActionCount; A++)
            {
                Vector2 MarkCenter = new Vector2(Left + A * MarkSpacing, Y);
                List<Vector2> ListCorner = GetCircle(MarkCenter, MarkSize, 4);
                Shapes.AddDisc(MarkCenter, ListCorner, ShownColor);
            }
        }

        private static void DrawText(CustomSpriteBatch g, ChoiceWheelSlice ShownSlice, Vector2 TextCenter, int TextWidth)
        {
            if (ShownSlice.IsEmpty())
            {
                return;
            }

            Color NameColor = Color.White;
            if (!ShownSlice.IsUsable)
            {
                NameColor = Color.Gray;
            }

            List<string> ListLine = GetLines(ShownSlice, TextWidth);
            float Y = GetTextTop(ShownSlice, ListLine.Count, TextCenter);
            foreach (string NameLine in ListLine)
            {
                TextHelper.DrawTextMiddleAligned(g, NameLine, new Vector2(TextCenter.X, Y), NameColor);
                Y += TextHelper.fntShadowFont.LineSpacing;
            }

            if (ShownSlice.Note.Length > 0)
            {
                TextHelper.DrawTextMiddleAligned(g, ShownSlice.Note, new Vector2(TextCenter.X, Y), MarkColor);
            }
        }
    }
}
