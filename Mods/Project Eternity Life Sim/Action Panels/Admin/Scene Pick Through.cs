using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The pieces under one point of the Scene view, front to back, so clicking there again steps to what the first one hides. The list
    // belongs to the view it was picked in; once the camera, the floor, the edits or the world change, it is picked again.
    internal sealed class ScenePickThrough
    {
        // The hits listed for the player, front to back.
        internal List<ChunkSurfaceHit> ListHits;
        // Filled by a new pick, then swapped with ListHits.
        internal List<ChunkSurfaceHit> ListPicked;
        // A click close to the last one picks at the same point again.
        bool RepeatPick;
        // What the list was picked in.
        internal Point SamplePoint;
        Rectangle SamplePane;
        Matrix SampleView;
        int SampleRevision;
        int SampleFloor;
        bool SampleCutFloors;
        internal bool Sampled;
        WorldSlot SampleWorld;
        MapInfo SampleAnchor;

        internal ScenePickThrough()
        {
            ListHits = new List<ChunkSurfaceHit>();
            ListPicked = new List<ChunkSurfaceHit>();
        }

        internal static PlacedPiece GetPiece(ChunkSurfaceHit Surface)
        {
            if (Surface.Furniture != null)
            {
                return Surface.Furniture;
            }
            return Surface.Building;
        }

        internal bool IsCurrent(Rectangle Pane, Matrix View, int Revision, int Floor, bool CutFloors)
        {
            return !Sampled || (SampleRevision == Revision && SamplePane == Pane && SampleView == View && SampleFloor == Floor && SampleCutFloors == CutFloors
                && SampleWorld == WorldStream.Slot && SampleAnchor == WorldAnchor.View);
        }

        internal void Clear()
        {
            ListHits.Clear();
            Sampled = false;
            SampleWorld = null;
            SampleAnchor = null;
        }

        // Returns the point to pick at, which is the last one when the click is within 4 pixels of it, and empties ListPicked for the pick.
        internal Point StartPick(Point ScreenPoint)
        {
            Point Difference = ScreenPoint - SamplePoint;
            RepeatPick = ListHits.Count > 0 && Math.Abs(Difference.X) <= 4 && Math.Abs(Difference.Y) <= 4;
            ListPicked.Clear();
            if (RepeatPick)
            {
                return SamplePoint;
            }

            return ScreenPoint;
        }

        // Keeps the new pick in place of the listed one and returns the hit to select: the chosen row when the pieces are the same, the
        // one behind the previous selection for a repeated click, the front one for a new point, or -1.
        internal int KeepPick(Point PickPoint, int Row, int PreviousIndex, Rectangle Pane, Matrix View, int Revision, int Floor, bool CutFloors)
        {
            bool SameHits = RepeatPick && ListHits.Count == ListPicked.Count;
            for (int H = 0; SameHits && H < ListPicked.Count; H++)
            {
                SameHits = GetPiece(ListHits[H]) == GetPiece(ListPicked[H]);
            }

            int Selected = -1;
            if (SameHits && Row >= 0 && Row < ListPicked.Count)
            {
                Selected = Row;
            }
            else if (Row < 0 && ListPicked.Count > 0)
            {
                Selected = 0;
                if (SameHits)
                {
                    Selected = (PreviousIndex + 1) % ListPicked.Count;
                }
            }

            List<ChunkSurfaceHit> ListPreviousHits = ListHits;
            ListHits = ListPicked;
            ListPicked = ListPreviousHits;
            ListPicked.Clear();
            SamplePoint = PickPoint;
            SamplePane = Pane;
            SampleView = View;
            SampleRevision = Revision;
            SampleFloor = Floor;
            SampleCutFloors = CutFloors;
            Sampled = true;
            SampleWorld = WorldStream.Slot;
            SampleAnchor = WorldAnchor.View;
            return Selected;
        }
    }
}
