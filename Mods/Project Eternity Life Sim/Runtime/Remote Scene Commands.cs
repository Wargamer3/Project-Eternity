using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Net;
using System.Text;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The scenes the world can play, for the Remote Control: lists them, changes them, shows a frame of one where it would play, and plays it. A changed scene is
    // the same file the Scene Workbench opens.
    public static class RemoteSceneCommands
    {
        private const string SceneKey = "scene";
        private const float DefaultFieldOfView = 45f;
        private const double FramesPerSecond = 60d;

        // scene=<name>, or the names of all of them without it.
        public static string GetSceneReport(NameValueCollection Query, out int StatusCode)
        {
            StatusCode = 200;
            string SceneName = Query[SceneKey];
            StringBuilder Report = new StringBuilder();
            if (SceneName == null)
            {
                foreach (string ListedName in SceneCatalog.GetNames())
                {
                    Report.AppendLine(ListedName);
                }

                return Report.ToString();
            }

            if (!SceneCatalog.HasFile(SceneName))
            {
                StatusCode = 404;
                return GetMissingSceneText(SceneName);
            }

            CinematicScene Scene = SceneBoxSplitter.CreateBoxedScene(SceneCatalog.ReadScene(SceneName));
            new SceneOutline(Scene).WriteReport(Report);
            WriteIssues(Report, new SceneIssues(Scene));
            return Report.ToString();
        }

        // Every kind of part a scene can hold and where it goes. type=<kind> shows the settings of one of them.
        public static string GetTypeReport(NameValueCollection Query, out int StatusCode)
        {
            StatusCode = 200;
            string ShownKind = Query["type"];
            StringBuilder Report = new StringBuilder();
            WriteType(Report, SceneOutline.PageKind, "in a dialogue", new SceneDialoguePage(), ShownKind);
            WriteType(Report, SceneOutline.AnswerKind, "in a dialogue", new SceneAnswer(), ShownKind);
            foreach (SceneEvent KnownEvent in RemoteSceneEdit.GetKnownEvents(CinematicScene.LoadAllSceneEvents()))
            {
                string Place = "in the scene";
                if (SceneDialogueMotion.CanHold(KnownEvent.SceneEventType))
                {
                    Place = "in a box or a page";
                }
                else if (KnownEvent.SceneEventType == SceneBox.EventType)
                {
                    Place = "in the scene or an answer";
                }
                else if (SceneDialogueAnswer.CanHold(KnownEvent.SceneEventType))
                {
                    Place = "in a box";
                }

                WriteType(Report, KnownEvent.SceneEventType, Place, KnownEvent, ShownKind);
            }

            if (Report.Length == 0)
            {
                StatusCode = 404;
                return "There is no kind " + ShownKind + ".";
            }

            return Report.ToString();
        }

        private static void WriteType(StringBuilder Report, string Kind, string Place, object NewSettingOwner, string ShownKind)
        {
            if (ShownKind == null)
            {
                Report.AppendLine(Kind + ", " + Place);
            }
            else if (string.Equals(ShownKind, Kind, StringComparison.OrdinalIgnoreCase))
            {
                Report.AppendLine(Kind + ", " + Place);
                RemoteSettings.WriteDescriptions(Report, NewSettingOwner);
            }
        }

        // The animations of a character with their length in frames. name=<character>, or the controlled or selected one; search=<words>.
        public static string GetClipList(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            StatusCode = 404;
            PlayerCharacter AnimatedCharacter = RemoteQuery.GetCharacter(Manager, Query["name"]);
            if (AnimatedCharacter == null)
            {
                return "Nobody of that name is loaded, or nobody is controlled or selected.";
            }

            LifeSimModel CharacterBody = AnimatedCharacter.Animation.BodyModel;
            if (CharacterBody == null)
            {
                return AnimatedCharacter.Name + " has no body yet: go closer.";
            }

            StatusCode = 200;
            string SearchedText = Query["search"];
            StringBuilder Report = new StringBuilder();
            foreach (string AnimationName in CharacterBody.AnimationNames)
            {
                if (SearchedText == null || AnimationName.Contains(SearchedText, StringComparison.OrdinalIgnoreCase))
                {
                    Report.AppendLine(AnimationName + ", " + Math.Round(CharacterBody.AnimationDuration(AnimationName) * FramesPerSecond) + " frames");
                }
            }

            return Report.ToString();
        }

        // Applies every line of the body (RemoteSceneEdit) to the scene as one change to undo, or none of them. scene=<name>, new=1 to write one from nothing.
        public static string Edit(NavMapGameManager Manager, HttpListenerRequest Request, out int StatusCode)
        {
            StatusCode = 400;
            string SceneName = Request.QueryString[SceneKey];
            bool StartsEmpty = Request.QueryString["new"] == "1";
            if (SceneName == null || !SceneCatalog.IsName(SceneName))
            {
                return "scene= is a name such as Roadside Tavern/Welcome.";
            }

            if (!StartsEmpty && !SceneCatalog.HasFile(SceneName))
            {
                return GetMissingSceneText(SceneName) + " Add new=1 to write it.";
            }

            List<string> ListLine = RemoteQuery.ReadLines(Request);
            if (ListLine.Count == 0)
            {
                return "The body holds the lines of the change.";
            }

            CinematicScene Scene = new CinematicScene();
            if (!StartsEmpty)
            {
                Scene = SceneBoxSplitter.CreateBoxedScene(SceneCatalog.ReadScene(SceneName));
            }

            RemoteSceneEdit SceneEdit = new RemoteSceneEdit(Scene);
            for (int L = 0; L < ListLine.Count; L++)
            {
                string Refusal;
                NameValueCollection LineSettings;
                if (!RemoteQuery.ParseLine(ListLine[L], out LineSettings, out Refusal) || !SceneEdit.Apply(LineSettings, out Refusal))
                {
                    return "Line " + (L + 1) + ": " + Refusal + " Nothing was changed.";
                }
            }

            StringBuilder Report = new StringBuilder();
            SceneIssues Issues = new SceneIssues(Scene);
            if (!Scene.CuesFitLength())
            {
                // The file would lose what starts after the end of its timeline.
                Report.AppendLine("Something starts after the end of its timeline. Nothing was changed.");
                WriteIssues(Report, Issues);
                return Report.ToString();
            }

            StatusCode = 200;
            byte[] ArrayBefore = SceneCatalog.ReadFile(SceneName);
            byte[] ArrayAfter = SceneEdit.GetFile();
            SceneCatalog.WriteFile(SceneName, ArrayAfter);
            RemoteQuery.GetPlayer(Manager).GetWorldEditHistory().Add(new SceneFileEdit("scene " + SceneName, SceneName, ArrayBefore, ArrayAfter));
            Report.AppendLine("Wrote " + SceneCatalog.GetScenePath(SceneName) + ", " + Scene.GetLength() + " frames.");
            SceneEdit.WriteChanges(Report);
            WriteIssues(Report, Issues);
            return Report.ToString();
        }

        private static void WriteIssues(StringBuilder Report, SceneIssues Issues)
        {
            if (Issues.ListMissingFile.Count == 0 && Issues.ListMistake.Count == 0)
            {
                return;
            }

            Report.AppendLine("To fix:");
            foreach (string MissingFile in Issues.ListMissingFile)
            {
                Report.AppendLine("  " + MissingFile);
            }

            foreach (string Mistake in Issues.ListMistake)
            {
                Report.AppendLine("  " + Mistake);
            }
        }

        // A frame of the scene where it would play, as a BMP, whatever the player is doing: scene=<name>, at=<address> with frame=<frames after it starts>,
        // building=<name or id> or area=<name>. camera= and target= look from another point than the scene does; without a scene, they show the building.
        public static void AskPicture(NavMapGameManager Manager, RemoteControlServer Server, HttpListenerContext Request)
        {
            NameValueCollection Query = Request.Request.QueryString;
            string Refusal;
            SceneCameraPose Camera;
            BuildingZone Lot;
            SceneAnchor Anchor;
            int Frame;
            if (!ReadCamera(Query, out Camera, out Refusal) || !RemoteBuildingCommands.GetScenePlace(Manager, Query, out Lot, out Anchor, out Refusal))
            {
                Server.WriteText(Request, 400, Refusal);
                return;
            }

            if (!RemoteQuery.ParseInt(Query["frame"], 0, out Frame) || Frame < 0)
            {
                Server.WriteText(Request, 400, "frame must be a whole number, 0 or more.");
                return;
            }

            string Address = Query["at"];
            if (Address == null)
            {
                Address = SceneOutline.SceneAddress;
            }

            SceneChain Chain;
            string SceneName = Query[SceneKey];
            if (SceneName == null)
            {
                if (Camera == null)
                {
                    Server.WriteText(Request, 400, "Without a scene, camera= and target= say what to look at.");
                    return;
                }

                Chain = new SceneChain(new CinematicScene(), Manager.Content.RootDirectory);
            }
            else
            {
                Refusal = GetPlayRefusal(SceneName);
                if (Refusal.Length > 0)
                {
                    Server.WriteText(Request, 409, Refusal);
                    return;
                }

                Chain = new SceneChain(SceneCatalog.GetScenePath(SceneName), Manager.Content.RootDirectory);
                SceneMoment.CloseWaitingDialogues(Chain.ListScene[0]);
            }

            if (new SceneOutline(Chain.ListScene[0]).GetEntry(Address) == null)
            {
                Server.WriteText(Request, 400, "The scene has nothing at " + Address + ".");
                return;
            }

            PlayerOverseer ShownPlayer = RemoteQuery.GetPlayer(Manager);
            PlayerCharacter WatchingCharacter = RemoteQuery.GetCharacter(Manager, null);
            SceneOpening Opening = new SceneOpening(ShownPlayer, Manager, Chain, WatchingCharacter, new SceneCast(WatchingCharacter, Lot), Anchor);
            RemoteScenePicture Picture = new RemoteScenePicture(Server, Request, new SceneMoment(Address, Frame), Camera);
            ShownPlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelShowScene(ShownPlayer, Manager, ShownPlayer.ActionHolder, Opening, Picture, Lot));
        }

        // The camera is null when the request doesn't give one.
        private static bool ReadCamera(NameValueCollection Query, out SceneCameraPose Camera, out string Refusal)
        {
            Camera = null;
            Refusal = string.Empty;
            if (Query["camera"] == null)
            {
                return true;
            }

            Vector3 Position;
            Vector3 Target;
            float FieldOfView;
            if (Query["target"] == null || !RemoteQuery.ParseVector(Query["camera"], out Position) || !RemoteQuery.ParseVector(Query["target"], out Target)
                || !RemoteQuery.ParseFloat(Query["fov"], DefaultFieldOfView, out FieldOfView))
            {
                Refusal = "camera and target are X,Y,Z and fov is a number of degrees.";
                return false;
            }

            Camera = new SceneCameraPose(Position, Target, FieldOfView, 0f);
            return true;
        }

        // Plays the scene for the player from its start: scene=<name>, building=<name or id> or area=<name>.
        public static void Play(NavMapGameManager Manager, RemoteControlServer Server, HttpListenerContext Request)
        {
            NameValueCollection Query = Request.Request.QueryString;
            string SceneName = Query[SceneKey];
            if (SceneName == null)
            {
                Server.WriteText(Request, 400, "scene= names the scene to play.");
                return;
            }

            string Refusal = GetPlayRefusal(SceneName);
            PlayerCharacter WatchingCharacter = RemoteQuery.GetControlledCharacter(Manager);
            if (Refusal.Length == 0 && WatchingCharacter == null)
            {
                Refusal = "Nobody is controlled.";
            }

            BuildingZone Lot;
            SceneAnchor Anchor;
            if (Refusal.Length > 0 || !RemoteBuildingCommands.GetScenePlace(Manager, Query, out Lot, out Anchor, out Refusal)
                || !WorldStream.Slot.Logic.PlayScene(RemoteQuery.GetPlayer(Manager), new RemoteSceneRun(Server, Request, WatchingCharacter, SceneName), Lot, Anchor, out Refusal))
            {
                Server.WriteText(Request, 409, Refusal);
            }
        }

        // Empty when the scene can be shown: a file it names and doesn't find would end the game.
        private static string GetPlayRefusal(string SceneName)
        {
            if (!SceneCatalog.HasFile(SceneName))
            {
                return GetMissingSceneText(SceneName);
            }

            return string.Join(Environment.NewLine, new SceneIssues(SceneCatalog.ReadScene(SceneName)).ListMissingFile);
        }

        private static string GetMissingSceneText(string SceneName)
        {
            return "There is no scene " + SceneName + ".";
        }
    }
}
