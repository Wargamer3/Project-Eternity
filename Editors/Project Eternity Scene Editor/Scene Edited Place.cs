using System;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// What the workbench edits: the scene, what its open tab shows of it, and the frame the playhead is on.
    /// </summary>
    public sealed class SceneEditedPlace
    {
        public CinematicScene Scene;
        // The answers of the player the scene is shown through. The current frame is counted along them.
        public readonly SceneShownPath ShownPath;
        // What the shown tab was opened for: a dialogue page, a box or a clip. Null on the tabs that are always there.
        public object OpenClip { get; private set; }
        // The same when it is a page or a box; null otherwise.
        public SceneDialoguePage OpenPage { get; private set; }
        public SceneBox OpenBox { get; private set; }
        public int CurrentFrame;
        public int PageFrame;

        public SceneEditedPlace(CinematicScene Scene)
        {
            this.Scene = Scene;
            ShownPath = new SceneShownPath(Scene);
        }

        /// <summary>
        /// Goes to the tab opened for a page, a box or a clip, or with null to one that is always there.
        /// </summary>
        public void Open(object Clip)
        {
            OpenClip = Clip;
            OpenPage = Clip as SceneDialoguePage;
            OpenBox = Clip as SceneBox;
        }

        /// <summary>
        /// The tracks of everything the scene plays, with the answers it is shown through.
        /// </summary>
        public List<SceneWorkbenchTrack> GetSceneTracks()
        {
            return SceneTracks.GetSceneTracks(Scene, ShownPath);
        }

        /// <summary>
        /// The timeline of a page or of a box, or the one a clip belongs to; null for a clip that is gone.
        /// </summary>
        public CinematicScene GetClipScene(object Clip)
        {
            if (Clip is SceneBox)
            {
                return ((SceneBox)Clip).Timeline;
            }

            if (Clip is SceneDialoguePage)
            {
                return ((SceneDialoguePage)Clip).Motion;
            }

            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                if (SceneTimeline.ListAnimation.Contains(Clip as SceneAnimation) || SceneTimeline.ListModelClip.Contains(Clip as SceneModelClip))
                {
                    return SceneTimeline;
                }
            }

            return null;
        }

        /// <summary>
        /// The timeline that takes what is added or moved: that of the shown tab, or of the box the playhead is on along the path.
        /// </summary>
        public CinematicScene GetEditedScene()
        {
            if (OpenClip != null)
            {
                return GetClipScene(OpenClip);
            }

            return ShownPath.GetEditedPart(ShownPath.Route, CurrentFrame).Timeline;
        }

        // The frame of that timeline the playhead is on.
        public int GetEditedFrame()
        {
            if (OpenPage != null)
            {
                return PageFrame;
            }

            return ShownPath.GetNearestFrame(GetEditedScene(), CurrentFrame);
        }

        public List<SceneWorkbenchTrack> GetEditedTracks()
        {
            if (OpenPage != null)
            {
                return SceneTracks.GetPageTracks(Scene, OpenPage.Motion);
            }

            if (OpenBox != null)
            {
                List<SceneWorkbenchTrack> ListBoxTrack = SceneTracks.GetTimelineTracks(Scene, OpenBox.Timeline, false);
                new SceneLastKeys(ShownPath, OpenBox.Timeline).GiveTo(ListBoxTrack);
                return ListBoxTrack;
            }

            if (OpenClip != null)
            {
                return GetClipTracks(OpenClip);
            }

            return GetSceneTracks();
        }

        /// <summary>
        /// The tracks of what the scene plays under the open box, on the frames of that box; none unless it belongs to an answer that plays while the scene goes on.
        /// </summary>
        public List<SceneUnderTrack> GetTracksUnder()
        {
            if (OpenBox == null || SceneShownPath.GetLayer(ShownPath.Route, ShownPath.GetAnswer(OpenBox.Timeline)) == null)
            {
                return new List<SceneUnderTrack>();
            }

            int StartFrame = ShownPath.Route.GetRouteFrame(OpenBox.Timeline, 0);
            if (StartFrame < 0)
            {
                // The scene ends before the box.
                return new List<SceneUnderTrack>();
            }

            return SceneUnderTrack.CreateTracks(ShownPath, GetSceneTracks(), StartFrame, OpenBox.Timeline.FrameCount);
        }

        /// <summary>
        /// The track that holds a clip, on the timeline the clip belongs to.
        /// </summary>
        public List<SceneWorkbenchTrack> GetClipTracks(object Clip)
        {
            List<SceneWorkbenchTrack> ListClipTrack = new List<SceneWorkbenchTrack>();
            CinematicScene ClipScene = GetClipScene(Clip);
            if (ClipScene != null)
            {
                foreach (SceneWorkbenchTrack ClipTrack in SceneTracks.GetTimelineTracks(Scene, ClipScene, false))
                {
                    if (ClipTrack.ListEntry.Contains(Clip))
                    {
                        ListClipTrack.Add(ClipTrack);
                    }
                }
            }

            return ListClipTrack;
        }

        // The tracks of one page or box, on its own frames.
        public List<SceneWorkbenchTrack> GetPageOrBoxTracks(CinematicScene EditedScene)
        {
            if (OpenPage != null)
            {
                return SceneTracks.GetPageTracks(Scene, EditedScene);
            }

            return SceneTracks.GetTimelineTracks(Scene, EditedScene, false);
        }

        /// <summary>
        /// The box that holds an entry of the whole scene; null for an entry of another timeline, or for one that sets the stage.
        /// </summary>
        public SceneBox GetHoldingBox(SceneWorkbenchTrack EntryTrack, object Entry)
        {
            SceneRouteTrack RouteTrack = EntryTrack as SceneRouteTrack;
            if (RouteTrack == null)
            {
                return null;
            }

            return ShownPath.GetBox(RouteTrack.GetTimeline(Entry));
        }

        /// <summary>
        /// Keeps the playhead on the same frame of the same box once the path has changed. When it no longer goes through it, the playhead goes back to the last box it still goes through.
        /// </summary>
        public void KeepPlayhead(CinematicScene PreviousRoute)
        {
            SceneRoutePart FramePart = ShownPath.GetEditedPart(PreviousRoute, CurrentFrame);
            bool PlaysOver = PreviousRoute.GetRoutePart(CurrentFrame).Timeline != FramePart.Timeline;
            bool LeavesRoute = PlaysOver && ShownPath.Route.GetRouteFrame(FramePart.Timeline, 0) < 0;
            if (ShownPath.GetBox(FramePart.Timeline) == null || LeavesRoute)
            {
                // The box was cut, joined or deleted, or it played over the scene, which stays on the same frame without it.
                CurrentFrame = Math.Clamp(CurrentFrame, 0, ShownPath.Route.FrameCount - 1);
                return;
            }

            List<SceneRoutePart> ListPart = PreviousRoute.GetRouteParts();
            int PartIndex = ListPart.IndexOf(FramePart);
            int TimelineFrame = Math.Min(FramePart.GetTimelineFrame(CurrentFrame), FramePart.Timeline.FrameCount - 1);
            int PreviousFrame = CurrentFrame;
            CurrentFrame = ShownPath.Route.GetRouteFrame(FramePart.Timeline, TimelineFrame);
            if (PlaysOver && CurrentFrame < 0)
            {
                CurrentFrame = Math.Min(PreviousFrame, ShownPath.Route.FrameCount - 1);
            }

            while (CurrentFrame < 0 && PartIndex > 0)
            {
                PartIndex--;
                TimelineFrame = ListPart[PartIndex].GetTimelineFrame(ListPart[PartIndex + 1].Frame - 1);
                CurrentFrame = ShownPath.Route.GetRouteFrame(ListPart[PartIndex].Timeline, TimelineFrame);
            }

            CurrentFrame = Math.Max(0, CurrentFrame);
        }
    }
}
