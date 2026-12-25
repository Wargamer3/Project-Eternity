using System.Collections;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// What the shown path plays, gathered from its boxes as if a single timeline held it. Each entry stays in its own box.
    /// </summary>
    public sealed class SceneRouteEntries
    {
        private readonly List<CinematicScene> ListTimeline;
        private readonly List<IList> ListGatheredList;
        // The timeline of each entry, by the place of its list among those of the timeline. A list is only read once it is needed: captured scenes have hundreds of thousands of entries.
        private readonly Dictionary<int, Dictionary<object, CinematicScene>> DicTimelineByEntryByList;
        public readonly CinematicScene GatheredScene;

        public SceneRouteEntries(SceneShownPath ShownPath)
        {
            ListTimeline = new List<CinematicScene>();
            DicTimelineByEntryByList = new Dictionary<int, Dictionary<object, CinematicScene>>();
            GatheredScene = new CinematicScene();
            ListGatheredList = GetLists(GatheredScene);
            List<SceneRoutePart> ListPart = ShownPath.Route.GetRouteParts();
            Dictionary<CinematicScene, int> DicShownLengthByTimeline = new Dictionary<CinematicScene, int>();
            for (int P = 0; P < ListPart.Count; P++)
            {
                // A question inside a box comes back to it, and an answer that leaves the scene cuts it short.
                CinematicScene PartTimeline = ListPart[P].Timeline;
                DicShownLengthByTimeline[PartTimeline] = ListPart[P].GetTimelineFrame(ShownPath.GetPartEnd(P));
                if (!ListTimeline.Contains(PartTimeline))
                {
                    ListTimeline.Add(PartTimeline);
                }
            }

            foreach (CinematicScene Timeline in ListTimeline)
            {
                Gather(Timeline, DicShownLengthByTimeline[Timeline]);
            }
        }

        private void Gather(CinematicScene Timeline, int ShownLength)
        {
            List<IList> ListTimelineList = GetLists(Timeline);
            for (int L = 0; L < ListTimelineList.Count; L++)
            {
                foreach (SceneEvent Entry in ListTimelineList[L])
                {
                    if (Entry.Frame < ShownLength)
                    {
                        ListGatheredList[L].Add(Entry);
                    }
                }
            }
        }

        /// <summary>
        /// The lists of everything a box plays, always in the same order.
        /// </summary>
        private static List<IList> GetLists(CinematicScene Timeline)
        {
            List<IList> ListTimelineList = new List<IList>();
            ListTimelineList.Add(Timeline.ListCameraCut);
            ListTimelineList.Add(Timeline.ListDialogue);
            ListTimelineList.Add(Timeline.ListButtonPrompt);
            ListTimelineList.Add(Timeline.ListAudio);
            ListTimelineList.Add(Timeline.ListVideo);
            ListTimelineList.Add(Timeline.ListAnimation);
            ListTimelineList.Add(Timeline.ListOverlay);
            ListTimelineList.Add(Timeline.ListPosition);
            ListTimelineList.Add(Timeline.ListRotation);
            ListTimelineList.Add(Timeline.ListScale);
            ListTimelineList.Add(Timeline.ListOpacity);
            ListTimelineList.Add(Timeline.ListTexture);
            ListTimelineList.Add(Timeline.ListMouthKey);
            ListTimelineList.Add(Timeline.ListMaterialUv);
            ListTimelineList.Add(Timeline.ListModelClip);
            ListTimelineList.Add(Timeline.ListGesture);
            ListTimelineList.Add(Timeline.ListObjectFog);
            ListTimelineList.Add(Timeline.ListShadow);
            ListTimelineList.Add(Timeline.ListCameraPosition);
            ListTimelineList.Add(Timeline.ListCameraTarget);
            ListTimelineList.Add(Timeline.ListCameraLens);
            ListTimelineList.Add(Timeline.ListCameraRoll);
            ListTimelineList.Add(Timeline.ListCameraFollow);
            ListTimelineList.Add(Timeline.ListCameraFocus);
            ListTimelineList.Add(Timeline.ListLight);
            ListTimelineList.Add(Timeline.ListPointLight);
            ListTimelineList.Add(Timeline.ListFade);
            ListTimelineList.Add(Timeline.ListColorGrade);
            ListTimelineList.Add(Timeline.ListFilmLook);
            ListTimelineList.Add(Timeline.ListShake);
            ListTimelineList.Add(Timeline.ListLightingTransition);
            ListTimelineList.Add(Timeline.ListSignalWait);
            ListTimelineList.Add(Timeline.ListTransparency);
            ListTimelineList.Add(Timeline.ListAttachment);
            ListTimelineList.Add(Timeline.ListFace);
            ListTimelineList.Add(Timeline.ListSpeech);
            return ListTimelineList;
        }

        /// <summary>
        /// The place of a list of the gathered scene among its lists; -1 for one that isn't part of what boxes play.
        /// </summary>
        public int GetListIndex(IList GatheredList)
        {
            return ListGatheredList.IndexOf(GatheredList);
        }

        private Dictionary<object, CinematicScene> GetTimelinesByEntry(int ListIndex)
        {
            Dictionary<object, CinematicScene> DicTimelineByEntry;
            if (!DicTimelineByEntryByList.TryGetValue(ListIndex, out DicTimelineByEntry))
            {
                DicTimelineByEntry = new Dictionary<object, CinematicScene>();
                foreach (CinematicScene Timeline in ListTimeline)
                {
                    foreach (object Entry in GetLists(Timeline)[ListIndex])
                    {
                        DicTimelineByEntry.Add(Entry, Timeline);
                    }
                }

                DicTimelineByEntryByList.Add(ListIndex, DicTimelineByEntry);
            }

            return DicTimelineByEntry;
        }

        public CinematicScene GetTimeline(int ListIndex, object Entry)
        {
            return GetTimelinesByEntry(ListIndex)[Entry];
        }

        /// <summary>
        /// How many of these entries each box holds, in the order the path goes through them.
        /// </summary>
        public List<int> GetCounts(int ListIndex, IList ListEntry)
        {
            Dictionary<CinematicScene, int> DicCountByTimeline = new Dictionary<CinematicScene, int>();
            foreach (CinematicScene Timeline in ListTimeline)
            {
                DicCountByTimeline.Add(Timeline, 0);
            }

            foreach (object Entry in ListEntry)
            {
                DicCountByTimeline[GetTimeline(ListIndex, Entry)]++;
            }

            List<int> ListCount = new List<int>();
            foreach (CinematicScene Timeline in ListTimeline)
            {
                ListCount.Add(DicCountByTimeline[Timeline]);
            }

            return ListCount;
        }

        public void Add(int ListIndex, object Entry, CinematicScene Timeline)
        {
            GetTimelinesByEntry(ListIndex).Add(Entry, Timeline);
            GetLists(Timeline)[ListIndex].Add(Entry);
        }

        /// <summary>
        /// Moves an entry to another box, or to the same one.
        /// </summary>
        public void MoveTo(int ListIndex, object Entry, CinematicScene NextTimeline)
        {
            Dictionary<object, CinematicScene> DicTimelineByEntry = GetTimelinesByEntry(ListIndex);
            CinematicScene Timeline = DicTimelineByEntry[Entry];
            if (NextTimeline != Timeline)
            {
                GetLists(Timeline)[ListIndex].Remove(Entry);
                GetLists(NextTimeline)[ListIndex].Add(Entry);
                DicTimelineByEntry[Entry] = NextTimeline;
            }
        }

        /// <summary>
        /// Takes entries out of the boxes that hold them.
        /// </summary>
        public void Delete(int ListIndex, HashSet<object> SetDeletedEntry)
        {
            foreach (CinematicScene Timeline in ListTimeline)
            {
                SceneWorkbenchTrack.DeleteEntries(GetLists(Timeline)[ListIndex], SetDeletedEntry);
            }
        }
    }
}
