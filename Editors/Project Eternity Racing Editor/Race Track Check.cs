using System.Collections.Generic;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// What is wrong with a race track: the errors that stop the game, at the start or once a bot runs out of links, and the warnings about the objects
    /// the bots never pass by.
    /// </summary>
    public sealed class RaceTrackCheck
    {
        /// <summary>
        /// The start grid of the longest race: its racers, and the vampire bot behind them.
        /// </summary>
        private const int PlayerStartCount = RacingMap.MaxRacerCount + 1;

        public readonly List<string> ListError;
        public readonly List<string> ListWarning;

        /// <summary>
        /// The layout is null for a map without a track.
        /// </summary>
        public RaceTrackCheck(RaceTrackLayout Layout)
        {
            ListError = new List<string>();
            ListWarning = new List<string>();

            if (Layout == null)
            {
                ListError.Add("The map has no track.");
                return;
            }

            if (Layout.ListPlayerStart.Count < PlayerStartCount)
            {
                ListError.Add("The track has " + Layout.ListPlayerStart.Count + " player starts, a race needs " + PlayerStartCount + ".");
            }

            if (Layout.ListCheckpoint.Count == 0)
            {
                ListError.Add("The track has no checkpoint.");
                return;
            }

            CheckWays(Layout);
            CheckChoices(Layout);
            CheckObjects(Layout);
        }

        /// <summary>
        /// Every player start must lead to the first checkpoint, and every checkpoint to the next one, around the lap.
        /// </summary>
        private void CheckWays(RaceTrackLayout Layout)
        {
            foreach (RaceTrackObject PlayerStart in Layout.ListPlayerStart)
            {
                CheckWay(PlayerStart, Layout.ListCheckpoint[0]);
            }

            for (int C = 0; C < Layout.ListCheckpoint.Count; ++C)
            {
                CheckWay(Layout.ListCheckpoint[C], Layout.ListCheckpoint[(C + 1) % Layout.ListCheckpoint.Count]);
            }
        }

        private void CheckWay(RaceTrackObject StartObject, RaceTrackObject Destination)
        {
            List<RaceTrackObject> ListStartObject = new List<RaceTrackObject>();
            ListStartObject.Add(StartObject);
            if (!GetListReachedObject(ListStartObject).Contains(Destination))
            {
                ListError.Add("No links lead from " + RaceTrackLayout.GetObjectName(StartObject) + " to " + RaceTrackLayout.GetObjectName(Destination) + ".");
            }
        }

        /// <summary>
        /// The choices of an object are only used on the way to their checkpoint, which must be the one ahead, and must all lead to it.
        /// </summary>
        private void CheckChoices(RaceTrackLayout Layout)
        {
            foreach (RaceTrackObject ChoosingObject in Layout.GetAllObjects())
            {
                if (ChoosingObject.ListChoice.Count == 0)
                {
                    continue;
                }

                string ObjectName = RaceTrackLayout.GetObjectName(ChoosingObject);
                int CheckpointIndex = ChoosingObject.ListChoice[0].CheckpointIndex;
                if (CheckpointIndex != Layout.GetCheckpointIndexAhead(ChoosingObject))
                {
                    ListWarning.Add("The choices of " + ObjectName + " are for checkpoint " + CheckpointIndex + ", which is not the one ahead.");
                }

                if (CheckpointIndex < 0 || CheckpointIndex >= Layout.ListCheckpoint.Count)
                {
                    continue;
                }

                foreach (RaceTrackChoice CheckedChoice in ChoosingObject.ListChoice)
                {
                    if (CheckedChoice.IsOpenToBots())
                    {
                        CheckChoice(CheckedChoice, Layout.ListCheckpoint[CheckpointIndex]);
                    }
                }
            }
        }

        private void CheckChoice(RaceTrackChoice CheckedChoice, RaceTrackObject TargetCheckpoint)
        {
            List<RaceTrackObject> ListDestination = new List<RaceTrackObject>();
            ListDestination.Add(CheckedChoice.Destination);
            if (CheckedChoice.Destination != TargetCheckpoint && !GetListReachedObject(ListDestination).Contains(TargetCheckpoint))
            {
                ListError.Add("The choice from " + RaceTrackLayout.GetObjectName(CheckedChoice.StartObject) + " to " + RaceTrackLayout.GetObjectName(CheckedChoice.Destination) +
                    " never leads to " + RaceTrackLayout.GetObjectName(TargetCheckpoint) + ".");
            }
        }

        /// <summary>
        /// The repair bays are left out, as the native tracks link none of them, and the player starts and checkpoints, whose ways are checked.
        /// </summary>
        private void CheckObjects(RaceTrackLayout Layout)
        {
            List<RaceTrackObject> ListCheckedObject = new List<RaceTrackObject>();
            ListCheckedObject.AddRange(Layout.ListWeaponGate);
            ListCheckedObject.AddRange(Layout.ListPathNode);

            List<RaceTrackObject> ListReachedObject = GetListReachedObject(Layout.ListPlayerStart);
            foreach (RaceTrackObject CheckedObject in ListCheckedObject)
            {
                if (CheckedObject.ListIncomingLink.Count == 0)
                {
                    ListWarning.Add("No link goes to " + RaceTrackLayout.GetObjectName(CheckedObject) + ".");
                }
                else if (!ListReachedObject.Contains(CheckedObject))
                {
                    ListWarning.Add("No links lead from the player starts to " + RaceTrackLayout.GetObjectName(CheckedObject) + ".");
                }
                else if (CheckedObject.ListLink.Count == 0)
                {
                    ListWarning.Add("No link leaves " + RaceTrackLayout.GetObjectName(CheckedObject) + ".");
                }
            }
        }

        /// <summary>
        /// The objects one link or more away from the start objects. A start object is among them when links lead back to it.
        /// </summary>
        private static List<RaceTrackObject> GetListReachedObject(List<RaceTrackObject> ListStartObject)
        {
            List<RaceTrackObject> ListReachedObject = new List<RaceTrackObject>();
            foreach (RaceTrackObject StartObject in ListStartObject)
            {
                AddLinkedObjects(StartObject, ListReachedObject);
            }

            for (int R = 0; R < ListReachedObject.Count; ++R)
            {
                AddLinkedObjects(ListReachedObject[R], ListReachedObject);
            }

            return ListReachedObject;
        }

        private static void AddLinkedObjects(RaceTrackObject LinkedObject, List<RaceTrackObject> ListReachedObject)
        {
            foreach (RaceTrackLink LeavingLink in LinkedObject.ListLink)
            {
                if (!ListReachedObject.Contains(LeavingLink.EndObject))
                {
                    ListReachedObject.Add(LeavingLink.EndObject);
                }
            }
        }
    }
}
