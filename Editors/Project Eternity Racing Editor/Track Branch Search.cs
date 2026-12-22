using System.Collections.Generic;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// Finds the links that a new link makes a way to the next checkpoint and that the bots still ignore, as they only take the links
    /// the choices of an object name once it has some.
    /// </summary>
    public sealed class TrackBranchSearch
    {
        private readonly RaceTrackLayout Layout;
        private readonly RaceTrackLink NewLink;
        /// <summary>
        /// The new link when its start has choices, or else the links that lead to it from the nearest objects with choices.
        /// </summary>
        public readonly List<RaceTrackLink> ListIgnoredLink;

        public TrackBranchSearch(RaceTrackLayout Layout, RaceTrackLink NewLink)
        {
            this.Layout = Layout;
            this.NewLink = NewLink;
            ListIgnoredLink = new List<RaceTrackLink>();

            if (NewLink.StartObject.ListChoice.Count > 0)
            {
                if (!HasChoice(NewLink) && IsWayToCheckpoint(NewLink, true))
                {
                    ListIgnoredLink.Add(NewLink);
                }

                return;
            }

            AddLinksToNewLink();
        }

        private void AddLinksToNewLink()
        {
            List<RaceTrackObject> ListPassedObject = new List<RaceTrackObject>();
            ListPassedObject.Add(NewLink.StartObject);
            for (int P = 0; P < ListPassedObject.Count; ++P)
            {
                foreach (RaceTrackLink IncomingLink in ListPassedObject[P].ListIncomingLink)
                {
                    if (IncomingLink.StartObject.ListChoice.Count == 0)
                    {
                        if (!ListPassedObject.Contains(IncomingLink.StartObject))
                        {
                            ListPassedObject.Add(IncomingLink.StartObject);
                        }
                    }
                    else if (!HasChoice(IncomingLink) && IsWayToCheckpoint(IncomingLink, true) && !IsWayToCheckpoint(IncomingLink, false))
                    {
                        ListIgnoredLink.Add(IncomingLink);
                    }
                }
            }
        }

        private static bool HasChoice(RaceTrackLink CheckedLink)
        {
            foreach (RaceTrackChoice ObjectChoice in CheckedLink.StartObject.ListChoice)
            {
                if (ObjectChoice.Destination == CheckedLink.EndObject)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether the link leads to the checkpoint of its start's choices without coming back to its start, with or without the new link.
        /// </summary>
        private bool IsWayToCheckpoint(RaceTrackLink CheckedLink, bool HasNewLink)
        {
            int CheckpointIndex = Layout.GetChoiceCheckpointIndex(CheckedLink.StartObject);
            if (CheckpointIndex < 0 || CheckpointIndex >= Layout.ListCheckpoint.Count)
            {
                return false;
            }

            List<RaceTrackObject> ListReachedObject = new List<RaceTrackObject>();
            ListReachedObject.Add(CheckedLink.EndObject);
            for (int R = 0; R < ListReachedObject.Count; ++R)
            {
                foreach (RaceTrackLink LeavingLink in ListReachedObject[R].ListLink)
                {
                    bool IsOpen = HasNewLink || LeavingLink != NewLink;
                    if (IsOpen && LeavingLink.EndObject != CheckedLink.StartObject && !ListReachedObject.Contains(LeavingLink.EndObject))
                    {
                        ListReachedObject.Add(LeavingLink.EndObject);
                    }
                }
            }

            return ListReachedObject.Contains(Layout.ListCheckpoint[CheckpointIndex]);
        }
    }
}
