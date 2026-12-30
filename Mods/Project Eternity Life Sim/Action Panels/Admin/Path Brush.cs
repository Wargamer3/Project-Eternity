using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal class PathBrush
    {
        sealed class Draft
        {
            internal readonly List<RiverPoint> Points;
            internal readonly int Selected;
            internal readonly bool Curve;
            internal readonly float Level;

            internal Draft(List<RiverPoint> Points, int Selected, bool Curve, float Level)
            {
                this.Points = new List<RiverPoint>(Points);
                this.Selected = Selected;
                this.Curve = Curve;
                this.Level = Level;
            }
        }

        internal readonly List<RiverPoint> ListPoints;
        readonly List<Draft> ListHistory;
        int HistoryPosition;
        bool DragRecorded;
        internal bool HasDraft
        {
            get
            {
                return ListPoints.Count > 0 || ListHistory.Count > 0;
            }
        }
        internal bool Curved = true;
        internal float LevelOffset;
        internal int Selected = -1;
        internal bool Dragging;
        Point GrabPixel;

        protected PathBrush()
        {
            ListHistory = new List<Draft>();
            ListPoints = new List<RiverPoint>();
        }

        internal void ClearPoints()
        {
            ListPoints.Clear();
            ListHistory.Clear();
            HistoryPosition = 0;
            Dragging = false;
            Selected = -1;
        }

        protected void Remember()
        {
            ListHistory.RemoveRange(HistoryPosition, ListHistory.Count - HistoryPosition);
            ListHistory.Add(new Draft(ListPoints, Selected, Curved, LevelOffset));
            if (ListHistory.Count > 40)
            {
                ListHistory.RemoveAt(0);
            }
            HistoryPosition = ListHistory.Count;
        }

        internal string Step(bool Forward)
        {
            int Index = HistoryPosition - 1;
            if (Forward)
            {
                Index = HistoryPosition;
            }
            if (Index < 0 || Index >= ListHistory.Count)
            {
                return "No more path point edits in this direction. Esc closes the draft.";
            }
            Draft Restore = ListHistory[Index];
            ListHistory[Index] = new Draft(ListPoints, Selected, Curved, LevelOffset);
            ListPoints.Clear();
            ListPoints.AddRange(Restore.Points);
            Selected = Restore.Selected;
            Curved = Restore.Curve;
            LevelOffset = Restore.Level;
            Dragging = false;
            HistoryPosition = Index;
            if (Forward)
            {
                HistoryPosition++;
                return "Redid path point edit.";
            }
            return "Undid path point edit.";
        }

        internal void ToggleCurve()
        {
            if (Selected > 0)
            {
                Remember();
            }
            Curved = !Curved;
            if (Selected > 0)
            {
                RiverPoint Point = ListPoints[Selected];
                Point.Curved = Curved;
                ListPoints[Selected] = Point;
            }
        }

        internal void RemovePoint()
        {
            int Index = Selected;
            if (Index < 0)
            {
                Index = ListPoints.Count - 1;
            }
            if (Index >= 0)
            {
                Remember();
                ListPoints.RemoveAt(Index);
            }
            Selected = -1;
            Dragging = false;
        }

        // The reach whose middle handle is under the pointer, or -1. Reach is the index of the point that ends it.
        protected int NearestMiddleHandle(Point Pointer, Viewport Pane, Matrix Camera, Matrix Lens, float Radius)
        {
            if (ListPoints.Count < 2)
            {
                return -1;
            }
            RiverCourse Route = new RiverCourse(Guid.Empty, ListPoints, 0f, Radius);
            int Reach = -1;
            float Best = 64.001f;
            for (int P = 1; P < ListPoints.Count; P++)
            {
                Vector3 Pixel = WorldEditorUI.WorldPixel(Route.GetReachMiddle(P), Pane, Camera, Lens);
                float Distance = Vector2.DistanceSquared(new Vector2(Pixel.X, Pixel.Y), Pointer.ToVector2());
                if (Pixel.Z > 0f && Pixel.Z < 1f && Distance < Best)
                {
                    Reach = P;
                    Best = Distance;
                }
            }
            return Reach;
        }

        // Inserts a bend at the middle of the reach and starts dragging it.
        string GrabMiddle(int Reach, float Radius, Point Pointer)
        {
            RiverCourse Route = new RiverCourse(Guid.Empty, ListPoints, 0f, Radius);
            Vector3 Middle = Route.GetReachMiddle(Reach);
            Remember();
            ListPoints.Insert(Reach, new RiverPoint(Middle, ListPoints[Reach].Curved, GetGravelAt(Reach)));
            Selected = Reach;
            Curved = ListPoints[Reach].Curved;
            Dragging = true;
            DragRecorded = true;
            GrabPixel = Pointer;
            return "Drag the new bend. C changes the incoming segment.";
        }

        // Each point, gold when selected or under the pointer, the middle handle of each reach, and the direction a curve leaves each
        // curved bend in.
        protected void DrawHandles(CustomSpriteBatch Batch, Viewport Pane, Matrix Camera, Matrix Lens, float Radius, Point Pointer, bool ShowMiddles)
        {
            int Hovered = -1;
            int HoveredReach = -1;
            if (!Dragging)
            {
                Hovered = NearestHandle(Pointer, Pane, Camera, Lens);
                if (Hovered < 0 && ShowMiddles)
                {
                    HoveredReach = NearestMiddleHandle(Pointer, Pane, Camera, Lens, Radius);
                }
            }
            if (ListPoints.Count >= 2)
            {
                RiverCourse Route = new RiverCourse(Guid.Empty, ListPoints, 0f, Radius);
                for (int P = 1; P < ListPoints.Count; P++)
                {
                    if (ShowMiddles)
                    {
                        Color MiddleInk = new Color(200, 220, 230, 150);
                        if (P == HoveredReach)
                        {
                            MiddleInk = Color.Gold;
                        }
                        WorldEditorUI.WorldCircle(Batch, Pane, Camera, Lens, Route.GetReachMiddle(P), 2f, MiddleInk);
                    }
                    if (P + 1 < ListPoints.Count && (ListPoints[P].Curved || ListPoints[P + 1].Curved))
                    {
                        Vector3 Here = ListPoints[P].Position;
                        float Before = Vector2.Distance(new Vector2(Here.X, Here.Y), new Vector2(ListPoints[P - 1].Position.X, ListPoints[P - 1].Position.Y));
                        float After = Vector2.Distance(new Vector2(Here.X, Here.Y), new Vector2(ListPoints[P + 1].Position.X, ListPoints[P + 1].Position.Y));
                        Vector3 Arm = new Vector3(Route.Tangent(P) * (Math.Min(Before, After) / 3f), 0f);
                        WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, Here - Arm, Here + Arm, new Color(255, 214, 120, 170));
                    }
                }
            }
            for (int P = 0; P < ListPoints.Count; P++)
            {
                if (P == Selected || P == Hovered)
                {
                    WorldEditorUI.WorldCircle(Batch, Pane, Camera, Lens, ListPoints[P].Position, 5f, Color.Gold);
                }
            }
        }

        protected int NearestHandle(Point Pointer, Viewport Pane, Matrix Camera, Matrix Lens)
        {
            int Handle = -1;
            float Best = 100.001f;
            for (int P = 0; P < ListPoints.Count; P++)
            {
                Vector3 Pixel = WorldEditorUI.WorldPixel(ListPoints[P].Position, Pane, Camera, Lens);
                float Distance = Vector2.DistanceSquared(new Vector2(Pixel.X, Pixel.Y), Pointer.ToVector2());
                if (Pixel.Z > 0f && Pixel.Z < 1f && Distance < Best)
                {
                    Handle = P;
                    Best = Distance;
                }
            }
            return Handle;
        }

        internal string PlacePoint(Vector3 At, float Radius, bool Shift, Point Pointer, Viewport Pane, Matrix Camera, Matrix Lens, string Hint)
        {
            if (!Shift)
            {
                int Handle = NearestHandle(Pointer, Pane, Camera, Lens);
                if (Handle >= 0)
                {
                    Selected = Handle;
                    Curved = ListPoints[Handle].Curved;
                    Dragging = true;
                    DragRecorded = false;
                    GrabPixel = Pointer;
                    return "Drag the point. C changes the incoming segment.";
                }
                int Reach = NearestMiddleHandle(Pointer, Pane, Camera, Lens, Radius);
                if (Reach > 0)
                {
                    return GrabMiddle(Reach, Radius, Pointer);
                }
            }
            int Insert = ListPoints.Count;
            if (Shift && ListPoints.Count >= 2)
            {
                RiverCourse Route = new RiverCourse(Guid.Empty, ListPoints, 0f, Radius);
                Insert = Route.NearestReach(new Vector2(At.X, At.Y));
            }
            if ((Insert > 0 && Near(ListPoints[Insert - 1].Position, At)) || (Insert < ListPoints.Count && Near(ListPoints[Insert].Position, At)))
            {
                return "Place distinct points.";
            }
            Remember();
            ListPoints.Insert(Insert, new RiverPoint(At, Curved, GetGravelAt(Insert)));
            Selected = -1;
            return Hint;
        }

        // The gravel for a new point, from the points it goes between: a river keeps its banks as it grows.
        private Vector2 GetGravelAt(int Insert)
        {
            if (ListPoints.Count == 0)
            {
                return Vector2.Zero;
            }

            Vector2 Before = ListPoints[Math.Max(0, Insert - 1)].Gravel;
            Vector2 After = ListPoints[Math.Min(ListPoints.Count - 1, Insert)].Gravel;
            return (Before + After) * 0.5f;
        }

        protected static bool Near(Vector3 A, Vector3 B)
        {
            return Vector2.DistanceSquared(new Vector2(A.X, A.Y), new Vector2(B.X, B.Y)) < 1f;
        }

        internal void DragPoint(Vector3 At, Point Pointer)
        {
            if (Dragging && Vector2.DistanceSquared(Pointer.ToVector2(), GrabPixel.ToVector2()) > 9f)
            {
                if (!DragRecorded)
                {
                    Remember();
                    DragRecorded = true;
                }
                RiverPoint DraggedPoint = ListPoints[Selected];
                DraggedPoint.Position = At;
                ListPoints[Selected] = DraggedPoint;
            }
        }

    }
}
