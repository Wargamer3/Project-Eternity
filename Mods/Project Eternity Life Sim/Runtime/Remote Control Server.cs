using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Started and stopped from the world editor's Remote Control tab, answers requests on localhost, so a tool outside the game
    // can look at it: /state lists the clock, the players, their cameras and panels and the world editor's selection, /timings the pass
    // timings that F8 shows, /screenshot the frame as a BMP, /encounter the fight, /inspect a character and /trace its journal. POST requests
    // place characters and creatures for a fight and end it (RemoteEncounterCommands), place catalog furniture (RemotePlaceCommands),
    // give orders (RemoteOrderCommands), start a trace (RemoteTraceCommands), write scenes and show or play them (RemoteSceneCommands), change the
    // world's logic (RemoteLogicCommands) and show the scene the Scene Workbench edits (RemoteSceneView). A request is taken in the update
    // and answered there, or at the end of the draw for a picture, so nothing reads the game beside it. It keeps running after the tab or the
    // admin menu closes, and logs each request for the tab but those of the workbench, which never stop.
    public sealed class RemoteControlServer
    {
        // The Scene Workbench looks for the game there.
        public const int Port = SceneViewRequest.GamePort;
        const int LogLength = 500;

        HttpListener Listener;
        Task<HttpListenerContext> PendingRequest;
        // A /screenshot or /scene/picture request waiting for the end of the draw.
        HttpListenerContext ScreenshotRequest;
        // Newest last.
        public readonly List<string> ListLog;
        // Changes with each log line, so the tab knows when to list them again.
        public int LogRevision;
        readonly RemoteEncounterCommands EncounterCommands;
        readonly RemotePlaceCommands PlaceCommands;
        readonly RemoteTraceCommands TraceCommands;
        // Null before the first start.
        RemoteSceneView SceneView;

        public RemoteControlServer()
        {
            ListLog = new List<string>();
            EncounterCommands = new RemoteEncounterCommands();
            PlaceCommands = new RemotePlaceCommands();
            TraceCommands = new RemoteTraceCommands();
        }

        public bool IsRunning()
        {
            return Listener != null;
        }

        public void Start()
        {
            if (Listener != null)
            {
                return;
            }

            foreach (IPEndPoint ActiveEndPoint in IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners())
            {
                if (ActiveEndPoint.Port == Port)
                {
                    Log("Port " + Port + " is already in use; the server did not start.");
                    return;
                }
            }

            Listener = new HttpListener();
            Listener.Prefixes.Add("http://localhost:" + Port + "/");
            // Whoever asked can hang up while a scene gets ready.
            Listener.IgnoreWriteExceptions = true;
            Listener.Start();
            SceneView = new RemoteSceneView();
            PendingRequest = Listener.GetContextAsync();
            Log("Started on http://localhost:" + Port + "/");
        }

        public void Stop()
        {
            if (Listener == null)
            {
                return;
            }

            if (ScreenshotRequest != null)
            {
                ScreenshotRequest.Response.Abort();
                ScreenshotRequest = null;
            }

            SceneView.Stop();
            // The pending GetContextAsync ends with the listener; nothing reads it after this.
            Listener.Close();
            Listener = null;
            PendingRequest = null;
            Log("Stopped.");
        }

        public void ClearLog()
        {
            ListLog.Clear();
            LogRevision++;
        }

        public void Update(NavMapGameManager Manager, GameTime gameTime)
        {
            if (Listener != null)
            {
                EncounterCommands.WatchEncounter(Manager);
                TraceCommands.RecordTrace(gameTime);
            }

            if (Listener == null || ScreenshotRequest != null || SceneView.IsWaitingForPicture() || !PendingRequest.IsCompleted)
            {
                return;
            }

            HttpListenerContext Request = PendingRequest.Result;
            PendingRequest = Listener.GetContextAsync();
            if (Request.Request.HttpMethod == "POST" && Request.Request.Url.AbsolutePath == SceneViewRequest.GamePath)
            {
                SceneView.Ask(Manager, Request, gameTime);
                return;
            }

            AnswerRequest(Request, Manager);
        }

        // Answers the request with the next frame drawn.
        public void TakePicture(HttpListenerContext Request)
        {
            ScreenshotRequest = Request;
        }

        public bool IsTakingPicture(HttpListenerContext Request)
        {
            return ScreenshotRequest == Request;
        }

        // Ends the sprite batch Game.Draw began, so the sprites every screen queued are in the picture, and begins it again the same way.
        public void EndDraw(CustomSpriteBatch g)
        {
            bool ShowsWorkbenchScene = SceneView != null && SceneView.IsWaitingForPicture();
            if (ScreenshotRequest == null && !ShowsWorkbenchScene)
            {
                return;
            }

            g.End();
            if (ScreenshotRequest != null)
            {
                AnswerScreenshot(g.GraphicsDevice);
            }

            if (ShowsWorkbenchScene)
            {
                SceneView.AnswerWithPicture(g.GraphicsDevice);
            }

            g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
        }

        void AnswerScreenshot(GraphicsDevice Device)
        {
            int Width = Device.PresentationParameters.BackBufferWidth;
            int Height = Device.PresentationParameters.BackBufferHeight;
            Color[] ArrayPixel = new Color[Width * Height];
            Device.GetBackBufferData(ArrayPixel);
            Log(ScreenshotRequest.Request.HttpMethod + " " + ScreenshotRequest.Request.Url.AbsolutePath + "  200");
            RemoteScreenshot Screenshot = new RemoteScreenshot(ScreenshotRequest, ArrayPixel, Width, Height);
            Task.Run(Screenshot.Answer);
            ScreenshotRequest = null;
        }

        void AnswerRequest(HttpListenerContext Request, NavMapGameManager Manager)
        {
            if (Request.Request.HttpMethod == "POST")
            {
                AnswerCommand(Request, Manager);
                return;
            }

            if (Request.Request.HttpMethod != "GET")
            {
                WriteText(Request, 405, "Only GET and POST are answered.");
                return;
            }

            switch (Request.Request.Url.AbsolutePath)
            {
                case "/":
                    WriteText(Request, 200, GetPathList());
                    return;

                case "/encounter":
                    WriteText(Request, 200, EncounterCommands.GetEncounterReport(Manager));
                    return;

                case "/encounter/decisions":
                    WriteText(Request, 200, EncounterCommands.GetDecisionReport(Request.Request.QueryString));
                    return;

                case "/town":
                    WriteText(Request, 200, RemoteTownCommands.GetTownReport(Manager));
                    return;

                case "/state":
                    WriteText(Request, 200, GetStateReport(Manager));
                    return;

                case "/inspect":
                    int InspectStatusCode;
                    string Inspection = RemoteInspectCommands.GetInspection(Manager, Request.Request.QueryString, out InspectStatusCode);
                    WriteText(Request, InspectStatusCode, Inspection);
                    return;

                case "/trace":
                    WriteText(Request, 200, TraceCommands.GetJournal());
                    return;

                case "/inventory":
                    int InventoryStatusCode;
                    string InventoryReport = RemoteInventoryCommands.GetInventory(Manager, Request.Request.QueryString, out InventoryStatusCode);
                    WriteText(Request, InventoryStatusCode, InventoryReport);
                    return;

                case "/gear":
                    int GearStatusCode;
                    string GearList = RemoteInventoryCommands.GetGearList(Request.Request.QueryString, out GearStatusCode);
                    WriteText(Request, GearStatusCode, GearList);
                    return;

                case "/timings":
                    WriteText(Request, 200, LifeSimRenderResources.Get(GameScreen.GraphicsDevice).PassTimings.GetReport());
                    return;

                case "/screenshot":
                    TakePicture(Request);
                    return;

                case "/buildings":
                    WriteText(Request, 200, RemoteBuildingCommands.GetBuildingList(Request.Request.QueryString));
                    return;

                case "/building":
                    int BuildingStatusCode;
                    string BuildingReport = RemoteBuildingCommands.GetBuildingReport(Manager, Request.Request.QueryString, out BuildingStatusCode);
                    WriteText(Request, BuildingStatusCode, BuildingReport);
                    return;

                case "/scene":
                    int SceneStatusCode;
                    string SceneReport = RemoteSceneCommands.GetSceneReport(Request.Request.QueryString, out SceneStatusCode);
                    WriteText(Request, SceneStatusCode, SceneReport);
                    return;

                case "/scene/types":
                    int SceneTypeStatusCode;
                    string SceneTypeReport = RemoteSceneCommands.GetTypeReport(Request.Request.QueryString, out SceneTypeStatusCode);
                    WriteText(Request, SceneTypeStatusCode, SceneTypeReport);
                    return;

                case "/scene/picture":
                    RemoteSceneCommands.AskPicture(Manager, this, Request);
                    return;

                case "/clips":
                    int ClipStatusCode;
                    string ClipList = RemoteSceneCommands.GetClipList(Manager, Request.Request.QueryString, out ClipStatusCode);
                    WriteText(Request, ClipStatusCode, ClipList);
                    return;

                case "/logic":
                    WriteText(Request, 200, RemoteLogicCommands.GetLogicReport());
                    return;

                case "/logic/types":
                    WriteText(Request, 200, RemoteLogicCommands.GetTypeReport(Request.Request.QueryString));
                    return;

                case "/history":
                    WriteText(Request, 200, RemoteHistoryCommands.GetHistory(Manager));
                    return;

                default:
                    WriteText(Request, 404, "Unknown path. GET / lists the paths.");
                    return;
            }
        }

        void AnswerCommand(HttpListenerContext Request, NavMapGameManager Manager)
        {
            switch (Request.Request.Url.AbsolutePath)
            {
                case "/spawn":
                    int StatusCode;
                    string SpawnResult = EncounterCommands.Spawn(Manager, Request.Request.QueryString, out StatusCode);
                    WriteText(Request, StatusCode, SpawnResult);
                    return;

                case "/spawn/clear":
                    WriteText(Request, 200, EncounterCommands.ClearSpawned(Manager));
                    return;

                case "/encounter/start":
                    int StartStatusCode;
                    string StartResult = EncounterCommands.StartEncounter(Manager, Request.Request.QueryString, out StartStatusCode);
                    WriteText(Request, StartStatusCode, StartResult);
                    return;

                case "/encounter/end":
                    WriteText(Request, 200, EncounterCommands.EndEncounter(Manager));
                    return;

                case "/encounter/turn":
                    int TurnStatusCode;
                    string TurnResult = EncounterCommands.EndTurn(Manager, out TurnStatusCode);
                    WriteText(Request, TurnStatusCode, TurnResult);
                    return;

                case "/time":
                    int TimeStatusCode;
                    string TimeResult = RemoteTownCommands.PassHours(Manager, Request.Request.QueryString, out TimeStatusCode);
                    WriteText(Request, TimeStatusCode, TimeResult);
                    return;

                case "/place":
                    int PlaceStatusCode;
                    string PlaceResult = PlaceCommands.Place(Manager, Request.Request.QueryString, out PlaceStatusCode);
                    WriteText(Request, PlaceStatusCode, PlaceResult);
                    return;

                case "/place/clear":
                    WriteText(Request, 200, PlaceCommands.ClearPlaced());
                    return;

                case "/order":
                    int OrderStatusCode;
                    string OrderResult = RemoteOrderCommands.GiveOrder(Manager, Request.Request.QueryString, out OrderStatusCode);
                    WriteText(Request, OrderStatusCode, OrderResult);
                    return;

                case "/inventory/give":
                    int GiveStatusCode;
                    string GiveResult = RemoteInventoryCommands.Give(Manager, Request.Request.QueryString, out GiveStatusCode);
                    WriteText(Request, GiveStatusCode, GiveResult);
                    return;

                case "/inventory/take":
                    int TakeStatusCode;
                    string TakeResult = RemoteInventoryCommands.Take(Manager, Request.Request.QueryString, out TakeStatusCode);
                    WriteText(Request, TakeStatusCode, TakeResult);
                    return;

                case "/inventory/wield":
                    int WieldStatusCode;
                    string WieldResult = RemoteInventoryCommands.Wield(Manager, Request.Request.QueryString, out WieldStatusCode);
                    WriteText(Request, WieldStatusCode, WieldResult);
                    return;

                case "/inventory/wear":
                    int WearStatusCode;
                    string WearResult = RemoteInventoryCommands.Wear(Manager, Request.Request.QueryString, out WearStatusCode);
                    WriteText(Request, WearStatusCode, WearResult);
                    return;

                case "/inventory/coins":
                    int CoinsStatusCode;
                    string CoinsResult = RemoteInventoryCommands.ChangeCoins(Manager, Request.Request.QueryString, out CoinsStatusCode);
                    WriteText(Request, CoinsStatusCode, CoinsResult);
                    return;

                case "/trace":
                    int TraceStatusCode;
                    string TraceResult = TraceCommands.StartTrace(Manager, Request.Request.QueryString, out TraceStatusCode);
                    WriteText(Request, TraceStatusCode, TraceResult);
                    return;

                case "/scene/edit":
                    int SceneEditStatusCode;
                    string SceneEditResult = RemoteSceneCommands.Edit(Manager, Request.Request, out SceneEditStatusCode);
                    WriteText(Request, SceneEditStatusCode, SceneEditResult);
                    return;

                case "/scene/play":
                    RemoteSceneCommands.Play(Manager, this, Request);
                    return;

                case "/logic/edit":
                    int LogicEditStatusCode;
                    string LogicEditResult = RemoteLogicCommands.Edit(Manager, Request.Request, out LogicEditStatusCode);
                    WriteText(Request, LogicEditStatusCode, LogicEditResult);
                    return;

                case "/undo":
                    WriteText(Request, 200, RemoteHistoryCommands.Step(Manager, false));
                    return;

                case "/redo":
                    WriteText(Request, 200, RemoteHistoryCommands.Step(Manager, true));
                    return;

                default:
                    WriteText(Request, 404, "Unknown command. GET / lists the paths.");
                    return;
            }
        }

        static string GetPathList()
        {
            StringBuilder PathList = new StringBuilder();
            PathList.AppendLine("GET /state  clock, players, cameras, panels and the world editor's selection");
            PathList.AppendLine("GET /inspect?name=<character>  position, pose, clip, orders with the path ahead, and the furniture within 6 m with its size; without a name, the controlled or selected character");
            PathList.AppendLine("GET /trace  the journal of the last trace: one line per update with feet, yaw, speed, pose, seat motion, clip and order step");
            PathList.AppendLine("GET /timings  pass timings (F8)");
            PathList.AppendLine("GET /inventory?name=<character>  coins, Bulk, weapons with their hands, armor, shield and items with their paths");
            PathList.AppendLine("GET /gear?kind=weapon|armor|shield|item&search=<words>  the gear files that hold the words, by path");
            PathList.AppendLine("POST /inventory/give?name=<character>&weapon=|armor=|shield=|item=<name or path>&count=<n>  gives gear: a weapon goes in a free hand, armor and a shield are worn");
            PathList.AppendLine("POST /inventory/take?name=<character>&weapon=|item=<name>&count=<n>, or armor=1 or shield=1  takes gear away; an item without count goes entirely");
            PathList.AppendLine("POST /inventory/wield?name=<character>&weapon=<name>  puts a carried weapon in the main hand");
            PathList.AppendLine("POST /inventory/wear?name=<character>&item=<name>  wears a carried item, or takes it off");
            PathList.AppendLine("POST /inventory/coins?name=<character>&add=<n>  adds coins, or takes them with a negative n");
            PathList.AppendLine("GET /screenshot  the frame as a BMP");
            PathList.AppendLine("GET /encounter  the current or last encounter: round, turn, combatants with Hit Points and spell slots, and its result log");
            PathList.AppendLine("GET /encounter/decisions?name=<combatant>  what the AI weighed, chose and planned at each of its decisions in that encounter; without a name, for everyone");
            PathList.AppendLine("GET /town  what each town thinks of the household and holds against it, the crimes not told yet, the requests and those who follow it for a pay");
            PathList.AppendLine("POST /time?hours=<n>  lets hours go by at once, for the clock and the towns");
            PathList.AppendLine("POST /spawn?character=<path>&x=<feet>&y=<feet>&ai=0|1  places a character beside the controlled one, or on the ground at the center of the camera");
            PathList.AppendLine("POST /spawn?bestiary=<path>&count=<n>&x=<feet>&y=<feet>  places a pack of creatures, 5 feet apart");
            PathList.AppendLine("POST /spawn/clear  ends the encounter and takes away everything /spawn placed");
            PathList.AppendLine("POST /encounter/start?watch=0|1  starts an encounter with everything /spawn placed, without waiting for anyone to see an enemy; the local players watch it unless watch=0");
            PathList.AppendLine("POST /encounter/end  ends the encounter");
            PathList.AppendLine("POST /encounter/turn  ends the turn of the controlled character");
            PathList.AppendLine("POST /place?item=<catalog name>&x=<feet>&y=<feet>&angle=<degrees>&grid=0|1&name=<character>  places a piece as admin mode does, x and y from the character "
                + "(the controlled or selected one without a name), or from the ground at the center of the camera");
            PathList.AppendLine("POST /place/clear  takes back every piece /place put down");
            PathList.AppendLine("POST /order?name=<character>&action=walk|<capability>&x=<feet>&y=<feet>  walks to the spot x and y feet from the character, or uses the capability "
                + "the interact menu offers there, such as action=Sit; a capability nothing offers lists what is offered");
            PathList.AppendLine("POST /trace?name=<character>&seconds=<n>  starts a journal of the character for n seconds, 10 by default and at most 60");
            PathList.AppendLine("GET /buildings?search=<words>  the buildings of the world with their id and their workers");
            PathList.AppendLine("GET /building?building=<name or id>  its size, door, workers with their shift and post, people and furniture, in the coordinates its scenes use; "
                + "without a name, the building around the controlled or selected character or the center of the camera");
            PathList.AppendLine("GET /scene?scene=<name>  every part of a scene of Content/Scenes/Life Sim by its address, with its settings and what is wrong in it; without a name, the list of scenes");
            PathList.AppendLine("GET /scene/types?type=<kind>  the kinds of parts a scene holds and where they go, or the settings of one kind");
            PathList.AppendLine("GET /scene/picture?scene=<name>&at=<address>&frame=<n>&building=<name or id>|area=<name>  that frame of the scene where it would play, as a BMP; "
                + "camera=X,Y,Z&target=X,Y,Z&fov=<degrees> look from another point, and show the building without a scene");
            PathList.AppendLine("GET /clips?name=<character>&search=<words>  the animations of a character with their length in frames, 60 to a second");
            PathList.AppendLine("GET /logic  the areas and nodes of the world's logic with their links and what is wrong in them");
            PathList.AppendLine("GET /logic/types?type=<node>  the kinds of nodes with their inputs, outputs and settings");
            PathList.AppendLine("GET /history  the edits of the world that can be undone and redone");
            PathList.AppendLine("POST /scene/edit?scene=<name>&new=0|1  applies the lines of the body as one change to undo, or none of them; new=1 starts from an empty scene:");
            PathList.AppendLine("    add=<kind>&in=<address>&as=<label>&place=<n>&length=<frames>&<setting>=<value>   set=<address>&<setting>=<value>   remove=<address>");
            PathList.AppendLine("    Text is UTF-8; in a value write %26 for &, %2B for + and %25 for %");
            PathList.AppendLine("POST /scene/play?scene=<name>&building=<name or id>|area=<name>  plays the scene for the player; nothing remembers that it played");
            PathList.AppendLine("POST " + SceneViewRequest.GamePath + "  what the Scene Workbench asks, in its own binary form, to show the scene it edits: its Show in game button");
            PathList.AppendLine("POST /logic/edit?building=<name or id>  applies the lines of the body as one change to undo, or none of them, with points counted from the building:");
            PathList.AppendLine("    area=<name>&x=&z=&width=&depth=|radius=&lowest=&highest=&rename=   add=<node>&as=<label>&<setting>=<value>   set=<node>&<setting>=<value>");
            PathList.AppendLine("    link=<node>&output=<name>&to=<node>&input=<name>   unlink= with the same   remove=<node>   removearea=<name>");
            PathList.AppendLine("POST /undo and POST /redo  the last edit of the world, made by a command or in the world editor");
            PathList.AppendLine("A POST needs a length, even an empty body: curl -X POST -d \"\" <url>");
            return PathList.ToString();
        }

        static string GetStateReport(NavMapGameManager Manager)
        {
            StringBuilder Report = new StringBuilder();
            Report.AppendLine("Clock: day " + Manager.Clock.Day + ", hour " + Manager.Clock.Hour.ToString("0.00"));
            int Seat = 0;
            foreach (PlayerOverseer ActivePlayer in Manager.ListLocalPlayer)
            {
                Seat++;
                if (ActivePlayer == null)
                {
                    continue;
                }

                Report.AppendLine("Player " + Seat + ": pane " + ActivePlayer.Pane.X + " " + ActivePlayer.Pane.Y + " " + ActivePlayer.Pane.Width + " " + ActivePlayer.Pane.Height);
                if (ActivePlayer.Camera != null)
                {
                    Matrix CameraWorld = Matrix.Invert(ActivePlayer.Camera.View);
                    Report.AppendLine("  Camera: eye " + FormatVector(CameraWorld.Translation) + ", forward " + FormatVector(CameraWorld.Forward));
                }

                PlaySession Session = ActivePlayer.Session;
                if (Session != null)
                {
                    Report.AppendLine("  Session: admin " + Session.AdminOpen + ", build " + Session.BuildOpen + ", view " + Session.View);
                    Report.AppendLine("  Fight: fighting " + Session.Fighting + ", practice " + (Session.Practice != null));
                    if (Session.Controlled != null)
                    {
                        PlayerCharacter Controlled = Session.Controlled;
                        Report.AppendLine("  Controlled: " + Controlled.Name + " at " + FormatVector(Controlled.Position));
                        bool UsedByThisPlayer = Controlled.SharedMapContex != null && Controlled.SharedMapContex.User == ActivePlayer;
                        Report.AppendLine("  Controlled combat: in combat " + Controlled.Combat.IsInCombat + ", encounter " + (Controlled.Combat.CombatEncounter != null) + ", AI controlled " + Controlled.AI.AIControlled
                            + ", turn based " + Controlled.AI.TurnBased + ", used by this player " + UsedByThisPlayer);
                    }
                }

                List<ActionPanel> ListPanel = ActivePlayer.ActionHolder.GetActionPanels();
                Report.Append("  Panels:");
                foreach (ActionPanel OpenPanel in ListPanel)
                {
                    Report.Append(" " + OpenPanel.Name);
                }
                Report.AppendLine();
                if (Session != null && Session.OpenedWorldEditor != null && ListPanel.Contains(Session.OpenedWorldEditor))
                {
                    Session.OpenedWorldEditor.WriteInspection(Report);
                }
            }
            return Report.ToString();
        }

        public static string FormatVector(Vector3 Value)
        {
            return Value.X.ToString("0.00") + " " + Value.Y.ToString("0.00") + " " + Value.Z.ToString("0.00");
        }

        void Log(string Line)
        {
            if (ListLog.Count >= LogLength)
            {
                ListLog.RemoveAt(0);
            }

            ListLog.Add(DateTime.Now.ToString("HH:mm:ss") + "  " + Line);
            LogRevision++;
        }

        public void WriteText(HttpListenerContext Request, int StatusCode, string Text)
        {
            WriteResponse(Request, StatusCode, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(Text));
        }

        void WriteResponse(HttpListenerContext Request, int StatusCode, string ContentType, byte[] ArrayBody)
        {
            Log(Request.Request.HttpMethod + " " + Request.Request.Url.AbsolutePath + "  " + StatusCode);
            Request.Response.StatusCode = StatusCode;
            Request.Response.ContentType = ContentType;
            Request.Response.ContentLength64 = ArrayBody.Length;
            Request.Response.OutputStream.Write(ArrayBody, 0, ArrayBody.Length);
            Request.Response.Close();
        }
    }
}
