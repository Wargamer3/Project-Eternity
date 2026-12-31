using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class ActionPanelWorldEditor : ActionPanelAdminMenu
    {
        internal enum Pages { Assets, Terrain, Model, Scene, Characters, World, Environment, Trees, Logic, RemoteControl }

        readonly WorldEditorUI UI;
        readonly ModelBlocks Blocks;
        readonly ModelFaceDrag FaceDrag;
        readonly SceneLots Lots;
        readonly SceneGroup Group;
        readonly TreeBrush Trees;
        readonly SceneHierarchy Hierarchy;
        Structure RenamingHouse;
        System.Threading.Tasks.Task<string> BuildingNameInput;
        // The name prompt of a new map checkpoint, while it is open.
        System.Threading.Tasks.Task<string> CheckpointNameInput;
        // The gamepad's answers for the sidebar search, the issue search and the shortcut search.
        System.Threading.Tasks.Task<string> SearchInput;
        System.Threading.Tasks.Task<string> IssueSearchInput;
        System.Threading.Tasks.Task<string> ShortcutSearchInput;
        readonly ScenePlaytests Playtests;
        readonly SceneVisibility Visibility;
        bool ShiftHeld;
        readonly SceneBoxSelection Box;
        readonly EnvironmentPage Environment;
        readonly LogicPage Logic;
        readonly CharacterPalette People;
        readonly WorldMoveHandles Handles;
        readonly WorldEditHistory History;
        readonly List<string> ListRows;
        readonly AssetPage Assets;
        // The overridden and locally edited linked pieces, found when the Scene rows are built.
        readonly Dictionary<PlacedPiece, string> DicLinkStateByPiece;
        // The next click on a surface places the shared pivot.
        bool PickingPivot;
        readonly SceneMirror Mirror;
        readonly InteriorCheck Interior;
        readonly MapValidation Validation;
        readonly EmitterInspector Emitter;
        readonly MaterialInspector Material;
        readonly PieceUsers Users;
        readonly AssetSharing Sharing;
        readonly PerformanceOverlay Performance;
        readonly SceneSelectionFilter SelectionFilter;
        readonly SceneSelectionSets SelectionSets;
        readonly SceneSelectionMeasure Measure;
        readonly MeasureRuler Ruler;
        readonly SceneDiagnostics Diagnostics;
        // The side panel edge the pointer is dragging, or None.
        EditorPanelLayout.Edges DraggedEdge;
        readonly ScenePickThrough PickedThrough;
        readonly WorldPage WorldTab;
        bool BrowsingViews
        {
            get
            {
                return Page == Pages.World && WorldPage.ShowsViews(SelectedRow);
            }
        }
        LifeSimFreeCamera Camera;
        MapInfo StartChunk;
        Vector3 StartPoint;
        Vector3 Focus;
        Pages Page;
        readonly WorldEditorInput Input;
        readonly EditorShortcuts Shortcuts;
        readonly ShortcutList ShortcutPanel;
        readonly EditorTextPrompt TextPrompt;
        FurnitureItem InspectedStair;
        DungeonSeedEditor Entrance;
        bool TransformEntrance;
        Vector2 ControllerPan;
        string Search = "";
        string SelectedRow = "";
        string Message = "Drag an asset into the world. Hold Shift to pan faster.";
        // Esc was pressed during a region regeneration. It cancels on release, so the editor never sees the press.
        bool RegionCancelHeld;
        bool Typing;
        bool Grid;
        float SceneGridSpacing = 8f;
        float SceneAngleDegrees = 45f;
        bool SceneReferencePivot;
        int Floor;
        readonly TerrainPage Terrain;
        bool WaitingForDig;

        ChunkSurfaceHit Hit;
        bool HasHit;
        MapInfo TargetChunk;
        PlacedPiece Target;
        Structure SceneHouse;
        BuildingZone SceneLot;
        readonly RemoteControlPage RemoteControl;
        readonly PiecePlacement Placement;
        readonly PieceGrab Grab;
        bool Suspended;

        public ActionPanelWorldEditor(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Holder)
            : base(Owner, MapManager, Holder, false)
        {
            Owner.Session.OpenedWorldEditor = this;
            UI = new WorldEditorUI();
            Input = new WorldEditorInput();
            Shortcuts = new EditorShortcuts();
            ShortcutPanel = new ShortcutList();
            TextPrompt = new EditorTextPrompt();
            UI.Shortcuts = Shortcuts;
            UI.ShortcutPanel = ShortcutPanel;
            UI.Keyboard = TextPrompt.Keyboard;
            RemoteControl = new RemoteControlPage(MapManager.RemoteControl);
            WorldTab = new WorldPage(TextPrompt);
            Terrain = new TerrainPage();
            Trees = new TreeBrush();
            Assets = new AssetPage();
            UI.Assets = Assets;
            DicLinkStateByPiece = new Dictionary<PlacedPiece, string>();
            UI.DicLinkStateByPiece = DicLinkStateByPiece;
            Mirror = new SceneMirror();
            UI.Mirror = Mirror;
            Interior = new InteriorCheck();
            UI.Interior = Interior;
            Validation = new MapValidation();
            UI.Validation = Validation;
            Emitter = new EmitterInspector();
            UI.Emitter = Emitter;
            Material = new MaterialInspector();
            UI.Material = Material;
            Users = new PieceUsers();
            UI.Users = Users;
            Sharing = new AssetSharing(TextPrompt);
            UI.Sharing = Sharing;
            Performance = new PerformanceOverlay();
            UI.Performance = Performance;
            SelectionFilter = new SceneSelectionFilter();
            UI.SelectionFilter = SelectionFilter;
            SelectionSets = new SceneSelectionSets();
            UI.SelectionSets = SelectionSets;
            Measure = new SceneSelectionMeasure();
            UI.Measure = Measure;
            Ruler = new MeasureRuler();
            UI.Ruler = Ruler;
            Diagnostics = new SceneDiagnostics();
            UI.Diagnostics = Diagnostics;
            UI.TerrainBrush = Terrain.BrushSettings;
            Blocks = new ModelBlocks();
            FaceDrag = new ModelFaceDrag();
            People = new CharacterPalette();
            Handles = new WorldMoveHandles();
            History = Owner.GetWorldEditHistory();
            Lots = new SceneLots(History);
            Group = new SceneGroup();
            Playtests = new ScenePlaytests(TextPrompt);
            Visibility = new SceneVisibility();
            if (MapManager.Clock.Weather == null)
            {
                MapManager.Clock.Weather = new WorldWeather();
            }
            Environment = new EnvironmentPage(MapManager.Clock.Weather, History, TextPrompt);
            UI.EnvironmentTab = Environment;
            Logic = new LogicPage(History, TextPrompt);
            UI.LogicTab = Logic;
            ListRows = new List<string>();
            PickedThrough = new ScenePickThrough();
            Box = new SceneBoxSelection();
            Placement = new PiecePlacement();
            Grab = new PieceGrab();
            Hierarchy = new SceneHierarchy(Visibility, SelectionFilter);
        }

        public override void OnSelect()
        {
            if (Camera == null && GameScreen.GraphicsDevice != null)
            {
                StartChunk = Owner.Cursor.CurrentMapInfo;
                StartPoint = Owner.Cursor.LocalPosition;
                PlayerCharacter Player = Owner.Session.Controlled;
                if (Player != null && Player.SharedMapContex != null && Player.SharedMapContex.CurrentMapInfo != null)
                {
                    Vector3 Feet = Player.Position;
                    Owner.Cursor.Place(Player.SharedMapContex.CurrentMapInfo, new Vector3(Feet.X, Feet.Z, Feet.Y));
                }
                Focus = Owner.Cursor.WorldPosition;
                Camera = new LifeSimFreeCamera(GameScreen.GraphicsDevice, Owner);
                Camera.Aim(Focus);
            }
            Input.Open(Owner);
            BuildRows();
        }

        // Describes the page, the status line and the selected pieces for RemoteControlServer's /state.
        public void WriteInspection(StringBuilder Report)
        {
            Report.AppendLine("  World editor: page " + Page + ", status \"" + Message + "\"");
            Report.AppendLine("  Selected pieces: " + Group.DicSelected.Count);
            foreach (PlacedPiece SelectedPiece in Group.DicSelected.Keys)
            {
                string BuildingName = "no building";
                if (SelectedPiece.Structure != null)
                {
                    BuildingName = SelectedPiece.Structure.DisplayName;
                }

                string Reference = "";
                if (SelectedPiece == Group.Reference)
                {
                    Reference = ", reference";
                }

                BoxVolume Body = SelectedPiece.Body;
                Report.AppendLine("    " + SceneHierarchy.GetPieceName(SelectedPiece) + " in " + BuildingName + ": position " + RemoteControlServer.FormatVector(Body.Position) + ", yaw "
                    + MathHelper.ToDegrees(Body.Angle).ToString("0.0") + ", floor " + Body.Floor + Reference);
            }
        }

        bool Filter(string Text)
        {
            return Text.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        void RestoreSceneView(SceneHierarchyView View)
        {
            Search = View.Search;
            UI.First = View.First;
            Hierarchy.RestoreBranches(View);
            UI.SceneToolsOpen = false;
            Typing = false;
            BuildRows();
            Layout();
        }

        // The folders the page list is grouped in: assets, characters and trees. Null on the other pages, and while Assets shows packages.
        TagFolders GetPageFolders()
        {
            if (Page == Pages.Assets && !Sharing.ShowingPackages)
            {
                return Assets.Folders;
            }
            if (Page == Pages.Characters)
            {
                return People.Folders;
            }
            if (Page == Pages.Trees)
            {
                return Trees.Folders;
            }
            return null;
        }

        void BuildRows()
        {
            if (SceneHouse != null && !SceneHouse.Alive)
            {
                foreach (Structure Current in WorldStream.Structures.Structures)
                {
                    if (Current.Id == SceneHouse.Id)
                    {
                        SceneHouse = Current;
                        break;
                    }
                }
            }
            ListRows.Clear();
            Hierarchy.Clear();
            Playtests.ClearRows();
            switch (Page)
            {
                case Pages.Assets:
                    if (Sharing.ShowingPackages)
                    {
                        Sharing.AddRows(ListRows, Search);
                    }
                    else
                    {
                        Assets.AddRows(ListRows, Search);
                    }
                    break;

                case Pages.Trees:
                    Trees.AddRows(ListRows, Search);
                    break;

                case Pages.Terrain:
                    TerrainPage.AddRows(ListRows, Search);
                    break;

                case Pages.Model:
                    foreach (string Tool in ModelBlocks.Tools)
                    {
                        if (Filter(Tool))
                        {
                            ListRows.Add(Tool);
                        }
                    }
                    break;

                case Pages.Scene:
                    RefreshSceneSelection();
                    CatalogLinkLookup.FindLocalChanges(DicLinkStateByPiece);
                    Hierarchy.Build(ListRows, Search, Owner.Cursor.CurrentMapInfo, SceneHouse, SceneLot);
                    Playtests.AddRows(ListRows, Search, SceneHouse, Hierarchy);
                    break;

                case Pages.Characters:
                    People.AddRows(ListRows, Search);
                    break;

                case Pages.Environment:
                    Environment.AddRows(ListRows, Search);
                    break;

                case Pages.Logic:
                    Logic.AddRows(ListRows, Search);
                    break;

                case Pages.World:
                    WorldTab.AddRows(ListRows, Search);
                    break;

                case Pages.RemoteControl:
                    RemoteControl.AddRows(ListRows, Search);
                    break;
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            AmbienceListener.Place(Focus);
            if (WorldTab.Region.IsRunning())
            {
                UpdateRegionRegeneration();
                Owner.EndKeys();
                return;
            }
            ControllerHelper Pad = Owner.GetEditorPad();
            MouseState MouseNow = Mouse.GetState();
            KeyboardState KeysNow = Keyboard.GetState();
            bool PadWasActive = Input.IsPadActive();
            if (Input.ChooseDevice(Owner, Pad, MouseNow, KeysNow))
            {
                // The gamepad was disconnected in the middle of an edit.
                if (PadWasActive && Pad == null)
                {
                    FinishStroke();
                    ClearDrag();
                    People.Template = null;
                    Terrain.Water.Cancel();
                }
                if (Box.Dragging)
                {
                    CancelBoxSelection();
                }
            }

            ControllerPan = Vector2.Zero;
            TextPrompt.PadActive = Input.IsPadActive();
            if (!Input.IsPadActive())
            {
                Input.SetFocusing(false);
            }
            if (Input.IsPadActive())
            {
                ReadControllerFrame(gameTime, Pad);
            }
            else if (Owner.OwnsKeyboard)
            {
                ReadFrame(gameTime, MouseNow, KeysNow);
            }
            Owner.EndKeys();
        }

        // The gamepad stands in for the keyboard shortcuts through the buttons bound to them, and B is Esc. View turns on focus, where the
        // d-pad moves the cursor from button to button and B leaves focus. While a shortcut waits for its new button, the pad only binds it.
        void ReadControllerFrame(GameTime Time, ControllerHelper Pad)
        {
            if (ShortcutPanel.Open && ShortcutPanel.Capture == ShortcutList.Captures.PadButton)
            {
                string Bound = ShortcutPanel.CapturePadButton(Pad, Shortcuts);
                if (Bound.Length > 0)
                {
                    Message = Bound;
                }
                Input.ReadPadPointer(Pad, Owner.Pane, Time);
                Layout();
                return;
            }
            if (Pad.IsButtonPressed(Buttons.Back))
            {
                Input.SetFocusing(!Input.IsFocusing());
                Message = "Button focus off.";
                if (Input.IsFocusing())
                {
                    Message = "Button focus: the d-pad moves between buttons, A presses, B or View leaves.";
                }
            }
            bool LeavesFocus = Input.IsFocusing() && Pad.IsButtonPressed(Buttons.B);
            if (LeavesFocus)
            {
                Input.SetFocusing(false);
                Message = "Button focus off.";
            }
            MouseState MouseNow = Input.ReadPadPointer(Pad, Owner.Pane, Time);
            if (Input.IsFocusing())
            {
                MoveFocus(Pad, MouseNow);
                MouseNow = Input.ReadPadPointer(Pad, Owner.Pane, Time);
            }
            List<Keys> ListHeldKeys = new List<Keys>();
            if (Pad.IsButtonDown(Buttons.B) && !LeavesFocus && !Input.IsFocusing())
            {
                ListHeldKeys.Add(Keys.Escape);
            }
            else if (!Typing && !Input.IsFocusing() && !TextPrompt.Keyboard.IsOpen())
            {
                Shortcuts.AddPadKeys(Pad, ListHeldKeys);
            }
            KeyboardState KeysNow = new KeyboardState(ListHeldKeys.ToArray());
            if (!Pad.IsButtonDown(Buttons.B) && !TerrainDigging.Busy && MouseNow.LeftButton == ButtonState.Released && Input.PreviousMouse.LeftButton == ButtonState.Released)
            {
                int Step = 0;
                if (Pad.IsButtonPressed(Buttons.RightShoulder))
                {
                    Step++;
                }
                if (Pad.IsButtonPressed(Buttons.LeftShoulder))
                {
                    Step--;
                }
                if (Step != 0 && !UI.BoxSelectOpen && Group.PendingName == null && !WorldTab.IsAsking() && !Playtests.IsNaming() && BuildingNameInput == null && Playtests.Steps.Test == null
                    && UI.Timeline == null && UI.Links == null && UI.Replacement == null && UI.PointTool == null && UI.TransformInspector == null
                    && !MapManager.ScenePlay.Choosing)
                {
                    int Count = Enum.GetValues<Pages>().Length;
                    FinishStroke();
                    ClearDrag();
                    People.Template = null;
                    Typing = false;
                    SwitchPage((Convert.ToInt32(Page) + Count + Step) % Count);
                }
            }
            Vector2 Stick = Pad.RightStickPosition();
            if (Stick.LengthSquared() > .01f)
            {
                ControllerPan = new Vector2(Stick.X, -Stick.Y);
            }
            ReadFrame(Time, MouseNow, KeysNow);
        }

        // Moves the cursor onto the nearest enabled button in the direction pressed on the d-pad, the panels laid out for this frame first.
        void MoveFocus(ControllerHelper Pad, MouseState MouseNow)
        {
            Point Direction = Point.Zero;
            if (Pad.IsButtonPressed(Buttons.DPadUp))
            {
                Direction = new Point(0, -1);
            }
            else if (Pad.IsButtonPressed(Buttons.DPadDown))
            {
                Direction = new Point(0, 1);
            }
            else if (Pad.IsButtonPressed(Buttons.DPadLeft))
            {
                Direction = new Point(-1, 0);
            }
            else if (Pad.IsButtonPressed(Buttons.DPadRight))
            {
                Direction = new Point(1, 0);
            }
            if (Direction == Point.Zero)
            {
                return;
            }
            Layout();
            Point Pointer = new Point(MouseNow.X - Owner.Pane.X, MouseNow.Y - Owner.Pane.Y);
            Input.PlacePadPointer(UI.GetFocusNeighbour(Pointer, Direction));
        }

        internal void ReadFrame(GameTime Time, MouseState Mouse, KeyboardState KeysDown)
        {
            Visibility.ClearLocksFromPreviousWorld();
            if (Camera == null || Owner.Pane.Width <= 0 || Owner.Pane.Height <= 0)
            {
                return;
            }
            if (MapManager.ScenePlay.Resuming)
            {
                CancelBoxSelection();
                Input.PreviousMouse = Mouse;
                Input.PreviousKeys = KeysDown;
                MapManager.ScenePlay.Resuming = Mouse.LeftButton == ButtonState.Pressed || KeysDown.IsKeyDown(Keys.F1) || KeysDown.IsKeyDown(Keys.Escape);
                return;
            }
            if (TextPrompt.Keyboard.IsOpen())
            {
                ReadScreenKeyboard(Mouse, KeysDown);
                Input.PreviousKeys = KeysDown;
                Input.PreviousMouse = Mouse;
                return;
            }
            if (HasAnsweredSearch())
            {
                BuildRows();
            }
            if (BuildingNameInput != null)
            {
                if (BuildingNameInput.IsCompleted)
                {
                    if (BuildingNameInput.IsCompletedSuccessfully && BuildingNameInput.Result != null)
                    {
                        BuildingNameEdit Edit = new BuildingNameEdit(RenamingHouse, BuildingNameInput.Result);
                        if (Edit.Switch())
                        {
                            History.Add(Edit);
                            BuildRows();
                            Message = "Building renamed to " + RenamingHouse.DisplayName + ".";
                        }
                    }
                    RenamingHouse = null;
                    BuildingNameInput = null;
                }
                Input.PreviousKeys = KeysDown;
                Input.PreviousMouse = Mouse;
                return;
            }
            if (Environment.Grounds.IsNaming())
            {
                Message = Environment.Grounds.ReadName();
                Input.PreviousKeys = KeysDown;
                Input.PreviousMouse = Mouse;
                return;
            }
            if (Playtests.IsNaming())
            {
                if (Playtests.SaveAnsweredName())
                {
                    BuildRows();
                    UI.First = 0;
                }
                Input.PreviousKeys = KeysDown;
                Input.PreviousMouse = Mouse;
                return;
            }
            if (Logic.IsAsking())
            {
                string AnswerMessage;
                if (Logic.HasAnswered(out AnswerMessage))
                {
                    if (AnswerMessage.Length > 0)
                    {
                        Message = AnswerMessage;
                    }
                    BuildRows();
                }
                Input.PreviousKeys = KeysDown;
                Input.PreviousMouse = Mouse;
                return;
            }
            if (Sharing.IsNaming())
            {
                string RenameMessage;
                if (Sharing.HasAnsweredRename(out RenameMessage))
                {
                    if (RenameMessage.Length > 0)
                    {
                        Message = RenameMessage;
                        SelectedRow = "";
                    }
                    BuildRows();
                }
                Input.PreviousKeys = KeysDown;
                Input.PreviousMouse = Mouse;
                return;
            }
            if (CheckpointNameInput != null)
            {
                if (CheckpointNameInput.IsCompleted)
                {
                    string CheckpointName = CheckpointNameInput.GetAwaiter().GetResult();
                    CheckpointNameInput = null;
                    SaveCheckpoint(CheckpointName);
                }
                Input.PreviousKeys = KeysDown;
                Input.PreviousMouse = Mouse;
                return;
            }
            if (WorldTab.IsNaming())
            {
                string ViewName;
                CameraBookmark Original;
                if (WorldTab.HasAnsweredName(out ViewName, out Original))
                {
                    SaveBookmark(ViewName, Original);
                }
                Input.PreviousKeys = KeysDown;
                Input.PreviousMouse = Mouse;
                return;
            }
            if (TerrainDigging.Busy)
            {
                CancelBoxSelection();
                WaitingForDig = true;
                Message = TerrainDigging.Status;
                Input.PreviousMouse = Mouse;
                Input.PreviousKeys = KeysDown;
                return;
            }
            if (WaitingForDig)
            {
                WaitingForDig = false;
                Message = TerrainDigging.Status;
            }
            if (Suspended)
            {
                CancelBoxSelection();
                Suspended = false;
                Input.PreviousMouse = Mouse;
                Input.PreviousKeys = KeysDown;
                BuildRows();
            }
            // The run's pace applies while a route or playtest runs; its timeouts count the seconds the world actually ran.
            if (Playtests.Route.Mode == SceneRoute.Modes.Running)
            {
                MapManager.Pace.Active = true;
            }
            else if (MapManager.Pace.Active)
            {
                MapManager.Pace.Reset();
                Playtests.Spawn.Placing = false;
            }
            if (Page == Pages.Scene && Playtests.Route.Mode != SceneRoute.Modes.Off)
            {
                Playtests.Route.Refresh(MapManager, History.Revision, MapManager.Pace.SimulatedSeconds);
            }
            if (Page == Pages.Scene && Playtests.Runner.Advance(Playtests.Route, MapManager, History.Revision))
            {
                BuildRows();
            }
            if (Page == Pages.Scene && Hierarchy.ListedChunk != Owner.Cursor.CurrentMapInfo)
            {
                BuildRows();
            }
            if (Page == Pages.Environment && Environment.Weather.ListedRevision != MapManager.Clock.Weather.ZoneRevision)
            {
                Environment.Weather.Reconcile();
                BuildRows();
            }
            if (Page == Pages.Logic)
            {
                string TestMessage = Logic.CheckTest(History.Revision);
                if (TestMessage.Length > 0)
                {
                    Message = TestMessage;
                }
            }
            if (Page == Pages.Logic && Logic.NeedsRows())
            {
                Logic.Reconcile();
                BuildRows();
            }
            if (Page == Pages.RemoteControl && RemoteControl.HasUnlistedLog())
            {
                BuildRows();
            }
            ShiftHeld = KeysDown.IsKeyDown(Keys.LeftShift) || KeysDown.IsKeyDown(Keys.RightShift);
            Input.Pointer = new Point(Mouse.X - Owner.Pane.X, Mouse.Y - Owner.Pane.Y);
            Layout();
            bool Down = Mouse.LeftButton == ButtonState.Pressed;
            bool Press = Down && Input.PreviousMouse.LeftButton == ButtonState.Released;
            bool Release = !Down && Input.PreviousMouse.LeftButton == ButtonState.Pressed;
            int Wheel = Mouse.ScrollWheelValue - Input.PreviousMouse.ScrollWheelValue;
            bool InView = UI.View.Contains(Input.Pointer) && !UI.IsOverPerformance(Input.Pointer) && !UI.IsOverTreeGraph(Input.Pointer);
            float Seconds = Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds);
            if (Press && DraggedEdge == EditorPanelLayout.Edges.None)
            {
                DraggedEdge = UI.GetPanelEdge(Input.Pointer);
            }
            if (DraggedEdge != EditorPanelLayout.Edges.None)
            {
                if (Down)
                {
                    UI.DragPanelEdge(DraggedEdge, Input.Pointer);
                }
                else
                {
                    DraggedEdge = EditorPanelLayout.Edges.None;
                }
                Input.PreviousMouse = Mouse;
                Input.PreviousKeys = KeysDown;
                return;
            }
            if (ReadModalFrame(Mouse, KeysDown, Press, Release, Wheel, InView, Seconds))
            {
                Input.PreviousMouse = Mouse;
                Input.PreviousKeys = KeysDown;
                return;
            }
            Lots.Reconcile();
            Environment.Weather.Reconcile();
            if (People.Selected != null && People.Selected.Movement.ResidentChunk == null && !Owner.Session.Assigned.Contains(People.Selected))
            {
                People.Selected = null;
            }
            if (ShortcutPanel.Open && ShortcutPanel.Capture == ShortcutList.Captures.Key)
            {
                string Bound = ShortcutPanel.CaptureKey(KeysDown, Input, Shortcuts);
                if (Bound.Length > 0)
                {
                    Message = Bound;
                }
                Layout();
                Input.PreviousMouse = Mouse;
                Input.PreviousKeys = KeysDown;
                return;
            }
            if (!ShortcutPanel.Open && Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Play))
            {
                Play();
                return;
            }
            if (Input.Pressed(KeysDown, Keys.Escape))
            {
                PressEscape();
                Input.PreviousMouse = Mouse;
                Input.PreviousKeys = KeysDown;
                return;
            }
            if (Entrance != null && Entrance.EditingSeed)
            {
                Entrance.ReadSeed(KeysDown, Input.PreviousKeys);
            }
            else if (Page == Pages.Environment && Environment.Weather.Mode == WeatherEditor.Modes.Name)
            {
                Environment.Weather.Rename(KeysDown, Input.PreviousKeys);
                if (Environment.Weather.Mode != WeatherEditor.Modes.Name)
                {
                    BuildRows();
                }
            }
            else if (Lots.Mode == SceneLots.Modes.Name || Lots.Mode == SceneLots.Modes.Price)
            {
                Lots.Type(KeysDown, Input.PreviousKeys);
                if (Lots.Mode == SceneLots.Modes.Edit)
                {
                    BuildRows();
                }
            }
            else if (ShortcutPanel.Open && ShortcutPanel.Typing)
            {
                bool Finished;
                ShortcutPanel.Search = TypeText(ShortcutPanel.Search, KeysDown, out Finished);
                ShortcutPanel.FirstRow = 0;
                ShortcutPanel.Typing = !Finished;
            }
            else if (Validation.IsOpen() && Validation.Filter.Typing)
            {
                ReadIssueSearch(KeysDown);
            }
            else if (Typing)
            {
                ReadSearch(KeysDown);
            }
            else
            {
                if (ReadShortcuts(KeysDown))
                {
                    return;
                }

                bool Control = KeysDown.IsKeyDown(Keys.LeftControl) || KeysDown.IsKeyDown(Keys.RightControl);
                if (!Grab.Grabbing && !Control)
                {
                    if (Page == Pages.Scene && !UI.PickThroughOpen && Lots.Mode == SceneLots.Modes.Off && ShiftHeld && Placement.Name == null && InView && Wheel != 0)
                    {
                        Group.Radius = Math.Clamp(Group.Radius + Wheel / 15f, 0f, 128f);
                        Wheel = 0;
                    }
                    if (Page == Pages.Trees && ShiftHeld && InView && Wheel != 0)
                    {
                        Trees.ChangeRadius(Wheel);
                        Wheel = 0;
                    }
                    Navigate(Mouse, KeysDown, InView, Wheel, Seconds);
                }
            }
            if (Wheel != 0 && Input.Pointer.X >= 0 && Input.Pointer.X < UI.View.X)
            {
                UI.ScrollRows(-Math.Sign(Wheel) * 3);
                Layout();
            }
            else if (Wheel != 0 && Page == Pages.Characters && Input.Pointer.X >= UI.View.Right)
            {
                if (People.Selected != null && People.Inspector.Page != ResidentInspector.Pages.Roster)
                {
                    People.Inspector.First -= Math.Sign(Wheel) * 3;
                }
                else
                {
                    UI.FirstAssignment -= Math.Sign(Wheel) * 3;
                }
                Layout();
            }
            if (Page == Pages.Scene && Playtests.Route.Following && Playtests.Route.RunPerson != null)
            {
                ViewPerson(Playtests.Route.RunPerson);
            }
            Camera.Aim(Focus);
            bool EditRiver = Terrain.EditsRiver(KeysDown.IsKeyDown(Keys.LeftShift) || KeysDown.IsKeyDown(Keys.RightShift));
            People.Hover = null;
            if (UI.PickThroughOpen && (!CanPickThrough() || !PickThroughViewCurrent()))
            {
                Layout();
            }
            bool PickingSelection = Visibility.HasLocks && CanPickThrough();
            HasHit = InView && !UI.PickThroughOpen && PickAtScreenPoint(new Point(Mouse.X, Mouse.Y), EditRiver, out Hit, null, PickingSelection);
            if (Ruler.Active)
            {
                Ruler.SetHover(Hit, HasHit);
            }
            if (Page == Pages.Trees)
            {
                Trees.AimPointer(HasHit, Hit);
            }
            if (HasHit)
            {
                if (Lots.Mode != SceneLots.Modes.Off)
                {
                    Lots.Aim(new Vector2(Hit.WorldPosition.X, Hit.WorldPosition.Z));
                }
                if (Page == Pages.Environment)
                {
                    Environment.Weather.Aim(Hit.WorldPosition);
                }
                if (Page == Pages.Logic)
                {
                    Logic.AreaTool.Aim(Hit.WorldPosition);
                }
            }
            if (Page == Pages.Characters)
            {
                People.Aim(HasHit, Hit, MapManager.UpdatedMaps);
            }
            if (Target != null && !Grab.Grabbing && !UI.PickThroughOpen)
            {
                Handles.Project(LocalPane(), UI.View, Pivot(), Projection(), Camera.View);
            }
            if (Press && PressMouse(Mouse, KeysDown, InView))
            {
                Input.PreviousMouse = Mouse;
                Input.PreviousKeys = KeysDown;
                return;
            }
            if (Page == Pages.Trees)
            {
                Trees.Paint(Down, HasHit);
            }
            if (Page == Pages.Logic)
            {
                Logic.Drag(Down, UI.ToUnits(Input.Pointer));
            }
            Terrain.Drag(Down, HasHit, Hit, Input.Pointer, Seconds);
            if (FaceDrag.Dragging && MapCursor.TryScreenRay(new Viewport(Owner.Pane), Camera.View, Projection(), new Vector2(Mouse.X, Mouse.Y), out Ray FaceRay, out float FaceRayLength))
            {
                FaceDrag.Drag(FaceRay, Grid);
                Message = FaceDrag.GetStatus();
            }
            if (Release)
            {
                Terrain.Release();
                Lots.Release(HasHit, Input.Pointer);
                if (Page == Pages.Environment)
                {
                    Environment.Weather.Release(HasHit && InView);
                    BuildRows();
                }
                if (Page == Pages.Logic)
                {
                    string ReleaseMessage = Logic.Release(HasHit && InView, Floor);
                    if (ReleaseMessage.Length > 0)
                    {
                        Message = ReleaseMessage;
                    }
                    BuildRows();
                }
            }
            Placement.Preview = null;
            if (Placement.Name != null && HasHit && Group.Copies == null && !Placement.PlacesHouse())
            {
                PreviewFurniture();
            }
            if (Grab.DraggingAxis)
            {
                Grab.DragAxis(Handles.Offset(Input.Pointer, Grid, MoveGridSpacing()), Page == Pages.Scene && Grid);
            }
            else if (Grab.Grabbing && HasHit)
            {
                Grab.DragOnPlane(Input.Pointer, new Viewport(Owner.Pane), Camera.View, Projection(), new Vector2(Mouse.X, Mouse.Y), Grid, MoveGridSpacing());
            }
            if (Mounting() && Grab.MovedMouse)
            {
                Grab.MountPlan = null;
                if (HasHit)
                {
                    Message = Grab.PreviewMount((FurnitureItem)Target, TargetChunk, Hit, Group, Owner.Session, Grid, SceneGridSpacing);
                }
            }
            if (Release)
            {
                ReleaseMouse(InView);
            }
            Input.PreviousMouse = Mouse;
            Input.PreviousKeys = KeysDown;
        }

        // What Escape does next: the innermost open tool it closes, the drag or edit it cancels, or leaving the editor.
        EditorEscape.Steps GetEscapeStep()
        {
            if (ShortcutPanel.Open)
            {
                return EditorEscape.Steps.CloseShortcutList;
            }
            if (UI.HistoryOpen)
            {
                return EditorEscape.Steps.CloseHistory;
            }
            if (UI.PickThroughOpen)
            {
                return EditorEscape.Steps.ClosePickThrough;
            }
            if (FaceDrag.Dragging)
            {
                return EditorEscape.Steps.CancelFacePush;
            }
            if (Page == Pages.Scene && Ruler.Active && !Typing)
            {
                return EditorEscape.Steps.CloseRuler;
            }
            if (Page == Pages.Scene && Validation.IsOpen() && Validation.Filter.Typing)
            {
                return EditorEscape.Steps.StopIssueSearch;
            }
            if (Page == Pages.Scene && (PickingPivot || Mirror.Open) && !Typing)
            {
                return EditorEscape.Steps.CancelPivotOrMirror;
            }
            if (Page == Pages.Scene && Interior.IsOpen() && !Typing)
            {
                return EditorEscape.Steps.CloseInteriorCheck;
            }
            if (Page == Pages.Scene && Validation.IsOpen() && !Typing)
            {
                return EditorEscape.Steps.CloseValidation;
            }
            if (Page == Pages.Scene && Emitter.IsOpen() && !Typing)
            {
                return EditorEscape.Steps.CloseEmitter;
            }
            if (Page == Pages.Scene && Material.IsOpen() && !Typing)
            {
                return EditorEscape.Steps.CloseMaterial;
            }
            if (Page == Pages.Scene && SelectionSets.Open && !Typing)
            {
                return EditorEscape.Steps.CloseSelectionSets;
            }
            if (Page == Pages.Scene && UI.SceneToolsOpen && !Typing)
            {
                return EditorEscape.Steps.CloseSceneTools;
            }
            if (Page == Pages.Scene && !Typing && Playtests.Route.Mode != SceneRoute.Modes.Off && !Grab.Grabbing && Placement.Name == null)
            {
                return EditorEscape.Steps.CancelPlaytest;
            }
            if (Entrance != null && (Entrance.EditingSeed || Entrance.Confirming || Entrance.ChoosingDrawing))
            {
                return EditorEscape.Steps.ResetEntrance;
            }
            if (Page == Pages.Characters && !Typing && People.Inspector.Page != ResidentInspector.Pages.Roster && People.Template == null)
            {
                return EditorEscape.Steps.BackToRoster;
            }
            if (Page == Pages.Environment && Environment.Weather.Mode != WeatherEditor.Modes.Select)
            {
                return EditorEscape.Steps.CancelWeatherEdit;
            }
            if (Page == Pages.Environment && Environment.Sea.Open)
            {
                return EditorEscape.Steps.CloseSeaColors;
            }
            if (Page == Pages.Environment && Environment.Meadows.Open)
            {
                return EditorEscape.Steps.CloseGrassZones;
            }
            if (Page == Pages.Environment && Environment.Grounds.Open)
            {
                return EditorEscape.Steps.CloseGrounds;
            }
            if (Page == Pages.Logic && Logic.IsBusy())
            {
                return EditorEscape.Steps.CancelLogicEdit;
            }
            if (Lots.Mode != SceneLots.Modes.Off && !Typing)
            {
                return EditorEscape.Steps.CancelLotEdit;
            }
            if (People.DraggedAssignment != null)
            {
                return EditorEscape.Steps.CancelSlotDrag;
            }
            if (People.Template != null)
            {
                return EditorEscape.Steps.CancelCharacterPlacement;
            }
            if (Trees.Dragging)
            {
                return EditorEscape.Steps.CancelTreeStroke;
            }
            if (Placement.Name != null)
            {
                return EditorEscape.Steps.CancelPlacement;
            }
            if (Grab.Grabbing)
            {
                return EditorEscape.Steps.CancelMove;
            }
            if (Typing)
            {
                return EditorEscape.Steps.StopTyping;
            }
            if (Terrain.HasDraft())
            {
                return EditorEscape.Steps.DiscardTerrainDraft;
            }
            return EditorEscape.Steps.Leave;
        }

        // Escape closes the innermost open tool, cancels the drag or edit in progress, or leaves the editor.
        void PressEscape()
        {
            switch (GetEscapeStep())
            {
                case EditorEscape.Steps.CloseShortcutList:
                    ShortcutPanel.Toggle();
                    break;

                case EditorEscape.Steps.CloseHistory:
                    UI.HistoryOpen = false;
                    break;

                case EditorEscape.Steps.ClosePickThrough:
                    ClosePickThrough();
                    break;

                case EditorEscape.Steps.CancelFacePush:
                    FaceDrag.Cancel();
                    Message = "Face push cancelled.";
                    break;

                case EditorEscape.Steps.CloseRuler:
                    Message = Ruler.Toggle();
                    break;

                case EditorEscape.Steps.StopIssueSearch:
                    Validation.Filter.Typing = false;
                    break;

                case EditorEscape.Steps.CancelPivotOrMirror:
                    PickingPivot = false;
                    Mirror.Close();
                    Message = "Cancelled.";
                    break;

                case EditorEscape.Steps.CloseInteriorCheck:
                    Interior.Close();
                    break;

                case EditorEscape.Steps.CloseValidation:
                    Validation.Close();
                    break;

                case EditorEscape.Steps.CloseEmitter:
                    Emitter.Close();
                    break;

                case EditorEscape.Steps.CloseMaterial:
                    Material.Close();
                    break;

                case EditorEscape.Steps.CloseSelectionSets:
                    SelectionSets.Open = false;
                    break;

                case EditorEscape.Steps.CloseSceneTools:
                    UI.SceneToolsOpen = false;
                    break;

                case EditorEscape.Steps.CancelPlaytest:
                    Playtests.Cancel();
                    Message = "";
                    BuildRows();
                    break;

                case EditorEscape.Steps.ResetEntrance:
                    Entrance.Reset();
                    break;

                case EditorEscape.Steps.BackToRoster:
                    People.Inspector.Show(People.Selected, ResidentInspector.Pages.Roster);
                    break;

                case EditorEscape.Steps.CancelWeatherEdit:
                    Environment.Weather.Cancel();
                    break;

                case EditorEscape.Steps.CloseSeaColors:
                    Environment.Sea.Open = false;
                    break;

                case EditorEscape.Steps.CloseGrassZones:
                    Environment.Meadows.Open = false;
                    break;

                case EditorEscape.Steps.CloseGrounds:
                    Environment.Grounds.Open = false;
                    break;

                case EditorEscape.Steps.CancelLogicEdit:
                    Logic.Cancel();
                    Message = "";
                    BuildRows();
                    break;

                case EditorEscape.Steps.CancelLotEdit:
                    Lots.Cancel();
                    Message = Lots.Hint;
                    break;

                case EditorEscape.Steps.CancelSlotDrag:
                    ClearDrag();
                    Message = "Slot order unchanged.";
                    break;

                case EditorEscape.Steps.CancelCharacterPlacement:
                    People.Template = null;
                    Message = "Placement cancelled.";
                    break;

                case EditorEscape.Steps.CancelTreeStroke:
                    Trees.Cancel();
                    Message = "Tree stroke cancelled.";
                    break;

                case EditorEscape.Steps.CancelPlacement:
                    CancelEdit("Placement cancelled.");
                    break;

                case EditorEscape.Steps.CancelMove:
                    CancelEdit("Move cancelled.");
                    break;

                case EditorEscape.Steps.StopTyping:
                case EditorEscape.Steps.DiscardTerrainDraft:
                    CancelEdit(Terrain.GetHint());
                    break;

                default:
                    Play();
                    break;
            }
        }

        // Ends typing and drops the placement, move or terrain draft in progress.
        void CancelEdit(string CancelMessage)
        {
            Message = CancelMessage;
            Typing = false;
            Terrain.CancelDrafts();
            FinishStroke();
            ClearDrag();
        }

        // The keyboard shortcuts of the pages. Returns true when a slot key left the editor for that character.
        bool ReadShortcuts(KeyboardState KeysDown)
        {
            if (Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.ShortcutList))
            {
                Message = ShortcutPanel.Toggle();
            }
            if (ShortcutPanel.Open)
            {
                return false;
            }
            bool Control = KeysDown.IsKeyDown(Keys.LeftControl) || KeysDown.IsKeyDown(Keys.RightControl);
            bool Redo = Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Redo);
            if (Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Undo) || Redo)
            {
                FinishStroke();
                ClearDrag();
                StepHistory(Redo);
            }
            if (!Control && Page == Pages.Characters && People.DraggedAssignment == null && People.Template == null)
            {
                for (int N = 0; N < 9; N++)
                {
                    if (Input.Pressed(KeysDown, Keys.D1 + N) || Input.Pressed(KeysDown, Keys.NumPad1 + N))
                    {
                        if (Owner.Session.TrySelectSlot(N + 1))
                        {
                            Owner.Session.CloseAdmin();
                            AddToPanelListAndSelect(new ActionPanelTakeCharacter(Owner, MapManager, ListActionMenuChoice, Owner.Session.Controlled));
                            return true;
                        }
                        Message = "Slot " + (N + 1) + " is unavailable.";
                        break;
                    }
                }
            }
            if (Page == Pages.Environment && Environment.Weather.Selected != null && Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Delete))
            {
                Environment.Weather.Command(13);
                BuildRows();
            }
            if (Page == Pages.Logic && Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Delete))
            {
                Message = Logic.DeleteSelected();
                BuildRows();
            }
            if (Page == Pages.Scene && Lots.Mode == SceneLots.Modes.Off && !Grab.Grabbing && Placement.Name == null && Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Duplicate))
            {
                DuplicateScene();
            }
            if (Page == Pages.Scene && Lots.Mode == SceneLots.Modes.Off && !Grab.Grabbing && Placement.Name == null && Group.DicSelected.Count < 2
                && Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Delete))
            {
                DeletePiece();
            }
            if (Page == Pages.Model && Placement.Name == null && Blocks.Owns(Target))
            {
                if (Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Duplicate))
                {
                    DuplicateBlock();
                }
                else if (Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Delete))
                {
                    DeletePiece();
                }
                else if (Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Rotate))
                {
                    Transform(Vector3.Zero, MathHelper.PiOver4);
                }
                else if (Input.Pressed(KeysDown, Keys.D1) || Input.Pressed(KeysDown, Keys.D2) || Input.Pressed(KeysDown, Keys.D3))
                {
                    int Axis = 0;
                    if (Input.Pressed(KeysDown, Keys.D2))
                    {
                        Axis = 1;
                    }
                    if (Input.Pressed(KeysDown, Keys.D3))
                    {
                        Axis = 2;
                    }
                    int Direction = Axis * 2;
                    if (KeysDown.IsKeyUp(Keys.LeftShift) && KeysDown.IsKeyUp(Keys.RightShift))
                    {
                        Direction++;
                    }
                    ResizeBlock(Direction);
                }
            }
            if (Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.ToggleGrid))
            {
                Grid = !Grid;
            }
            bool FloorDown = Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.FloorDown);
            if (Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.FloorUp) || FloorDown)
            {
                int Step = 1;
                if (FloorDown)
                {
                    Step = -1;
                }
                if (Page == Pages.Terrain && Terrain.UsesWaterLevel())
                {
                    Terrain.Water.AdjustLevel(Step);
                }
                else
                {
                    ChangeFloor(Step);
                }
            }
            if (Page == Pages.Scene && Target != null && !Visibility.IsLocked(Target) && Placement.Name == null && !Grab.Grabbing
                && Lots.Mode == SceneLots.Modes.Off && Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Rotate))
            {
                float Turn = SceneTurn();
                if (ShiftHeld)
                {
                    Turn = -Turn;
                }
                Transform(Vector3.Zero, Turn);
            }
            if (Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Rotate) && Placement.Name != null)
            {
                float Turn = WallPlan.RotationStep(Placement.Name, Grid);
                if (Page == Pages.Scene && Group.Copies != null)
                {
                    Turn = CopyTurn();
                }
                Placement.Rotate(Turn);
            }
            if (Placement.Name != null && WallPlan.CanPlaceOverhead(Placement.Name) && Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Overhead))
            {
                Placement.ToggleOverhead();
            }
            if (Placement.Name != null && Page != Pages.Model && WallPlan.CanRepeat(Placement.Name) && Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.RepeatAlongEdge))
            {
                Placement.ToggleRepeat();
                Message = "Single piece placement.";
                if (Placement.Repeating)
                {
                    Message = "Repeat along edge. Click where the row starts, then where it ends.";
                }
            }
            if (Placement.RepeatsAlongEdge() && Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.NarrowerGap))
            {
                Placement.ChangeRepeatGap(-1);
            }
            if (Placement.RepeatsAlongEdge() && Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.WiderGap))
            {
                Placement.ChangeRepeatGap(1);
            }
            if (Shortcuts.IsPressed(KeysDown, Input, EditorShortcuts.Actions.Frame) && Target != null)
            {
                FrameSceneSelection();
            }
            if (Page == Pages.Terrain)
            {
                string KeyMessage = Terrain.ReadKeys(KeysDown, Input, History);
                if (KeyMessage != "")
                {
                    Message = KeyMessage;
                }
            }
            return false;
        }

        // A click in the panel or the view. Returns true when a running playtest ignores the click and the frame ends.
        bool PressMouse(MouseState Mouse, KeyboardState KeysDown, bool InView)
        {
            EditorButton Button = UI.At(Input.Pointer);
            SceneHierarchyView PreviousView = null;
            if (Page == Pages.Scene && Lots.Mode == SceneLots.Modes.Off && ((Button == null && InView) || (Button != null && Button.Control == EditorControls.Row)))
            {
                PreviousView = Hierarchy.GetView(Search, UI.First);
            }
            Typing = false;
            if (ShortcutPanel.Open && Button == null)
            {
                return false;
            }
            if (Button != null)
            {
                if (Group.Copies == null || (Button.Control != EditorControls.RotateCopy && Button.Control != EditorControls.Snap))
                {
                    ClearDrag();
                }
                People.Template = null;
                Activate(Button);
            }
            else if (UI.PickThroughOpen && InView && Mouse.RightButton == ButtonState.Released)
            {
                PickThrough(new Point(Mouse.X, Mouse.Y), -1);
            }
            else if (Page == Pages.Scene && InView && Ruler.Active)
            {
                Message = Ruler.AddPoint();
                return true;
            }
            else if (Page == Pages.Scene && InView && PickingPivot)
            {
                if (HasHit)
                {
                    PlacePivot();
                }
            }
            else if (Page == Pages.Scene && InView && Playtests.Spawn.Placing)
            {
                if (HasHit)
                {
                    Message = Playtests.Spawn.Place(Hit, MapManager, Playtests.Runner);
                }
                return true;
            }
            else if (Page == Pages.Scene && InView && Playtests.Route.Mode != SceneRoute.Modes.Off)
            {
                if (Playtests.Runner.Current != null)
                {
                    return true;
                }
                if (Playtests.Route.Mode == SceneRoute.Modes.Start)
                {
                    if (HasHit && People.Hover != null)
                    {
                        Playtests.Route.PickPerson(People.Hover, Hit.Chunk);
                    }
                }
                else if (Playtests.Route.Mode == SceneRoute.Modes.Ground)
                {
                    if (HasHit)
                    {
                        Playtests.Route.PickStart(Hit);
                    }
                }
                else if (HasHit)
                {
                    Playtests.Route.PickDestination(Hit.Furniture, Hit.Chunk, MapManager, History.Revision);
                }
            }
            else if (Page == Pages.Trees && InView)
            {
                string TreeMessage = Trees.Press(HasHit, Hit, Mouse);
                if (TreeMessage.Length > 0)
                {
                    Message = TreeMessage;
                }
            }
            else if (Page == Pages.Environment && InView)
            {
                if (Environment.Press(HasHit))
                {
                    BuildRows();
                }
            }
            else if (Page == Pages.Logic && InView)
            {
                string PressMessage = Logic.Press(HasHit, Hit, People.Hover, UI.ToUnits(Input.Pointer));
                if (PressMessage.Length > 0)
                {
                    Message = PressMessage;
                }
                BuildRows();
            }
            else if (Page == Pages.Characters && InView)
            {
                if (People.Template == null)
                {
                    People.Selected = People.Hover;
                    Message = "Drag a character from the roster or click someone in the world.";
                }
            }
            else if (Lots.Mode != SceneLots.Modes.Off && HasHit)
            {
                Lots.Press(Hit, Input.Pointer, LocalPane(), Camera.View, Projection());
                BuildRows();
            }
            else if (InView && Target != null && Placement.Name == null && (Page == Pages.Assets || Page == Pages.Scene || (Page == Pages.Model && SelectedRow == "Select")) 
                && (Page != Pages.Scene || (!ShiftHeld && (!Group.Additive || Group.DicSelected.Count > 1))) && Handles.Grab(Input.Pointer))
            {
                if (UsesGroupTransform())
                {
                    Grab.DraggedGroup = new SceneTransformEdit(Group, TargetChunk, Owner.Session, "group transform", ScenePivotPiece());
                }
                Grab.StartAxisDrag(Input.Pointer);
            }
            else if (InView && Page == Pages.Scene && Placement.Name == null && (ShiftHeld || Group.Additive) && Lots.Mode == SceneLots.Modes.Off)
            {
                if (HasHit)
                {
                    if (Group.Radius > 0f)
                    {
                        Group.BrushFurniture(Hit, Floor, MapManager.UpdatedMaps, Visibility);
                        UpdateGroupTarget();
                    }
                    else
                    {
                        PlacedPiece Piece = Hit.Furniture;
                        if (Piece == null)
                        {
                            Piece = Hit.Building;
                        }
                        Group.Select(Piece, Hit.Chunk, true);
                        UpdateGroupTarget();
                    }
                    BuildRows();
                }
            }
            else if (Page != Pages.World && Placement.Name == null && HasHit && Mouse.RightButton == ButtonState.Released)
            {
                PressWorld(KeysDown.IsKeyDown(Keys.LeftShift) || KeysDown.IsKeyDown(Keys.RightShift));
            }
            Hierarchy.Remember(PreviousView, Search, UI.First);
            return false;
        }

        // Ends the drag: drops the placed asset, applies the move, or reorders the character slots.
        void ReleaseMouse(bool InView)
        {
            FinishStroke();
            if (FaceDrag.Dragging)
            {
                WorldEdit FaceEdit = FaceDrag.Finish();
                Message = "Drag a face of a block or brush prop to push or pull it.";
                if (FaceEdit != null)
                {
                    History.Add(FaceEdit);
                    Message = "Face moved.";
                }
                return;
            }
            if (People.DraggedAssignment != null)
            {
                EditorButton DestinationSlot = UI.At(Input.Pointer);
                if (DestinationSlot != null && DestinationSlot.Control == EditorControls.AssignedSlot)
                {
                    string AssignmentMessage = CharacterPalette.ChangeAssignment(Owner.Session.Assigned, People.DraggedAssignment, DestinationSlot.Value, History);
                    if (AssignmentMessage != "")
                    {
                        Message = AssignmentMessage;
                    }
                }
            }
            else if (Page == Pages.Characters && People.Template != null)
            {
                EditorButton Released = UI.At(Input.Pointer);
                if (HasHit)
                {
                    Message = People.Place(MapManager, Hit, History);
                }
                if (Released == null || Released.Control != EditorControls.Row || ListRows[Released.Value] != People.Template)
                {
                    People.Template = null;
                }
            }
            // A drop that fails keeps the asset in hand, so the player can try another spot. The status line says what blocked it.
            bool KeepPlacement = false;
            if (Placement.Name != null && HasHit)
            {
                if (Placement.WaitsForSpanStart(Page == Pages.Model))
                {
                    Placement.StartSpan(Hit.Chunk, CursorGround.From(Hit.LocalPosition));
                    Message = "Click the other end of the wall.  Esc cancels";
                    return;
                }
                string DroppedName = Placement.Name;
                KeepPlacement = !Drop();
                if (!KeepPlacement && Page == Pages.Assets)
                {
                    AssetPage.RememberUse(DroppedName);
                }
            }
            else if (Placement.Name != null && InView)
            {
                KeepPlacement = true;
                Message = "Nothing under the cursor to place on. Point at the ground or a surface, or cancel.";
            }
            else if (Grab.Grabbing && Grab.MovedMouse && InView && (Grab.DraggingAxis || HasHit))
            {
                if (Mounting())
                {
                    if (Grab.HasValidMount())
                    {
                        if (Grab.DraggedGroup.Switch())
                        {
                            History.Add(Grab.DraggedGroup);
                            Message = "Mounted the selection.";
                            UpdateGroupTarget();
                            BuildRows();
                        }
                        else
                        {
                            Message = "Move cancelled. Check the selection, destination chunk and floor.";
                        }
                    }
                }
                else
                {
                    Transform(Grab.MoveOffset, 0f);
                }
            }
            EditorButton ReleasedOn = UI.At(Input.Pointer);
            bool KeepCopy = Group.Copies != null && (InView || (ReleasedOn != null
                && (ReleasedOn.Control == EditorControls.Duplicate || ReleasedOn.Control == EditorControls.RotateCopy || ReleasedOn.Control == EditorControls.Snap
                || (Page == Pages.Assets && ReleasedOn.Control == EditorControls.Row))));
            if (!KeepPlacement && !KeepCopy
                && (Page != Pages.Model || Placement.Name == null || ReleasedOn == null || (ReleasedOn.Control != EditorControls.Row && ReleasedOn.Control != EditorControls.Duplicate)))
            {
                ClearDrag();
            }
        }

        // Reads the frame for the open dialog or tool that takes over the editor. Returns false when none is open.
        bool ReadModalFrame(MouseState Mouse, KeyboardState KeysDown, bool Press, bool Release, int Wheel, bool InView, float Seconds)
        {
            if (MapManager.ScenePlay.Choosing)
            {
                ReadScenePlayFrame(Mouse, KeysDown, Press, Wheel, InView);
                return true;
            }

            if (UI.TransformInspector != null)
            {
                ReadNumericTransform(KeysDown, Press);
                return true;
            }

            if (UI.PointTool != null)
            {
                ReadPointToolFrame(Mouse, KeysDown, Press, Wheel, InView, Seconds);
                return true;
            }

            if (UI.Replacement != null)
            {
                ReadReplacementFrame(Mouse, KeysDown, Press, Wheel, InView, Seconds);
                return true;
            }

            if (UI.Links != null)
            {
                ReadCatalogLinksFrame(Mouse, KeysDown, Press, Wheel, InView, Seconds);
                return true;
            }

            if (UI.CopyTest != null)
            {
                ReadPlaytestCopyFrame(Mouse, KeysDown, Press, Wheel, InView, Seconds);
                return true;
            }

            if (UI.Timeline != null)
            {
                ReadTimelineFrame(Mouse, KeysDown, Press, Wheel, InView, Seconds);
                return true;
            }

            if (Playtests.Steps.Test != null)
            {
                ReadStepEditorFrame(Mouse, KeysDown, Press, Wheel, InView, Seconds);
                return true;
            }

            if (WorldTab.DeletingView != null)
            {
                ReadViewDeletionFrame(KeysDown, Press);
                return true;
            }

            if (Group.PendingName != null)
            {
                ReadGroupName(KeysDown, Press);
                return true;
            }

            if (SelectionSets.IsRenaming())
            {
                ReadSetName(KeysDown, Press);
                return true;
            }

            if (UI.BoxSelectOpen)
            {
                ReadBoxSelection(KeysDown, Press, Release, Wheel);
                return true;
            }

            return false;
        }

        EditorButton GetPressedButton(bool Press)
        {
            if (!Press)
            {
                return null;
            }

            return UI.At(Input.Pointer);
        }

        // Chooses where Play Here starts, or scrolls its roster.
        void ReadScenePlayFrame(MouseState Mouse, KeyboardState KeysDown, bool Press, int Wheel, bool InView)
        {
            ScenePlaySession PlayHere = MapManager.ScenePlay;
            if (Input.Pressed(KeysDown, Keys.Escape))
            {
                PlayHere.Choosing = false;
                PlayHere.Message = "";
            }
            else if (Wheel != 0 && Input.Pointer.X < UI.View.X)
            {
                PlayHere.First -= Math.Sign(Wheel) * 3;
            }
            else if (Press)
            {
                EditorButton Choice = UI.At(Input.Pointer);
                if (Choice != null)
                {
                    Activate(Choice);
                }
                else if (InView && Pick(Mouse, false, out ChunkSurfaceHit Spawn))
                {
                    Logic.StopTest();
                    PlayHere.Start(Spawn);
                }
            }
        }

        // Point-to-point snap: picks the points in the view.
        void ReadPointToolFrame(MouseState Mouse, KeyboardState KeysDown, bool Press, int Wheel, bool InView, float Seconds)
        {
            EditorButton PressedButton = GetPressedButton(Press);
            ScenePointSnap Tool = UI.PointTool;
            Tool.Hovering = false;
            if (Input.Pressed(KeysDown, Keys.Escape))
            {
                UI.PointTool = null;
            }
            else if (PressedButton != null)
            {
                Activate(PressedButton);
            }
            else if (InView)
            {
                Navigate(Mouse, KeysDown, true, Wheel, Seconds);
                Camera.Aim(Focus);
                if (Tool.Choosing && Pick(Mouse, false, out ChunkSurfaceHit PointHit))
                {
                    Tool.Aim(PointHit, Press);
                }
            }
        }

        // Prop replacement: its search, lists and the view.
        void ReadReplacementFrame(MouseState Mouse, KeyboardState KeysDown, bool Press, int Wheel, bool InView, float Seconds)
        {
            EditorButton PressedButton = GetPressedButton(Press);
            PropReplacement Choice = UI.Replacement;
            if (Choice.Scanning)
            {
                Choice.ScanFrame();
            }
            if (Input.Pressed(KeysDown, Keys.Escape) || !PieceTransformEdit.Present(Choice.Chunk, Choice.Original) || !LifeKnowledge.FurniturePresent(Choice.Chunk, Choice.Original))
            {
                EndReplacement();
            }
            else if (PressedButton != null)
            {
                Activate(PressedButton);
            }
            else if (Wheel != 0 && !InView)
            {
                if (Input.Pointer.X >= UI.View.Right)
                {
                    Choice.FirstLocation -= Math.Sign(Wheel) * 3;
                }
                else
                {
                    Choice.First -= Math.Sign(Wheel) * 3;
                }
            }
            else if (Choice.Searching)
            {
                string Text = Choice.Search;
                foreach (Keys Key in KeysDown.GetPressedKeys())
                {
                    if (!Input.Pressed(KeysDown, Key))
                    {
                        continue;
                    }
                    if (Key == Keys.Back && Text.Length > 0)
                    {
                        Text = Text.Substring(0, Text.Length - 1);
                    }
                    else if (Key == Keys.Enter)
                    {
                        Choice.Searching = false;
                    }
                    else
                    {
                        Text += EditorLetter(Key, false);
                    }
                }
                if (Text != Choice.Search)
                {
                    Choice.Search = Text;
                    Choice.Filter();
                }
                if (Press && InView)
                {
                    Choice.Searching = false;
                }
            }
            else if (InView)
            {
                Navigate(Mouse, KeysDown, true, Wheel, Seconds);
                Camera.Aim(Focus);
            }
        }

        // Catalog links: their lists and the view.
        void ReadCatalogLinksFrame(MouseState Mouse, KeyboardState KeysDown, bool Press, int Wheel, bool InView, float Seconds)
        {
            if (UI.Links.PendingVariantName != null)
            {
                ReadVariantName(KeysDown, Press);
                return;
            }
            EditorButton PressedButton = GetPressedButton(Press);
            if (Input.Pressed(KeysDown, Keys.Escape))
            {
                UI.Links = null;
                BuildRows();
            }
            else if (PressedButton != null)
            {
                Activate(PressedButton);
            }
            else if (Wheel != 0 && !InView)
            {
                if (Input.Pointer.X < UI.View.Left)
                {
                    UI.Links.First -= Math.Sign(Wheel) * 3;
                }
                else
                {
                    UI.Links.FirstDetail -= Math.Sign(Wheel) * 3;
                }
            }
            else if (InView)
            {
                Navigate(Mouse, KeysDown, true, Wheel, Seconds);
                Camera.Aim(Focus);
            }
        }

        // Copying a playtest to another building: picks its targets in the view.
        void ReadPlaytestCopyFrame(MouseState Mouse, KeyboardState KeysDown, bool Press, int Wheel, bool InView, float Seconds)
        {
            EditorButton PressedButton = GetPressedButton(Press);
            if (Input.Pressed(KeysDown, Keys.Escape))
            {
                UI.CopyTest = null;
            }
            else if (PressedButton != null)
            {
                Activate(PressedButton);
            }
            else if (Press && InView && Pick(Mouse, false, out ChunkSurfaceHit CopyHit))
            {
                UI.CopyTest.Pick(CopyHit);
            }
            else if (Wheel != 0 && !InView)
            {
                if (Input.Pointer.X < UI.View.Left)
                {
                    UI.CopyTest.First -= Math.Sign(Wheel) * 3;
                }
                else
                {
                    UI.CopyTest.FirstOption -= Math.Sign(Wheel) * 3;
                }
            }
            else if (InView)
            {
                Navigate(Mouse, KeysDown, true, Wheel, Seconds);
                Camera.Aim(Focus);
            }
        }

        // A playtest's recorded markers.
        void ReadTimelineFrame(MouseState Mouse, KeyboardState KeysDown, bool Press, int Wheel, bool InView, float Seconds)
        {
            EditorButton PressedButton = GetPressedButton(Press);
            if (Input.Pressed(KeysDown, Keys.Escape))
            {
                UI.Timeline = null;
                UI.SelectedMarker = null;
                BuildRows();
            }
            else if (PressedButton != null)
            {
                Activate(PressedButton);
            }
            else if (!InView && Wheel != 0)
            {
                if (Input.Pointer.X < UI.View.X)
                {
                    UI.FirstPreviousMarker -= Math.Sign(Wheel) * 3;
                }
                else
                {
                    UI.FirstLatestMarker -= Math.Sign(Wheel) * 3;
                }
            }
            else if (InView)
            {
                Navigate(Mouse, KeysDown, true, Wheel, Seconds);
                Camera.Aim(Focus);
            }
        }

        // The playtest step editor: its roster, its picks and the view.
        void ReadStepEditorFrame(MouseState Mouse, KeyboardState KeysDown, bool Press, int Wheel, bool InView, float Seconds)
        {
            if (Input.Pressed(KeysDown, Keys.Escape))
            {
                if (Playtests.Steps.Roster)
                {
                    Playtests.Steps.Roster = false;
                    Playtests.Steps.PendingPerson = null;
                    Playtests.Steps.Message = "";
                }
                else if (Playtests.Steps.Picking)
                {
                    Playtests.Steps.Picking = false;
                    Playtests.Steps.Message = "";
                }
                else
                {
                    Playtests.Steps.Close();
                    BuildRows();
                }
            }
            else
            {
                Navigate(Mouse, KeysDown, InView, Wheel, Seconds);
                Camera.Aim(Focus);
                if (Input.Pressed(KeysDown, Keys.PageUp) || Input.Pressed(KeysDown, Keys.PageDown))
                {
                    int Direction = -1;
                    if (Input.Pressed(KeysDown, Keys.PageUp))
                    {
                        Direction = 1;
                    }
                    ChangeFloor(Direction);
                }
                if (Wheel != 0 && Input.Pointer.X < UI.View.X)
                {
                    if (Playtests.Steps.Roster)
                    {
                        Playtests.Steps.FirstPerson -= Math.Sign(Wheel) * 3;
                    }
                    else
                    {
                        Playtests.Steps.First -= Math.Sign(Wheel) * 3;
                    }
                }
                if (Press)
                {
                    EditorButton Choice = UI.At(Input.Pointer);
                    if (Choice != null)
                    {
                        Activate(Choice);
                    }
                    else if (InView && Playtests.Steps.PendingPerson != null && Pick(Mouse, false, out ChunkSurfaceHit Start))
                    {
                        Playtests.Steps.SetStart(Start);
                    }
                    else if (InView && Playtests.Steps.Picking && Pick(Mouse, false, out ChunkSurfaceHit Picked))
                    {
                        Playtests.Steps.Pick(Picked);
                    }
                }
            }
        }

        // Confirms or cancels deleting a saved view.
        void ReadViewDeletionFrame(KeyboardState KeysDown, bool Press)
        {
            EditorButton Choice = UI.At(Input.Pointer);
            if (Input.Pressed(KeysDown, Keys.Escape) || (Press && Choice != null && Choice.Control == EditorControls.CancelDeleteView))
            {
                WorldTab.DeletingView = null;
                Message = "Deletion cancelled.";
            }
            else if (Press && Choice != null && Choice.Control == EditorControls.ConfirmDeleteView)
            {
                ChangeBookmark(WorldTab.DeletingView, null);
                WorldTab.DeletingView = null;
            }
        }

        void ReadNumericTransform(KeyboardState KeysDown, bool Press)
        {
            SceneTransformInspector Inspector = UI.TransformInspector;
            if (Inspector.ReadKeypad())
            {
                return;
            }
            EditorButton Button = null;
            if (Press)
            {
                Button = UI.At(Input.Pointer);
            }
            if (Input.Pressed(KeysDown, Keys.Escape) || (Button != null && Button.Control == EditorControls.NumericCancel))
            {
                UI.TransformInspector = null;
                return;
            }
            if (Input.Pressed(KeysDown, Keys.Enter) || (Button != null && Button.Control == EditorControls.NumericApply))
            {
                SceneTransformEdit Edit = Inspector.Apply();
                if (Inspector.Accepted)
                {
                    SceneGridSpacing = Inspector.GridSpacing;
                    SceneAngleDegrees = Inspector.AngleDegrees;
                    SceneReferencePivot = Inspector.ReferencePivot;
                    UI.TransformInspector = null;
                    Message = "Transform settings applied.";
                    if (Edit != null)
                    {
                        History.Add(Edit);
                        Message = "Transformed the selection. Ctrl+Z undoes the whole edit.";
                    }
                    BuildRows();
                }
                return;
            }
            if (Button != null)
            {
                switch (Button.Control)
                {
                    case EditorControls.NumericField:
                        Inspector.Focus(Button.Value, Input.IsPadActive());
                        break;

                    case EditorControls.NumericMode:
                        Inspector.SelectMode(Button.Value == 1);
                        break;

                    case EditorControls.NumericSpace:
                        Inspector.SelectSpace(Button.Value == 1);
                        break;

                    case EditorControls.NumericPivot:
                        Inspector.SelectPivot(Button.Value == 1);
                        break;

                    case EditorControls.NumericRotation:
                        Inspector.SelectRotation(Button.Value == 1);
                        break;
                }
            }
            if (Input.Pressed(KeysDown, Keys.Tab))
            {
                Inspector.MoveFocus(ShiftHeld);
                return;
            }
            bool Control = KeysDown.IsKeyDown(Keys.LeftControl) || KeysDown.IsKeyDown(Keys.RightControl);
            foreach (Keys Key in KeysDown.GetPressedKeys())
            {
                if (Input.Pressed(KeysDown, Key))
                {
                    Inspector.ReadKey(Key, Control);
                }
            }
        }

        void ReadGroupName(KeyboardState State, bool Press)
        {
            EditorButton Button = null;
            if (Press)
            {
                Button = UI.At(Input.Pointer);
            }
            if (Input.Pressed(State, Keys.Escape) || (Button != null && Button.Control == EditorControls.CancelGroup))
            {
                Group.PendingName = null;
                Message = "Group save cancelled.";
                return;
            }
            if (Input.Pressed(State, Keys.Enter) || (Button != null && Button.Control == EditorControls.SaveGroup))
            {
                Group.SaveGroup(out Message);
                return;
            }
            foreach (Keys Key in State.GetPressedKeys())
            {
                if (!Input.Pressed(State, Key))
                {
                    continue;
                }
                string Letter = EditorLetter(Key, ShiftHeld);
                if (Letter.Length == 0 && Key != Keys.Back)
                {
                    continue;
                }
                if (Group.ReplaceName)
                {
                    Group.PendingName = "";
                    Group.ReplaceName = false;
                }
                if (Key == Keys.Back && Group.PendingName.Length > 0)
                {
                    Group.PendingName = Group.PendingName.Substring(0, Group.PendingName.Length - 1);
                }
                else if (Group.PendingName.Length < 80)
                {
                    Group.PendingName += Letter;
                }
            }
        }

        // Types the name of the chosen selection set. Enter or a click elsewhere keeps it; Esc leaves the old name.
        void ReadSetName(KeyboardState State, bool Press)
        {
            EditorButton Button = null;
            if (Press)
            {
                Button = UI.At(Input.Pointer);
            }
            if (Input.Pressed(State, Keys.Escape))
            {
                SelectionSets.CancelRename();
                Message = "The set kept its name.";
                return;
            }
            if (Input.Pressed(State, Keys.Enter) || Press)
            {
                Message = SelectionSets.ApplyRename();
                if (Button != null && Button.Control != EditorControls.SelectionSetRename)
                {
                    Activate(Button);
                }
                return;
            }
            foreach (Keys Key in State.GetPressedKeys())
            {
                if (!Input.Pressed(State, Key))
                {
                    continue;
                }
                string Letter = EditorLetter(Key, ShiftHeld);
                if (Letter.Length == 0 && Key != Keys.Back)
                {
                    continue;
                }
                if (SelectionSets.ReplaceName)
                {
                    SelectionSets.PendingName = "";
                    SelectionSets.ReplaceName = false;
                }
                if (Key == Keys.Back && SelectionSets.PendingName.Length > 0)
                {
                    SelectionSets.PendingName = SelectionSets.PendingName.Substring(0, SelectionSets.PendingName.Length - 1);
                }
                else if (SelectionSets.PendingName.Length < SceneSelectionSets.NameLength)
                {
                    SelectionSets.PendingName += Letter;
                }
            }
        }

        // Selects every piece the hierarchy lists, which the filter and the search already narrowed. Folded branches list none.
        void SelectListedPieces()
        {
            if (!ShiftHeld && !Group.Additive)
            {
                Group.Clear();
            }
            foreach (PlacedPiece Listed in Hierarchy.GetPieceByRow())
            {
                if (Listed != null && !Visibility.IsLocked(Listed))
                {
                    Group.Add(Listed, ScenePieceChunk(Listed));
                }
            }
            UpdateGroupTarget();
            BuildRows();
            Message = Group.DicSelected.Count + " pieces selected from the listed rows. Unfold a branch to include its pieces.";
        }

        // Types the name of a new variant. Enter or Save variant saves it; Esc or Cancel drops it.
        void ReadVariantName(KeyboardState State, bool Press)
        {
            CatalogLinks Links = UI.Links;
            EditorButton Button = null;
            if (Press)
            {
                Button = UI.At(Input.Pointer);
            }
            if (Input.Pressed(State, Keys.Escape) || (Button != null && Button.Control == EditorControls.CatalogVariant && Button.Value == 2))
            {
                Links.PendingVariantName = null;
                Links.Message = "Variant cancelled.";
                return;
            }
            if (Input.Pressed(State, Keys.Enter) || (Button != null && Button.Control == EditorControls.CatalogVariant && Button.Value == 1))
            {
                Links.SaveVariant();
                return;
            }
            foreach (Keys Key in State.GetPressedKeys())
            {
                if (!Input.Pressed(State, Key))
                {
                    continue;
                }
                string Letter = EditorLetter(Key, ShiftHeld);
                if (Key == Keys.Back && Links.PendingVariantName.Length > 0)
                {
                    Links.PendingVariantName = Links.PendingVariantName.Substring(0, Links.PendingVariantName.Length - 1);
                }
                else if (Letter.Length > 0 && Links.PendingVariantName.Length < 60)
                {
                    Links.PendingVariantName += Letter;
                }
            }
        }

        static string EditorLetter(Keys Key, bool Shift)
        {
            if (Key >= Keys.A && Key <= Keys.Z)
            {
                if (Shift)
                {
                    return Key.ToString();
                }
                return Key.ToString().ToLowerInvariant();
            }
            if (Key >= Keys.D0 && Key <= Keys.D9)
            {
                return (Key - Keys.D0).ToString();
            }
            if (Key >= Keys.NumPad0 && Key <= Keys.NumPad9)
            {
                return (Key - Keys.NumPad0).ToString();
            }
            switch (Key)
            {
                case Keys.Space:
                    return " ";

                case Keys.OemMinus:
                    return "-";

                case Keys.OemQuotes:
                    return "'";

                default:
                    return "";
            }
        }

        // Types the words the issue list must hold; Enter ends typing and keeps them.
        void ReadIssueSearch(KeyboardState State)
        {
            MapIssueFilter Filter = Validation.Filter;
            bool Finished;
            string Typed = TypeText(Filter.Search, State, out Finished);
            if (Typed != Filter.Search)
            {
                Filter.Search = Typed;
                Validation.FirstRow = 0;
            }
            Filter.Typing = !Finished;
        }

        // The text with the letters pressed this frame added and Backspace applied. Finished is set when Enter was pressed.
        string TypeText(string Text, KeyboardState State, out bool Finished)
        {
            Finished = false;
            bool Shift = State.IsKeyDown(Keys.LeftShift) || State.IsKeyDown(Keys.RightShift);
            foreach (Keys Key in State.GetPressedKeys())
            {
                if (!Input.Pressed(State, Key))
                {
                    continue;
                }
                string Letter = EditorLetter(Key, Shift);
                if (Letter.Length > 0)
                {
                    Text += Letter;
                }
                else if (Key == Keys.Back && Text.Length > 0)
                {
                    Text = Text.Substring(0, Text.Length - 1);
                }
                else if (Key == Keys.Enter)
                {
                    Finished = true;
                }
            }
            return Text;
        }

        // Presses the on-screen key under a click. Escape cancels the prompt, as the system prompt's Cancel does.
        void ReadScreenKeyboard(MouseState Mouse, KeyboardState KeysDown)
        {
            Layout();
            Input.Pointer = new Point(Mouse.X - Owner.Pane.X, Mouse.Y - Owner.Pane.Y);
            if (Input.Pressed(KeysDown, Keys.Escape))
            {
                TextPrompt.Keyboard.Cancel();
                return;
            }
            if (Mouse.LeftButton != ButtonState.Pressed || Input.PreviousMouse.LeftButton != ButtonState.Released)
            {
                return;
            }
            EditorButton Button = UI.At(Input.Pointer);
            if (Button != null && Button.Control == EditorControls.ScreenKey)
            {
                TextPrompt.Keyboard.Press(Button.Value);
            }
        }

        // Applies the answers of the gamepad's search prompts. Returns true when the sidebar search changed.
        bool HasAnsweredSearch()
        {
            if (IssueSearchInput != null && IssueSearchInput.IsCompleted)
            {
                string Words = IssueSearchInput.GetAwaiter().GetResult();
                IssueSearchInput = null;
                if (Words != null)
                {
                    Validation.Filter.Search = Words;
                    Validation.FirstRow = 0;
                }
            }
            if (ShortcutSearchInput != null && ShortcutSearchInput.IsCompleted)
            {
                string Words = ShortcutSearchInput.GetAwaiter().GetResult();
                ShortcutSearchInput = null;
                if (Words != null)
                {
                    ShortcutPanel.Search = Words;
                    ShortcutPanel.FirstRow = 0;
                }
            }
            if (SearchInput == null || !SearchInput.IsCompleted)
            {
                return false;
            }
            string Answer = SearchInput.GetAwaiter().GetResult();
            SearchInput = null;
            if (Answer == null)
            {
                return false;
            }
            Search = Answer;
            UI.First = 0;
            return true;
        }

        void ReadSearch(KeyboardState State)
        {
            string Old = Search;
            foreach (Keys Key in State.GetPressedKeys())
            {
                if (!Input.Pressed(State, Key))
                {
                    continue;
                }
                string Letter = EditorLetter(Key, false);
                if (Letter.Length > 0)
                {
                    Search += Letter;
                }
                else if (Key == Keys.Back && Search.Length > 0)
                {
                    Search = Search.Substring(0, Search.Length - 1);
                }
                else if (Key == Keys.Enter)
                {
                    Typing = false;
                }
            }
            if (Old != Search)
            {
                if (Page == Pages.Scene && !Hierarchy.RecordedSearch)
                {
                    Hierarchy.Remember(Hierarchy.GetView(Old, UI.First), Search, UI.First);
                    Hierarchy.RecordedSearch = true;
                }
                Hierarchy.ClearSearchFolds();
                UI.First = 0;
                BuildRows();
                Layout();
            }
        }

        void Navigate(MouseState Mouse, KeyboardState KeysDown, bool InView, int Wheel, float Seconds)
        {
            if (InView && Mouse.RightButton == ButtonState.Pressed && Input.PreviousMouse.RightButton == ButtonState.Pressed)
            {
                if (Page == Pages.Scene)
                {
                    Camera.Orbit(Mouse.X - Input.PreviousMouse.X, Mouse.Y - Input.PreviousMouse.Y, 0f, MathHelper.PiOver2);
                }
                else
                {
                    Camera.Orbit(Mouse.X - Input.PreviousMouse.X, Mouse.Y - Input.PreviousMouse.Y);
                }
            }
            if (InView && Wheel != 0)
            {
                float Zoom = Camera.Distance * MathF.Pow(.85f, Wheel / 120f);
                if (Page == Pages.Scene)
                {
                    Camera.Distance = Math.Clamp(Zoom, 4f, 9990f);
                }
                else
                {
                    Camera.Distance = Math.Clamp(Zoom, 30f, 1800f);
                }
            }
            Vector2 Direction = ControllerPan;
            if (KeysDown.IsKeyDown(Keys.W))
            {
                Direction.Y--;
            }
            if (KeysDown.IsKeyDown(Keys.S))
            {
                Direction.Y++;
            }
            if (KeysDown.IsKeyDown(Keys.A))
            {
                Direction.X--;
            }
            if (KeysDown.IsKeyDown(Keys.D))
            {
                Direction.X++;
            }
            if (Direction != Vector2.Zero)
            {
                float PanSpeed = Camera.Distance;
                if (ShiftHeld)
                {
                    PanSpeed *= 4f;
                }
                Vector3 Step = LifeSimFreeCamera.GroundDirection(Direction, Camera.Yaw) * Seconds * PanSpeed;
                Vector3 Local = Focus + Step - ChunkOrigin.Shift(Owner.Cursor.CurrentMapInfo);
                if (!Owner.Cursor.TryCross(Local.X, Local.Z, Local.Y))
                {
                    Vector3 Ground = MapCursor.ClampToChunk(CursorGround.From(Local), Owner.Cursor.CurrentMapInfo, MapCursor.TileOf(Owner.Cursor.ActiveMap));
                    Owner.Cursor.SetLocalPosition(new Vector3(Ground.X, Ground.Z, Ground.Y));
                }
                Focus = Owner.Cursor.WorldPosition;
            }
        }

        Matrix Projection()
        {
            return Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Owner.Pane.Width / Convert.ToSingle(Owner.Pane.Height), 1f, 10000f);
        }

        bool CanPickThrough()
        {
            return Page == Pages.Scene && Lots.Mode == SceneLots.Modes.Off && Playtests.Route.Mode == SceneRoute.Modes.Off && !Playtests.Runner.RunningAll
                && Placement.Name == null && !Grab.Grabbing && Group.Copies == null;
        }

        void CancelBoxSelection()
        {
            UI.BoxSelectOpen = false;
            Box.Dragging = false;
        }

        void ReadBoxSelection(KeyboardState KeysDown, bool Press, bool Release, int Wheel)
        {
            if (Input.Pressed(KeysDown, Keys.Escape) || !CanPickThrough())
            {
                CancelBoxSelection();
                Message = "Box selection cancelled.";
                return;
            }

            Viewport Pane = LocalPane();
            Rectangle View = Rectangle.Intersect(UI.View, Pane.Bounds);
            if (Box.Dragging)
            {
                if (Release)
                {
                    Box.Dragging = false;
                    if (!View.IsEmpty)
                    {
                        Rectangle Bounds = Box.GetBounds(View, Input.Pointer);
                        if (Bounds.Width > 1 && Bounds.Height > 1)
                        {
                            ApplyBoxSelection(Bounds, Pane);
                        }
                    }
                }
                return;
            }
            if (Wheel != 0 && Input.Pointer.X >= 0 && Input.Pointer.X < UI.View.X)
            {
                UI.ScrollRows(-Math.Sign(Wheel) * 3);
            }
            if (!Press)
            {
                return;
            }
            EditorButton Button = UI.At(Input.Pointer);
            if (Button != null)
            {
                switch (Button.Control)
                {
                    case EditorControls.BoxSelectFilter:
                    case EditorControls.Floor:
                    case EditorControls.MultiSelect:
                        Activate(Button);
                        break;

                    case EditorControls.BoxSelect:
                        CancelBoxSelection();
                        Message = "Box selection cancelled.";
                        break;

                    default:
                        CancelBoxSelection();
                        Activate(Button);
                        break;
                }
            }
            else if (View.Contains(Input.Pointer))
            {
                Box.Begin(Input.Pointer, ShiftHeld || Group.Additive);
            }
        }

        void ApplyBoxSelection(Rectangle Bounds, Viewport Pane)
        {
            Camera.Aim(Focus);
            Group.SelectBox(Bounds, Pane, Camera.View, Projection(), Floor, MapManager.UpdatedMaps, Visibility, Box.ExtendsSelection || ShiftHeld, SelectionFilter);
            CancelBoxSelection();
            UpdateGroupTarget();
            BuildRows();
            Message = Group.DicSelected.Count + " pieces selected.";
            if (Target != null)
            {
                int HierarchyIndex = Hierarchy.IndexOf(Target);
                if (HierarchyIndex >= 0 && (HierarchyIndex < UI.First || HierarchyIndex >= UI.First + UI.VisibleRows))
                {
                    UI.First = Math.Max(0, HierarchyIndex - UI.VisibleRows / 2);
                }
                if (Group.DicSelected.Count == 1)
                {
                    Message = "Selected " + SceneHierarchy.GetPieceName(Target) + ".";
                }
            }
        }

        bool PickThroughViewCurrent()
        {
            return PickedThrough.IsCurrent(Owner.Pane, Camera.View, History.Revision, Floor, Visibility.CutFloors);
        }

        void ClearPickThroughHits()
        {
            PickedThrough.Clear();
            UI.ListPickThroughRows.Clear();
            UI.FirstPickThroughRow = 0;
            UI.PickThroughIndex = -1;
        }

        void ClosePickThrough()
        {
            UI.PickThroughOpen = false;
            ClearPickThroughHits();
        }

        void PickThrough(Point ScreenPoint, int Row)
        {
            Point PickPoint = PickedThrough.StartPick(ScreenPoint);
            ChunkSurfaceHit FrontHit;
            PickAtScreenPoint(PickPoint, false, out FrontHit, PickedThrough.ListPicked, Visibility.HasLocks);
            int Selected = PickedThrough.KeepPick(PickPoint, Row, UI.PickThroughIndex, Owner.Pane, Camera.View, History.Revision, Floor, Visibility.CutFloors);
            UI.ListPickThroughRows.Clear();
            for (int H = 0; H < PickedThrough.ListHits.Count; H++)
            {
                PlacedPiece Piece = ScenePickThrough.GetPiece(PickedThrough.ListHits[H]);
                UI.ListPickThroughRows.Add((H + 1) + ". " + SceneHierarchy.GetPieceName(Piece) + " / " + SceneHierarchy.GetFloorName(Piece.Floor));
            }
            UI.PickThroughIndex = Selected;
            if (Selected < 0)
            {
                UI.FirstPickThroughRow = 0;
                return;
            }

            ChunkSurfaceHit Surface = PickedThrough.ListHits[Selected];
            Group.Select(ScenePickThrough.GetPiece(Surface), Surface.Chunk, false);
            UpdateGroupTarget();
            BuildRows();
            if (Selected < UI.FirstPickThroughRow || Selected >= UI.FirstPickThroughRow + UI.VisibleRows)
            {
                UI.FirstPickThroughRow = Math.Max(0, Selected - UI.VisibleRows / 2);
            }
            int HierarchyIndex = Hierarchy.IndexOf(Target);
            if (HierarchyIndex >= 0 && (HierarchyIndex < UI.First || HierarchyIndex >= UI.First + UI.VisibleRows))
            {
                UI.First = Math.Max(0, HierarchyIndex - UI.VisibleRows / 2);
            }
            Message = "Selected " + SceneHierarchy.GetPieceName(Target) + ".";
        }

        bool Pick(MouseState Mouse, bool EditRiver, out ChunkSurfaceHit Surface)
        {
            return PickAtScreenPoint(new Point(Mouse.X, Mouse.Y), EditRiver, out Surface, null);
        }

        bool PickAtScreenPoint(Point ScreenPoint, bool EditRiver, out ChunkSurfaceHit Surface, List<ChunkSurfaceHit> ListPieceHits, bool SkipLocked = false)
        {
            Surface = new ChunkSurfaceHit();
            if (!MapCursor.TryScreenRay(new Viewport(Owner.Pane), Camera.View, Projection(), new Vector2(ScreenPoint.X, ScreenPoint.Y), out Ray Ray, out float Distance))
            {
                return false;
            }
            if (Page == Pages.Terrain && Terrain.Brush == TerrainStroke.Waterfall)
            {
                return TraversalSurfaces.Pick(MapManager.UpdatedMaps, Ray, Distance, false, out Surface);
            }
            bool Ground = (Page == Pages.Trees && Trees.PicksGround()) || Page == Pages.Environment || Page == Pages.Terrain || (Page == Pages.Logic && Logic.PicksGround())
                || Placement.ListHouseBuildings != null || Grab.Grabbing && !Mounting();
            if (Lots.Mode != SceneLots.Modes.Off && Lots.Mode != SceneLots.Modes.Entrance)
            {
                Ground = true;
            }
            bool Found = ChunkSurfaceQuery.TryRay(MapManager.UpdatedMaps, Ray, Distance, out Surface);
            if (Found)
            {
                Distance = Surface.Distance;
            }
            if (Page == Pages.Terrain && (Terrain.Brush == TerrainStroke.Drain || EditRiver))
            {
                return Terrain.Water.Picker.Pick(MapManager.UpdatedMaps, Ray, Distance + .05f, EditRiver, out Surface);
            }
            if (Page == Pages.Terrain && Terrain.Brush == TerrainStroke.EditRoad && Terrain.Roads.Selection == null)
            {
                if (ChunkSolidQuery.TryRay(MapManager.UpdatedMaps, Ray, Distance, int.MaxValue, true, out ChunkSurfaceHit Deck, true) && Deck.Building != null && Deck.Building.Interaction == "Bridge")
                {
                    Surface = Deck;
                    return true;
                }
            }
            int PickFloor = Floor;
            SceneVisibility Filter = null;
            if (Page == Pages.Scene)
            {
                Filter = Visibility;
            }
            if (Page == Pages.Model || Page == Pages.Trees || Page == Pages.Characters || (Filter != null && !Filter.CutFloors))
            {
                PickFloor = int.MaxValue;
            }
            PieceSight? SceneSight = null;
            if (Filter != null && Filter.CutFloors)
            {
                PieceSight Sight = PlacedBoxDraw.SightOf(Camera.View, Projection(), Floor, true, Focus, false);
                Sight.Eye = WorldAnchor.Absolute(Sight.Eye);
                SceneSight = Sight;
            }
            ICollection<PlacedPiece> Excluded = null;
            if (Mounting() || UI.PointTool != null && UI.PointTool.Choosing && (UI.PointTool.Count == 1 || UI.PointTool.Count == 3))
            {
                Excluded = Group.DicSelected.Keys;
            }
            if (!Ground && ChunkSolidQuery.CastRay(MapManager.UpdatedMaps, Ray, Distance, PickFloor, true, out ChunkSurfaceHit Solid, Page == Pages.Scene, Filter, SceneSight, Excluded, ListPieceHits, SkipLocked) && Solid.Chunk != null)
            {
                bool PickGround = false;
                if (Found && UI.CopyTest != null && UI.CopyTest.Destination != null && Solid.Furniture != null && !Solid.Furniture.BlocksBody())
                {
                    PlaytestCopy.Targets Kind = UI.CopyTest.ListBindings[UI.CopyTest.Selected].Kind;
                    PickGround = (Kind == PlaytestCopy.Targets.Start || Kind == PlaytestCopy.Targets.Walk)
                        && Math.Abs(Solid.WorldPosition.Y - Surface.WorldPosition.Y) <= NavMeshLimits.AgentMaxClimb;
                }
                if (!PickGround)
                {
                    Surface = Solid;
                    Found = true;
                    Distance = Solid.Distance;
                }
            }
            bool PickPerson = (Page == Pages.Characters && People.Template == null) || (Page == Pages.Scene && Playtests.Route.Mode == SceneRoute.Modes.Start)
                || (Page == Pages.Logic && Logic.PicksPerson());
            if (PickPerson && MapCursor.TryPickPerson(MapManager.UpdatedMaps, Ray, Distance, out People.Hover, out ChunkSurfaceHit PersonHit, PickFloor))
            {
                Surface = PersonHit;
                return true;
            }
            return Found;
        }

        void SwitchPage(int Index)
        {
            FaceDrag.Cancel();
            WorldTab.Generation.Release();
            if (Page == Pages.Scene)
            {
                Hierarchy.LastView = Hierarchy.GetView(Search, UI.First);
            }
            if (Page == Pages.Assets)
            {
                Assets.LastSearch = Search;
                Assets.LastFirst = UI.First;
                Assets.LastSelectedRow = SelectedRow;
            }
            CancelBoxSelection();
            ClosePickThrough();
            Trees.Cancel();
            if (Index != Convert.ToInt32(Pages.Scene))
            {
                Playtests.Runner.Cancel(Playtests.Route);
                Playtests.Route.Stop();
            }
            Group.Clear();
            Group.Additive = false;
            LeaveWeatherCamera();
            Environment.Cancel();
            Logic.StopTest();
            Logic.Cancel();
            Lots.Close();
            Terrain.DigBrush.Cancel();
            Terrain.Water.Cancel();
            Terrain.Roads.Cancel();
            Page = Enum.GetValues<Pages>()[Index];
            Search = "";
            UI.First = 0;
            UI.SceneToolsOpen = false;
            if (Page == Pages.Characters)
            {
                People.Open();
                Target = null;
                SelectedRow = "";
                Message = "Drag a character from the roster or click someone in the world.";
            }
            else if (Page == Pages.Trees)
            {
                Trees.Open();
                Target = null;
                SelectedRow = "";
                Message = "Choose a tree. Hold and drag to paint a grove or erase. Shift-wheel changes brush size.";
            }
            else if (Page == Pages.Terrain)
            {
                SelectedRow = Terrain.GetSelectedRow();
                Message = Terrain.GetHint();
            }
            else if (Page == Pages.World)
            {
                Target = null;
                SelectedRow = WorldPage.Views;
                Message = "";
            }
            else if (Page == Pages.RemoteControl)
            {
                Target = null;
                SelectedRow = "";
                Message = "";
            }
            else if (Page == Pages.Assets)
            {
                Search = Assets.LastSearch;
                SelectedRow = Assets.LastSelectedRow;
                BuildRows();
                UI.First = Assets.LastFirst;
                return;
            }
            else if (Page == Pages.Model)
            {
                SelectedRow = "Select";
                Target = null;
                Blocks.Furniture = null;
                Blocks.Building = null;
                Message = "Drag a block into the world, or click one to move, resize or copy it.";
            }
            else if (Page == Pages.Environment)
            {
                Environment.Open(Owner, Camera);
                Target = null;
                SelectedRow = "";
            }
            else if (Page == Pages.Logic)
            {
                Logic.Open(WorldStream.Slot.Logic);
                Target = null;
                SelectedRow = "";
                Message = "";
            }
            else if (Page == Pages.Scene)
            {
                if (Target != null && Visibility.IsLocked(Target))
                {
                    Target = null;
                }
                Group.Select(Target, TargetChunk, false);
                Message = "Shift-click to select pieces. Shift-wheel sizes the furniture brush. Ctrl+D copies.";
                if (Hierarchy.HasLastView())
                {
                    RestoreSceneView(Hierarchy.LastView);
                    return;
                }
            }
            BuildRows();
        }

        void Activate(EditorButton Button)
        {
            if (UI.PickThroughOpen)
            {
                switch (Button.Control)
                {
                    case EditorControls.PickThrough:
                    case EditorControls.PickThroughRow:
                    case EditorControls.Scroll:
                    case EditorControls.Snap:
                        break;

                    case EditorControls.Floor:
                    case EditorControls.Hide:
                    case EditorControls.Isolate:
                    case EditorControls.ShowAll:
                        ClearPickThroughHits();
                        break;

                    default:
                        ClosePickThrough();
                        break;
                }
            }
            switch (Button.Control)
            {
                case EditorControls.DungeonStyle:
                case EditorControls.Seed:
                case EditorControls.SeedDigit:
                case EditorControls.RegenerateDungeon:
                case EditorControls.DrawDungeon:
                case EditorControls.ForgetDrawing:
                    if (Entrance != null && !TransformEntrance)
                    {
                        Entrance.Command(Button);
                    }
                    return;

                case EditorControls.StartDrawing:
                    Entrance.StartDrawing(Enum.GetValues<DungeonSeedEditor.Sheets>()[Button.Value]);
                    OpenDrawing();
                    return;

                case EditorControls.OpenDrawing:
                    OpenDrawing();
                    return;
            }
            if (Entrance != null)
            {
                Entrance.Reset();
            }
            switch (Button.Control)
            {
                case EditorControls.ScrollAssignments:
                case EditorControls.InspectPage:
                case EditorControls.InspectUse:
                case EditorControls.InspectScroll:
                case EditorControls.AssignedSlot:
                case EditorControls.Character:
                    ActivateCharacterControl(Button);
                    break;

                case EditorControls.Lot:
                    if (Button.Value == 6)
                    {
                        Lots.Close();
                        Message = "Select a structure or draw a lot.";
                    }
                    else
                    {
                        Lots.Command(Button.Value);
                    }
                    BuildRows();
                    break;

                case EditorControls.EntrancePanel:
                    TransformEntrance = Button.Value == 1;
                    break;

                case EditorControls.SaveView:
                case EditorControls.SaveCheckpoint:
                case EditorControls.RenameView:
                case EditorControls.DeleteView:
                case EditorControls.JumpOnMap:
                case EditorControls.MapSize:
                case EditorControls.Generate:
                    ActivateWorldControl(Button);
                    break;

                case EditorControls.GenerationOption:
                case EditorControls.GenerationWeight:
                case EditorControls.NewSeed:
                    WorldTab.Generation.Activate(Button);
                    break;

                case EditorControls.RegionTown:
                    WorldTab.Region.ChangeTown(GetRegionStep(Button.Value));
                    FocusRegionTown();
                    break;

                case EditorControls.RegionReach:
                    WorldTab.Region.ChangeReach(GetRegionStep(Button.Value));
                    break;

                case EditorControls.RegionProtect:
                    WorldTab.Region.ToggleProtection(Button.Value);
                    break;

                case EditorControls.RegionApply:
                    Message = WorldStream.SaveWorld();
                    if (string.IsNullOrEmpty(Message))
                    {
                        WorldTab.Region.Start(WorldTab.Generation.Settings);
                        Message = "Generating the seed to rebuild " + WorldTab.Region.GetTownLabel() + ".";
                    }
                    break;

                case EditorControls.Lighting:
                case EditorControls.Bake:
                case EditorControls.SkyLook:
                case EditorControls.Weather:
                    if (Environment.Activate(Button))
                    {
                        BuildRows();
                    }
                    break;

                case EditorControls.SeaPanel:
                case EditorControls.SeaPreset:
                case EditorControls.SeaLayer:
                case EditorControls.SeaSetting:
                    Message = Environment.Sea.Activate(Button);
                    break;

                case EditorControls.GroundPanel:
                case EditorControls.GroundTab:
                case EditorControls.GroundWaterPart:
                case EditorControls.GroundCommand:
                case EditorControls.GroundSetting:
                    Message = Environment.Grounds.Activate(Button);
                    break;

                case EditorControls.MeadowPanel:
                case EditorControls.MeadowCommand:
                case EditorControls.MeadowSetting:
                    if (Button.Control == EditorControls.MeadowPanel && Button.Value == 2)
                    {
                        Environment.Sea.OpenZone();
                        break;
                    }

                    Message = Environment.Meadows.Activate(Button, new Vector2(Focus.X, Focus.Z));
                    break;

                case EditorControls.BakeScope:
                    Environment.ChangeScope(Button.Value);
                    break;

                case EditorControls.LogicView:
                case EditorControls.LogicCommand:
                case EditorControls.LogicProperty:
                case EditorControls.LogicNode:
                case EditorControls.LogicInput:
                case EditorControls.LogicOutput:
                    Message = Logic.Activate(Button, Floor, UI.ToUnits(Input.Pointer));
                    BuildRows();
                    break;

                case EditorControls.PreviewHour:
                    Environment.Preview.Step(MapManager.Clock, Button.Value);
                    break;

                case EditorControls.PreviewPreset:
                    if (Button.Value == 1)
                    {
                        Environment.Preview.Show(MapManager.Clock, 22f);
                    }
                    else if (Button.Value == 2)
                    {
                        Environment.Preview.Show(MapManager.Clock, 12f);
                    }
                    else
                    {
                        Environment.Preview.Release();
                    }
                    break;

                case EditorControls.TreeTool:
                case EditorControls.TreeRadius:
                case EditorControls.TreeSpacing:
                case EditorControls.TreeDensity:
                case EditorControls.TreeSlope:
                case EditorControls.TreeElevation:
                case EditorControls.TreeKeep:
                case EditorControls.TreeZones:
                case EditorControls.TreeGeneratorAction:
                case EditorControls.TreeSettingDown:
                case EditorControls.TreeSettingUp:
                case EditorControls.TreeGraphNode:
                case EditorControls.TreeLeavesInput:
                case EditorControls.TreeLeavesOutput:
                    Trees.Activate(Button);
                    break;

                case EditorControls.Tab:
                    SwitchPage(Button.Value);
                    break;

                case EditorControls.ToggleRemoteControl:
                case EditorControls.ClearRemoteLog:
                    RemoteControl.Activate(Button.Control);
                    break;

                case EditorControls.SceneTools:
                case EditorControls.BoxSelect:
                case EditorControls.BoxSelectFilter:
                case EditorControls.PickThrough:
                case EditorControls.PickThroughRow:
                case EditorControls.TopView:
                case EditorControls.FrontView:
                case EditorControls.SideView:
                case EditorControls.FrameScene:
                case EditorControls.NewSceneLot:
                case EditorControls.EditSceneLot:
                case EditorControls.SceneBack:
                case EditorControls.SceneForward:
                case EditorControls.RenameBuilding:
                case EditorControls.SelectSupportedProps:
                case EditorControls.SurfaceDrag:
                case EditorControls.LockSelection:
                case EditorControls.ToggleShellLock:
                case EditorControls.UnlockAll:
                case EditorControls.Hide:
                case EditorControls.Isolate:
                case EditorControls.ShowAll:
                case EditorControls.SaveGroup:
                case EditorControls.GroupPanel:
                case EditorControls.Arrange:
                case EditorControls.MultiSelect:
                    ActivateSceneControl(Button);
                    break;

                case EditorControls.Search:
                    Hierarchy.RecordedSearch = false;
                    Environment.Weather.Cancel();
                    Lots.Close();
                    UI.SceneToolsOpen = false;
                    if (Input.IsPadActive())
                    {
                        SearchInput = TextPrompt.Show("Search", "Words the list must hold.", Search);
                    }
                    else
                    {
                        Typing = true;
                    }
                    break;

                case EditorControls.Row:
                    Choose(Button.Value);
                    break;

                case EditorControls.TagFolder:
                    UI.PageFolders.Open(Button.Value);
                    BuildRows();
                    UI.First = 0;
                    break;

                case EditorControls.TagFolderBack:
                    UI.PageFolders.Back();
                    BuildRows();
                    UI.First = 0;
                    break;

                case EditorControls.Play:
                    Play();
                    break;

                case EditorControls.Save:
                    Logic.StopTest();
                    Message = WorldStream.SaveWorld();
                    if (string.IsNullOrEmpty(Message))
                    {
                        Message = "World saved.";
                    }
                    break;

                case EditorControls.Undo:
                case EditorControls.Redo:
                    StepHistory(Button.Control == EditorControls.Redo);
                    break;

                case EditorControls.History:
                    UI.HistoryOpen = !UI.HistoryOpen;
                    if (UI.HistoryOpen)
                    {
                        Performance.Hide(MapManager, LifeSimRenderResources.Get(GameScreen.GraphicsDevice).Costs);
                    }
                    break;

                case EditorControls.Performance:
                    TogglePerformance();
                    break;

                case EditorControls.TogglePanel:
                    UI.TogglePanel(Button.Value);
                    break;

                case EditorControls.PerformanceTab:
                    Performance.ChangeTab(Enum.GetValues<PerformanceOverlay.Tabs>()[Button.Value]);
                    break;

                case EditorControls.PerformanceGroup:
                    JumpToCostGroup(Button.Value);
                    break;

                case EditorControls.PerformanceScroll:
                    Performance.Scroll(Button.Value);
                    break;

                case EditorControls.AssetCategory:
                    Assets.OpenChoice(AssetPage.Choices.Category);
                    BuildRows();
                    UI.First = 0;
                    break;

                case EditorControls.AssetPack:
                    Assets.OpenChoice(AssetPage.Choices.Pack);
                    BuildRows();
                    UI.First = 0;
                    break;

                case EditorControls.AssetShow:
                    Assets.CycleShow();
                    BuildRows();
                    UI.First = 0;
                    Message = "Showing " + Assets.GetFilterSummary() + ".";
                    break;

                case EditorControls.AssetUsable:
                    Assets.UsableOnly = !Assets.UsableOnly;
                    BuildRows();
                    UI.First = 0;
                    Message = "Showing " + Assets.GetFilterSummary() + ".";
                    break;

                case EditorControls.AssetFavorite:
                    Message = Assets.ToggleFavorite(SelectedRow);
                    BuildRows();
                    break;

                case EditorControls.AssetThumbnails:
                    Assets.Thumbnails = !Assets.Thumbnails;
                    break;

                case EditorControls.AssetPackage:
                    Message = Sharing.ExportSelected(SelectedRow);
                    break;

                case EditorControls.AssetRenameGroup:
                    ClearDrag();
                    Sharing.AskRename(SelectedRow);
                    break;

                case EditorControls.AssetPackages:
                    ClearDrag();
                    Message = Sharing.TogglePackages();
                    SelectedRow = "";
                    BuildRows();
                    UI.First = 0;
                    break;

                case EditorControls.AssetImport:
                    Message = Sharing.ImportSelected(SelectedRow);
                    Validation.Close();
                    BuildRows();
                    break;

                case EditorControls.TextSize:
                    WorldEditorUI.CycleTextScale();
                    Message = "Interface size " + Convert.ToInt32(WorldEditorUI.TextScale * 100f) + "%. A small window keeps it smaller so the panels fit.";
                    break;

                case EditorControls.HistoryRow:
                    JumpHistory(Button.Value);
                    break;

                case EditorControls.Scroll:
                    UI.ScrollRows(Button.Value * UI.VisibleRows);
                    break;

                case EditorControls.Snap:
                    Grid = !Grid;
                    break;

                case EditorControls.PlayHere:
                case EditorControls.RealTimeEncounters:
                case EditorControls.CancelPlayHere:
                case EditorControls.PlayCharacter:
                case EditorControls.PlayScroll:
                case EditorControls.Timeline:
                case EditorControls.CopyTest:
                case EditorControls.CopyBack:
                case EditorControls.CopyBuilding:
                case EditorControls.CopyRow:
                case EditorControls.CopyOption:
                case EditorControls.CopyScroll:
                case EditorControls.CopyOptionScroll:
                case EditorControls.CopySave:
                case EditorControls.TimelineBack:
                case EditorControls.PreviousMarker:
                case EditorControls.LatestMarker:
                case EditorControls.PreviousScroll:
                case EditorControls.LatestScroll:
                case EditorControls.RequireMarker:
                case EditorControls.RemoveCheck:
                case EditorControls.EditPlaytest:
                case EditorControls.StepRow:
                case EditorControls.PlaytestRoster:
                case EditorControls.PlaytestPerson:
                case EditorControls.RosterScroll:
                case EditorControls.StepCommand:
                case EditorControls.RunNearbyPlaytests:
                case EditorControls.RunAllPlaytests:
                case EditorControls.RerunPlaytest:
                case EditorControls.StopPlaytests:
                case EditorControls.RouteStart:
                case EditorControls.SavePlaytest:
                case EditorControls.RunRoute:
                case EditorControls.FollowRoute:
                case EditorControls.StopRoute:
                case EditorControls.RouteGround:
                case EditorControls.RouteClear:
                case EditorControls.RouteSolids:
                case EditorControls.SelectBlocker:
                case EditorControls.PlaytestPause:
                case EditorControls.PlaytestStep:
                case EditorControls.PlaytestSpeed:
                case EditorControls.PlaytestClock:
                case EditorControls.PlaytestRestart:
                case EditorControls.PlaytestSpawnPerson:
                case EditorControls.PlaytestSpawnPlace:
                    ActivatePlaytestControl(Button);
                    break;

                case EditorControls.JumpToUser:
                    if (Button.Value < Users.ListPeople.Count)
                    {
                        PlayerCharacter User = Users.ListPeople[Button.Value];
                        ViewPerson(User);
                        Message = "Looking at " + Users.GetLabel(Button.Value) + ".";
                    }
                    break;

                case EditorControls.CatalogLinkMode:
                    UI.LinkOnDrop = !UI.LinkOnDrop;
                    break;

                case EditorControls.NumericTransform:
                case EditorControls.PointSnap:
                case EditorControls.SnapRestart:
                case EditorControls.SnapHeading:
                case EditorControls.SnapApply:
                case EditorControls.SnapCancel:
                    ActivateTransformToolControl(Button);
                    break;

                case EditorControls.FindProps:
                case EditorControls.ReplaceProp:
                case EditorControls.PropScope:
                case EditorControls.PropInclude:
                case EditorControls.PropIncludeAll:
                case EditorControls.PropScroll:
                case EditorControls.PropView:
                case EditorControls.ReplaceChoice:
                case EditorControls.ReplaceFilter:
                case EditorControls.ReplaceScroll:
                case EditorControls.ReplaceSearch:
                case EditorControls.ReplaceCancel:
                case EditorControls.ReplaceApply:
                    ActivateReplacementControl(Button);
                    break;

                case EditorControls.CatalogScan:
                case EditorControls.CatalogQueue:
                case EditorControls.CatalogBatch:
                case EditorControls.CatalogTest:
                case EditorControls.CatalogLinks:
                case EditorControls.CatalogSource:
                case EditorControls.CatalogInstance:
                case EditorControls.CatalogAdopt:
                case EditorControls.CatalogReview:
                case EditorControls.CatalogApply:
                case EditorControls.CatalogPublish:
                case EditorControls.CatalogDetach:
                case EditorControls.CatalogBack:
                case EditorControls.CatalogScroll:
                case EditorControls.CatalogDetailScroll:
                case EditorControls.CatalogSelectMembers:
                case EditorControls.CatalogVariant:
                case EditorControls.CatalogVariantChoice:
                    EditCatalogLink(Button);
                    break;

                case EditorControls.CatalogTrace:
                    TraceCatalogSource();
                    break;

                case EditorControls.CatalogOverride:
                    ToggleCatalogOverride();
                    break;

                case EditorControls.DiagnosticOverlay:
                    Message = Diagnostics.Shift(Button.Value);
                    KeepOverlayCosts();
                    break;

                case EditorControls.MeasureRuler:
                    PickingPivot = false;
                    Message = Ruler.Toggle();
                    break;

                case EditorControls.MeasureUndo:
                    Ruler.RemoveLast();
                    break;

                case EditorControls.MeasureClear:
                    Ruler.Clear();
                    Message = "Ruler cleared.";
                    break;

                case EditorControls.PivotPoint:
                    Ruler.Active = false;
                    PickingPivot = !PickingPivot;
                    Message = "Click a surface to place the pivot. Rotation, the move handles, the exact transform and mirroring use it.";
                    break;

                case EditorControls.ClearPivot:
                    Group.ClearPivotPoint();
                    PickingPivot = false;
                    RebuildMirror();
                    Message = "Pivot cleared. Transforms use the reference piece or the selection center again.";
                    break;

                case EditorControls.MirrorCopy:
                    Mirror.Begin(Group, TargetChunk, ScenePivotPiece());
                    Message = "Review the mirrored copies, then apply. The mirror plane goes through the pivot and follows the reference piece.";
                    break;

                case EditorControls.MirrorAxis:
                    Mirror.ToggleAxis(Group, TargetChunk, ScenePivotPiece());
                    break;

                case EditorControls.MirrorApply:
                    ApplyMirror();
                    break;

                case EditorControls.MirrorCancel:
                    Mirror.Close();
                    Message = "Mirror cancelled.";
                    break;

                case EditorControls.InteriorCheck:
                    if (SceneHouse != null && SceneHouse.Alive)
                    {
                        UI.SceneToolsOpen = false;
                        Validation.Close();
                        Interior.Open(SceneHouse, History.Revision, MapManager.Clock.Hour);
                        Message = "Rooms are outlined by floor: green reachable, orange blocked by a prop, red cut off. Pick a room to see the way there.";
                    }
                    break;

                case EditorControls.InteriorBack:
                    Interior.Close();
                    break;

                case EditorControls.InteriorRoom:
                    Interior.SelectRoom(Button.Value);
                    break;

                case EditorControls.InteriorScroll:
                    Interior.Scroll(Button.Value, UI.GetInteriorRows());
                    break;

                case EditorControls.InteriorEntrance:
                    Interior.ChooseNextEntrance();
                    break;

                case EditorControls.PlaytestHour:
                    Playtests.Steps.ChangeHour(Button.Value);
                    break;

                case EditorControls.PlaytestWeather:
                    Playtests.Steps.ChangeWeather(Button.Value);
                    break;

                case EditorControls.InteriorTab:
                    Interior.ShowPeople(Button.Value == 1);
                    break;

                case EditorControls.InteriorPerson:
                    Interior.SelectPerson(Button.Value);
                    break;

                case EditorControls.InteriorPeopleScroll:
                    Interior.ScrollPeople(Button.Value, UI.GetInteriorPeopleRows());
                    break;

                case EditorControls.InteriorJob:
                    if (Interior.CanEditSchedule())
                    {
                        Message = Interior.ChangeJob(Button.Value, History);
                    }
                    break;

                case EditorControls.InteriorShiftStart:
                case EditorControls.InteriorShiftEnd:
                    if (Interior.CanEditSchedule())
                    {
                        Message = Interior.ChangeShift(Button.Control == EditorControls.InteriorShiftEnd, Button.Value, History);
                    }
                    break;

                case EditorControls.InteriorRole:
                    if (Interior.CanSetRole())
                    {
                        Message = Interior.ChangeRole(Button.Value, History);
                    }
                    break;

                case EditorControls.InteriorSetEntrance:
                    if (Interior.CanSetEntrance())
                    {
                        Message = Interior.SetEntrance(History);
                    }
                    break;

                case EditorControls.ValidateMap:
                    UI.SceneToolsOpen = false;
                    Interior.Close();
                    Validation.Open(History.Revision);
                    Message = "Checking every building and the loose props of the loaded chunks. Pick an issue to select its piece.";
                    break;

                case EditorControls.ValidationBack:
                    Validation.Close();
                    break;

                case EditorControls.Measure:
                    Measure.Shown = !Measure.Shown;
                    Message = "Measure off.";
                    if (Measure.Shown)
                    {
                        Message = "Measure on: the selection's box with its size, and the distance between the last two picked pieces.";
                    }
                    break;

                case EditorControls.SelectionOpen:
                    if (SelectionSets.Open)
                    {
                        SelectionSets.Open = false;
                        SelectionSets.CancelRename();
                    }
                    else
                    {
                        UI.SceneToolsOpen = false;
                        Interior.Close();
                        Validation.Close();
                        Emitter.Close();
                        Material.Close();
                        SelectionSets.Open = true;
                        Message = "Filter the hierarchy and box selection by type and floor, or save and recall named selections.";
                    }
                    break;

                case EditorControls.SelectionBack:
                    SelectionSets.Open = false;
                    SelectionSets.CancelRename();
                    break;

                case EditorControls.SelectionType:
                    SelectionFilter.ChangeType(Button.Value);
                    BuildRows();
                    break;

                case EditorControls.SelectionFloor:
                    SelectionFilter.ChangeFloor(Button.Value);
                    BuildRows();
                    break;

                case EditorControls.SelectionClearFilter:
                    SelectionFilter.Clear();
                    BuildRows();
                    break;

                case EditorControls.SelectionKeep:
                    int Dropped = SelectionFilter.KeepIncluded(Group);
                    UpdateGroupTarget();
                    BuildRows();
                    Message = "Kept " + Group.DicSelected.Count + " pieces, dropped " + Dropped + ".";
                    break;

                case EditorControls.SelectionListed:
                    SelectListedPieces();
                    break;

                case EditorControls.SelectionSave:
                    Message = SelectionSets.SaveSelection(Group);
                    break;

                case EditorControls.SelectionSet:
                    Message = SelectionSets.SelectSet(Button.Value, Group, Visibility, ShiftHeld || Group.Additive);
                    UpdateGroupTarget();
                    BuildRows();
                    break;

                case EditorControls.SelectionSetAdd:
                    Message = SelectionSets.AddSelection(SelectionSets.ChosenIndex, Group);
                    break;

                case EditorControls.SelectionSetRemove:
                    Message = SelectionSets.RemoveSelection(SelectionSets.ChosenIndex, Group);
                    break;

                case EditorControls.SelectionSetRename:
                    SelectionSets.BeginRename(SelectionSets.ChosenIndex);
                    Message = "Type the set's name, then press Enter.";
                    break;

                case EditorControls.SelectionSetDelete:
                    Message = SelectionSets.DeleteSet(SelectionSets.ChosenIndex);
                    break;

                case EditorControls.SelectionSetScroll:
                    SelectionSets.FirstRow = Math.Max(0, SelectionSets.FirstRow + Button.Value);
                    break;

                case EditorControls.EmitterOpen:
                    FurnitureItem SelectedProp = GetSelectedFurniture();
                    if (SelectedProp != null)
                    {
                        UI.SceneToolsOpen = false;
                        Interior.Close();
                        Validation.Close();
                        Material.Close();
                        Emitter.Open(SelectedProp, Group.DicSelected[Group.Reference]);
                        Message = "Lamp light is drawn in its colour around the bulb, the sound radius in blue.";
                    }
                    break;

                case EditorControls.EmitterBack:
                    Emitter.Close();
                    break;

                case EditorControls.MaterialOpen:
                    if (Group.DicSelected.Count > 0)
                    {
                        UI.SceneToolsOpen = false;
                        Interior.Close();
                        Validation.Close();
                        Emitter.Close();
                        SelectionSets.Open = false;
                        SelectionSets.CancelRename();
                        Material.OpenSelection(Group);
                        Message = "Paint and variants apply to the selection. Effect attachments are drawn where the effects leave the model.";
                    }
                    break;

                case EditorControls.MaterialBack:
                    Material.Close();
                    break;

                case EditorControls.MaterialPaint:
                    Message = Material.ChangePaint(Button.Value, History);
                    break;

                case EditorControls.MaterialVariant:
                    Message = Material.ChangeVariant(Button.Value, History);
                    break;

                case EditorControls.MaterialEffect:
                    Message = Material.ChangeEffect(Button.Value);
                    break;

                case EditorControls.MaterialEditEffect:
                    Message = Material.OpenEffectEditor(LifeSimRenderResources.Get(GameScreen.GraphicsDevice).TavernEffects);
                    break;

                case EditorControls.EmitterColor:
                    Message = Emitter.ChangeColor(Button.Value, History);
                    break;

                case EditorControls.EmitterIntensity:
                    Message = Emitter.ChangeIntensity(Button.Value, History);
                    break;

                case EditorControls.EmitterReach:
                    Message = Emitter.ChangeReach(Button.Value, History);
                    break;

                case EditorControls.EmitterSchedule:
                    Message = Emitter.ChangeSchedule(History);
                    break;

                case EditorControls.EmitterSound:
                    Message = Emitter.ChangeSound(Button.Value, History);
                    break;

                case EditorControls.EmitterRadius:
                    Message = Emitter.ChangeRadius(Button.Value, History);
                    break;

                case EditorControls.EmitterVolume:
                    Message = Emitter.ChangeVolume(Button.Value, History);
                    break;

                case EditorControls.ValidationRescan:
                    Validation.Rescan(History.Revision);
                    break;

                case EditorControls.ValidationTab:
                    Validation.ShowsTests = Button.Value == 1;
                    break;

                case EditorControls.ValidationIssue:
                    Validation.Filter.Typing = false;
                    if (Button.Value < Validation.Filter.ListShownIssues.Count)
                    {
                        JumpToIssue(Validation.Filter.ListShownIssues[Button.Value]);
                    }
                    break;

                case EditorControls.ValidationScroll:
                    Validation.Scroll(Button.Value, UI.GetIssueRows());
                    break;

                case EditorControls.ValidationKind:
                    Validation.Filter.ShiftKind(Button.Value);
                    Validation.FirstRow = 0;
                    break;

                case EditorControls.ValidationFloor:
                    Validation.Filter.OnlyShownFloor = !Validation.Filter.OnlyShownFloor;
                    Validation.FirstRow = 0;
                    break;

                case EditorControls.ValidationSearch:
                    if (Input.IsPadActive())
                    {
                        IssueSearchInput = TextPrompt.Show("Find in issues", "Words the issue text or kind must hold.", Validation.Filter.Search);
                    }
                    else
                    {
                        Validation.Filter.Typing = !Validation.Filter.Typing;
                    }
                    break;

                case EditorControls.Shortcuts:
                    Message = ShortcutPanel.Toggle();
                    break;

                case EditorControls.ShortcutKey:
                    Message = ShortcutPanel.BeginCapture(ShortcutPanel.ListShownShortcuts[Button.Value], ShortcutList.Captures.Key);
                    break;

                case EditorControls.ShortcutPad:
                    Message = ShortcutPanel.BeginCapture(ShortcutPanel.ListShownShortcuts[Button.Value], ShortcutList.Captures.PadButton);
                    break;

                case EditorControls.ShortcutSearch:
                    if (Input.IsPadActive())
                    {
                        ShortcutSearchInput = TextPrompt.Show("Find a shortcut", "Words the name, place, key or button must hold.", ShortcutPanel.Search);
                    }
                    else
                    {
                        ShortcutPanel.Typing = !ShortcutPanel.Typing;
                    }
                    break;

                case EditorControls.ShortcutScroll:
                    ShortcutPanel.Scroll(Button.Value, UI.GetShortcutRows());
                    break;

                case EditorControls.ShortcutReset:
                    Message = Shortcuts.ResetAll();
                    break;

                case EditorControls.ValidationTestScroll:
                    Validation.ScrollTests(Button.Value, UI.GetValidationRows(), WorldStream.Slot.Playtests.Count);
                    break;

                case EditorControls.ValidationTest:
                    if (Button.Value < WorldStream.Slot.Playtests.Count && !Playtests.Runner.RunningAll)
                    {
                        StartPlaytests(WorldStream.Slot.Playtests[Button.Value]);
                    }
                    break;

                case EditorControls.RunStaleTests:
                    if (Validation.ListStaleTests.Count > 0 && !Playtests.Runner.RunningAll)
                    {
                        StartPlaytests(null, new List<SavedNpcPlaytest>(Validation.ListStaleTests));
                        Message = "Running the " + Validation.ListStaleTests.Count + " stale playtests.";
                    }
                    break;

                case EditorControls.Floor:
                    ChangeFloor(Button.Value);
                    break;

                case EditorControls.Radius:
                case EditorControls.WaterLook:
                case EditorControls.WaterLevel:
                case EditorControls.LeftGravel:
                case EditorControls.RightGravel:
                case EditorControls.RoadMaterial:
                case EditorControls.RoadSnap:
                case EditorControls.RoadCurve:
                case EditorControls.RoadPoint:
                case EditorControls.DeleteRoad:
                case EditorControls.CrossingKind:
                case EditorControls.ApplyRoad:
                case EditorControls.RiverMode:
                case EditorControls.RemovePoint:
                case EditorControls.ApplyRiver:
                case EditorControls.TerrainFalloff:
                case EditorControls.TerrainStrength:
                case EditorControls.TerrainLotMask:
                case EditorControls.TerrainDoorways:
                case EditorControls.TerrainHeightMask:
                case EditorControls.TerrainLevel:
                case EditorControls.TerrainMix:
                case EditorControls.PaintGround:
                case EditorControls.PaintSetting:
                case EditorControls.RoadPreset:
                case EditorControls.WaterPreset:
                    string ToolMessage = Terrain.Activate(Button, History);
                    if (ToolMessage != "")
                    {
                        Message = ToolMessage;
                    }
                    break;

                case EditorControls.Resize:
                    ResizeBlock(Button.Value);
                    break;

                case EditorControls.RotateCopy:
                    Placement.Rotate(CopyTurn());
                    break;

                case EditorControls.Duplicate:
                    if (Page == Pages.Scene)
                    {
                        DuplicateScene();
                        break;
                    }
                    DuplicateBlock();
                    break;

                case EditorControls.Delete:
                    DeletePiece();
                    break;

                case EditorControls.Transform:
                    float Step = 1f;
                    if (Grid)
                    {
                        Step = MoveGridSpacing();
                    }
                    if (Button.Value % 2 == 0)
                    {
                        Step = -Step;
                    }
                    Vector3 Offset = Vector3.Zero;
                    float Turn = 0f;
                    switch (Button.Value / 2)
                    {
                        case 0:
                            Offset.X = Step;
                            break;

                        case 1:
                            Offset.Y = Step;
                            break;

                        case 2:
                            Offset.Z = Step;
                            break;

                        case 3:
                            Turn = Math.Sign(Step) * MathHelper.Pi / 12f;
                            if (Page == Pages.Scene)
                            {
                                Turn = Math.Sign(Step) * SceneTurn();
                            }
                            break;
                    }
                    Transform(Offset, Turn);
                    break;
            }
        }

        // Play Here, saved playtests, their timelines, copies, step editor and route recording.
        void ActivatePlaytestControl(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.PlayHere:
                    MapManager.ScenePlay.Open();
                    break;

                case EditorControls.RealTimeEncounters:
                    MapManager.Encounters.RealTimeEncounters = !MapManager.Encounters.RealTimeEncounters;
                    Message = "Encounters play in turns from now on.";
                    if (MapManager.Encounters.RealTimeEncounters)
                    {
                        Message = "Encounters play in real time from now on.";
                    }
                    break;

                case EditorControls.CancelPlayHere:
                    MapManager.ScenePlay.Choosing = false;
                    MapManager.ScenePlay.Message = "";
                    break;

                case EditorControls.PlayCharacter:
                    MapManager.ScenePlay.Selected = Button.Value;
                    break;

                case EditorControls.PlayScroll:
                    MapManager.ScenePlay.First += Button.Value;
                    break;

                case EditorControls.Timeline:
                    if (Playtests.Runner.Current != null)
                    {
                        Message = "Finish or stop the current playtest to inspect its history.";
                        break;
                    }
                    if (Button.Value < 0)
                    {
                        UI.Timeline = Playtests.Steps.Test;
                    }
                    else if (Playtests.GetTestAt(Button.Value) != null)
                    {
                        UI.Timeline = Playtests.GetTestAt(Button.Value);
                    }
                    UI.FirstPreviousMarker = 0;
                    UI.FirstLatestMarker = 0;
                    UI.SelectedMarker = null;
                    UI.TimelineHint = "";
                    Typing = false;
                    Playtests.Route.Following = false;
                    break;

                case EditorControls.CopyTest:
                    UI.CopyTest = new PlaytestCopy(UI.Timeline);
                    break;

                case EditorControls.CopyBack:
                    UI.CopyTest = null;
                    break;

                case EditorControls.CopyBuilding:
                    if (Button.Value < 0)
                    {
                        UI.CopyTest = new PlaytestCopy(UI.Timeline);
                        break;
                    }
                    Structure Building = UI.CopyTest.ListBuildings[Button.Value];
                    MapInfo Home = CameraChunk(Convert.ToSingle(Building.OriginX), Convert.ToSingle(Building.OriginY));
                    if (Home != null)
                    {
                        MapManager.AwakeMap(Home);
                        if (UI.CopyTest.ChooseBuilding(Building))
                        {
                            PlaceView(Home, new Vector3(Convert.ToSingle(Building.OriginX), Building.Bounds.Min.Z, Convert.ToSingle(Building.OriginY)));
                        }
                    }
                    break;

                case EditorControls.CopyRow:
                    UI.CopyTest.Selected = Button.Value;
                    UI.CopyTest.FirstOption = 0;
                    UI.CopyTest.Message = "";
                    ShowCopyTarget();
                    break;

                case EditorControls.CopyOption:
                    UI.CopyTest.ChooseOption(Button.Value);
                    ShowCopyTarget();
                    break;

                case EditorControls.CopyScroll:
                    UI.CopyTest.First += Button.Value;
                    break;

                case EditorControls.CopyOptionScroll:
                    UI.CopyTest.FirstOption += Button.Value;
                    break;

                case EditorControls.CopySave:
                    SavedNpcPlaytest NewTest = UI.CopyTest.Save();
                    if (NewTest != null)
                    {
                        SceneHouse = UI.CopyTest.Destination;
                        UI.CopyTest = null;
                        UI.Timeline = NewTest;
                        UI.SelectedMarker = null;
                        UI.FirstPreviousMarker = UI.FirstLatestMarker = 0;
                        UI.TimelineHint = "Saved " + NewTest.Name + ". Return to Scene to run it.";
                        UI.First = 0;
                        BuildRows();
                    }
                    break;

                case EditorControls.TimelineBack:
                    UI.Timeline = null;
                    UI.SelectedMarker = null;
                    BuildRows();
                    break;

                case EditorControls.PreviousMarker:
                case EditorControls.LatestMarker:
                    int RunIndex = 0;
                    if (Button.Control == EditorControls.LatestMarker)
                    {
                        RunIndex = UI.Timeline.ListRuns.Count - 1;
                    }
                    PlaytestMarker Marker = UI.Timeline.ListRuns[RunIndex].ListMarkers[Button.Value];
                    UI.SelectedMarker = Marker;
                    MapInfo MarkerMap = CameraChunk(Marker.Point.X, Marker.Point.Z);
                    if (MarkerMap != null)
                    {
                        Floor = Marker.Floor;
                        Visibility.CutFloors = true;
                        PlaceView(MarkerMap, Marker.Point);
                        UI.TimelineHint = Marker.Seconds.ToString("0.0") + "s / " + Marker.PersonName + " " + Marker.Description() + " / Floor " + Floor;
                    }
                    else
                    {
                        UI.TimelineHint = "The recorded location is unavailable.";
                    }
                    break;

                case EditorControls.PreviousScroll:
                    UI.FirstPreviousMarker += Button.Value;
                    break;

                case EditorControls.LatestScroll:
                    UI.FirstLatestMarker += Button.Value;
                    break;

                case EditorControls.RequireMarker:
                    UI.TimelineHint = ScenePlaytests.ChangeTimelineCheck(UI.Timeline, UI.SelectedMarker, -1);
                    break;

                case EditorControls.RemoveCheck:
                    UI.TimelineHint = ScenePlaytests.ChangeTimelineCheck(UI.Timeline, null, Button.Value);
                    break;

                case EditorControls.EditPlaytest:
                    SavedNpcPlaytest Saved = Playtests.GetTestAt(Button.Value);
                    if (Saved != null)
                    {
                        Playtests.Cancel();
                        Lots.Close();
                        Group.Clear();
                        Target = null;
                        Typing = false;
                        Playtests.Steps.Open(Saved);
                    }
                    break;

                case EditorControls.StepRow:
                    Playtests.Steps.Edit(PlaytestEditor.Commands.Select, Button.Value, Floor);
                    break;

                case EditorControls.PlaytestRoster:
                    if (Playtests.Steps.Roster)
                    {
                        Playtests.Steps.Roster = false;
                        Playtests.Steps.PendingPerson = null;
                        Playtests.Steps.Message = "";
                    }
                    else
                    {
                        Playtests.Steps.OpenRoster();
                    }
                    break;

                case EditorControls.PlaytestPerson:
                    Playtests.Steps.ChoosePerson(Button.Value);
                    break;

                case EditorControls.RosterScroll:
                    Playtests.Steps.FirstPerson += Button.Value;
                    break;

                case EditorControls.StepCommand:
                    string StepHint;
                    if (Playtests.EditStep((PlaytestEditor.Commands)Button.Value, Floor, UI.VisibleRows, out StepHint))
                    {
                        BuildRows();
                    }
                    if (StepHint != "")
                    {
                        Message = StepHint;
                    }
                    break;

                case EditorControls.RunNearbyPlaytests:
                    if (SceneHouse != null && SceneHouse.Alive && Playtests.ListNearbyTests.Count > 0)
                    {
                        StartPlaytests(null, Playtests.ListNearbyTests);
                    }
                    else
                    {
                        Message = "No saved playtests use this structure.";
                    }
                    break;

                case EditorControls.RunAllPlaytests:
                    StartPlaytests(null);
                    break;

                case EditorControls.RerunPlaytest:
                    if (Playtests.Runner.Inspected != null)
                    {
                        StartPlaytests(Playtests.Runner.Inspected);
                    }
                    break;

                case EditorControls.StopPlaytests:
                    Playtests.Cancel();
                    Message = "Playtests stopped.";
                    BuildRows();
                    break;

                case EditorControls.RouteStart:
                    UI.SceneToolsOpen = false;
                    Playtests.Runner.Cancel(Playtests.Route);
                    BuildRows();
                    Lots.Close();
                    Group.Clear();
                    Target = null;
                    Playtests.Route.Begin();
                    break;

                case EditorControls.SavePlaytest:
                    Playtests.AskName();
                    break;

                case EditorControls.RunRoute:
                    Playtests.Route.Run();
                    break;

                case EditorControls.FollowRoute:
                    Playtests.Route.Following = !Playtests.Route.Following;
                    break;

                case EditorControls.StopRoute:
                    Playtests.Route.Stop();
                    Playtests.Runner.Cancel(Playtests.Route);
                    BuildRows();
                    break;

                case EditorControls.RouteGround:
                    Playtests.Route.Mode = SceneRoute.Modes.Ground;
                    Playtests.Route.Status = "Pick the ground, a floor or a landing.";
                    break;

                case EditorControls.RouteClear:
                    Playtests.Cancel();
                    Message = "";
                    break;

                case EditorControls.RouteSolids:
                    Playtests.Route.ShowSolids = !Playtests.Route.ShowSolids;
                    break;

                case EditorControls.SelectBlocker:
                    UI.SceneToolsOpen = false;
                    SelectRouteBlocker(Playtests.Route.Diagnostics.Blocker);
                    break;

                case EditorControls.PlaytestPause:
                    Message = MapManager.Pace.TogglePause();
                    break;

                case EditorControls.PlaytestStep:
                    Message = MapManager.Pace.Step();
                    break;

                case EditorControls.PlaytestSpeed:
                    Message = MapManager.Pace.ChangeSpeed(Button.Value);
                    break;

                case EditorControls.PlaytestClock:
                    Playtests.Route.ShiftHour(MapManager.Clock, Button.Value);
                    Message = "Clock moved to " + TownPerson.GetHourLabel(Convert.ToSingle(MapManager.Clock.Hour)) + " for this run.";
                    break;

                case EditorControls.PlaytestRestart:
                    if (Playtests.Runner.Current != null && !Playtests.Runner.RunningAll)
                    {
                        StartPlaytests(Playtests.Runner.Current);
                        Message = "Restarted from the recorded hour, weather, starts and random rolls.";
                    }
                    break;

                case EditorControls.PlaytestSpawnPerson:
                    Message = Playtests.Spawn.ChangePerson(Button.Value);
                    break;

                case EditorControls.PlaytestSpawnPlace:
                    Message = Playtests.Spawn.BeginPlacing();
                    break;
            }
        }

        // Moves the view to the character's feet on their floor.
        void ViewPerson(PlayerCharacter Person)
        {
            MapInfo Here = Person.SharedMapContex.CurrentMapInfo;
            if (Here != null)
            {
                Floor = ActionPanelLifeCursor.FloorUnder(Here, Person.Position);
                PlaceView(Here, ChunkOrigin.ModelWorld(Person.Position, ChunkOrigin.Shift(Here)));
            }
        }

        // Finding props and replacing them with another model.
        void ActivateReplacementControl(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.FindProps:
                case EditorControls.ReplaceProp:
                    if (Group.DicSelected.Count == 1 && Group.Reference is FurnitureItem Furnishing && Furnishing.Interaction != "Dungeon Gate")
                    {
                        if (UI.Replacement == null)
                        {
                            UI.Replacement = new PropReplacement(Furnishing, Group.DicSelected[Furnishing], Visibility);
                            Visibility.SetReplacement(UI.Replacement);
                        }
                        if (Button.Control == EditorControls.FindProps)
                        {
                            UI.Replacement.ChangeScope(PropReplacement.Scopes.Floor);
                        }
                        Typing = false;
                    }
                    break;

                case EditorControls.PropScope:
                    UI.Replacement.ChangeScope((PropReplacement.Scopes)Button.Value);
                    break;

                case EditorControls.PropInclude:
                    PropLocation Location = UI.Replacement.ListLocations[Button.Value];
                    UI.Replacement.Include(Location, !Location.Included);
                    break;

                case EditorControls.PropIncludeAll:
                    foreach (PropLocation Match in UI.Replacement.ListLocations)
                    {
                        UI.Replacement.Include(Match, Button.Value != 0);
                    }
                    break;

                case EditorControls.PropScroll:
                    UI.Replacement.FirstLocation += Button.Value;
                    break;

                case EditorControls.PropView:
                    PropLocation Place = UI.Replacement.ListLocations[Button.Value];
                    if (Place.Bind(Place.AtStart))
                    {
                        Floor = Place.Live.Floor;
                        PlaceView(Place.Chunk, ChunkOrigin.ModelWorld(Place.Live.Position, ChunkOrigin.Shift(Place.Live, ChunkOrigin.Near(Place.Chunk))));
                    }
                    break;

                case EditorControls.ReplaceChoice:
                    UI.Replacement.Searching = false;
                    UI.Replacement.Choose(Button.Value);
                    break;

                case EditorControls.ReplaceFilter:
                    UI.Replacement.SeatsOnly = !UI.Replacement.SeatsOnly;
                    UI.Replacement.Filter();
                    break;

                case EditorControls.ReplaceScroll:
                    UI.Replacement.First += Button.Value;
                    break;

                case EditorControls.ReplaceSearch:
                    UI.Replacement.Searching = true;
                    break;

                case EditorControls.ReplaceCancel:
                    EndReplacement();
                    break;

                case EditorControls.ReplaceApply:
                    if (UI.Replacement.Chosen != null && UI.Replacement.IncludedCount > 0 && !UI.Replacement.Scanning && !UI.Replacement.Failed)
                    {
                        ReplacePropEdit Swap = new ReplacePropEdit(UI.Replacement);
                        if (Swap.Count == 0)
                        {
                            EndReplacement();
                            break;
                        }
                        if (Swap.Switch())
                        {
                            History.Add(Swap);
                            Message = Swap.Label;
                            EndReplacement();
                        }
                        else
                        {
                            UI.Replacement.Message = "The original prop changed. Cancel and select it again.";
                        }
                    }
                    break;
            }
        }

        // The numeric transform inspector and the point-to-point snap.
        void ActivateTransformToolControl(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.NumericTransform:
                    if (Group.Reference != null && Group.Copies == null)
                    {
                        ClearDrag();
                        Typing = false;
                        UI.TransformInspector = new SceneTransformInspector(Group, Group.DicSelected[Group.Reference], Owner.Session, SceneGridSpacing, SceneAngleDegrees, SceneReferencePivot, TextPrompt);
                    }
                    break;

                case EditorControls.PointSnap:
                case EditorControls.SnapRestart:
                    if (Group.Reference != null)
                    {
                        UI.PointTool = new ScenePointSnap(Group, Group.DicSelected[Group.Reference], Owner.Session);
                        Typing = false;
                    }
                    break;

                case EditorControls.SnapHeading:
                    UI.PointTool.Orienting = true;
                    UI.PointTool.Message = "Pick a second point on the original selection to set its direction.";
                    break;

                case EditorControls.SnapApply:
                    if (UI.PointTool.Apply())
                    {
                        History.Add(UI.PointTool.Edit);
                        UI.PointTool = null;
                        Message = "Snapped the selection.";
                        BuildRows();
                    }
                    else
                    {
                        UI.PointTool.Message = "The points or selection changed, or the destination is unavailable. Restart to pick again.";
                    }
                    break;

                case EditorControls.SnapCancel:
                    UI.PointTool = null;
                    break;
            }
        }

        // The Scene tools: selection, visibility and locks, views, lots, buildings and saved groups.
        void ActivateSceneControl(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.SceneTools:
                    UI.SceneToolsOpen = !UI.SceneToolsOpen;
                    Typing = false;
                    break;

                case EditorControls.BoxSelect:
                    if (CanPickThrough())
                    {
                        UI.BoxSelectOpen = true;
                        UI.SceneToolsOpen = false;
                        Typing = false;
                        HasHit = false;
                    }
                    break;

                case EditorControls.BoxSelectFilter:
                    SelectionFilter.ChangeType(1);
                    BuildRows();
                    break;

                case EditorControls.PickThrough:
                    if (UI.PickThroughOpen)
                    {
                        ClosePickThrough();
                    }
                    else if (CanPickThrough())
                    {
                        UI.PickThroughOpen = true;
                        UI.SceneToolsOpen = false;
                        Typing = false;
                    }
                    break;

                case EditorControls.PickThroughRow:
                    PickThrough(PickedThrough.SamplePoint, Button.Value);
                    break;

                case EditorControls.TopView:
                case EditorControls.FrontView:
                case EditorControls.SideView:
                    Camera.Yaw = 0f;
                    Camera.Pitch = MathHelper.PiOver2;
                    if (Button.Control == EditorControls.TopView)
                    {
                        Camera.Pitch = 0f;
                    }
                    else if (Button.Control == EditorControls.SideView)
                    {
                        Camera.Yaw = MathHelper.PiOver2;
                    }
                    Camera.Aim(Focus);
                    FrameSceneSelection();
                    break;

                case EditorControls.FrameScene:
                    FrameSceneSelection();
                    break;

                case EditorControls.NewSceneLot:
                case EditorControls.EditSceneLot:
                    Group.Clear();
                    Target = null;
                    Playtests.Route.Clear();
                    UI.SceneToolsOpen = false;
                    if (Button.Control == EditorControls.NewSceneLot)
                    {
                        Lots.New(SceneHouse);
                    }
                    else
                    {
                        BuildingZone Lot = SceneLot;
                        if (SceneHouse != null && SceneHouse.Alive)
                        {
                            Lot = SceneHouse.Lot;
                        }
                        if (Lot != null && WorldStream.Lots.Find(Lot.Id) != Lot)
                        {
                            Lot = null;
                        }
                        Lots.Select(Lot);
                    }
                    break;

                case EditorControls.SceneBack:
                    if (Hierarchy.CanGoBack())
                    {
                        RestoreSceneView(Hierarchy.GoBack(Hierarchy.GetView(Search, UI.First)));
                    }
                    break;

                case EditorControls.SceneForward:
                    if (Hierarchy.CanGoForward())
                    {
                        RestoreSceneView(Hierarchy.GoForward(Hierarchy.GetView(Search, UI.First)));
                    }
                    break;

                case EditorControls.RenameBuilding:
                    if (SceneHouse != null && SceneHouse.Alive)
                    {
                        RenamingHouse = SceneHouse;
                        string Prompt = "Rename " + SceneHouse.DisplayName + ". Leave empty to use its default name.";
                        BuildingNameInput = TextPrompt.Show("Rename building", Prompt, SceneHouse.Name);
                    }
                    break;

                case EditorControls.SelectSupportedProps:
                    Message = Group.IncludeSupportedProps(Visibility);
                    UI.SceneToolsOpen = false;
                    UpdateGroupTarget();
                    BuildRows();
                    break;

                case EditorControls.SurfaceDrag:
                    UI.MountOnDrag = !UI.MountOnDrag;
                    break;

                case EditorControls.LockSelection:
                    if (Group.DicSelected.Count > 0)
                    {
                        Visibility.LockSelection(Group.DicSelected);
                        RefreshAfterLockChange();
                        Message = "Selection locked.";
                    }
                    break;

                case EditorControls.ToggleShellLock:
                    if (SceneHouse != null && SceneHouse.Alive)
                    {
                        bool Locked = !Visibility.ShellLocked(SceneHouse);
                        Visibility.SetShellLock(SceneHouse, Locked);
                        RefreshAfterLockChange();
                        Message = SceneHouse.DisplayName + " shell unlocked.";
                        if (Locked)
                        {
                            Message = SceneHouse.DisplayName + " shell locked.";
                        }
                    }
                    break;

                case EditorControls.UnlockAll:
                    Visibility.UnlockAll();
                    RefreshAfterLockChange();
                    Message = "All pieces unlocked.";
                    break;

                case EditorControls.Hide:
                case EditorControls.Isolate:
                case EditorControls.ShowAll:
                    if (Button.Control == EditorControls.ShowAll)
                    {
                        Visibility.ShowAll();
                        Message = "Showing all pieces and floors.";
                    }
                    else if (Group.DicSelected.Count == 0)
                    {
                        Message = "Select one or more pieces first.";
                    }
                    else if (Button.Control == EditorControls.Hide)
                    {
                        Visibility.Hide(Group.DicSelected);
                        Group.Clear();
                        UpdateGroupTarget();
                        Message = "Selection hidden.";
                    }
                    else
                    {
                        Visibility.Isolate(Group.DicSelected);
                        Message = "Showing only the selected pieces.";
                    }
                    BuildRows();
                    break;

                case EditorControls.SaveGroup:
                    string BaseName = SceneHierarchy.GetPieceName(Group.Reference);
                    if (string.IsNullOrWhiteSpace(BaseName) || BaseName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || BaseName.Length > 60)
                    {
                        BaseName = "Scene";
                    }
                    BaseName += " group";
                    Group.PendingName = BaseName;
                    int Suffix = 2;
                    while (File.Exists(Path.Combine(SceneGroup.GroupFolder, Group.PendingName + ".bin")))
                    {
                        Group.PendingName = BaseName + " " + Suffix++;
                    }
                    Group.ReplaceName = true;
                    Message = "Type a name or keep the suggestion. Enter saves. Esc cancels.";
                    break;

                case EditorControls.GroupPanel:
                    Group.Arranging = Button.Value == 1;
                    if (Group.Arranging)
                    {
                        Message = "The last picked piece sets the reference axes. Equal gaps keep both ends fixed.";
                    }
                    break;

                case EditorControls.Arrange:
                    Arrange(Enum.GetValues<SceneGroup.Arrangements>()[Button.Value]);
                    break;

                case EditorControls.MultiSelect:
                    Group.Additive = !Group.Additive;
                    break;
            }
        }

        // The character roster, sheet and player slots.
        void ActivateCharacterControl(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.ScrollAssignments:
                    UI.FirstAssignment += Button.Value;
                    break;

                case EditorControls.InspectPage:
                case EditorControls.InspectUse:
                case EditorControls.InspectScroll:
                    bool WasBrowsingGear = People.BrowsingGear;
                    string InspectorMessage = People.Activate(Button);
                    if (InspectorMessage.Length > 0)
                    {
                        Message = InspectorMessage;
                    }
                    if (WasBrowsingGear != People.BrowsingGear)
                    {
                        BuildRows();
                        UI.First = 0;
                    }
                    break;

                case EditorControls.AssignedSlot:
                    People.Selected = Owner.Session.Assigned[Button.Value];
                    People.DraggedAssignment = People.Selected;
                    Message = "Drag a numbered slot to reorder. In play, use 1-9 or cycle with Q and E.";
                    break;

                case EditorControls.Character:
                    if (Button.Value == 3)
                    {
                        Message = People.NextPackSize();
                        break;
                    }
                    PlayerCharacter Selected = People.Selected;
                    if (Button.Value == 2 && Selected != null)
                    {
                        string ToggleMessage = People.ToggleAssignment(Owner, History);
                        if (ToggleMessage != "")
                        {
                            Message = ToggleMessage;
                        }
                        break;
                    }
                    if (Selected == null || Selected.Movement.ResidentChunk == null)
                    {
                        break;
                    }
                    if (Button.Value == 0)
                    {
                        People.Inspector.Show(Selected, ResidentInspector.Pages.Sheet);
                    }
                    else if (Selected.SharedMapContex.User == null || Selected.SharedMapContex.User == Owner)
                    {
                        Owner.Session.CloseAdmin();
                        AddToPanelListAndSelect(new ActionPanelTakeCharacter(Owner, MapManager, ListActionMenuChoice, Selected));
                    }
                    else
                    {
                        Message = "Another player controls this character.";
                    }
                    break;
            }
        }

        // Copies the map as the editor shows it into a named checkpoint. Checkpoints are restored from the map picker.
        void SaveCheckpoint(string Name)
        {
            if (Name == null)
            {
                return;
            }
            Name = Name.Trim();
            string Problem = WorldCheckpoint.GetNameProblem(WorldStream.Slot, Name);
            if (Problem.Length > 0)
            {
                Message = Problem;
                return;
            }
            WorldCheckpoint Saved = WorldCheckpoint.CaptureOpen(Name);
            Message = "Saved checkpoint " + Saved.Name + ". Restore it from the map picker > Checkpoints.";
        }

        // Saved views, the world map and map generation.
        void ActivateWorldControl(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.SaveView:
                    WorldTab.AskNewName();
                    break;

                case EditorControls.SaveCheckpoint:
                    CheckpointNameInput = TextPrompt.Show("Save map checkpoint", "Name this checkpoint. Unsaved edits are included; the map stays unsaved.",
                        WorldCheckpoint.GetTimedName(WorldStream.Slot, "Checkpoint"));
                    break;

                case EditorControls.RenameView:
                    WorldTab.AskRename(SelectedRow);
                    break;

                case EditorControls.DeleteView:
                    string DeleteQuestion = WorldTab.AskDelete(SelectedRow);
                    if (DeleteQuestion != "")
                    {
                        Message = DeleteQuestion;
                    }
                    break;

                case EditorControls.JumpOnMap:
                    JumpOnMap();
                    break;

                case EditorControls.MapSize:
                    WorldTab.MapSize = Button.Value;
                    break;

                case EditorControls.Generate:
                    int Seed = WorldTab.GetGenerationSeed(SelectedRow);
                    WorldGenerator.WorldSize Size = WorldTab.GetGenerationSize(SelectedRow);
                    Message = WorldStream.SaveWorld();
                    if (string.IsNullOrEmpty(Message))
                    {
                        Suspended = true;
                        WorldTab.Generation.Release();
                        AddToPanelListAndSelect(new ActionPanelGenerateMap(Owner, MapManager, ListActionMenuChoice, Seed, Size, WorldTab.Generation.Settings));
                    }
                    break;
            }
        }

        // Generates the seed while the editor waits, then rebuilds the region as one undo step. Esc cancels.
        void UpdateRegionRegeneration()
        {
            if (Keyboard.GetState().IsKeyDown(Keys.Escape))
            {
                RegionCancelHeld = true;
                return;
            }
            if (RegionCancelHeld)
            {
                RegionCancelHeld = false;
                WorldTab.Region.Cancel();
                Message = "Region regeneration cancelled.";
                return;
            }
            if (!WorldTab.Region.Step())
            {
                return;
            }
            string Report;
            WorldEdit Edit = WorldTab.Region.Merge(out Report);
            if (Edit != null)
            {
                History.Add(Edit);
            }
            Message = Report;
        }

        // Even values step back and odd values step forward.
        static int GetRegionStep(int Value)
        {
            if (Value % 2 == 1)
            {
                return 1;
            }
            return -1;
        }

        // Moves the camera over the village the region is centered on.
        void FocusRegionTown()
        {
            Vector2 Center = WorldTab.Region.GetCenter();
            MapInfo Chunk = CameraChunk(Center.X, Center.Y);
            if (Chunk == null)
            {
                return;
            }
            Vector3 Corner = ChunkOrigin.Shift(Chunk);
            float Ground = HeightField.View(Chunk, Center.X - Corner.X, Center.Y - Corner.Z, 0);
            PlaceView(Chunk, new Vector3(Center.X, Ground, Center.Y));
        }

        // The region's edge, green rings on protected buildings and orange rings on the ones it replaces.
        void DrawRegionMarks(CustomSpriteBatch Batch)
        {
            EditorRing Ring = GetRing();
            Vector2 Center = WorldTab.Region.GetCenter();
            float Height;
            if (PathReadout.SampleGround(Center, out Height))
            {
                Ring.Draw(Batch, new Vector3(Center.X, Height, Center.Y), WorldTab.Region.GetRadius(), Color.Gold);
            }
            foreach (RegionBuilding Building in WorldTab.Region.ListBuildings)
            {
                Vector2 BuildingCenter = Building.GetCenter();
                if (!PathReadout.SampleGround(BuildingCenter, out Height))
                {
                    continue;
                }
                Color Ink = Color.Orange;
                if (Building.Protected)
                {
                    Ink = Color.LimeGreen;
                }
                Ring.Draw(Batch, new Vector3(BuildingCenter.X, Height, BuildingCenter.Y), 48f, Ink);
            }
        }

        // The seed preview over the world view: land and water, the region borders in white and each village's reach in its region's color.
        void DrawGenerationPreview(CustomSpriteBatch Batch)
        {
            Rectangle View = UI.View;
            int Side = Math.Min(View.Width - 32, View.Height - 76);
            if (Side < 32)
            {
                return;
            }

            Batch.Draw(GameScreen.sprPixel, View, new Color(0, 0, 0, 210));
            Rectangle MapBounds = new Rectangle(View.X + (View.Width - Side) / 2, View.Y + 16, Side, Side);
            Texture2D Picture = WorldTab.Generation.GetTexture(Batch.GraphicsDevice);
            if (Picture != null)
            {
                Batch.Draw(Picture, MapBounds, Color.White);
            }
            ProjectEternity.Core.TextHelper.DrawText(Batch, WorldTab.Generation.GetStatus(), new Vector2(MapBounds.X, MapBounds.Bottom + 8), Color.White);
            ProjectEternity.Core.TextHelper.DrawText(Batch, "Blue tavern, gold abandoned, red demonic. White lines are region borders.", new Vector2(MapBounds.X, MapBounds.Bottom + 30), Color.LightGray);
        }

        void RefreshAfterLockChange()
        {
            PlacedPiece PreviousReference = Group.Reference;
            Group.RemoveLocked(Visibility);
            if (Group.Reference != PreviousReference || (Target != null && Visibility.IsLocked(Target)))
            {
                Structure FocusedHouse = SceneHouse;
                BuildingZone FocusedLot = SceneLot;
                UpdateGroupTarget();
                SceneHouse = FocusedHouse;
                SceneLot = FocusedLot;
            }
            ClearPickThroughHits();
            BuildRows();
        }

        void FocusSceneBuilding(Structure House, BuildingZone Lot)
        {
            SceneLot = Lot;
            if (SceneHouse != House && !Group.Additive && !ShiftHeld)
            {
                Group.Clear();
                Target = null;
            }
            SceneHouse = House;
        }

        void FrameSceneSelection()
        {
            if (Page != Pages.Scene)
            {
                CenterSceneSelection();
                return;
            }
            if (Group.DicSelected.Count == 0 || TargetChunk == null)
            {
                return;
            }
            Rectangle Pane = LocalPane().Bounds;
            Rectangle View = Rectangle.Intersect(UI.View, Pane);
            if (View.Width < 4 || View.Height < 4)
            {
                return;
            }
            View.Inflate(-Math.Max(1, View.Width / 16), -Math.Max(1, View.Height / 16));
            Matrix Lens = Projection();
            float Left = (2f * View.Left / Pane.Width - 1f) / Lens.M11;
            float Right = (2f * View.Right / Pane.Width - 1f) / Lens.M11;
            float Top = (1f - 2f * View.Top / Pane.Height) / Lens.M22;
            float Bottom = (1f - 2f * View.Bottom / Pane.Height) / Lens.M22;
            float MiddleX = (Left + Right) * .5f;
            float MiddleY = (Bottom + Top) * .5f;

            List<Vector3> ListCorners = Group.FramingCorners();
            BoundingBox Bounds = BoundingBox.CreateFromPoints(ListCorners);
            Vector3 Center = Bounds.Min + (Bounds.Max - Bounds.Min) * .5f;
            Matrix Axes = Matrix.Invert(Camera.View);
            float Distance = 4f;
            float Farthest = 0f;
            foreach (Vector3 Corner in ListCorners)
            {
                Vector3 Relative = Corner - Center;
                float X = Vector3.Dot(Relative, Axes.Right);
                float Y = Vector3.Dot(Relative, Axes.Up);
                float Z = Vector3.Dot(Relative, Axes.Backward);
                // Each corner must clear the near plane and all four edges of the unobscured viewport.
                Distance = Math.Max(Distance, Z + 2f);
                Distance = Math.Max(Distance, (X + Right * Z) / (Right - MiddleX));
                Distance = Math.Max(Distance, (-X - Left * Z) / (MiddleX - Left));
                Distance = Math.Max(Distance, (Y + Top * Z) / (Top - MiddleY));
                Distance = Math.Max(Distance, (-Y - Bottom * Z) / (MiddleY - Bottom));
                Farthest = Math.Min(Farthest, Z);
            }
            if (Distance - Farthest >= 10000f)
            {
                Message = "Selection exceeds the camera draw distance. Select a smaller group to fit.";
                return;
            }

            Camera.Distance = Distance;
            Vector3 At = WorldAnchor.Absolute(Center - Distance * (Axes.Right * MiddleX + Axes.Up * MiddleY));
            MapInfo Chunk = ChunkCross.At(At.X, At.Z);
            if (Chunk == null)
            {
                Chunk = TargetChunk;
            }
            PlaceView(Chunk, At);
        }

        void CenterSceneSelection()
        {
            if (Target != null && TargetChunk != null)
            {
                PlaceView(TargetChunk, WorldAnchor.Absolute(Pivot()));
            }
        }

        MapInfo ScenePieceChunk(PlacedPiece Piece)
        {
            if (Piece.Structure != null)
            {
                MapInfo Home = ChunkCross.At(Convert.ToSingle(Piece.Structure.OriginX + Piece.Position.X), Convert.ToSingle(Piece.Structure.OriginY + Piece.Position.Y));
                if (Home != null)
                {
                    return Home;
                }
            }
            return Hierarchy.ListedChunk;
        }

        void SelectRouteBlocker(SceneRouteProp Obstacle)
        {
            if (Obstacle != null && LifeKnowledge.FurniturePresent(Obstacle.Map, Obstacle.Piece))
            {
                SelectPlacedPiece(Obstacle.Map, Obstacle.Piece);
            }
        }

        // Selects the piece, shows its building and floor in Scene and moves the view onto it. Map is the chunk of a loose piece.
        void SelectPlacedPiece(MapInfo Map, PlacedPiece Piece)
        {
            Lots.Close();
            Visibility.Reveal(Piece);
            MapInfo Home = Map;
            if (Piece.Structure != null)
            {
                Structure House = Piece.Structure;
                MapInfo Chunk = ChunkCross.At(Convert.ToSingle(House.OriginX + Piece.Position.X), Convert.ToSingle(House.OriginY + Piece.Position.Y));
                if (Chunk != null)
                {
                    Home = Chunk;
                }
            }
            if (Visibility.IsLocked(Piece))
            {
                Group.Clear();
                Target = null;
                Message = SceneHierarchy.GetPieceName(Piece) + " is locked for editing.";
            }
            else
            {
                Group.Select(Piece, Home, false);
                UpdateGroupTarget();
            }
            SceneHouse = Piece.Structure;
            SceneLot = null;
            if (SceneHouse != null)
            {
                SceneLot = SceneHouse.Lot;
            }
            Floor = Piece.Floor;
            Vector3 Center = Piece.Position + Vector3.UnitZ * Piece.Height * .5f;
            Vector3 Where = ChunkOrigin.ModelWorld(Center, ChunkOrigin.Shift(Piece, ChunkOrigin.Near(Home)));
            PlaceView(Home, WorldAnchor.Absolute(Where));
            Search = "";
            Hierarchy.Reveal(Piece);
            BuildRows();
            UI.First = Math.Max(0, Hierarchy.IndexOf(Piece));
        }

        // The selected piece when exactly one piece of furniture is selected, or null.
        FurnitureItem GetSelectedFurniture()
        {
            if (Group.DicSelected.Count != 1 || Group.Reference == null)
            {
                return null;
            }
            PlacedPiece Reference = Group.Reference;
            IList<FurnitureItem> ListFurniture = Group.DicSelected[Reference].LooseFurniture;
            if (Reference.Structure != null)
            {
                ListFurniture = Reference.Structure.Furniture;
            }
            foreach (FurnitureItem Furnishing in ListFurniture)
            {
                if (Furnishing == Reference)
                {
                    return Furnishing;
                }
            }
            return null;
        }

        // Selects the issue's piece, shows its floor and frames it, or looks at the place when the issue has no piece left to select. The
        // chunk under the issue is loaded when the camera is far from it, and a loose prop whose chunk was unloaded since the scan is
        // found again in the reloaded chunk.
        void JumpToIssue(MapIssue Issue)
        {
            if (Issue.LogicNode >= 0)
            {
                SwitchPage(Convert.ToInt32(Pages.Logic));
                if (Issue.LogicNode < Logic.Logic.ListMapScript.Count)
                {
                    Logic.ShowNode(Issue.LogicNode);
                }
                Message = Issue.Text + ".";
                BuildRows();
                return;
            }
            Validation.SelectedIssue = Issue;
            MapInfo Home = CameraChunk(Issue.WorldPoint.X, Issue.WorldPoint.Y);
            if (Home == null)
            {
                return;
            }
            Message = Issue.Text + ".";
            Visibility.CutFloors = true;
            PlacedPiece IssuePiece = null;
            if (Issue.HasPiece())
            {
                IssuePiece = Issue.Piece;
            }
            else if (Issue.LooseProp != null)
            {
                IssuePiece = FindReloadedProp(Home, Issue.LooseProp);
            }
            if (IssuePiece != null)
            {
                SelectPlacedPiece(Home, IssuePiece);
                FrameSceneSelection();
                return;
            }
            Lots.Close();
            Group.Clear();
            Target = null;
            SceneHouse = Issue.House;
            SceneLot = null;
            if (SceneHouse != null)
            {
                SceneLot = SceneHouse.Lot;
            }
            Floor = Issue.Floor;
            PlaceView(Home, new Vector3(Issue.WorldPoint.X, Issue.WorldPoint.Z, Issue.WorldPoint.Y));
            BuildRows();
        }

        // The prop of a reloaded chunk standing where a prop of the unloaded copy stood, with the same catalog name, or null.
        static FurnitureItem FindReloadedProp(MapInfo Chunk, FurnitureItem ScannedProp)
        {
            foreach (FurnitureItem LooseProp in Chunk.LooseFurniture)
            {
                if (LooseProp.Interaction == ScannedProp.Interaction && Vector3.DistanceSquared(LooseProp.Position, ScannedProp.Position) < 1f)
                {
                    return LooseProp;
                }
            }
            return null;
        }

        void EndReplacement()
        {
            UI.Replacement = null;
            Visibility.SetReplacement(null);
            BuildRows();
        }

        void EditCatalogLink(EditorButton Button)
        {
            CatalogLinks Links = UI.Links;
            switch (Button.Control)
            {
                case EditorControls.CatalogLinks:
                    UI.Links = new CatalogLinks(Group, SceneHouse, Owner.Cursor.CurrentMapInfo);
                    Typing = false;
                    break;

                case EditorControls.CatalogScan:
                    if (Links == null)
                    {
                        Links = new CatalogLinks(Group, SceneHouse, Owner.Cursor.CurrentMapInfo);
                        UI.Links = Links;
                    }
                    Typing = false;
                    Links.ScanMap();
                    break;

                case EditorControls.CatalogQueue:
                    Links.QueueSelection();
                    break;

                case EditorControls.CatalogBatch:
                    Links.ApplyMapUpdates(History, true);
                    BuildRows();
                    break;

                case EditorControls.CatalogTest:
                    MapInfo.PieceSelection TestHome = Links.Selected.Container();
                    if (TestHome == null || TestHome.Structure == null)
                    {
                        Links.Message = "The selected building is unavailable.";
                        break;
                    }
                    SceneHouse = TestHome.Structure;
                    BuildRows();
                    if (Playtests.ListNearbyTests.Count == 0)
                    {
                        Links.Message = "No saved playtests use this building.";
                        break;
                    }
                    UI.Links = null;
                    StartPlaytests(null, Playtests.ListNearbyTests);
                    break;

                case EditorControls.CatalogBack:
                    UI.Links = null;
                    if (Button.Value == 1)
                    {
                        UI.Links = new CatalogLinks(Group, SceneHouse, Owner.Cursor.CurrentMapInfo);
                    }
                    BuildRows();
                    break;

                case EditorControls.CatalogSource:
                    Links.Open(Links.Sources[Button.Value]);
                    break;

                case EditorControls.CatalogInstance:
                    Links.Inspect(Button.Value);
                    if (Links.Preview != null)
                    {
                        MapInfo.PieceSelection Home = Links.Selected.Container();
                        Floor = Links.Selected.Floor;
                        PlaceView(Home.Chunk, ChunkOrigin.ModelWorld(Home.ToChunk(Links.Selected.Origin), ChunkOrigin.Shift(Home.Chunk)));
                    }
                    break;

                case EditorControls.CatalogAdopt:
                    Links.Adopt(Button.Value == 1 || Button.Value == 2 && Links.Whole, Button.Value == 2);
                    break;

                case EditorControls.CatalogReview:
                    CatalogChange Change = Links.Preview.Changes[Button.Value];
                    if (Change.Conflict)
                    {
                        Change.UseSource = !Change.UseSource;
                    }
                    PlacedPiece Piece = Change.After;
                    if (Piece == null)
                    {
                        Piece = Change.Before;
                    }
                    MapInfo.PieceSelection Container = Links.Preview.Placement.Container();
                    Floor = Piece.Floor;
                    Visibility.CutFloors = true;
                    PlaceView(Container.Chunk, ChunkOrigin.ModelWorld(Container.ToChunk(Piece.Position), ChunkOrigin.Shift(Container.Chunk)));
                    Links.Message = Change.Name + " / floor " + Floor + " / " + Piece.Position.X.ToString("0.0") + ", " + Piece.Position.Y.ToString("0.0");
                    break;

                case EditorControls.CatalogDetach:
                    Links.Detach(History);
                    BuildRows();
                    break;

                case EditorControls.CatalogApply:
                    if (Links.MapUpdates)
                    {
                        Links.ApplyMapUpdates(History, false);
                    }
                    else
                    {
                        Links.Apply(History);
                    }
                    BuildRows();
                    break;

                case EditorControls.CatalogPublish:
                    if (Button.Value == 0)
                    {
                        Links.ReviewPublication();
                    }
                    else if (Button.Value == 1)
                    {
                        Links.Publish();
                    }
                    else
                    {
                        Links.Publishing = false;
                    }
                    break;

                case EditorControls.CatalogScroll:
                    Links.First += Button.Value;
                    break;

                case EditorControls.CatalogDetailScroll:
                    Links.FirstDetail += Button.Value;
                    break;

                case EditorControls.CatalogSelectMembers:
                    SelectPlacementMembers(Links);
                    break;

                case EditorControls.CatalogVariant:
                    if (Button.Value == 0)
                    {
                        Links.BeginVariant();
                    }
                    else if (Button.Value == 1)
                    {
                        Links.SaveVariant();
                    }
                    else
                    {
                        Links.PendingVariantName = null;
                        Links.Message = "Variant cancelled.";
                    }
                    break;

                case EditorControls.CatalogVariantChoice:
                    Links.PreviewVariant(Links.ListVariants[Button.Value]);
                    break;
            }
        }

        // Places the mirrored copies in one undo step.
        void ApplyMirror()
        {
            int PieceCount = Group.DicSelected.Count;
            WorldEdit Edit = Mirror.CreateEdit(Group, Owner.Session);
            if (Edit == null || !Edit.Switch())
            {
                Message = "Mirror cancelled. A piece changed or the destination is unloaded.";
                return;
            }
            History.Add(Edit);
            BuildRows();
            Message = "Placed " + PieceCount + " mirrored pieces. Ctrl+Z removes them.";
        }

        // An open mirror preview follows a pivot that moved or was cleared.
        void RebuildMirror()
        {
            if (Mirror.Open)
            {
                Mirror.Begin(Group, TargetChunk, ScenePivotPiece());
            }
        }

        // Places the shared pivot where the cursor hits a surface. The grid puts it on a tile corner; on a piece without the grid it snaps
        // to the piece's nearest corner, edge midpoint, center or socket.
        void PlacePivot()
        {
            SceneSnapPoints Snap = new SceneSnapPoints(Hit);
            Vector3 PivotGround = CursorGround.From(Snap.Point - ChunkOrigin.Shift(Hit.Chunk));
            if (Grid)
            {
                Vector3 Corner = BuildFloor.SnapCorner(PivotGround, MoveGridSpacing(), true);
                PivotGround.X = Corner.X;
                PivotGround.Y = Corner.Y;
            }
            Group.SetPivotPoint(Hit.Chunk, PivotGround);
            PickingPivot = false;
            RebuildMirror();
            Message = "Pivot placed. It stays until you clear it, so other selections turn and mirror around it too.";
            if (!Grid && Snap.Kind != SceneSnapPoints.Kinds.Surface)
            {
                Message = "Pivot placed on " + Snap.GetLabel() + ". It stays until you clear it, so other selections turn and mirror around it too.";
            }
        }

        // A selection turns as a group around the pivot when it has several pieces, or one piece and a placed pivot.
        bool UsesGroupTransform()
        {
            if (Page != Pages.Scene || Group.DicSelected.Count == 0)
            {
                return false;
            }
            return Group.DicSelected.Count > 1 || Group.HasPivotPoint || DoorFrameLeaves.GetUnselectedLeaves(Group).Count > 0 || MountedProps.GetUnselectedProps(Group).Count > 0;
        }

        // Opens the Catalog source of the selected linked piece with its placement under review.
        void TraceCatalogSource()
        {
            CatalogPlacement Link = CatalogLinkLookup.GetPlacement(Group.Reference);
            if (Link == null)
            {
                Message = "The selected piece is not linked to a Catalog source.";
                return;
            }
            string SourcePath = CatalogLayout.SourcePath(Link.Source);
            if (SourcePath != null && !File.Exists(SourcePath))
            {
                Message = Link.Source + " is no longer in the Catalog.";
                return;
            }

            CatalogLinks Links = new CatalogLinks(Group, SceneHouse, Owner.Cursor.CurrentMapInfo);
            UI.Links = Links;
            Typing = false;
            Links.Open(Link.Source);
            Links.Inspect(Links.Placements.IndexOf(Link));
        }

        // Overrides the selected pieces of the reference piece's placement, or clears their overrides when the reference is overridden.
        void ToggleCatalogOverride()
        {
            CatalogPlacement Link = CatalogLinkLookup.GetPlacement(Group.Reference);
            if (Link == null)
            {
                return;
            }

            bool Overriding = !CatalogLinkLookup.IsOverridden(Link, Group.Reference);
            List<Guid> ListMember = new List<Guid>();
            foreach (PlacedPiece SelectedPiece in Group.DicSelected.Keys)
            {
                if (Link.HasMember(SelectedPiece) && CatalogLinkLookup.IsOverridden(Link, SelectedPiece) != Overriding)
                {
                    ListMember.Add(Link.GetMemberId(SelectedPiece));
                }
            }
            CatalogOverrideEdit Edit = new CatalogOverrideEdit(Link, ListMember, Overriding);
            Edit.Switch();
            History.Add(Edit);
            BuildRows();
            Message = Edit.Label + ". Source updates leave overridden pieces as they are.";
            if (!Overriding)
            {
                Message = Edit.Label + ". The next source update can change these pieces again.";
            }
        }

        // Closes the links and selects the live pieces of the reviewed placement in Scene.
        void SelectPlacementMembers(CatalogLinks Links)
        {
            CatalogPlacement Link = Links.Selected;
            MapInfo.PieceSelection Home = Link.Container();
            if (Home == null)
            {
                Links.Message = "The linked structure is no longer present.";
                return;
            }

            UI.Links = null;
            Group.Clear();
            foreach (PlacedPiece Live in CatalogLayout.Pieces(Home.Buildings, Home.Furniture))
            {
                if (Link.HasMember(Live) && !Visibility.IsLocked(Live))
                {
                    Group.Select(Live, Home.Chunk, true);
                }
            }
            if (Home.Structure != null)
            {
                SceneHouse = Home.Structure;
            }
            Target = Group.Reference;
            TargetChunk = Home.Chunk;
            BuildRows();
            Message = Group.DicSelected.Count + " linked pieces selected.";
        }

        void ShowCopyTarget()
        {
            PlaytestCopy.Binding Row = UI.CopyTest.ListBindings[UI.CopyTest.Selected];
            Vector3 Point;
            if (Row.Point != null)
            {
                Point = CursorGround.From(Row.Point.First);
                Floor = Row.Floor;
            }
            else if (Row.Piece != null)
            {
                Structure House = UI.CopyTest.Destination;
                Point = new Vector3(Convert.ToSingle(House.OriginX) + Row.Piece.Position.X, Row.Piece.Position.Z, Convert.ToSingle(House.OriginY) + Row.Piece.Position.Y);
                Floor = Row.Piece.Floor;
            }
            else
            {
                return;
            }
            MapInfo Map = CameraChunk(Point.X, Point.Z);
            if (Map != null)
            {
                Visibility.CutFloors = true;
                PlaceView(Map, Point);
            }
        }

        void StartPlaytests(SavedNpcPlaytest Single, IList<SavedNpcPlaytest> Nearby = null)
        {
            Lots.Close();
            if (Nearby == null)
            {
                Group.Clear();
                Target = null;
            }
            UI.First = 0;
            Playtests.Runner.Begin(Playtests.Route, MapManager, History.Revision, Single, Nearby);
            BuildRows();
        }

        void InspectPlaytest(SavedNpcPlaytest Test, ScenePlaytestResult Result)
        {
            Playtests.Cancel();
            Playtests.Runner.Inspected = Test;
            Group.Clear();
            Target = null;
            if (Result.Blocker != null && LifeKnowledge.FurniturePresent(Result.Blocker.Map, Result.Blocker.Piece))
            {
                SelectRouteBlocker(Result.Blocker);
            }
            else
            {
                MapInfo Map = CameraChunk(Result.WorldPoint.X, Result.WorldPoint.Z);
                if (Map != null)
                {
                    Floor = Result.Floor;
                    PlaceView(Map, Result.WorldPoint);
                }
            }
            Message = Result.Reason;
            BuildRows();
            UI.First = 0;
        }

        void Choose(int Row)
        {
            switch (Page)
            {
                case Pages.RemoteControl:
                    // The Remote Control rows are its log, which has nothing to choose.
                    return;

                case Pages.Trees:
                    Trees.Choose(ListRows[Row]);
                    return;

                case Pages.Scene:
                    ChooseSceneRow(Row);
                    return;

                case Pages.Assets:
                    if (Assets.Choosing != AssetPage.Choices.None)
                    {
                        Message = Assets.Choose(Row);
                        BuildRows();
                        UI.First = 0;
                        return;
                    }
                    if (Sharing.ShowingPackages)
                    {
                        SelectedRow = ListRows[Row];
                        Message = "Importing copies only the files this game does not have yet.";
                        return;
                    }
                    break;
            }

            SelectedRow = ListRows[Row];
            switch (Page)
            {
                case Pages.World:
                    Message = "";
                    CameraBookmark ChosenView = WorldPage.GetBookmark(SelectedRow);
                    if (ChosenView != null)
                    {
                        RestoreBookmark(ChosenView);
                    }
                    break;

                case Pages.Characters:
                    bool ChoseInGearList = People.BrowsingGear;
                    Message = People.Choose(SelectedRow);
                    if (ChoseInGearList && !People.BrowsingGear)
                    {
                        BuildRows();
                        UI.First = 0;
                    }
                    break;

                case Pages.Model:
                    if (SelectedRow == ModelFaceDrag.ToolName)
                    {
                        Message = "Drag a face of a block or brush prop to push or pull it. G snaps by 8.";
                    }
                    else if (SelectedRow != "Select" && !ModelBlocks.ShapeTool(SelectedRow))
                    {
                        Placement.Begin(SelectedRow, 0f);
                        Message = "Release or click to place. R rotates. G snaps to the grid. Esc cancels.";
                    }
                    else if (SelectedRow != "Select")
                    {
                        Message = "Click the prop to apply " + SelectedRow + ".";
                    }
                    else
                    {
                        Message = "Click a block to edit it.";
                    }
                    break;

                case Pages.Assets:
                    if (!Placement.LoadAsset(SelectedRow, UI.LinkOnDrop, Group, out Message))
                    {
                        ClearDrag();
                    }
                    break;

                case Pages.Terrain:
                    Message = Terrain.Choose(SelectedRow);
                    break;

                case Pages.Environment:
                    Environment.Choose(Row);
                    break;

                case Pages.Logic:
                    Message = Logic.Choose(Row, new Point(UI.View.Width / 2, UI.View.Height / 2));
                    BuildRows();
                    break;
            }
        }

        // A playtest row runs or inspects its test, a building or lot row focuses it and opens its branch, and while a route is being
        // recorded a seat row becomes its destination. Other rows select their piece.
        void ChooseSceneRow(int Row)
        {
            SavedNpcPlaytest Test = Playtests.GetTestAt(Row);
            if (Test != null)
            {
                ScenePlaytestResult Result = Playtests.Runner.ResultOf(Test);
                if (Result != null && Result.Outcome != ScenePlaytestResult.Outcomes.Passed)
                {
                    InspectPlaytest(Test, Result);
                }
                else
                {
                    StartPlaytests(Test);
                }
                return;
            }

            Structure RowHouse = Hierarchy.GetBuildingAt(Row);
            BuildingZone RowLot = Hierarchy.GetLotAt(Row);
            if (RowHouse != null)
            {
                FocusSceneBuilding(RowHouse, RowHouse.Lot);
                SceneHierarchy.LoadBuilding(RowHouse);
            }
            else if (RowLot != null)
            {
                FocusSceneBuilding(RowLot.Structure, RowLot);
            }
            if (Hierarchy.ToggleBranchAt(Row, Search) || RowLot != null)
            {
                BuildRows();
                return;
            }

            PlacedPiece Piece = Hierarchy.GetPiece(Row);
            if (Playtests.Route.Mode != SceneRoute.Modes.Off && Piece != null)
            {
                PickRouteDestination(Piece);
                return;
            }

            SelectedRow = ListRows[Row];
            if (Piece == null || Visibility.IsLocked(Piece))
            {
                return;
            }

            Lots.Close();
            MapInfo PieceChunk = ScenePieceChunk(Piece);
            bool Additive = ShiftHeld || Group.Additive;
            Group.Select(Piece, PieceChunk, Additive);
            UpdateGroupTarget();
            if (Target != null)
            {
                if (Floor != Target.Floor)
                {
                    Visibility.CutFloors = true;
                }
                Floor = Target.Floor;
                if (!Additive)
                {
                    CenterSceneSelection();
                }
                BuildRows();
                int Index = Hierarchy.IndexOf(Target);
                if (Index >= 0 && (Index < UI.First || Index >= UI.First + UI.VisibleRows))
                {
                    UI.First = Math.Max(0, Index - UI.VisibleRows / 2);
                }
            }
            Message = "Shift-click to toggle pieces. Ctrl+D copies the selection.";
        }

        // A seat or a counter that serves drinks becomes the route's destination, once the route asks for one.
        void PickRouteDestination(PlacedPiece Piece)
        {
            if (Playtests.Runner.Current != null)
            {
                return;
            }
            if (Playtests.Route.Mode != SceneRoute.Modes.Seat && Playtests.Route.Mode != SceneRoute.Modes.Result && Playtests.Route.Mode != SceneRoute.Modes.Finished)
            {
                return;
            }

            MapInfo Map = ScenePieceChunk(Piece);
            IList<FurnitureItem> ListFurniture = Map.LooseFurniture;
            if (Piece.Structure != null)
            {
                ListFurniture = Piece.Structure.Furniture;
            }
            foreach (FurnitureItem Furnishing in ListFurniture)
            {
                if (Furnishing == Piece && (FurnitureUse.IsSeat(Furnishing) || TavernLife.ServesDrinks(Furnishing.Interaction)))
                {
                    Playtests.Route.PickDestination(Furnishing, Map, MapManager, History.Revision);
                    break;
                }
            }
        }

        // Undoes or redoes one edit at a time up to the chosen row of the history list. Stops at an edit that can no longer switch, or
        // while a dig it started is still running.
        void JumpHistory(int TargetPosition)
        {
            while (History.Position != TargetPosition)
            {
                int PreviousPosition = History.Position;
                StepHistory(TargetPosition > PreviousPosition);
                if (History.Position == PreviousPosition || WaitingForDig)
                {
                    return;
                }
            }
        }

        void StepHistory(bool Forward)
        {
            if (Page == Pages.Terrain && Terrain.HasDraftSteps())
            {
                Message = Terrain.StepDraft(Forward);
                return;
            }
            People.Template = null;
            Terrain.DigBrush.Cancel();
            Terrain.Water.Cancel();
            if (Lots.Mode != SceneLots.Modes.Off)
            {
                Lots.Select(Lots.Lot);
                Lots.Reconcile();
            }
            Environment.RememberSelection();
            Structure PreviousTargetHouse = null;
            if (Target != null)
            {
                PreviousTargetHouse = Target.Structure;
            }
            Message = History.Step(Forward);
            if (Page == Pages.Scene && Target != null && Target.Structure != PreviousTargetHouse && Group.DicSelected.ContainsKey(Target))
            {
                UpdateGroupTarget();
            }
            if (Page == Pages.Environment)
            {
                Environment.RestoreSelection(Message);
            }
            if (Page == Pages.Logic)
            {
                // The setting being picked may be of a node that is gone.
                Logic.Cancel();
            }
            Lots.Reconcile();
            if (Lots.Mode != SceneLots.Modes.Off)
            {
                Lots.Hint = Message;
            }
            WaitingForDig = TerrainDigging.Busy;
            BuildRows();
        }

        void PressWorld(bool Shift)
        {
            if (Page == Pages.Terrain)
            {
                string PressMessage = Terrain.Press(Hit, Shift, Input.Pointer, LocalPane(), Camera.View, Projection(), History);
                if (PressMessage != "")
                {
                    Message = PressMessage;
                }
                WaitingForDig = TerrainDigging.Busy;
                return;
            }
            if (Page == Pages.Model && ModelBlocks.ShapeTool(SelectedRow))
            {
                Model();
                return;
            }
            if (Page == Pages.Model && SelectedRow == ModelFaceDrag.ToolName)
            {
                BeginFaceDrag();
                return;
            }
            if (Page == Pages.Model)
            {
                Blocks.Furniture = Hit.Furniture;
                Blocks.Building = Hit.Building;
            }
            Target = Hit.Furniture;
            if (Target == null)
            {
                Target = Hit.Building;
            }
            TargetChunk = Hit.Chunk;
            if (Page == Pages.Scene)
            {
                if (Target != null && Group.DicSelected.Count > 1 && Group.DicSelected.ContainsKey(Target))
                {
                    Group.PickReference(Target);
                    Grab.DraggedGroup = new SceneTransformEdit(Group, TargetChunk, Owner.Session, "group transform", ScenePivotPiece());
                }
                else
                {
                    Group.Select(Target, TargetChunk, false);
                }
            }
            SceneHouse = null;
            SceneLot = null;
            if (Target != null)
            {
                SceneHouse = Target.Structure;
                if (SceneHouse != null)
                {
                    SceneLot = SceneHouse.Lot;
                }
                if (Page != Pages.Model)
                {
                    SelectedRow = SceneHierarchy.GetPieceName(Target);
                }
                Grab.StartGrab(Input.Pointer, Hit.WorldPosition);
                Message = "Drag a handle to move on one axis.  F frames the selection   G toggles snapping";
                if (Page == Pages.Model && Blocks.Owns(Target))
                {
                    Message = "Drag to move. R rotates. 1/2/3 grow width/depth/height (Shift shrinks). Ctrl+D copies. Delete removes.";
                }
            }
            if (Page == Pages.Scene)
            {
                Hierarchy.Reveal(Target);
                BuildRows();
                UI.First = Math.Max(0, Hierarchy.IndexOf(Target) - UI.VisibleRows / 2);
                if (Target != null)
                {
                    Message = "Drag a handle to move. F frames the selected piece. Delete removes it.";
                }
            }
        }

        // Starts pushing the face under the cursor: a block face from the hit normal, or the brush face the pointer ray enters.
        void BeginFaceDrag()
        {
            Vector2 Pixel = new Vector2(Input.Pointer.X + Owner.Pane.X, Input.Pointer.Y + Owner.Pane.Y);
            if (!MapCursor.TryScreenRay(new Viewport(Owner.Pane), Camera.View, Projection(), Pixel, out Ray PointerRay, out float PointerRayLength))
            {
                return;
            }
            Blocks.Furniture = Hit.Furniture;
            Blocks.Building = Hit.Building;
            PlacedPiece Pushed = Hit.Furniture;
            if (Pushed == null)
            {
                Pushed = Hit.Building;
            }
            bool Started = false;
            if (Blocks.Owns(Pushed))
            {
                Started = FaceDrag.BeginBlock(Hit, Pushed);
            }
            else if (Hit.Furniture != null && Hit.Furniture.Brushes != null && Hit.Furniture.Brushes.Count > 0)
            {
                Started = FaceDrag.BeginBrush(Hit.Chunk, Hit.Furniture, PointerRay);
            }
            if (!Started)
            {
                Message = "Point at a face of a block or brush prop. Pieces with a model keep their authored mesh.";
                return;
            }
            Target = Pushed;
            TargetChunk = Hit.Chunk;
            Message = FaceDrag.GetStatus();
        }

        void Model()
        {
            Vector3 Ground = CursorGround.From(Hit.LocalPosition);
            FurnitureItem Piece = Hit.Furniture;
            bool Add = SelectedRow == "Add box";
            MapInfo.PieceSelection Selection = SelectionAtHit(Ground, false);
            if (Piece == null && Add)
            {
                Piece = new FurnitureItem();
                Piece.Position = Selection.Point;
                Piece.Interaction = "Prop";
                Piece.Width = 16f;
                Piece.Length = 16f;
                Piece.Height = 24f;
                Piece.Swatch = new Vector3(.55f, .55f, .52f);
                Piece.Brushes = new List<ConvexBrush>();
                FurniturePlacementEdit Placement = new FurniturePlacementEdit(Selection, Piece);
                PropBrushTool.AddBox(Piece, Selection.Point);
                if (!Placement.Switch())
                {
                    Message = "The destination is no longer available.";
                    return;
                }
                History.Add(Placement);
            }
            else if (Piece == null || (!Add && (Piece.Brushes == null || Piece.Brushes.Count == 0)))
            {
                Message = "Point at a brush prop.";
                return;
            }
            else
            {
                if (Piece.Brushes == null)
                {
                    Piece.Brushes = new List<ConvexBrush>();
                }
                BrushShapeEdit Edit = new BrushShapeEdit(Hit.Chunk, Piece);
                if (Add)
                {
                    PropBrushTool.AddBox(Piece, Selection.Point);
                }
                else if (SelectedRow == "Clip wedge")
                {
                    PropBrushTool.Clip(Piece);
                }
                else
                {
                    if (Piece.Brushes.Count < 2)
                    {
                        Message = "Subtract needs two brushes in the prop.";
                        return;
                    }
                    PropBrushTool.Subtract(Piece);
                }
                History.Add(Edit);
            }
            WorldStream.QueueChunkSave(Hit.Chunk);
            if (Piece.Structure != null)
            {
                WorldStream.QueueWildStructureSave(Piece.Structure);
            }
            Target = Piece;
            TargetChunk = Hit.Chunk;
            Message = SelectedRow + " applied.";
        }

        MapInfo.PieceSelection SelectionAtHit(Vector3 Ground, bool PreviewOnly)
        {
            Structure Group = null;
            if (Hit.Building != null)
            {
                Group = Hit.Building.Structure;
            }
            else if (Hit.Furniture != null)
            {
                Group = Hit.Furniture.Structure;
            }
            if (Group == null)
            {
                BuildingZone Lot = BuildingZones.At(Hit.Chunk, Ground.X, Ground.Y);
                if (PreviewOnly && Lot != null && Lot.Structure == null)
                {
                    return new MapInfo.PieceSelection(Hit.Chunk, Lot, null, Array.Empty<FurnitureItem>(), Array.Empty<BuildingItem>(), Ground);
                }
                return Hit.Chunk.SelectPieces(Ground);
            }
            Vector2 Origin = StructureWorld.Between(Hit.Chunk, Group);
            Vector3 Point = new Vector3(Ground.X - Origin.X, Ground.Y - Origin.Y, Ground.Z);
            return new MapInfo.PieceSelection(Hit.Chunk, Group.Lot, Group, Group.Furniture, Group.Buildings, Point);
        }

        bool Mounting()
        {
            return Page == Pages.Scene && UI.MountOnDrag && Grab.Grabbing && !Grab.DraggingAxis && Target is FurnitureItem && BuildCatalog.Find(Target.Interaction) != null;
        }

        void PreviewFurniture()
        {
            Vector3 Ground = CursorGround.From(Hit.LocalPosition);
            Placement.Destination = SelectionAtHit(Ground, true);
            float Tile = MapCursor.TileOf(Hit.Chunk.MapMapContainer.ActiveMap);
            if (Page == Pages.Model)
            {
                Placement.Preview = Blocks.Preview(Placement.Name, Placement.Destination, Hit.Normal, Hit.Solid, Tile, Grid, Placement.Angle, Floor);
                return;
            }

            Placement.PreviewPiece(Hit, Ground, Tile, Floor, Grid);
        }

        Vector3 HouseGround()
        {
            Vector3 Ground = BuildFloor.SnapCenter(CursorGround.From(Hit.LocalPosition), MoveGridSpacing(), Grid);
            Ground.Z = Hit.LocalPosition.Y;
            return Ground;
        }

        // Places the asset or copy in hand where the cursor points. Returns false with the reason in Message when nothing was placed.
        bool Drop()
        {
            if (Group.Copies != null)
            {
                if (!GroupFits())
                {
                    Message = "Choose an upward-facing surface for the group.";
                    return false;
                }
                MapInfo.PieceSelection Home = SelectionAtHit(HouseGround(), false);
                int DestinationFloor = Floor;
                if (Hit.Building != null)
                {
                    DestinationFloor = Hit.Building.Floor;
                }
                else if (Hit.Furniture != null)
                {
                    DestinationFloor = Hit.Furniture.Floor;
                }
                int PieceCount = Group.Copies.AddFurniture.Count + Group.Copies.AddBuilding.Count;
                BuildResult PlacedGroup = Group.Copies;
                WorldEdit Edit = Group.Place(Home, Placement.Angle, DestinationFloor, Owner.Session);
                if (Edit.Switch())
                {
                    History.Add(PlacedCatalogEdit.Attach(Edit, Placement.Name, Placement.Catalog, PlacedGroup.AddBuilding, PlacedGroup.AddFurniture, Home.Chunk));
                    Message = "Placed " + PieceCount + " pieces. Ctrl+Z removes the group.";
                    BuildRows();
                    return true;
                }
                Message = "Placement cancelled. The destination chunk or building is no longer loaded.";
                return false;
            }
            if (Placement.PlacesHouse())
            {
                WorldEdit Edit = Placement.CreateHouseEdit(Hit.Chunk, HouseGround());
                if (Edit.Switch())
                {
                    History.Add(PlacedCatalogEdit.Attach(Edit, Placement.Name, Placement.Catalog, Placement.ListHouseBuildings, Placement.ListHouseFurniture, Hit.Chunk));
                    Target = Placement.ListHouseFurniture[0];
                    TargetChunk = Hit.Chunk;
                    SceneHouse = Target.Structure;
                    Message = Placement.Name + " placed. Open Scene to edit its pieces.";
                    return true;
                }
                Message = "Placement cancelled. The destination chunk or building is no longer loaded.";
                return false;
            }
            Placement.MovePreviewOntoLot();
            if (Placement.Preview != null && Placement.Preview.Valid && (Page == Pages.Model || WallCatalog.Find(Placement.Name) != null))
            {
                ArchitecturePlacementEdit Edit = new ArchitecturePlacementEdit(Placement.Name, Placement.Destination, Placement.Preview);
                if (Edit.Switch())
                {
                    History.Add(Edit);
                    Target = Placement.Preview.BuildingGhost;
                    if (Target == null)
                    {
                        Target = Placement.Preview.FurnitureGhost;
                    }
                    TargetChunk = Hit.Chunk;
                    SceneHouse = Target.Structure;
                    if (Page == Pages.Model)
                    {
                        Blocks.Building = Placement.Preview.BuildingGhost;
                        Blocks.Furniture = Placement.Preview.FurnitureGhost;
                        LifeKnowledge.SharePlacedFurniture(Placement.Destination.Lot, Hit.Chunk, Blocks.Furniture, Owner.Session);
                    }
                    Message = Placement.Name + " placed.";
                    return true;
                }
                Message = "Placement cancelled. The destination chunk or building is no longer loaded.";
                return false;
            }
            if (Placement.Preview == null || !Placement.Preview.Valid || Placement.Preview.AddFurniture.Count != 1)
            {
                Message = "Choose a suitable support.";
                if (Placement.Preview != null && !string.IsNullOrEmpty(Placement.Preview.Reason))
                {
                    Message = Placement.Preview.Reason;
                }
                return false;
            }
            FurnitureItem Piece = Placement.Preview.AddFurniture[0];
            WorldEdit FurnitureDrop;
            if (Placement.IsBuildingOfItsOwn())
            {
                FurnitureDrop = Placement.CreateEntranceEdit(Hit.Chunk);
            }
            else
            {
                FurnitureDrop = new FurniturePlacementEdit(Placement.Destination, Piece);
            }

            if (FurnitureDrop.Switch())
            {
                History.Add(FurnitureDrop);
                Target = Piece;
                TargetChunk = Hit.Chunk;
                SceneHouse = Piece.Structure;
                Message = Placement.Name + " placed.";
                return true;
            }
            Message = "Placement cancelled. The destination chunk or building is no longer loaded.";
            return false;
        }

        void UpdateGroupTarget()
        {
            Target = Group.Reference;
            if (Target != null)
            {
                TargetChunk = Group.DicSelected[Target];
                if (Page == Pages.Scene)
                {
                    SceneHouse = Target.Structure;
                    SceneLot = null;
                    if (SceneHouse != null)
                    {
                        SceneLot = SceneHouse.Lot;
                    }
                    Hierarchy.Reveal(Target);
                }
            }
        }

        void Arrange(SceneGroup.Arrangements Command)
        {
            if (Group.Reference == null || Group.DicSelected.Count < 2)
            {
                return;
            }
            MapInfo Origin = Group.DicSelected[Group.Reference];
            string Label = "align selection";
            if (Command == SceneGroup.Arrangements.Across || Command == SceneGroup.Arrangements.AlongDepth)
            {
                Label = "distribute selection";
            }
            SceneTransformEdit Edit = new SceneTransformEdit(Group, Origin, Owner.Session, Label);
            if (!Edit.Arrange(Command, Group.Reference, out Message))
            {
                return;
            }
            if (Edit.Switch())
            {
                History.Add(Edit);
                BuildRows();
            }
            else
            {
                Message = "Arrangement cancelled. A piece changed or its destination is unloaded.";
            }
        }

        void DuplicateScene()
        {
            Group.BeginCopy();
            if (Group.Copies != null)
            {
                Placement.Begin("Scene selection", 0f);
                Message = "R rotates the copy. G snaps its center. Click to place. Esc cancels.";
            }
        }

        bool GroupFits()
        {
            return Hit.Normal.Y > .5f;
        }

        void DuplicateBlock()
        {
            if (!Blocks.Owns(Target))
            {
                return;
            }
            Placement.Begin(ModelBlocks.Name(Blocks.Furniture, Blocks.Building), Target.Angle);
            Blocks.Copying = true;
            SelectedRow = Placement.Name;
            Message = "Click to place the copy. R rotates. Esc cancels.";
        }

        void ResizeBlock(int Direction)
        {
            if (!Blocks.Owns(Target))
            {
                return;
            }
            Vector3 Size = new Vector3(Target.Width, Target.Length, Target.Height);
            float Increment = 1f;
            if (Grid)
            {
                Increment = 8f;
            }
            if (Direction % 2 == 0)
            {
                Increment = -Increment;
            }
            switch (Direction / 2)
            {
                case 0:
                    Size.X += Increment;
                    break;

                case 1:
                    Size.Y += Increment;
                    break;

                case 2:
                    Size.Z += Increment;
                    break;
            }
            Size = Vector3.Max(Size, Vector3.One);
            if (Size.X == Target.Width && Size.Y == Target.Length && Size.Z == Target.Height)
            {
                return;
            }
            BlockSizeEdit Edit = new BlockSizeEdit(TargetChunk, Target, Size, Target.Position);
            if (Edit.Switch())
            {
                History.Add(Edit);
                Message = "Block resized.";
            }
        }

        void DeletePiece()
        {
            if (Target == null || TargetChunk == null || (Page == Pages.Model && !Blocks.Owns(Target)))
            {
                return;
            }
            Structure Group = Target.Structure;
            MapInfo.PieceSelection Selection = new MapInfo.PieceSelection(TargetChunk, null, null, TargetChunk.LooseFurniture, TargetChunk.LooseBuildings, Target.Position);
            if (Group != null)
            {
                Selection = new MapInfo.PieceSelection(TargetChunk, Group.Lot, Group, Group.Furniture, Group.Buildings, Target.Position);
            }
            BuildResult Removal = new BuildResult();
            Removal.Valid = true;
            foreach (FurnitureItem Furniture in Selection.Furniture)
            {
                if (Furniture == Target)
                {
                    Removal.RemoveFurniture.Add(Furniture);
                    break;
                }
            }
            if (Removal.RemoveFurniture.Count == 0)
            {
                foreach (BuildingItem Building in Selection.Buildings)
                {
                    if (Building == Target)
                    {
                        Removal.RemoveBuilding.Add(Building);
                        break;
                    }
                }
            }
            if (Removal.RemoveFurniture.Count == 0 && Removal.RemoveBuilding.Count == 0)
            {
                return;
            }
            string Name = SceneHierarchy.GetPieceName(Target);
            ArchitecturePlacementEdit Edit = new ArchitecturePlacementEdit("delete " + Name, Selection, Removal, Owner.Session);
            if (Edit.Switch())
            {
                History.Add(Edit);
                Target = null;
                Blocks.Furniture = null;
                Blocks.Building = null;
                SelectedRow = "";
                if (Page == Pages.Model)
                {
                    SelectedRow = "Select";
                }
                BuildRows();
                Message = "Deleted " + Name + ". Ctrl+Z restores it.";
            }
        }

        float MoveGridSpacing()
        {
            if (Page == Pages.Scene)
            {
                return SceneGridSpacing;
            }
            return 8f;
        }

        float SceneTurn()
        {
            if (Grid)
            {
                return MathHelper.ToRadians(SceneAngleDegrees);
            }
            return MathHelper.Pi / 12f;
        }

        float CopyTurn()
        {
            if (Page == Pages.Scene && Grid)
            {
                return MathHelper.ToRadians(SceneAngleDegrees);
            }
            return MathHelper.PiOver4;
        }

        void Transform(Vector3 Offset, float Turn)
        {
            if (Grab.DraggedGroup != null || UsesGroupTransform())
            {
                SceneTransformEdit EditGroup = Grab.DraggedGroup;
                if (EditGroup == null)
                {
                    EditGroup = new SceneTransformEdit(Group, TargetChunk, Owner.Session, "group transform", ScenePivotPiece());
                }
                EditGroup.SetDestination(Offset, Turn);
                if (EditGroup.Switch())
                {
                    History.Add(EditGroup);
                    Message = "Transformed the selection. Ctrl+Z undoes the whole edit.";
                    BuildRows();
                }
                else
                {
                    Message = "Group edit cancelled. A piece changed or its destination is unloaded.";
                }
                return;
            }
            if (Target == null || (Offset == Vector3.Zero && Turn == 0f))
            {
                return;
            }
            Vector3 Position = Target.Position + Offset;
            if (Target.Structure == null && ChunkCross.Outside(TargetChunk, Position.X, Position.Y))
            {
                Message = "Keep the center of this loose piece inside its owning chunk.";
                return;
            }
            PieceTransformEdit Edit = new PieceTransformEdit(TargetChunk, Target, Position, MathHelper.WrapAngle(Target.Angle + Turn));
            if (Edit.Switch())
            {
                History.Add(Edit);
                if (Page == Pages.Scene)
                {
                    BuildRows();
                }
                Message = "Moved " + SceneHierarchy.GetPieceName(Target);
            }
        }

        void FinishStroke()
        {
            if (Trees.Dragging)
            {
                string StrokeMessage = Trees.FinishStroke(History);
                if (StrokeMessage != "")
                {
                    Message = StrokeMessage;
                }
            }
            string TerrainMessage = Terrain.FinishStroke(History);
            if (TerrainMessage != "")
            {
                Message = TerrainMessage;
            }
        }

        void ClearDrag()
        {
            if (Page == Pages.Model && Placement.Name != null)
            {
                SelectedRow = "Select";
            }
            People.DraggedAssignment = null;
            Blocks.Copying = false;
            Group.Copies = null;
            Placement.Clear();
            Grab.Clear();
        }

        void OpenDrawing()
        {
            AddToPanelListAndSelect(new ActionPanelDungeonDrawing(Owner, MapManager, ListActionMenuChoice, this, Input, Entrance.Run));
        }

        public void Play()
        {
            FinishStroke();
            ClearDrag();
            Performance.Hide(MapManager, LifeSimRenderResources.Get(GameScreen.GraphicsDevice).Costs);
            OnCancelPanel();
            RemoveFromPanelList(this);
        }

        void LeaveWeatherCamera()
        {
            if (Page == Pages.Environment)
            {
                Environment.Leave(Owner, Camera);
            }
        }

        protected override void OnCancelPanel()
        {
            Owner.Session.CloseAdmin();
            Logic.StopTest();
            CancelBoxSelection();
            ClosePickThrough();
            Playtests.Cancel();
            Visibility.SetReplacement(null);
            UI.Replacement = null;
            Visibility.ShowAll();
            Visibility.UnlockAll();
            LeaveWeatherCamera();
            Terrain.Water.Cancel();
            Terrain.Roads.Cancel();
            if (StartChunk != null)
            {
                MapInfo Home = WorldStream.ChunkAt(StartChunk.ChunkX, StartChunk.ChunkZ, true);
                Owner.Cursor.Place(Home, StartPoint);
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelWorldEditor(Owner, MapManager, ListActionMenuChoice);
        }

        void RefreshSceneSelection()
        {
            if (Group.Copies == null)
            {
                bool TargetWasSelected = Target != null && Group.DicSelected.ContainsKey(Target);
                Group.RemoveMissing();
                if (TargetWasSelected && (Group.Reference != Target || Group.DicSelected[Target] != TargetChunk))
                {
                    UpdateGroupTarget();
                }
            }
        }

        void InspectEntrance()
        {
            if (Page == Pages.Scene)
            {
                RefreshSceneSelection();
            }
            if (Target != null && !PieceTransformEdit.Present(TargetChunk, Target))
            {
                Target = null;
            }
            if (Page != Pages.Scene || Lots.Mode != SceneLots.Modes.Off || Group.DicSelected.Count > 1 || Group.Copies != null || Target == null || Target.Interaction != "Dungeon Gate")
            {
                InspectedStair = null;
                Entrance = null;
                return;
            }
            if (Target == InspectedStair)
            {
                Entrance.Refresh();
                return;
            }
            InspectedStair = null;
            Entrance = null;
            List<FurnitureItem> ListFurniture = TargetChunk.LooseFurniture;
            if (Target.Structure != null)
            {
                ListFurniture = Target.Structure.Furniture;
            }
            foreach (FurnitureItem Stair in ListFurniture)
            {
                if (Stair == Target)
                {
                    InspectedStair = Stair;
                    DungeonRun Run = MapManager.Home.Entrances.Open(Stair, MapManager.Home, TargetChunk);
                    Entrance = new DungeonSeedEditor(Run);
                    TransformEntrance = false;
                    break;
                }
            }
        }

        void Layout()
        {
            UI.PageFolders = GetPageFolders();
            UI.CanPickThrough = CanPickThrough();
            if (UI.PickThroughOpen && !UI.CanPickThrough)
            {
                ClosePickThrough();
            }
            if (UI.PickThroughOpen && !PickThroughViewCurrent())
            {
                ClearPickThroughHits();
            }
            InspectEntrance();
            int SelectedIndex = ListRows.IndexOf(SelectedRow);
            string Details = SceneHierarchy.GetPieceName(Target);
            string Location = "";
            if (Target != null)
            {
                Vector3 P = Target.Position;
                Location = "X " + P.X.ToString("0.#") + "   Y " + P.Z.ToString("0.#") + "   Z " + P.Y.ToString("0.#");
            }
            string Hint = Message;
            if (Placement.Name != null && Placement.Preview != null && !Placement.Preview.Valid)
            {
                Hint = Placement.Preview.Reason;
            }
            else if (Page != Pages.Model && Placement.RepeatsAlongEdge())
            {
                Hint = Placement.GetRepeatSummary();
            }
            bool EditBlock = Page == Pages.Model && Blocks.Owns(Target);
            UI.NearbyCount = -1;
            UI.SceneLockHouse = null;
            UI.RemoteControlRunning = RemoteControl.IsRunning();
            UI.SelectedLink = null;
            UI.ListTerrainReadout.Clear();
            UI.Generation = WorldTab.Generation;
            UI.Region = WorldTab.Region;
            if (Page == Pages.Terrain)
            {
                Terrain.AddReadout(UI.ListTerrainReadout, HasHit, Hit);
            }
            else if (Page == Pages.Trees)
            {
                Trees.AddReadout(UI.ListTerrainReadout);
            }
            UI.SelectionOverridden = false;
            UI.PickingPivot = PickingPivot;
            UI.HasPivotPoint = Group.HasPivotPoint;
            if (Mirror.Open && (Page != Pages.Scene || !Mirror.Shows(Group)))
            {
                Mirror.Close();
            }
            if (Interior.IsOpen() && Page != Pages.Scene)
            {
                Interior.Close();
            }
            Interior.Refresh(History.Revision, MapManager.Clock.Hour);
            if (Validation.IsOpen() && Page != Pages.Scene)
            {
                Validation.Close();
            }
            if (Emitter.IsOpen() && Page != Pages.Scene)
            {
                Emitter.Close();
            }
            Emitter.Refresh();
            if (Material.IsOpen() && Page != Pages.Scene)
            {
                Material.Close();
            }
            Material.Refresh(LifeSimRenderResources.Get(GameScreen.GraphicsDevice).TavernEffects);
            FurnitureItem UsedPiece = null;
            MapInfo UsedChunk = null;
            if (Page == Pages.Scene)
            {
                UsedPiece = GetSelectedFurniture();
            }
            if (UsedPiece != null)
            {
                UsedChunk = Group.DicSelected[Group.Reference];
            }
            Users.Refresh(UsedPiece, UsedChunk);
            UI.SharingRow = SelectedRow;
            if (Page == Pages.Assets)
            {
                Sharing.Refresh(SelectedRow);
            }
            if (SelectionSets.Open && Page != Pages.Scene)
            {
                SelectionSets.Open = false;
                SelectionSets.CancelRename();
            }
            if (SelectionSets.Open)
            {
                SelectionSets.Refresh();
            }
            if (SelectionSets.Open || Measure.Shown)
            {
                Measure.Refresh(Group);
            }
            if (Emitter.IsOpen())
            {
                UI.EmitterBakeLabel = Emitter.GetBakeLabel(LifeSimRenderResources.Get(GameScreen.GraphicsDevice).HouseLight);
            }
            Validation.Refresh(History.Revision, Floor);
            if (Page == Pages.Scene)
            {
                LifeSimRenderResources Resources = LifeSimRenderResources.Get(GameScreen.GraphicsDevice);
                Diagnostics.Refresh(Focus, History.Revision, Floor, Visibility.CutFloors, MapManager.UpdatedMaps, Resources.Costs, Resources.HouseLight);
            }
            Playtests.Staleness.Update(Playtests.Runner);
            if (Performance.Open)
            {
                Performance.Refresh(LifeSimRenderResources.Get(GameScreen.GraphicsDevice).Costs, Focus);
            }
            if (Validation.IsOpen())
            {
                Playtests.Staleness.GatherStaleTests(Validation.ListStaleTests);
            }
            switch (Page)
            {
                case Pages.Scene:
                    if (Target != null)
                    {
                        SelectedIndex = Hierarchy.IndexOf(Target);
                    }
                    UI.SelectedLink = CatalogLinkLookup.GetPlacement(Group.Reference);
                    if (UI.SelectedLink != null)
                    {
                        UI.SelectionOverridden = CatalogLinkLookup.IsOverridden(UI.SelectedLink, Group.Reference);
                    }
                    if (Group.DicSelected.Count > 1)
                    {
                        Details = Group.DicSelected.Count + " pieces selected";
                        Location = GetGroupLocation(Details);
                    }
                    Hint = GetSceneHint(Hint);
                    if (SceneHouse != null && SceneHouse.Alive)
                    {
                        UI.NearbyCount = Playtests.ListNearbyTests.Count;
                        UI.SceneLockHouse = SceneHouse;
                    }
                    break;

                case Pages.Assets:
                    if (SelectedIndex >= 0 && Assets.Choosing == AssetPage.Choices.None)
                    {
                        Details = Assets.GetDetails(SelectedRow);
                        Location = Assets.GetModelStatus(SelectedRow);
                    }
                    break;

                case Pages.Model:
                    if (EditBlock)
                    {
                        Details = ModelBlocks.Name(Blocks.Furniture, Blocks.Building);
                        Location = "W " + Target.Width.ToString("0.#") + "   D " + Target.Length.ToString("0.#") + "   H " + Target.Height.ToString("0.#");
                    }
                    break;

                case Pages.World:
                    WorldTab.StepPreview(SelectedRow);
                    if (SelectedRow == WorldPage.RegionRow && WorldTab.Region.HasTowns())
                    {
                        WorldTab.Region.GatherBuildings(History.Revision);
                    }
                    Details = WorldTab.GetDetails(SelectedRow);
                    Location = WorldTab.GetLocation(SelectedRow, Floor);
                    Hint = WorldTab.GetHint(SelectedRow);
                    if (!string.IsNullOrEmpty(Message))
                    {
                        Hint = Message;
                    }
                    break;

                case Pages.Environment:
                    SelectedIndex = Environment.GetSelectedIndex();
                    Details = Environment.GetDetails();
                    Location = Environment.GetLocation(MapManager, Focus);
                    Hint = Environment.GetHint();
                    UI.BakeLabel = Environment.GetBakeLabel();
                    Environment.Preview.Hold();
                    UI.PreviewLabel = Environment.Preview.GetLabel(MapManager.Clock);
                    Environment.SceneBuilding = SceneHouse;
                    Environment.RefreshBakeEstimates();
                    break;

                case Pages.Logic:
                    SelectedIndex = Logic.GetSelectedRow();
                    Details = Logic.GetDetails();
                    Location = Logic.GetLocation();
                    if (string.IsNullOrEmpty(Message))
                    {
                        Hint = Logic.Hint;
                    }
                    break;

                case Pages.RemoteControl:
                    SelectedIndex = -1;
                    Details = RemoteControl.GetDetails();
                    Location = RemoteControl.GetLocation();
                    Hint = RemoteControl.GetHint();
                    break;
            }

            if (UI.PickThroughOpen)
            {
                Hint = GetPickThroughHint();
            }
            if (UI.BoxSelectOpen)
            {
                Hint = SceneHierarchy.GetFloorName(Floor) + "   Enclose piece centers. Includes obscured pieces. Skips hidden and locked.";
            }
            bool CanPlaceOverhead = Placement.Name != null && WallPlan.CanPlaceOverhead(Placement.Name);
            bool CanRepeat = Placement.Name != null && Page != Pages.Model && WallPlan.CanRepeat(Placement.Name);
            UI.Controls = WorldEditorPrompts.GetControls(GetPromptMode(), Input.IsPadActive(), Grid, CanPlaceOverhead, CanRepeat, Shortcuts, EditorEscape.GetLabel(GetEscapeStep()));
            ShortcutPanel.Refresh(Shortcuts);
            UI.History = History;
            UI.Unsaved = WorldStream.Slot != null && WorldStream.Slot.HasUnsavedEdits();
            UI.HasBookmark = BrowsingViews && WorldPage.GetBookmark(SelectedRow) != null;
            UI.ConfirmDeleteView = WorldTab.DeletingView != null;
            UI.Route = Playtests.Route;
            UI.Playtests = Playtests.Runner;
            UI.Pace = MapManager.Pace;
            UI.RealTimeEncounters = MapManager.Encounters.RealTimeEncounters;
            UI.PlaytestHourLabel = "Hour " + TownPerson.GetHourLabel(Convert.ToSingle(MapManager.Clock.Hour));
            UI.Spawn = Playtests.Spawn;
            UI.Steps = Playtests.Steps;
            UI.Staleness = Playtests.Staleness;
            UI.ScenePlay = MapManager.ScenePlay;
            UI.PlaytestRows = Playtests.DicPlaytestByRow;
            UI.CanGoBack = Hierarchy.CanGoBack();
            UI.CanGoForward = Hierarchy.CanGoForward();
            UI.PadLayout = Input.IsPadActive();
            Point Units = UI.BeginScaledLayout(Owner.Pane.Width, Owner.Pane.Height);
            UI.Layout(Units.X, Units.Y, Page, ListRows, SelectedIndex, Search, Typing, Floor, Grid, Terrain.Radius, Details, Location, Hint, Terrain.Brush, Terrain.Water, EditBlock, Lots, People, Owner.Session.Assigned, Environment.Weather, Environment.Lighting, WorldTab.MapSize, MapManager.Home.Funds, Entrance, TransformEntrance, Group, Hierarchy.GetPieceByRow(), Visibility, Page == Pages.Scene && !Visibility.CutFloors, Trees, Terrain.Roads);
            UI.EndScaledLayout();
        }

        // The mode the controls line describes. Dialogs that take over the editor come first, then the tools in hand.
        WorldEditorPrompts.Modes GetPromptMode()
        {
            if (UI.HistoryOpen || UI.TransformInspector != null || UI.PointTool != null || UI.Replacement != null || UI.Links != null || UI.CopyTest != null || UI.Timeline != null
                || Playtests.Steps.Test != null || WorldTab.IsAsking() || Group.PendingName != null || MapManager.ScenePlay.Choosing)
            {
                return WorldEditorPrompts.Modes.Dialog;
            }
            if (UI.BoxSelectOpen)
            {
                return WorldEditorPrompts.Modes.BoxSelect;
            }
            if (UI.PickThroughOpen)
            {
                return WorldEditorPrompts.Modes.PickThrough;
            }
            if (Placement.Name != null || Group.Copies != null)
            {
                return WorldEditorPrompts.Modes.Placement;
            }
            if (Grab.Grabbing)
            {
                return WorldEditorPrompts.Modes.Move;
            }
            if (Page == Pages.Scene && Target != null)
            {
                return WorldEditorPrompts.Modes.Selection;
            }

            return WorldEditorPrompts.Modes.Browse;
        }

        // The reference piece while arranging, the copy's rotation while placing it, or the selection count.
        string GetGroupLocation(string SelectionCount)
        {
            if (Group.Copies != null)
            {
                return "Rotation " + MathHelper.ToDegrees(Placement.Angle).ToString("0") + " degrees";
            }
            if (Group.Arranging)
            {
                return "Ref   " + SceneHierarchy.GetPieceName(Group.Reference);
            }

            return SelectionCount;
        }

        // The multi-select brush, the route being recorded, and the last Play Here message replace the status line in Scene.
        string GetSceneHint(string Hint)
        {
            if (Group.PendingName == null && (ShiftHeld || Group.Additive) && Group.Copies == null && !Group.Arranging && Lots.Mode == SceneLots.Modes.Off)
            {
                Hint = "Click to toggle one piece. Shift-wheel expands the furniture brush.";
                if (Group.Radius > 0f)
                {
                    Hint = "Click to add furniture inside the ring. Shift-wheel changes radius (" + Group.Radius.ToString("0") + ").";
                }
            }
            if (Playtests.Route.Mode != SceneRoute.Modes.Off && Group.PendingName == null)
            {
                Hint = Playtests.Route.Status;
                if (Playtests.Runner.RunningAll && Playtests.Runner.Current != null)
                {
                    Hint = Playtests.Runner.Progress() + Hint;
                }
            }
            ScenePlaySession PlayHere = MapManager.ScenePlay;
            if (!PlayHere.Choosing && PlayHere.Message.Length > 0)
            {
                Message = PlayHere.Message;
                Hint = Message;
                PlayHere.Message = "";
            }
            return Hint;
        }

        string GetPickThroughHint()
        {
            if (UI.ListPickThroughRows.Count == 0)
            {
                if (PickedThrough.Sampled)
                {
                    return "No selectable pieces here. Click elsewhere or press Esc.";
                }
                return "Click the scene to list overlapping pieces. Esc exits.";
            }
            if (UI.PickThroughIndex < 0)
            {
                return "The overlaps changed. Choose a piece from the updated list.";
            }

            return "Click the scene again to cycle, or choose a piece from the list. Esc exits.";
        }

        void SaveBookmark(string Name, CameraBookmark Original)
        {
            if (Name == null)
            {
                return;
            }
            Name = Name.Trim();
            string NameProblem = WorldPage.GetNameProblem(Name, Original);
            if (NameProblem != "")
            {
                Message = NameProblem;
                return;
            }
            if (Original != null)
            {
                ChangeBookmark(Original, new CameraBookmark(Name, Original.Focus, Original.Yaw, Original.Pitch, Original.Distance, Original.Floor, Original.CutFloors));
                return;
            }
            ChangeBookmark(null, new CameraBookmark(Name, Focus, Camera.Yaw, Camera.Pitch, Camera.Distance, Floor, Visibility.CutFloors));
        }

        // Selects the changed view, or the bookmarks row after a deletion, with the search cleared so it is listed.
        void ChangeBookmark(CameraBookmark Original, CameraBookmark Replacement)
        {
            Message = WorldPage.ChangeBookmark(Original, Replacement);
            SelectedRow = WorldPage.Views;
            if (Replacement != null)
            {
                SelectedRow = WorldPage.GetRow(Replacement);
            }
            Search = "";
            BuildRows();
            UI.First = Math.Max(0, ListRows.IndexOf(SelectedRow) - UI.VisibleRows + 1);
        }

        void JumpOnMap()
        {
            Rectangle Bounds = UI.WorldMapBounds;
            if (!Bounds.Contains(Input.Pointer) || !IslandMap.Bounds(WorldStream.Slot, out float X, out float Z, out float Width, out float Depth))
            {
                return;
            }
            float WorldX = X + (Input.Pointer.X - Bounds.Left + .5f) / Bounds.Width * Width;
            float WorldZ = Z + (Input.Pointer.Y - Bounds.Top + .5f) / Bounds.Height * Depth;
            MapInfo Chunk = CameraChunk(WorldX, WorldZ);
            if (Chunk == null)
            {
                return;
            }
            Vector3 Corner = ChunkOrigin.Shift(Chunk);
            float Ground = HeightField.View(Chunk, WorldX - Corner.X, WorldZ - Corner.Z, 0);
            Floor = 0;
            SelectedRow = WorldPage.Views;
            Message = "";
            PlaceView(Chunk, new Vector3(WorldX, Ground, WorldZ));
        }

        void RestoreBookmark(CameraBookmark SavedView)
        {
            MapInfo Chunk = CameraChunk(SavedView.Focus.X, SavedView.Focus.Z);
            if (Chunk == null)
            {
                return;
            }
            Camera.Yaw = SavedView.Yaw;
            Camera.Pitch = SavedView.Pitch;
            Camera.Distance = SavedView.Distance;
            Floor = SavedView.Floor;
            Visibility.CutFloors = SavedView.CutFloors;
            PlaceView(Chunk, SavedView.Focus);
            Message = "Restored " + SavedView.Name + ".";
        }

        MapInfo CameraChunk(float WorldX, float WorldZ)
        {
            float Size = WorldStream.Slot.ChunkSize;
            return WorldStream.ChunkAt(Convert.ToInt32(MathF.Floor(WorldX / Size)), Convert.ToInt32(MathF.Floor(WorldZ / Size)), true);
        }

        // Opens the cost overlay, which turns the counters and pass timings on, or closes it and puts them back.
        void TogglePerformance()
        {
            RenderCostFrame Costs = LifeSimRenderResources.Get(GameScreen.GraphicsDevice).Costs;
            if (Performance.Open)
            {
                Performance.Hide(MapManager, Costs);
                KeepOverlayCosts();
                return;
            }
            UI.HistoryOpen = false;
            Performance.Show(MapManager, Costs);
            Message = "Perf: Frame splits the saved world from editor previews; Groups lists the costliest groups, click one to go there.";
        }

        // The active LOD overlay reads the render costs, so they keep counting while it is shown, and stop with it unless Perf is open.
        void KeepOverlayCosts()
        {
            RenderCostFrame Costs = LifeSimRenderResources.Get(GameScreen.GraphicsDevice).Costs;
            if (Diagnostics.Overlay == SceneDiagnostics.Overlays.ActiveLod)
            {
                Costs.Enabled = true;
            }
            else if (!Performance.Open)
            {
                Costs.Enabled = false;
            }
        }

        // Moves the camera to where a group of the cost overlay drew; the overlay rings it.
        void JumpToCostGroup(int GroupIndex)
        {
            Vector3 GroupPoint = Performance.SelectGroup(GroupIndex);
            MapInfo Chunk = CameraChunk(GroupPoint.X, GroupPoint.Z);
            if (Chunk == null)
            {
                return;
            }
            PlaceView(Chunk, GroupPoint);
        }

        void PlaceView(MapInfo Chunk, Vector3 At)
        {
            Focus = At;
            Owner.Cursor.Place(Chunk, Focus - ChunkOrigin.Shift(Chunk));
            Camera.Aim(Focus);
        }

        void ChangeFloor(int Step)
        {
            int PreviousFloor = Floor;
            Floor = BuildFloor.Shift(Floor, Step);
            if (Page == Pages.Scene || BrowsingViews)
            {
                Focus.Y += BuildFloor.Surface(Floor) - BuildFloor.Surface(PreviousFloor);
                Owner.Cursor.SetLocalPosition(Focus - ChunkOrigin.Shift(Owner.Cursor.CurrentMapInfo));
                Visibility.CutFloors = true;
            }
        }

        void PrepareMap(LifeSimMap Map)
        {
            Map.ShownFloor = Floor;
            Map.HideFloorsAbove = (Page == Pages.Scene || BrowsingViews) && Visibility.CutFloors;
            Map.ShowCursor = false;
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            if (Camera == null)
            {
                return;
            }
            Camera.Aim(Focus);
            SceneVisibility Filter = null;
            if (Page == Pages.Scene)
            {
                Filter = Visibility;
            }
            int VisibleFloor = -1;
            if ((Page == Pages.Scene || BrowsingViews) && Visibility.CutFloors)
            {
                VisibleFloor = Floor;
            }
            MapManager.DrawChunks(Batch, Camera, PrepareMap, null, Owner.Session, VisibleFloor, Filter);
            Environment.StartPendingBake(Batch.GraphicsDevice);
            // What only the editor draws is counted apart from the saved world.
            RenderCostFrame Costs = LifeSimRenderResources.Get(Batch.GraphicsDevice).Costs;
            Costs.BeginCategory(Batch.GraphicsDevice, RenderCostFrame.Categories.EditorPreview);
            if (Page == Pages.Trees && Trees.HasModelsToDraw())
            {
                Batch.End();
                Trees.DrawModels(Batch.GraphicsDevice, Camera.View, Projection());
                Batch.Begin();
            }
            DrawPreview(Batch);
            Costs.EndCategory(Batch.GraphicsDevice, RenderCostFrame.Categories.EditorPreview);
            MapManager.BeginOverlay(Batch);
            Matrix PreviousScale = Batch.Scale;
            Batch.End();
            Batch.Scale = Matrix.Identity;
            Batch.Begin();
            Layout();
            switch (Page)
            {
                case Pages.Trees:
                    Trees.DrawMarks(Batch, GetRing(), HasHit, Hit.WorldPosition);
                    break;

                case Pages.Terrain:
                    bool InsertPoint = Input.PreviousKeys.IsKeyDown(Keys.LeftShift) || Input.PreviousKeys.IsKeyDown(Keys.RightShift);
                    Terrain.Draw(Batch, GetRing(), HasHit, Hit, ShiftHeld, InsertPoint, Input.Pointer);
                    break;

                case Pages.Scene:
                    DrawSceneMarks(Batch);
                    break;

                case Pages.Characters:
                    People.DrawMarks(Batch, GetRing(), HasHit, Hit.WorldPosition);
                    break;

                case Pages.Environment:
                    Environment.Draw(Batch, LocalPane(), Camera.View, Projection());
                    Environment.DrawLamps(Batch, GetRing(), Focus);
                    break;

                case Pages.Logic:
                    Logic.Draw(Batch, LocalPane(), Camera.View, Projection());
                    SpeechBubbles.Draw(Batch, ProjectEternity.Core.TextHelper.fntShadowFont, LocalPane(), Camera.View, Projection(), Camera.LookAtTarget);
                    break;
            }

            if (UI.PointTool != null)
            {
                DrawPointToolMarks(Batch);
            }
            if (Target != null && UI.PointTool == null && UI.Replacement == null && Placement.Name == null && Page != Pages.Terrain)
            {
                DrawTargetMarks(Batch);
            }
            if (UI.CopyTest != null && UI.CopyTest.Destination != null)
            {
                PlaytestCopy.Binding Row = UI.CopyTest.ListBindings[UI.CopyTest.Selected];
                if (Row.Point != null)
                {
                    Ring(Batch, CursorGround.From(Row.Point.First), PhysicsManager.CharacterRadius, Color.Gold);
                }
            }
            if (Performance.Open)
            {
                Performance.Draw(Batch, GetRing());
            }
            UI.Draw(Batch, Input.Pointer);
            if (Performance.Open && Performance.Tab == PerformanceOverlay.Tabs.Frame)
            {
                LifeSimRenderResources.Get(Batch.GraphicsDevice).PassTimings.Draw(Batch, UI.View.X + 12, UI.View.Y + 44);
            }
            if (BrowsingViews && UI.WorldMapBounds.Width > 0)
            {
                IslandMap.Draw(Batch, UI.WorldMapBounds, null, Focus.X, Focus.Z, true, string.Empty, string.Empty);
            }
            if (Page == Pages.World && WorldPage.IsGenerationRow(SelectedRow))
            {
                DrawGenerationPreview(Batch);
            }
            if (Page == Pages.World && SelectedRow == WorldPage.RegionRow && WorldTab.Region.HasTowns())
            {
                DrawRegionMarks(Batch);
            }
            if (WorldTab.Region.IsRunning())
            {
                Batch.Draw(GameScreen.sprPixel, UI.View, new Color(0, 0, 0, 170));
                ProjectEternity.Core.TextHelper.DrawText(Batch, WorldTab.Region.GetStatus(), new Vector2(UI.View.X + 16, UI.View.Y + 16), Color.White);
            }
            Costs.BeginCategory(Batch.GraphicsDevice, RenderCostFrame.Categories.EditorPreview);
            if (Page == Pages.Assets)
            {
                DrawAssetThumbnails(Batch);
            }
            if (Page == Pages.Assets && UI.View.Right < Owner.Pane.Width && Owner.Pane.Height >= 520)
            {
                DrawAssetCard(Batch);
            }
            Costs.EndCategory(Batch.GraphicsDevice, RenderCostFrame.Categories.EditorPreview);
            if (UI.View.Contains(Input.Pointer) && IsPlacementBlocked())
            {
                DrawBlockedTag(Batch);
            }
            Input.DrawPadPointer(Batch);
            Rectangle BoxView = Rectangle.Intersect(UI.View, LocalPane().Bounds);
            if (Box.Dragging && !BoxView.IsEmpty)
            {
                UI.DrawBoxSelection(Batch, Box.GetBounds(BoxView, Input.Pointer));
            }
            Batch.End();
            Batch.Scale = PreviousScale;
            Batch.Begin();
        }

        // The multi-select brush ring, a ring on each selected piece, the lot being edited, the route and the chosen timeline marker.
        void DrawSceneMarks(CustomSpriteBatch Batch)
        {
            if (Group.HasPivotPoint)
            {
                MapInfo Origin = Owner.Cursor.CurrentMapInfo;
                Vector3 PivotWorld = ChunkOrigin.ModelWorld(Group.GetPivotPoint(Origin), ChunkOrigin.Near(Origin));
                Ring(Batch, PivotWorld, PhysicsManager.CharacterRadius * .5f, Color.White);
                GetRing().DrawLabel(Batch, PivotWorld, "Pivot", Color.White);
            }
            if (Placement.Name == null && Lots.Mode == SceneLots.Modes.Off)
            {
                if (HasHit && Group.Radius > 0f && (ShiftHeld || Group.Additive))
                {
                    Ring(Batch, Hit.WorldPosition, Group.Radius, Color.Aquamarine);
                }
                if (Group.DicSelected.Count > 1)
                {
                    foreach (KeyValuePair<PlacedPiece, MapInfo> SelectedEntry in Group.DicSelected)
                    {
                        Vector3 Where = ChunkOrigin.ModelWorld(SelectedEntry.Key.Position, ChunkOrigin.Shift(SelectedEntry.Key, ChunkOrigin.Near(SelectedEntry.Value)));
                        if (Grab.Grabbing && Grab.MovedMouse)
                        {
                            Where += new Vector3(Grab.MoveOffset.X, Grab.MoveOffset.Z, Grab.MoveOffset.Y);
                        }
                        Color Tint = Color.Gold;
                        bool IsReference = Group.Arranging && Group.Reference == SelectedEntry.Key;
                        if (IsReference)
                        {
                            Tint = Color.Aquamarine;
                        }
                        Ring(Batch, WorldAnchor.Absolute(Where), Math.Max(4f, Math.Max(SelectedEntry.Key.Length, SelectedEntry.Key.Width) * .55f), Tint);
                        if (IsReference)
                        {
                            GetRing().DrawLabel(Batch, WorldAnchor.Absolute(Where), "Ref", Tint);
                        }
                    }
                }
            }
            if (Lots.Mode != SceneLots.Modes.Off)
            {
                Lots.Draw(Batch, LocalPane(), Camera.View, Projection(), HasHit, Hit);
            }
            if (Interior.IsOpen())
            {
                Interior.Draw(Batch, GetRing());
            }
            if (Validation.IsOpen())
            {
                Validation.Draw(Batch, GetRing());
            }
            Ruler.Draw(Batch, GetRing());
            Diagnostics.Draw(Batch, GetRing(), LifeSimRenderResources.Get(Batch.GraphicsDevice).Costs);
            if (Emitter.IsOpen())
            {
                Emitter.Draw(Batch, GetRing());
            }
            if (Material.IsOpen())
            {
                Material.Draw(Batch, GetRing());
            }
            if (Page == Pages.Scene)
            {
                Users.Draw(Batch, GetRing());
            }
            if (Page == Pages.Scene)
            {
                Measure.Draw(Batch, GetRing());
            }
            if (Playtests.Route.Mode != SceneRoute.Modes.Off)
            {
                Playtests.Route.Draw(Batch, LocalPane(), Camera.View, Projection());
            }
            if (UI.CopyTest == null && UI.Timeline != null && UI.SelectedMarker != null)
            {
                Ring(Batch, UI.SelectedMarker.Point, PhysicsManager.CharacterRadius, Color.Gold);
            }
        }

        // The asset or copy in hand cannot be dropped where the cursor points.
        bool IsPlacementBlocked()
        {
            if (Placement.Name == null || !HasHit)
            {
                return false;
            }
            if (Group.Copies != null)
            {
                return !GroupFits();
            }

            return !Placement.PlacesHouse() && Placement.Preview != null && !Placement.Preview.Valid;
        }

        // A tag beside the cursor on a blocked spot, so it reads without the ghost's color. The status line gives the reason.
        void DrawBlockedTag(CustomSpriteBatch Batch)
        {
            int Width = Convert.ToInt32(ProjectEternity.Core.TextHelper.fntShadowFont.MeasureString("Blocked").X * .92f) + 8;
            Rectangle Tag = new Rectangle(Input.Pointer.X + 14, Input.Pointer.Y + 10, Width, 20);
            WorldEditorUI.Fill(Batch, Tag, new Color(12, 16, 20, 220));
            WorldEditorUI.Label(Batch, "Blocked", Tag.X + 4, Tag.Y + 1, Width - 4, Color.White);
        }

        // The snap points picked so far and the hovered surface point.
        void DrawPointToolMarks(CustomSpriteBatch Batch)
        {
            EditorRing Marks = GetRing();
            for (int P = 0; P < UI.PointTool.Count; P++)
            {
                // Even points sit on the selection and odd points on the destination; the label says which, with the pair number.
                Color Ink = Color.Gold;
                string Name = "T" + (P / 2 + 1);
                if (P % 2 == 0)
                {
                    Ink = Color.Cyan;
                    Name = "S" + (P / 2 + 1);
                }
                Marks.Draw(Batch, UI.PointTool.Points[P], 3f, Ink);
                Marks.DrawLabel(Batch, UI.PointTool.Points[P], Name, Ink);
            }
            if (UI.PointTool.Hovering)
            {
                Ring(Batch, UI.PointTool.Hover, 2f, Color.White);
                Marks.DrawLabel(Batch, UI.PointTool.Hover, UI.PointTool.HoverLabel, Color.White);
                // From the source point to the destination under the cursor, with the distance between them.
                if (UI.PointTool.Count == 1 || UI.PointTool.Count == 3)
                {
                    Vector3 Source = UI.PointTool.Points[UI.PointTool.Count - 1];
                    Marks.DrawSegment(Batch, Source, UI.PointTool.Hover, Color.White);
                    float Meters = Vector3.Distance(Source, UI.PointTool.Hover) / PracticeMath.UnitsPerMeter;
                    Marks.DrawLabel(Batch, (Source + UI.PointTool.Hover) * .5f, Meters.ToString("0.00") + " m", Color.White);
                }
            }
        }

        // The ring on the selected piece and its move handles, both following the drag.
        void DrawTargetMarks(CustomSpriteBatch Batch)
        {
            Vector3 Where = ChunkOrigin.ModelWorld(Target.Position, ChunkOrigin.Shift(Target, ChunkOrigin.Near(TargetChunk)));
            Where = WorldAnchor.Absolute(Where);
            if (Grab.Grabbing && Grab.MovedMouse)
            {
                Where += new Vector3(Grab.MoveOffset.X, 0f, Grab.MoveOffset.Y);
            }
            if (Page != Pages.Scene || Group.DicSelected.Count <= 1)
            {
                Ring(Batch, Where, Math.Max(4f, Math.Max(Target.Length, Target.Width) * .55f));
            }
            if (UI.BoxSelectOpen || UI.PickThroughOpen || (Page != Pages.Assets && Page != Pages.Scene && (Page != Pages.Model || SelectedRow != "Select")))
            {
                return;
            }

            Vector3 Center = Pivot();
            if (!Grab.Grabbing)
            {
                Handles.Project(LocalPane(), UI.View, Center, Projection(), Camera.View);
            }
            else if (Grab.MovedMouse)
            {
                Center += new Vector3(Grab.MoveOffset.X, Grab.MoveOffset.Z, Grab.MoveOffset.Y);
            }
            Handles.Draw(Batch, UI.View, Center, LocalPane(), Projection(), Camera.View);
        }

        // The catalog card of the hovered asset row, or of the selected one.
        void DrawAssetCard(CustomSpriteBatch Batch)
        {
            string Asset = SelectedRow;
            EditorButton Hover = UI.At(Input.Pointer);
            if (Hover != null && Hover.Control == EditorControls.Row)
            {
                Asset = ListRows[Hover.Value];
            }
            CatalogItem Card = BuildCatalog.Find(Asset);
            SurfaceItem Surface = WallCatalog.Find(Asset);
            Rectangle Frame = new Rectangle(UI.View.Right + 5 + Owner.Pane.X, Owner.Pane.Bottom - 170, Owner.Pane.Width - UI.View.Right - 10, 130);
            if (Card != null)
            {
                BuildCatalog.DrawPreview(Batch, Card, Frame);
            }
            else if (Surface != null)
            {
                WallCatalog.DrawPreview(Batch, Surface, Frame);
            }
        }

        // A 3D preview of each visible catalog or wall asset in its row's thumbnail frame, and of each folder's first asset on its tile.
        // Houses and saved groups keep an empty frame.
        void DrawAssetThumbnails(CustomSpriteBatch Batch)
        {
            foreach (KeyValuePair<int, Rectangle> Thumbnail in UI.DicThumbnailBoundsByRow)
            {
                DrawAssetThumbnail(Batch, ListRows[Thumbnail.Key], Thumbnail.Value);
            }
            foreach (KeyValuePair<int, Rectangle> Thumbnail in UI.DicThumbnailBoundsByFolderTile)
            {
                DrawAssetThumbnail(Batch, UI.PageFolders.ListTile[Thumbnail.Key].FirstEntry, Thumbnail.Value);
            }
        }

        void DrawAssetThumbnail(CustomSpriteBatch Batch, string AssetName, Rectangle Thumbnail)
        {
            Rectangle Frame = new Rectangle(Thumbnail.X + Owner.Pane.X, Thumbnail.Y + Owner.Pane.Y, Thumbnail.Width, Thumbnail.Height);
            CatalogItem Card = BuildCatalog.Find(AssetName);
            SurfaceItem Surface = WallCatalog.Find(AssetName);
            if (Card != null)
            {
                BuildCatalog.DrawPreview(Batch, Card, Frame);
            }
            else if (Surface != null)
            {
                WallCatalog.DrawPreview(Batch, Surface, Frame);
            }
        }

        Viewport LocalPane()
        {
            return new Viewport(0, 0, Owner.Pane.Width, Owner.Pane.Height);
        }

        PlacedPiece ScenePivotPiece()
        {
            if (SceneReferencePivot && Group.DicSelected.Count > 1)
            {
                return Group.Reference;
            }
            return null;
        }

        Vector3 Pivot()
        {
            if (UsesGroupTransform())
            {
                return ChunkOrigin.ModelWorld(Group.TransformPivot(TargetChunk, ScenePivotPiece()), ChunkOrigin.Near(TargetChunk));
            }
            Vector3 Position = Target.Position + Vector3.UnitZ * Target.Height * .5f;
            return ChunkOrigin.ModelWorld(Position, ChunkOrigin.Shift(Target, ChunkOrigin.Near(TargetChunk)));
        }

        void Ring(CustomSpriteBatch Batch, Vector3 World, float RingRadius)
        {
            Ring(Batch, World, RingRadius, new Color(125, 250, 186));
        }

        void Ring(CustomSpriteBatch Batch, Vector3 World, float RingRadius, Color Tint)
        {
            GetRing().Draw(Batch, World, RingRadius, Tint);
        }

        EditorRing GetRing()
        {
            return new EditorRing(LocalPane(), Camera.View, Projection(), UI.View);
        }

        void DrawPreview(CustomSpriteBatch Batch)
        {
            if (Page == Pages.Scene && Mirror.Open)
            {
                Batch.End();
                Mirror.Draw(Batch.GraphicsDevice, Camera.View, Projection());
                Batch.Begin();
            }
            if (UI.PointTool != null && UI.PointTool.Count >= 2)
            {
                Batch.End();
                UI.PointTool.Edit.DrawPreview(Batch.GraphicsDevice, UI.PointTool.Offset, UI.PointTool.Turn, true, Camera.View, Projection());
                Batch.Begin();
                return;
            }
            if (Grab.DraggedGroup != null && Grab.MovedMouse)
            {
                Batch.End();
                Grab.DrawGroupPreview(Batch.GraphicsDevice, Mounting(), Camera.View, Projection());
                Batch.Begin();
                return;
            }
            if (!HasHit || Placement.Name == null)
            {
                return;
            }
            Batch.End();
            Matrix View = Camera.View;
            Matrix Lens = Projection();
            List<BuildingItem> ListPreviewBuildings = Placement.ListHouseBuildings;
            List<FurnitureItem> ListPreviewFurniture = Placement.ListHouseFurniture;
            bool Valid = true;
            if (Group.Copies != null)
            {
                ListPreviewBuildings = Group.Copies.AddBuilding;
                ListPreviewFurniture = Group.Copies.AddFurniture;
                Valid = GroupFits();
            }
            if (ListPreviewBuildings != null)
            {
                Vector3 Ground = HouseGround();
                Vector3 At = ChunkOrigin.Near(Hit.Chunk) + new Vector3(Ground.X, Ground.Z, Ground.Y);
                Placement.DrawHouse(Batch.GraphicsDevice, ListPreviewBuildings, ListPreviewFurniture, Valid, At, View, Lens);
            }
            else
            {
                Placement.DrawPreview(Batch.GraphicsDevice, View, Lens);
            }
            Batch.Begin();
        }
    }
}
