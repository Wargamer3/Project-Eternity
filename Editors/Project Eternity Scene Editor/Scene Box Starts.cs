using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// How the boxes of a path take the objects and cameras over. Read before and after the boxes change places, it tells which ones start from elsewhere since.
    /// </summary>
    public sealed class SceneBoxStarts
    {
        // An object that goes this many times farther in the first frame of a box than in the next one jumps. Slower ones only move on.
        private const float JumpFactor = 4;
        private readonly SceneMotion Motion;
        // By box, then by the kind of key, then by the name of what it moves.
        private readonly Dictionary<SceneBox, Dictionary<string, Dictionary<string, SceneTrackStart>>> DicStartByBox;
        // The boxes that start on another shot: nothing seems to jump there.
        private readonly HashSet<SceneBox> SetNewShotBox;

        public SceneBoxStarts(SceneShownPath ShownPath, CinematicScene Route)
        {
            Motion = new SceneMotion(Route);
            DicStartByBox = new Dictionary<SceneBox, Dictionary<string, Dictionary<string, SceneTrackStart>>>();
            SetNewShotBox = new HashSet<SceneBox>();
            foreach (SceneShownPart ShownPart in SceneShownPath.GetParts(Route))
            {
                SceneRoutePart BoxPart = ShownPart.Part;
                SceneBox StartedBox = ShownPath.GetBox(BoxPart.Timeline);
                if (DicStartByBox.ContainsKey(StartedBox))
                {
                    // It goes on after an answer given in the middle of it.
                    continue;
                }

                int BoxStart = BoxPart.Frame + Motion.GetStoryOffset(BoxPart.Frame);
                Dictionary<string, Dictionary<string, SceneTrackStart>> DicStart = ReadStarts(BoxPart.Timeline, BoxStart);
                DicStartByBox.Add(StartedBox, DicStart);
                if (ChangesShot(DicStart, BoxStart))
                {
                    SetNewShotBox.Add(StartedBox);
                }
            }
        }

        private Dictionary<string, Dictionary<string, SceneTrackStart>> ReadStarts(CinematicScene BoxTimeline, int BoxStart)
        {
            Dictionary<string, Dictionary<string, SceneMovingKey>> DicFirstKey = new Dictionary<string, Dictionary<string, SceneMovingKey>>();
            Dictionary<string, Dictionary<string, SceneTrackStart>> DicStart = new Dictionary<string, Dictionary<string, SceneTrackStart>>();
            AddFirstKeys(DicFirstKey, BoxTimeline);
            AddStarts(DicStart, DicFirstKey, BoxStart, BoxStart);
            foreach (SceneDialogue Dialogue in BoxTimeline.GetShownDialogues())
            {
                foreach (SceneDialoguePage Page in Dialogue.ListPage)
                {
                    SceneMotionSegment PageSegment = Motion.GetPageSegment(Page);
                    if (PageSegment != null)
                    {
                        DicFirstKey.Clear();
                        AddFirstKeys(DicFirstKey, Page.Motion);
                        AddStarts(DicStart, DicFirstKey, BoxStart, PageSegment.StoryStart);
                    }
                }
            }

            return DicStart;
        }

        /// <summary>
        /// Keeps the first key of a timeline for each object and camera it moves, when it comes before the one already known.
        /// </summary>
        public static void AddFirstKeys(Dictionary<string, Dictionary<string, SceneMovingKey>> DicFirstKey, CinematicScene KeyTimeline)
        {
            string KeyType = string.Empty;
            Dictionary<string, SceneMovingKey> DicKeyByName = null;
            foreach (SceneMovingKey MovingKey in KeyTimeline.GetMovingKeys())
            {
                // The keys of a kind follow one another: a big scene has hundreds of thousands of them.
                if (MovingKey.SceneEventType != KeyType)
                {
                    KeyType = MovingKey.SceneEventType;
                    DicKeyByName = SceneLastKeys.GetKeysByName(DicFirstKey, KeyType);
                }

                SceneMovingKey FirstKey;
                if (!DicKeyByName.TryGetValue(MovingKey.GetMovedName(), out FirstKey) || MovingKey.Frame < FirstKey.Frame)
                {
                    DicKeyByName[MovingKey.GetMovedName()] = MovingKey;
                }
            }
        }

        /// <summary>
        /// Adds how the box, or a page of its dialogue, takes over what nothing in the box moved before.
        /// </summary>
        private void AddStarts(Dictionary<string, Dictionary<string, SceneTrackStart>> DicStart, Dictionary<string, Dictionary<string, SceneMovingKey>> DicFirstKey, int BoxStart, int TimelineStart)
        {
            foreach (KeyValuePair<string, Dictionary<string, SceneMovingKey>> TypeKeys in DicFirstKey)
            {
                Dictionary<string, SceneTrackStart> DicStartByName;
                if (!DicStart.TryGetValue(TypeKeys.Key, out DicStartByName))
                {
                    DicStartByName = new Dictionary<string, SceneTrackStart>();
                    DicStart.Add(TypeKeys.Key, DicStartByName);
                }

                foreach (KeyValuePair<string, SceneMovingKey> NamedKey in TypeKeys.Value)
                {
                    if (!DicStartByName.ContainsKey(NamedKey.Key))
                    {
                        Vector4 LeftPose = NamedKey.Value.SamplePose(Motion, Math.Max(0, BoxStart - 1));
                        DicStartByName.Add(NamedKey.Key, new SceneTrackStart(NamedKey.Value, LeftPose, Jumps(NamedKey.Value, LeftPose, TimelineStart)));
                    }
                }
            }
        }

        private bool Jumps(SceneMovingKey FirstKey, Vector4 LeftPose, int TimelineStart)
        {
            if (FirstKey.Frame > 0)
            {
                return false;
            }

            Vector4 FirstPose = FirstKey.SamplePose(Motion, TimelineStart);
            float NextStep = FirstKey.GetChange(FirstPose, FirstKey.SamplePose(Motion, TimelineStart + 1)).Length();
            return FirstKey.GetChange(LeftPose, FirstPose).Length() > SceneAnswerSummary.GetSmallestMove(FirstKey) + NextStep * JumpFactor;
        }

        /// <summary>
        /// Whether a box starts with another camera, or with the shown one suddenly elsewhere.
        /// </summary>
        private bool ChangesShot(Dictionary<string, Dictionary<string, SceneTrackStart>> DicStart, int BoxStart)
        {
            SceneCameraCut ShownCut = Motion.GetCameraCut(BoxStart);
            if (ShownCut == null)
            {
                return false;
            }

            SceneCameraCut EarlierCut = Motion.GetCameraCut(Math.Max(0, BoxStart - 1));
            if (EarlierCut == null || EarlierCut.CameraName != ShownCut.CameraName)
            {
                return true;
            }

            foreach (Dictionary<string, SceneTrackStart> DicStartByName in DicStart.Values)
            {
                SceneTrackStart CameraStart;
                if (DicStartByName.TryGetValue(ShownCut.CameraName, out CameraStart) && MovesCamera(CameraStart.FirstKey) && CameraStart.Jumps)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool MovesCamera(SceneMovingKey MovingKey)
        {
            return MovingKey is SceneCameraValueKey || MovingKey is SceneCameraPositionKey || MovingKey is SceneCameraTargetKey;
        }

        /// <summary>
        /// What the boxes take from elsewhere than they did in an earlier state, or make jump since in the middle of a shot.
        /// </summary>
        public List<SceneBoxChange> GetChanges(SceneBoxStarts EarlierStarts)
        {
            List<SceneBoxChange> ListChange = new List<SceneBoxChange>();
            foreach (KeyValuePair<SceneBox, Dictionary<string, Dictionary<string, SceneTrackStart>>> BoxStarts in DicStartByBox)
            {
                SceneBoxChange Change = new SceneBoxChange(BoxStarts.Key);
                foreach (KeyValuePair<string, Dictionary<string, SceneTrackStart>> TypeStarts in BoxStarts.Value)
                {
                    foreach (KeyValuePair<string, SceneTrackStart> TrackStart in TypeStarts.Value)
                    {
                        AddChange(Change, TrackStart.Key, TrackStart.Value, EarlierStarts.GetStart(BoxStarts.Key, TypeStarts.Key, TrackStart.Key));
                    }
                }

                if (Change.SetJumpingName.Count > 0 || Change.SetMovedName.Count > 0)
                {
                    ListChange.Add(Change);
                }
            }

            return ListChange;
        }

        // How a box took something over; null for a box the path didn't go through, or that is new.
        private SceneTrackStart GetStart(SceneBox Box, string KeyType, string MovedName)
        {
            Dictionary<string, Dictionary<string, SceneTrackStart>> DicStart;
            Dictionary<string, SceneTrackStart> DicStartByName;
            SceneTrackStart FoundStart = null;
            if (DicStartByBox.TryGetValue(Box, out DicStart) && DicStart.TryGetValue(KeyType, out DicStartByName))
            {
                DicStartByName.TryGetValue(MovedName, out FoundStart);
            }

            return FoundStart;
        }

        private void AddChange(SceneBoxChange Change, string MovedName, SceneTrackStart Start, SceneTrackStart EarlierStart)
        {
            if (Start.Jumps && !MovesCamera(Start.FirstKey) && !SetNewShotBox.Contains(Change.Box) && (EarlierStart == null || !EarlierStart.Jumps))
            {
                Change.SetJumpingName.Add(MovedName);
            }

            if (Start.MovesOn() && EarlierStart != null && Start.FirstKey.GetChange(EarlierStart.LeftPose, Start.LeftPose).Length() > SceneAnswerSummary.GetSmallestMove(Start.FirstKey))
            {
                Change.SetMovedName.Add(MovedName);
            }
        }
    }
}
