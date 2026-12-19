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

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Started and stopped from the world editor's Remote Control tab, answers requests on localhost, so a tool outside the game
    // can look at it: /state lists the clock, the players, their cameras and panels and the world editor's selection, /timings the pass
    // timings that F8 shows, /screenshot the frame as a BMP, /encounter the fight, /inspect a character and /trace its journal. POST requests
    // place characters and creatures for a fight and end it (RemoteEncounterCommands), place catalog furniture (RemotePlaceCommands),
    // give orders (RemoteOrderCommands) and start a trace (RemoteTraceCommands). A request is taken in the update and answered there, or at the end of the
    // draw for the picture, so nothing reads the game beside it. It keeps running after the tab or the admin menu closes, and logs each
    // request for the tab.
    public sealed class RemoteControlServer
    {
        public const int Port = 8095;
        const int LogLength = 500;

        HttpListener Listener;
        Task<HttpListenerContext> PendingRequest;
        // A /screenshot request waiting for the end of the draw.
        HttpListenerContext ScreenshotRequest;
        // Newest last.
        public readonly List<string> ListLog;
        // Changes with each log line, so the tab knows when to list them again.
        public int LogRevision;
        readonly RemoteEncounterCommands EncounterCommands;
        readonly RemotePlaceCommands PlaceCommands;
        readonly RemoteTraceCommands TraceCommands;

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
            Listener.Start();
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

            if (Listener == null || ScreenshotRequest != null || !PendingRequest.IsCompleted)
            {
                return;
            }

            HttpListenerContext Request = PendingRequest.Result;
            PendingRequest = Listener.GetContextAsync();
            AnswerRequest(Request, Manager);
        }

        // Ends the sprite batch Game.Draw began, so the sprites every screen queued are in the picture, and begins it again the same way.
        public void EndDraw(CustomSpriteBatch g)
        {
            if (ScreenshotRequest == null)
            {
                return;
            }

            g.End();
            GraphicsDevice Device = g.GraphicsDevice;
            int Width = Device.PresentationParameters.BackBufferWidth;
            int Height = Device.PresentationParameters.BackBufferHeight;
            Color[] ArrayPixel = new Color[Width * Height];
            Device.GetBackBufferData(ArrayPixel);
            Log(ScreenshotRequest.Request.HttpMethod + " " + ScreenshotRequest.Request.Url.AbsolutePath + "  200");
            RemoteScreenshot Screenshot = new RemoteScreenshot(ScreenshotRequest, ArrayPixel, Width, Height);
            Task.Run(Screenshot.Answer);
            ScreenshotRequest = null;
            g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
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
                    ScreenshotRequest = Request;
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
            PathList.AppendLine("POST /spawn?character=<path>&x=<feet>&y=<feet>&ai=0|1  places a character beside the controlled one, or on the ground at the center of the camera");
            PathList.AppendLine("POST /spawn?bestiary=<path>&count=<n>&x=<feet>&y=<feet>  places a pack of creatures, 5 feet apart");
            PathList.AppendLine("POST /spawn/clear  ends the encounter and takes away everything /spawn placed");
            PathList.AppendLine("POST /encounter/start?watch=0|1  starts an encounter with everything /spawn placed, without waiting for anyone to see an enemy; the local players watch it unless watch=0");
            PathList.AppendLine("POST /encounter/end  ends the encounter");
            PathList.AppendLine("POST /place?item=<catalog name>&x=<feet>&y=<feet>&angle=<degrees>&grid=0|1&name=<character>  places a piece as admin mode does, x and y from the character "
                + "(the controlled or selected one without a name), or from the ground at the center of the camera");
            PathList.AppendLine("POST /place/clear  takes back every piece /place put down");
            PathList.AppendLine("POST /order?name=<character>&action=walk|<capability>&x=<feet>&y=<feet>  walks to the spot x and y feet from the character, or uses the capability "
                + "the interact menu offers there, such as action=Sit; a capability nothing offers lists what is offered");
            PathList.AppendLine("POST /trace?name=<character>&seconds=<n>  starts a journal of the character for n seconds, 10 by default and at most 60");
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
                    Report.AppendLine("  Session: admin " + Session.AdminOpen + ", build " + Session.BuildOpen + ", view " + Session.View + ", in dungeon " + Session.InDungeon);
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

        void WriteText(HttpListenerContext Request, int StatusCode, string Text)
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
