using System.Collections.Generic;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Where the selected entries of a track stand among the others, to find them again in another state of the scene.
    /// </summary>
    public sealed class SceneTrackPlaces
    {
        public readonly SceneWorkbenchTrack Track;
        private readonly List<int> ListIndex;
        private readonly List<int> ListBoxCount;
        // How many other entries stand on each frame.
        private readonly Dictionary<int, int> DicOtherCountByFrame;

        public SceneTrackPlaces(SceneWorkbenchTrack Track, SceneTimelineSelection Selection)
        {
            this.Track = Track;
            ListIndex = new List<int>();
            ListBoxCount = Track.GetBoxCounts();
            DicOtherCountByFrame = new Dictionary<int, int>();
            for (int E = 0; E < Track.ListEntry.Count; E++)
            {
                if (Selection.Contains(Track.ListEntry[E]))
                {
                    ListIndex.Add(E);
                }
                else if (ListBoxCount.Count > 0)
                {
                    int EntryFrame = Track.GetFrame(Track.ListEntry[E]);
                    int OtherCount;
                    DicOtherCountByFrame.TryGetValue(EntryFrame, out OtherCount);
                    DicOtherCountByFrame[EntryFrame] = OtherCount + 1;
                }
            }
        }

        /// <summary>
        /// The same entries on the same track of the other state. Those that went to another box or came back from it are the ones on frames no other entry has;
        /// none are found when something else changed too.
        /// </summary>
        public List<object> FindEntries(SceneWorkbenchTrack RestoredTrack)
        {
            List<object> ListFoundEntry = new List<object>();
            List<int> ListRestoredCount = RestoredTrack.GetBoxCounts();
            bool SameBoxes = ListRestoredCount.Count == ListBoxCount.Count;
            for (int B = 0; B < ListBoxCount.Count && SameBoxes; B++)
            {
                SameBoxes = ListRestoredCount[B] == ListBoxCount[B];
            }

            if (SameBoxes)
            {
                foreach (int EntryIndex in ListIndex)
                {
                    if (EntryIndex < RestoredTrack.ListEntry.Count)
                    {
                        ListFoundEntry.Add(RestoredTrack.ListEntry[EntryIndex]);
                    }
                }

                return ListFoundEntry;
            }

            Dictionary<int, int> DicLeftCountByFrame = new Dictionary<int, int>(DicOtherCountByFrame);
            foreach (object RestoredEntry in RestoredTrack.ListEntry)
            {
                int EntryFrame = RestoredTrack.GetFrame(RestoredEntry);
                int LeftCount;
                if (DicLeftCountByFrame.TryGetValue(EntryFrame, out LeftCount) && LeftCount > 0)
                {
                    DicLeftCountByFrame[EntryFrame] = LeftCount - 1;
                }
                else
                {
                    ListFoundEntry.Add(RestoredEntry);
                }
            }

            if (ListFoundEntry.Count != ListIndex.Count)
            {
                ListFoundEntry.Clear();
            }

            return ListFoundEntry;
        }
    }
}
