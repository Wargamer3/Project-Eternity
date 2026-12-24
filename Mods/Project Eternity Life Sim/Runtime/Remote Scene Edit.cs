using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Text;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A scene while the lines of a /scene/edit request change it, one after the other:
    //   add=<kind>&in=<address>&<setting>=<value>   a box, a page, an answer or any cue; in= is where it goes, the whole scene without it
    //   set=<address>&<setting>=<value>
    //   remove=<address>
    // An address is what SceneOutline writes, as it is once the lines before are applied. as=<label> on an added part names it for the lines after, alone or
    // as the start of an address. length=<frames> sets the timeline of a part, and place=<number> its place among those of its kind in the same list.
    public sealed class RemoteSceneEdit
    {
        private const string AddCommand = "add";
        private const string SetCommand = "set";
        private const string RemoveCommand = "remove";
        private const string HolderCommand = "in";
        private const string LabelCommand = "as";
        private const string LengthCommand = "length";
        private const string PlaceCommand = "place";
        // The length a dialogue page's timeline gets with its first cue.
        private const int DefaultPageLength = 120;

        private readonly CinematicScene Scene;
        private readonly Dictionary<string, SceneEvent> DicSceneEventByType;
        private readonly Dictionary<string, object> DicSettingOwnerByLabel;
        private readonly List<object> ListChangedSettingOwner;
        private readonly List<string> ListCommandName;
        // The scene as the lines applied so far leave it.
        private SceneOutline Outline;

        public RemoteSceneEdit(CinematicScene Scene)
        {
            this.Scene = Scene;
            DicSceneEventByType = CinematicScene.LoadAllSceneEvents();
            DicSettingOwnerByLabel = new Dictionary<string, object>();
            ListChangedSettingOwner = new List<object>();
            ListCommandName = new List<string>();
            ListCommandName.Add(AddCommand);
            ListCommandName.Add(SetCommand);
            ListCommandName.Add(RemoveCommand);
            ListCommandName.Add(HolderCommand);
            ListCommandName.Add(LabelCommand);
            ListCommandName.Add(LengthCommand);
            ListCommandName.Add(PlaceCommand);
            Outline = new SceneOutline(Scene);
        }

        // False when the line can't be applied. The scene is then of no use: a line can fail halfway.
        public bool Apply(NameValueCollection LineSettings, out string Refusal)
        {
            bool Applied;
            if (LineSettings[AddCommand] != null)
            {
                Applied = Add(LineSettings, out Refusal);
            }
            else if (LineSettings[SetCommand] != null)
            {
                Applied = Set(LineSettings, out Refusal);
            }
            else if (LineSettings[RemoveCommand] != null)
            {
                Applied = Remove(LineSettings[RemoveCommand], out Refusal);
            }
            else
            {
                Refusal = "A line starts with add=, set= or remove=.";
                return false;
            }

            return Applied;
        }

        private bool Add(NameValueCollection LineSettings, out string Refusal)
        {
            string HolderAddress = LineSettings[HolderCommand];
            if (HolderAddress == null)
            {
                HolderAddress = SceneOutline.SceneAddress;
            }

            SceneOutlineEntry Holder = GetEntry(HolderAddress);
            if (Holder == null)
            {
                Refusal = GetMissingAddressText(HolderAddress);
                return false;
            }

            object NewSettingOwner;
            string Kind = LineSettings[AddCommand];
            if (IsSameKind(Kind, SceneOutline.PageKind) || IsSameKind(Kind, SceneOutline.AnswerKind))
            {
                NewSettingOwner = AddDialoguePart(Kind, Holder);
                if (NewSettingOwner == null)
                {
                    Refusal = "A page or an answer goes in a dialogue, and " + Holder.Address + " is not one.";
                    return false;
                }

                if (!RemoteSettings.SetValues(NewSettingOwner, LineSettings, ListCommandName, out Refusal))
                {
                    return false;
                }
            }
            else
            {
                SceneEvent PrototypeEvent = GetPrototype(Kind);
                Refusal = GetHoldingRefusal(Kind, PrototypeEvent, Holder);
                if (Refusal.Length > 0)
                {
                    return false;
                }

                SceneEvent NewEvent = PrototypeEvent.Copy();
                if (!RemoteSettings.SetValues(NewEvent, LineSettings, ListCommandName, out Refusal))
                {
                    return false;
                }

                NewEvent.AddToScene(GetOrCreateTimeline(Holder));
                NewSettingOwner = NewEvent;
            }

            string Label = LineSettings[LabelCommand];
            if (Label != null)
            {
                DicSettingOwnerByLabel[Label] = NewSettingOwner;
            }

            return ApplyLengthAndPlace(NewSettingOwner, LineSettings, out Refusal);
        }

        // Null when the holder isn't a dialogue.
        private static object AddDialoguePart(string Kind, SceneOutlineEntry Holder)
        {
            if (Holder.Dialogue == null || Holder.Page != null || Holder.Answer != null)
            {
                return null;
            }

            if (IsSameKind(Kind, SceneOutline.PageKind))
            {
                SceneDialoguePage NewPage = new SceneDialoguePage();
                Holder.Dialogue.ListPage.Add(NewPage);
                return NewPage;
            }

            SceneAnswer NewAnswer = new SceneAnswer();
            Holder.Dialogue.ListAnswer.Add(NewAnswer);
            return NewAnswer;
        }

        // Null for a kind no scene knows, or that a file only uses to write another one.
        private SceneEvent GetPrototype(string Kind)
        {
            foreach (SceneEvent KnownEvent in GetKnownEvents(DicSceneEventByType))
            {
                if (IsSameKind(Kind, KnownEvent.SceneEventType))
                {
                    return KnownEvent;
                }
            }

            return null;
        }

        // One event of each kind that has settings, in alphabetical order.
        public static List<SceneEvent> GetKnownEvents(Dictionary<string, SceneEvent> DicSceneEventByType)
        {
            List<string> ListKind = new List<string>(DicSceneEventByType.Keys);
            ListKind.Sort(StringComparer.Ordinal);
            List<SceneEvent> ListKnownEvent = new List<SceneEvent>();
            foreach (string KnownKind in ListKind)
            {
                if (LogicGraph.GetProperties(DicSceneEventByType[KnownKind]).Count > 0)
                {
                    ListKnownEvent.Add(DicSceneEventByType[KnownKind]);
                }
            }

            return ListKnownEvent;
        }

        // Why that kind can't go there; empty when it can. The scene holds its stage and its boxes, an answer its boxes, a box or a page what plays in it.
        private string GetHoldingRefusal(string Kind, SceneEvent PrototypeEvent, SceneOutlineEntry Holder)
        {
            if (PrototypeEvent == null)
            {
                return "There is no kind " + Kind + ". GET /scene/types lists them.";
            }

            string EventType = PrototypeEvent.SceneEventType;
            if (EventType == Scene.Fog.SceneEventType || EventType == Scene.NextScene.SceneEventType)
            {
                return "A scene always has one " + EventType + ": use set=" + EventType + ".";
            }

            if (Holder.Page != null)
            {
                if (!SceneDialogueMotion.CanHold(EventType))
                {
                    return "The timeline of a page can't hold " + EventType + ".";
                }

                return string.Empty;
            }

            if (Holder.Timeline == null)
            {
                return Holder.Address + " can't hold anything.";
            }

            bool IsBox = EventType == SceneBox.EventType;
            bool SetsStage = !SceneDialogueAnswer.CanHold(EventType);
            if (Holder.Holder == null)
            {
                if (!IsBox && !SetsStage)
                {
                    return EventType + " goes in a box: add in=<address of a box>.";
                }
            }
            else if (SetsStage)
            {
                return EventType + " is part of the stage: it goes in the scene, without in=.";
            }
            else if (IsBox && Holder.Answer == null)
            {
                return "A box goes in the scene or in an answer.";
            }
            else if (!IsBox && Holder.Answer != null)
            {
                return EventType + " goes in a box of the answer: add one first.";
            }

            return string.Empty;
        }

        // A page gets its timeline with its first cue.
        private static CinematicScene GetOrCreateTimeline(SceneOutlineEntry TimelineEntry)
        {
            if (TimelineEntry.Timeline == null)
            {
                TimelineEntry.Page.Motion = new CinematicScene();
                TimelineEntry.Page.Motion.FrameCount = DefaultPageLength;
                return TimelineEntry.Page.Motion;
            }

            return TimelineEntry.Timeline;
        }

        private bool Set(NameValueCollection LineSettings, out string Refusal)
        {
            string Address = LineSettings[SetCommand];
            SceneOutlineEntry ChangedEntry = GetEntry(Address);
            if (ChangedEntry == null)
            {
                Refusal = GetMissingAddressText(Address);
                return false;
            }

            return RemoteSettings.SetValues(ChangedEntry.SettingOwner, LineSettings, ListCommandName, out Refusal) && ApplyLengthAndPlace(ChangedEntry.SettingOwner, LineSettings, out Refusal);
        }

        private bool Remove(string Address, out string Refusal)
        {
            Refusal = string.Empty;
            SceneOutlineEntry RemovedEntry = GetEntry(Address);
            if (RemovedEntry == null)
            {
                Refusal = GetMissingAddressText(Address);
                return false;
            }

            if (RemovedEntry.ListHolding == null)
            {
                Refusal = "A scene always has its " + RemovedEntry.Address + ".";
                return false;
            }

            RemovedEntry.ListHolding.Remove(RemovedEntry.SettingOwner);
            Outline = new SceneOutline(Scene);
            return true;
        }

        private bool ApplyLengthAndPlace(object ChangedSettingOwner, NameValueCollection LineSettings, out string Refusal)
        {
            Refusal = string.Empty;
            Outline = new SceneOutline(Scene);
            if (!ListChangedSettingOwner.Contains(ChangedSettingOwner))
            {
                ListChangedSettingOwner.Add(ChangedSettingOwner);
            }

            SceneOutlineEntry ChangedEntry = Outline.GetEntryOf(ChangedSettingOwner);
            string LengthText = LineSettings[LengthCommand];
            if (LengthText != null && !SetLength(ChangedEntry, LengthText, out Refusal))
            {
                return false;
            }

            string PlaceText = LineSettings[PlaceCommand];
            return PlaceText == null || Move(ChangedEntry, PlaceText, out Refusal);
        }

        private bool SetLength(SceneOutlineEntry ChangedEntry, string LengthText, out string Refusal)
        {
            Refusal = string.Empty;
            int Length;
            if (!RemoteQuery.ParseInt(LengthText, 0, out Length) || Length < 1)
            {
                Refusal = "length must be a whole number of frames, 1 or more.";
                return false;
            }

            if (ChangedEntry.Timeline == null && ChangedEntry.Page == null)
            {
                Refusal = ChangedEntry.Address + " has no timeline of its own.";
                return false;
            }

            if (ChangedEntry.Holder == null || ChangedEntry.Answer != null)
            {
                Refusal = ChangedEntry.Address + " lasts as long as its boxes: set theirs.";
                return false;
            }

            GetOrCreateTimeline(ChangedEntry).FrameCount = Length;
            Outline = new SceneOutline(Scene);
            return true;
        }

        private bool Move(SceneOutlineEntry MovedEntry, string PlaceText, out string Refusal)
        {
            Refusal = string.Empty;
            int Place;
            if (MovedEntry.ListHolding == null || !RemoteQuery.ParseInt(PlaceText, 0, out Place) || Place < 1 || Place > MovedEntry.ListHolding.Count)
            {
                Refusal = "place must be a number from 1 to how many the list holds.";
                return false;
            }

            MovedEntry.ListHolding.Remove(MovedEntry.SettingOwner);
            MovedEntry.ListHolding.Insert(Place - 1, MovedEntry.SettingOwner);
            Outline = new SceneOutline(Scene);
            return true;
        }

        // Null when nothing is at that address. An address can start with the label of an added part.
        private SceneOutlineEntry GetEntry(string Address)
        {
            string Label = Address;
            string AddressEnd = string.Empty;
            int LabelLength = Address.IndexOf('/');
            if (LabelLength >= 0)
            {
                Label = Address.Substring(0, LabelLength);
                AddressEnd = Address.Substring(LabelLength);
            }

            object LabelledSettingOwner;
            if (!DicSettingOwnerByLabel.TryGetValue(Label, out LabelledSettingOwner))
            {
                return Outline.GetEntry(Address);
            }

            SceneOutlineEntry LabelledEntry = Outline.GetEntryOf(LabelledSettingOwner);
            if (LabelledEntry == null)
            {
                return null;
            }

            return Outline.GetEntry(LabelledEntry.Address + AddressEnd);
        }

        private static string GetMissingAddressText(string Address)
        {
            return "The scene has nothing at " + Address + ".";
        }

        private static bool IsSameKind(string Kind, string KnownKind)
        {
            return string.Equals(Kind, KnownKind, StringComparison.OrdinalIgnoreCase);
        }

        // The parts the lines added or changed, with the address each one has in the end.
        public void WriteChanges(StringBuilder Report)
        {
            foreach (object ChangedSettingOwner in ListChangedSettingOwner)
            {
                SceneOutlineEntry ChangedEntry = Outline.GetEntryOf(ChangedSettingOwner);
                if (ChangedEntry != null)
                {
                    Report.AppendLine(SceneOutline.GetLine(ChangedEntry));
                }
            }
        }

        // The bytes of the scene's file.
        public byte[] GetFile()
        {
            using MemoryStream SceneStream = new MemoryStream();
            using BinaryWriter BW = new BinaryWriter(SceneStream);
            CinematicScene.WriteSceneEvents(BW, Scene.GetLength(), Scene.GetSceneEvents());
            BW.Flush();
            return SceneStream.ToArray();
        }
    }
}
