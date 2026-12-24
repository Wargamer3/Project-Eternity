using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The last key of each object and camera on the shown path before a box, those of the dialogue pages included: what the box moves starts from there.
    /// </summary>
    public sealed class SceneLastKeys
    {
        // By the kind of key, then by the name of what it moves.
        private readonly Dictionary<string, Dictionary<string, SceneMovingKey>> DicKeyByNameByType;
        private readonly Dictionary<SceneMovingKey, int> DicPageKeyFrame;

        public SceneLastKeys(SceneShownPath ShownPath, CinematicScene BoxTimeline)
        {
            DicKeyByNameByType = new Dictionary<string, Dictionary<string, SceneMovingKey>>();
            DicPageKeyFrame = new Dictionary<SceneMovingKey, int>();
            List<SceneRoutePart> ListPart = ShownPath.Route.GetRouteParts();
            for (int P = 0; P < ListPart.Count && ListPart[P].Timeline != BoxTimeline; P++)
            {
                ReadPart(ListPart[P], ListPart[P].GetTimelineFrame(ShownPath.GetPartEnd(P)));
            }
        }

        private void ReadPart(SceneRoutePart RoutePart, int PartEnd)
        {
            Dictionary<string, Dictionary<string, SceneMovingKey>> DicPartKey = new Dictionary<string, Dictionary<string, SceneMovingKey>>();
            foreach (SceneMovingKey MovingKey in RoutePart.Timeline.GetMovingKeys())
            {
                AddKey(DicPartKey, MovingKey, MovingKey.Frame, RoutePart.TimelineFrame, PartEnd);
            }

            foreach (SceneDialogue Dialogue in RoutePart.Timeline.ListDialogue)
            {
                foreach (SceneDialoguePage Page in Dialogue.ListPage)
                {
                    if (Page.HasMotion())
                    {
                        AddPageKeys(DicPartKey, Page.Motion, Dialogue.Frame, RoutePart.TimelineFrame, PartEnd);
                    }
                }
            }

            foreach (KeyValuePair<string, Dictionary<string, SceneMovingKey>> TypeKeys in DicPartKey)
            {
                foreach (KeyValuePair<string, SceneMovingKey> LastKey in TypeKeys.Value)
                {
                    GetKeysByName(DicKeyByNameByType, TypeKeys.Key)[LastKey.Key] = LastKey.Value;
                }
            }
        }

        // The keys of a page play while its dialogue holds the scene.
        private void AddPageKeys(Dictionary<string, Dictionary<string, SceneMovingKey>> DicPartKey, CinematicScene PageMotion, int DialogueFrame, int PartStart, int PartEnd)
        {
            Dictionary<string, Dictionary<string, SceneMovingKey>> DicPageKey = new Dictionary<string, Dictionary<string, SceneMovingKey>>();
            foreach (SceneMovingKey MovingKey in PageMotion.GetMovingKeys())
            {
                AddKey(DicPageKey, MovingKey, MovingKey.Frame, 0, PageMotion.FrameCount);
            }

            foreach (Dictionary<string, SceneMovingKey> DicKeyByName in DicPageKey.Values)
            {
                foreach (SceneMovingKey LastKey in DicKeyByName.Values)
                {
                    DicPageKeyFrame[LastKey] = DialogueFrame;
                    AddKey(DicPartKey, LastKey, DialogueFrame, PartStart, PartEnd);
                }
            }
        }

        private void AddKey(Dictionary<string, Dictionary<string, SceneMovingKey>> DicPartKey, SceneMovingKey MovingKey, int Frame, int PartStart, int PartEnd)
        {
            if (Frame < PartStart || Frame >= PartEnd)
            {
                return;
            }

            Dictionary<string, SceneMovingKey> DicKeyByName = GetKeysByName(DicPartKey, MovingKey.SceneEventType);
            string MovedName = MovingKey.GetMovedName();
            SceneMovingKey KnownKey;
            if (!DicKeyByName.TryGetValue(MovedName, out KnownKey) || GetPlayedFrame(KnownKey) <= Frame)
            {
                DicKeyByName[MovedName] = MovingKey;
            }
        }

        private int GetPlayedFrame(SceneMovingKey KnownKey)
        {
            int PageKeyFrame;
            if (DicPageKeyFrame.TryGetValue(KnownKey, out PageKeyFrame))
            {
                return PageKeyFrame;
            }

            return KnownKey.Frame;
        }

        /// <summary>
        /// The keys of one kind, by the name of what they move. The first key of a kind adds it.
        /// </summary>
        public static Dictionary<string, SceneMovingKey> GetKeysByName(Dictionary<string, Dictionary<string, SceneMovingKey>> DicKey, string KeyType)
        {
            Dictionary<string, SceneMovingKey> DicKeyByName;
            if (!DicKey.TryGetValue(KeyType, out DicKeyByName))
            {
                DicKeyByName = new Dictionary<string, SceneMovingKey>();
                DicKey.Add(KeyType, DicKeyByName);
            }

            return DicKeyByName;
        }

        /// <summary>
        /// Shows on the tracks of the box where their movements come from.
        /// </summary>
        public void GiveTo(List<SceneWorkbenchTrack> ListBoxTrack)
        {
            foreach (Dictionary<string, SceneMovingKey> DicKeyByName in DicKeyByNameByType.Values)
            {
                foreach (KeyValuePair<string, SceneMovingKey> LastKey in DicKeyByName)
                {
                    foreach (SceneWorkbenchTrack BoxTrack in ListBoxTrack)
                    {
                        if (BoxTrack.HoldsKeysOf(LastKey.Value.GetType(), LastKey.Key))
                        {
                            BoxTrack.KeyBefore = LastKey.Value;
                        }
                    }
                }
            }
        }
    }
}
