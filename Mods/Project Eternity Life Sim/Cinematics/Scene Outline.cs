using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Everything a scene is made of, in order, each part with an address such as Box 3/Dialogue 1/Answer 2/ModelClip 1: its kind and its place among those of that
    /// kind, inside the part that holds it.
    /// </summary>
    public sealed class SceneOutline
    {
        public const string SceneAddress = "Scene";
        public const string PageKind = "Page";
        public const string AnswerKind = "Answer";

        private readonly SceneOutlineEntry WholeSceneEntry;
        public readonly List<SceneOutlineEntry> ListEntry;

        public SceneOutline(CinematicScene Scene)
        {
            ListEntry = new List<SceneOutlineEntry>();
            WholeSceneEntry = new SceneOutlineEntry(SceneAddress, null, Scene, null);
            WholeSceneEntry.Timeline = Scene;
            ListEntry.Add(WholeSceneEntry);
            ListEntry.Add(new SceneOutlineEntry(Scene.Fog.SceneEventType, WholeSceneEntry, Scene.Fog, null));
            ListEntry.Add(new SceneOutlineEntry(Scene.NextScene.SceneEventType, WholeSceneEntry, Scene.NextScene, null));
            AddTimeline(WholeSceneEntry);
        }

        // Null when the scene has nothing at that address.
        public SceneOutlineEntry GetEntry(string Address)
        {
            foreach (SceneOutlineEntry ListedEntry in ListEntry)
            {
                if (string.Equals(ListedEntry.Address, Address, StringComparison.OrdinalIgnoreCase))
                {
                    return ListedEntry;
                }
            }

            return null;
        }

        // Null when that object isn't part of the scene.
        public SceneOutlineEntry GetEntryOf(object SettingOwner)
        {
            foreach (SceneOutlineEntry ListedEntry in ListEntry)
            {
                if (ListedEntry.SettingOwner == SettingOwner)
                {
                    return ListedEntry;
                }
            }

            return null;
        }

        private void AddTimeline(SceneOutlineEntry TimelineEntry)
        {
            CinematicScene Timeline = TimelineEntry.Timeline;
            Dictionary<string, int> DicCountByKind = new Dictionary<string, int>();
            foreach (IList ListCue in GetCueLists(Timeline))
            {
                foreach (SceneEvent TimelineCue in ListCue)
                {
                    AddEntry(TimelineEntry, TimelineCue.SceneEventType, DicCountByKind, TimelineCue, ListCue).Cue = TimelineCue;
                }
            }

            foreach (SceneDialogue SpokenDialogue in Timeline.ListDialogue)
            {
                SceneOutlineEntry DialogueEntry = AddEntry(TimelineEntry, SpokenDialogue.SceneEventType, DicCountByKind, SpokenDialogue, Timeline.ListDialogue);
                DialogueEntry.Cue = SpokenDialogue;
                DialogueEntry.Dialogue = SpokenDialogue;
                AddPages(DialogueEntry);
                AddAnswers(DialogueEntry);
            }

            foreach (SceneBox PlayedBox in Timeline.ListBox)
            {
                SceneOutlineEntry BoxEntry = AddEntry(TimelineEntry, PlayedBox.SceneEventType, DicCountByKind, PlayedBox, Timeline.ListBox);
                BoxEntry.Timeline = PlayedBox.Timeline;
                AddTimeline(BoxEntry);
            }
        }

        private void AddPages(SceneOutlineEntry DialogueEntry)
        {
            Dictionary<string, int> DicCountByKind = new Dictionary<string, int>();
            foreach (SceneDialoguePage ShownPage in DialogueEntry.Dialogue.ListPage)
            {
                SceneOutlineEntry PageEntry = AddEntry(DialogueEntry, PageKind, DicCountByKind, ShownPage, DialogueEntry.Dialogue.ListPage);
                PageEntry.Dialogue = DialogueEntry.Dialogue;
                PageEntry.Page = ShownPage;
                PageEntry.Timeline = ShownPage.Motion;
                if (ShownPage.Motion != null)
                {
                    AddTimeline(PageEntry);
                }
            }
        }

        private void AddAnswers(SceneOutlineEntry DialogueEntry)
        {
            Dictionary<string, int> DicCountByKind = new Dictionary<string, int>();
            foreach (SceneAnswer OfferedAnswer in DialogueEntry.Dialogue.ListAnswer)
            {
                SceneOutlineEntry AnswerEntry = AddEntry(DialogueEntry, AnswerKind, DicCountByKind, OfferedAnswer, DialogueEntry.Dialogue.ListAnswer);
                AnswerEntry.Dialogue = DialogueEntry.Dialogue;
                AnswerEntry.Answer = OfferedAnswer;
                AnswerEntry.Timeline = OfferedAnswer.Timeline;
                AddTimeline(AnswerEntry);
            }
        }

        private SceneOutlineEntry AddEntry(SceneOutlineEntry Holder, string Kind, Dictionary<string, int> DicCountByKind, object SettingOwner, IList ListHolding)
        {
            int KindCount;
            DicCountByKind.TryGetValue(Kind, out KindCount);
            KindCount++;
            DicCountByKind[Kind] = KindCount;
            string Address = Kind + " " + KindCount;
            if (Holder != WholeSceneEntry)
            {
                Address = Holder.Address + "/" + Address;
            }

            SceneOutlineEntry NewEntry = new SceneOutlineEntry(Address, Holder, SettingOwner, ListHolding);
            ListEntry.Add(NewEntry);
            return NewEntry;
        }

        // The stage first, then the cameras, the objects, and the rest. The dialogues and the boxes hold other parts, so they are listed apart.
        private static List<IList> GetCueLists(CinematicScene Timeline)
        {
            List<IList> ListCueList = new List<IList>();
            ListCueList.Add(Timeline.ListModel);
            ListCueList.Add(Timeline.ListWorldModel);
            ListCueList.Add(Timeline.ListCameraCut);
            ListCueList.Add(Timeline.ListCameraPosition);
            ListCueList.Add(Timeline.ListCameraTarget);
            ListCueList.Add(Timeline.ListCameraLens);
            ListCueList.Add(Timeline.ListCameraRoll);
            ListCueList.Add(Timeline.ListCameraFollow);
            ListCueList.Add(Timeline.ListCameraFocus);
            ListCueList.Add(Timeline.ListPosition);
            ListCueList.Add(Timeline.ListRotation);
            ListCueList.Add(Timeline.ListScale);
            ListCueList.Add(Timeline.ListModelClip);
            ListCueList.Add(Timeline.ListGesture);
            ListCueList.Add(Timeline.ListAnimation);
            ListCueList.Add(Timeline.ListTexture);
            ListCueList.Add(Timeline.ListMouthTexture);
            ListCueList.Add(Timeline.ListMouthKey);
            ListCueList.Add(Timeline.ListMaterialUv);
            ListCueList.Add(Timeline.ListOpacity);
            ListCueList.Add(Timeline.ListTransparency);
            ListCueList.Add(Timeline.ListLight);
            ListCueList.Add(Timeline.ListPointLight);
            ListCueList.Add(Timeline.ListLightingTransition);
            ListCueList.Add(Timeline.ListObjectFog);
            ListCueList.Add(Timeline.ListShadow);
            ListCueList.Add(Timeline.ListOverlay);
            ListCueList.Add(Timeline.ListVideo);
            ListCueList.Add(Timeline.ListFade);
            ListCueList.Add(Timeline.ListColorGrade);
            ListCueList.Add(Timeline.ListShake);
            ListCueList.Add(Timeline.ListSignalWait);
            ListCueList.Add(Timeline.ListAudio);
            ListCueList.Add(Timeline.ListCustomEvent);
            return ListCueList;
        }

        // One line for each part: its address, the frames of its timeline and its settings.
        public void WriteReport(StringBuilder Report)
        {
            foreach (SceneOutlineEntry ListedEntry in ListEntry)
            {
                // A fog or a next scene that was never set is left out.
                if (ListedEntry.Timeline != null || ListedEntry.ListHolding != null || RemoteSettings.GetText(ListedEntry.SettingOwner).Length > 0)
                {
                    Report.AppendLine(GetLine(ListedEntry));
                }
            }
        }

        public static string GetLine(SceneOutlineEntry ListedEntry)
        {
            string Line = ListedEntry.Address + "  ";
            string SettingText = RemoteSettings.GetText(ListedEntry.SettingOwner);
            if (ListedEntry.Timeline == null)
            {
                return Line + SettingText;
            }

            Line += "length=" + ListedEntry.Timeline.GetLength();
            if (SettingText.Length > 0)
            {
                Line += "&" + SettingText;
            }

            return Line;
        }
    }
}
