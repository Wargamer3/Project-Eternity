using System;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The copied timeline entries or box, alone in a scene; every open workbench can paste them.
    /// </summary>
    public static class SceneClipboard
    {
        private static byte[] ArrayCopiedSnapshot;
        private static readonly HashSet<string> SetCopiedEventType = new HashSet<string>();

        public static bool IsEmpty()
        {
            return ArrayCopiedSnapshot == null;
        }

        public static bool HoldsBox()
        {
            return SetCopiedEventType.Contains(SceneBox.EventType);
        }

        public static void CopyBox(SceneBox CopiedBox)
        {
            CinematicScene CopiedScene = new CinematicScene();
            CopiedScene.ListBox.Add(CopiedBox);
            SetCopiedEventType.Clear();
            SetCopiedEventType.Add(SceneBox.EventType);
            ArrayCopiedSnapshot = SceneSnapshot.Write(CopiedScene);
        }

        /// <summary>
        /// Copies the selected entries of the open tab, or of the whole scene as its path shows them.
        /// </summary>
        public static void CopySelection(SceneEditedPlace Place, SceneTimelineSelection Selection, Dictionary<string, SceneEvent> DicSceneEventByType)
        {
            CinematicScene CopiedScene = new CinematicScene();
            SetCopiedEventType.Clear();
            if (Place.OpenClip != null)
            {
                CopyEntries(CopiedScene, Place.GetClipScene(Place.OpenClip), Selection);
            }
            else
            {
                foreach (SceneShownPart ShownPart in SceneShownPath.GetParts(Place.ShownPath.Route))
                {
                    CopyRouteEntries(CopiedScene, ShownPart, Selection, DicSceneEventByType);
                }

                CopyEntries(CopiedScene, Place.Scene, Selection);
            }

            ArrayCopiedSnapshot = SceneSnapshot.Write(CopiedScene);
        }

        public static SceneBox ReadBox(Dictionary<string, SceneEvent> DicSceneEventByType)
        {
            return SceneSnapshot.Read(ArrayCopiedSnapshot, DicSceneEventByType).ListBox[0];
        }

        /// <summary>
        /// New entries like the copied ones, on the frames they were copied from.
        /// </summary>
        public static List<SceneEvent> ReadEntries(Dictionary<string, SceneEvent> DicSceneEventByType)
        {
            List<SceneEvent> ListPastedEntry = new List<SceneEvent>();
            // The settings saved beside the entries are read with them, only the entries themselves are pasted.
            foreach (SceneEvent CopiedEvent in SceneSnapshot.Read(ArrayCopiedSnapshot, DicSceneEventByType).GetSceneEvents())
            {
                if (SetCopiedEventType.Contains(CopiedEvent.SceneEventType))
                {
                    ListPastedEntry.Add(CopiedEvent);
                }
            }

            return ListPastedEntry;
        }

        /// <summary>
        /// Why the entries can't be pasted where the scene is edited; empty when they can.
        /// </summary>
        public static string GetRefusal(SceneEditedPlace Place, List<SceneEvent> ListPastedEntry)
        {
            foreach (string CopiedEventType in SetCopiedEventType)
            {
                if (Place.OpenPage != null && !SceneDialogueMotion.CanHold(CopiedEventType))
                {
                    return "A page timeline can't hold this kind of entry.";
                }

                if (Place.OpenClip != null && !SceneDialogueAnswer.CanHold(CopiedEventType))
                {
                    return "A box can't hold this kind of entry. Paste it on All tracks.";
                }
            }

            int TimelineLength = Place.ShownPath.Route.FrameCount;
            if (Place.OpenClip != null)
            {
                TimelineLength = Place.GetClipScene(Place.OpenClip).FrameCount;
            }

            int CoveredLength = GetLastFrame(ListPastedEntry) - GetFirstFrame(ListPastedEntry);
            if (CoveredLength >= TimelineLength)
            {
                return "The copied entries cover " + (CoveredLength + 1) + " frames, more than this timeline has.";
            }

            return string.Empty;
        }

        /// <summary>
        /// Adds the entries from the shown frame on. Those copied from one object or camera go to the one whose track is given.
        /// </summary>
        public static void Paste(SceneEditedPlace Place, List<SceneEvent> ListPastedEntry, SceneWorkbenchTrack TargetTrack)
        {
            int FirstFrame = GetFirstFrame(ListPastedEntry);
            int LastFrame = GetLastFrame(ListPastedEntry);
            GiveToTrack(Place, ListPastedEntry, TargetTrack);
            if (Place.OpenClip != null)
            {
                PasteInTimeline(Place, ListPastedEntry, FirstFrame);
            }
            else
            {
                PasteInBoxes(Place, ListPastedEntry, FirstFrame, LastFrame);
            }
        }

        private static int GetFirstFrame(List<SceneEvent> ListEntry)
        {
            int FirstFrame = int.MaxValue;
            foreach (SceneEvent Entry in ListEntry)
            {
                FirstFrame = Math.Min(FirstFrame, Entry.Frame);
            }

            return FirstFrame;
        }

        private static int GetLastFrame(List<SceneEvent> ListEntry)
        {
            int LastFrame = 0;
            foreach (SceneEvent Entry in ListEntry)
            {
                LastFrame = Math.Max(LastFrame, Entry.Frame);
            }

            return LastFrame;
        }

        /// <summary>
        /// Copies the selected entries a timeline holds.
        /// </summary>
        private static void CopyEntries(CinematicScene CopiedScene, CinematicScene CopiedTimeline, SceneTimelineSelection Selection)
        {
            foreach (SceneEvent SceneEntry in CopiedTimeline.GetSceneEvents())
            {
                if (Selection.Contains(SceneEntry))
                {
                    SceneEntry.AddToScene(CopiedScene);
                    SetCopiedEventType.Add(SceneEntry.SceneEventType);
                }
            }
        }

        /// <summary>
        /// Copies the selected entries of one part of the path on the frames it shows them, so they keep their distance from those of the other parts.
        /// </summary>
        private static void CopyRouteEntries(CinematicScene CopiedScene, SceneShownPart ShownPart, SceneTimelineSelection Selection, Dictionary<string, SceneEvent> DicSceneEventByType)
        {
            SceneRoutePart RoutePart = ShownPart.Part;
            int EndFrame = RoutePart.GetTimelineFrame(ShownPart.EndFrame);
            CinematicScene PartScene = new CinematicScene();
            foreach (SceneEvent SceneEntry in RoutePart.Timeline.GetSceneEvents())
            {
                if (Selection.Contains(SceneEntry) && SceneEntry.Frame >= RoutePart.TimelineFrame && SceneEntry.Frame < EndFrame)
                {
                    SceneEntry.AddToScene(PartScene);
                    SetCopiedEventType.Add(SceneEntry.SceneEventType);
                }
            }

            CinematicScene MovedScene = SceneSnapshot.Read(SceneSnapshot.Write(PartScene), DicSceneEventByType);
            foreach (SceneEvent MovedEntry in MovedScene.GetSceneEvents())
            {
                if (SetCopiedEventType.Contains(MovedEntry.SceneEventType))
                {
                    SceneMovement.MoveEvent(MovedEntry, RoutePart.Frame - RoutePart.TimelineFrame);
                    MovedEntry.AddToScene(CopiedScene);
                }
            }
        }

        /// <summary>
        /// Gives the pasted entries to the object or camera whose track is selected.
        /// </summary>
        private static void GiveToTrack(SceneEditedPlace Place, List<SceneEvent> ListPastedEntry, SceneWorkbenchTrack TargetTrack)
        {
            if (TargetTrack == null || TargetTrack.GroupName == null)
            {
                return;
            }

            CinematicScene EditedScene = Place.GetEditedScene();
            foreach (SceneEvent PastedEntry in ListPastedEntry)
            {
                PastedEntry.AddToScene(EditedScene);
            }

            // Their names are known once a timeline of the scene holds them.
            List<SceneWorkbenchTrack> ListEditedTrack = Place.GetPageOrBoxTracks(EditedScene);
            SceneTimelineSelection PastedSelection = new SceneTimelineSelection();
            PastedSelection.SelectAll(ListEditedTrack, new HashSet<object>(ListPastedEntry), null);
            PastedSelection.GiveToObject(TargetTrack, ListEditedTrack);
            PastedSelection.Delete();
        }

        // On a page or a box, everything moves back together when its end is too close.
        private static void PasteInTimeline(SceneEditedPlace Place, List<SceneEvent> ListPastedEntry, int FirstFrame)
        {
            CinematicScene EditedScene = Place.GetEditedScene();
            foreach (SceneEvent PastedEntry in ListPastedEntry)
            {
                PastedEntry.AddToScene(EditedScene);
            }

            SceneTimelineSelection PastedSelection = new SceneTimelineSelection();
            PastedSelection.SelectAll(Place.GetPageOrBoxTracks(EditedScene), new HashSet<object>(ListPastedEntry), null);
            int MovedFrameCount = Math.Min(Place.GetEditedFrame() - FirstFrame, PastedSelection.GetLargestMove(EditedScene.FrameCount, Place.OpenPage != null));
            PastedSelection.Move(Math.Max(MovedFrameCount, -FirstFrame));
        }

        // On the whole scene, each entry goes to the box that plays on its frame. What sets the stage isn't in a box.
        private static void PasteInBoxes(SceneEditedPlace Place, List<SceneEvent> ListPastedEntry, int FirstFrame, int LastFrame)
        {
            int PastedStart = Math.Min(Place.CurrentFrame, Place.ShownPath.Route.FrameCount - 1 - (LastFrame - FirstFrame));
            foreach (SceneEvent PastedEntry in ListPastedEntry)
            {
                int RouteFrame = PastedStart + PastedEntry.Frame - FirstFrame;
                SceneRoutePart FramePart = Place.ShownPath.GetEditedPart(Place.ShownPath.Route, RouteFrame);
                if (SceneDialogueAnswer.CanHold(PastedEntry.SceneEventType))
                {
                    SceneMovement.MoveEvent(PastedEntry, FramePart.GetTimelineFrame(RouteFrame) - PastedEntry.Frame);
                    PastedEntry.AddToScene(FramePart.Timeline);
                }
                else
                {
                    PastedEntry.Frame = RouteFrame;
                    PastedEntry.AddToScene(Place.Scene);
                }
            }
        }
    }
}
