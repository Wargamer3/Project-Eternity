using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// A track of the whole scene, with the answers it is shown through: the entries of every box the path goes through, on their route frames.
    /// </summary>
    public sealed class SceneRouteTrack : SceneWorkbenchTrack
    {
        private readonly SceneShownPath ShownPath;
        private readonly SceneRouteEntries RouteEntries;
        private readonly int ListIndex;

        private SceneRouteTrack(SceneShownPath ShownPath, SceneRouteEntries RouteEntries, SceneWorkbenchTrack GatheredTrack)
            : base(GatheredTrack)
        {
            this.ShownPath = ShownPath;
            this.RouteEntries = RouteEntries;
            ListIndex = RouteEntries.GetListIndex(ListSceneEntry);
        }

        /// <summary>
        /// Links the tracks of what the path plays to the boxes that hold it. Those of what sets the stage stay as they are.
        /// </summary>
        public static List<SceneWorkbenchTrack> LinkTracks(SceneShownPath ShownPath, SceneRouteEntries RouteEntries, List<SceneWorkbenchTrack> ListGatheredTrack)
        {
            List<SceneWorkbenchTrack> ListRouteTrack = new List<SceneWorkbenchTrack>();
            foreach (SceneWorkbenchTrack GatheredTrack in ListGatheredTrack)
            {
                if (GatheredTrack.IsGroupHeading || RouteEntries.GetListIndex(GatheredTrack.ListSceneEntry) < 0)
                {
                    ListRouteTrack.Add(GatheredTrack);
                }
                else
                {
                    ListRouteTrack.Add(new SceneRouteTrack(ShownPath, RouteEntries, GatheredTrack));
                }
            }

            return ListRouteTrack;
        }

        public override int GetFrame(object Entry)
        {
            return ShownPath.Route.GetRouteFrame(RouteEntries.GetTimeline(ListIndex, Entry), base.GetFrame(Entry));
        }

        /// <summary>
        /// A clip still playing when the player answers goes on through the answer.
        /// </summary>
        public override int GetDuration(object Entry)
        {
            int Duration = base.GetDuration(Entry);
            if (!HasEndFrame)
            {
                return Duration;
            }

            return ShownPath.GetRouteLength(RouteEntries.GetTimeline(ListIndex, Entry), base.GetFrame(Entry), Duration);
        }

        /// <summary>
        /// The timeline of the box that holds an entry.
        /// </summary>
        public CinematicScene GetTimeline(object Entry)
        {
            return RouteEntries.GetTimeline(ListIndex, Entry);
        }

        public override int GetTimelineLength(object Entry, int ShownLength)
        {
            return GetTimeline(Entry).FrameCount;
        }

        public override List<int> GetBoxCounts()
        {
            return RouteEntries.GetCounts(ListIndex, ListEntry);
        }

        /// <summary>
        /// Moves an entry to a frame of the route. It goes to the box that plays there, among those of the same answer when that one plays over the scene.
        /// </summary>
        public override void MoveTo(object Entry, int RouteFrame)
        {
            int KeptFrame = ShownPath.KeepWithTimeline(GetTimeline(Entry), RouteFrame);
            SceneRoutePart NextPart = ShownPath.GetPartBeside(GetTimeline(Entry), KeptFrame);
            CinematicScene NextTimeline = NextPart.Timeline;
            int NextFrame = NextPart.GetTimelineFrame(KeptFrame);
            SceneDialogue Dialogue = Entry as SceneDialogue;
            bool HasAnswers = Entry is SceneButtonPrompt || (Dialogue != null && Dialogue.ListAnswer.Count > 0);
            int AddedFrames = KeptFrame - GetFrame(Entry);
            if (HasAnswers && AddedFrames > 0)
            {
                // What follows a question moves with it: it can't go into its own answers.
                CinematicScene AskingTimeline = GetTimeline(Entry);
                NextFrame = ShownPath.GetHolderFrame(AskingTimeline, base.GetFrame(Entry)) + AddedFrames;
                NextTimeline = SceneShownPath.GetBoxOnFrame(ShownPath.GetHolder(AskingTimeline), ref NextFrame).Timeline;
            }

            RouteEntries.MoveTo(ListIndex, Entry, NextTimeline);
            base.MoveTo(Entry, NextFrame);
        }

        public override object AddEntry(int RouteFrame)
        {
            SceneRoutePart FramePart = ShownPath.GetEditedPart(ShownPath.Route, RouteFrame);
            object Entry = CreateEntry(FramePart.GetTimelineFrame(RouteFrame));
            RouteEntries.Add(ListIndex, Entry, FramePart.Timeline);
            ListEntry.Add(Entry);
            return Entry;
        }

        public override void DeleteEntries(HashSet<object> SetDeletedEntry)
        {
            RouteEntries.Delete(ListIndex, SetDeletedEntry);
            DeleteEntries(ListEntry, SetDeletedEntry);
        }
    }
}
