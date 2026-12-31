using System;
using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scripts;
using Pages = ProjectEternity.GameScreens.LifeSimScreen.ActionPanelWorldEditor.Pages;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal enum EditorControls { None, Tab, Search, Row, SceneTools, FrameScene, NewSceneLot, EditSceneLot, Undo, Redo, Play, Save, Snap, Floor, Radius, Transform, Scroll, WaterLook, SkyLook, SeaPanel, SeaPreset, SeaLayer, SeaSetting, MeadowPanel, MeadowCommand, MeadowSetting, GroundPanel, GroundTab, GroundWaterPart, GroundCommand, GroundSetting, PaintGround, PaintSetting, WaterLevel, LeftGravel, RightGravel, RiverMode, RemovePoint, ApplyRiver, Resize, Duplicate, Delete, Lot, Character, AssignedSlot, ScrollAssignments, Weather, Lighting, Bake, MapSize, Generate, InspectPage, InspectUse, InspectScroll, DungeonStyle, Seed, SeedDigit, RegenerateDungeon, DrawDungeon, StartDrawing, OpenDrawing, ForgetDrawing, EntrancePanel, MultiSelect, RotateCopy, GroupPanel, Arrange, SaveGroup, CancelGroup, Hide, Isolate, ShowAll, SelectBlocker, RouteStart, RouteGround, RouteClear, RouteSolids, RunRoute, PlayHere, PlayCharacter, PlayScroll, CancelPlayHere, EditPlaytest, SurfaceDrag, PointSnap, SnapHeading, SnapApply, SnapRestart, SnapCancel, ReplaceProp, FindProps, PropScope, PropInclude, PropIncludeAll, PropView, PropScroll, ReplaceChoice, ReplaceSearch, ReplaceFilter, ReplaceScroll, ReplaceApply, ReplaceCancel, CatalogLinks, CatalogScan, CatalogQueue, CatalogBatch, CatalogTest, CatalogLinkMode, CatalogSource, CatalogInstance, CatalogAdopt, CatalogReview, CatalogApply, CatalogPublish, CatalogDetach, CatalogBack, CatalogScroll, CatalogDetailScroll, CopyTest, CopyBuilding, CopyRow, CopyOption, CopySave, CopyBack, CopyScroll, CopyOptionScroll, Timeline, TimelineBack, PreviousMarker, LatestMarker, PreviousScroll, LatestScroll, RequireMarker, RemoveCheck, PlaytestRoster, PlaytestPerson, RosterScroll, StepCommand, StepRow, RunNearbyPlaytests, RunAllPlaytests, StopPlaytests, RerunPlaytest, SavePlaytest, FollowRoute, StopRoute, JumpOnMap, SaveView, RenameView, DeleteView, ConfirmDeleteView, CancelDeleteView, TreeTool, TreeRadius, TreeSpacing, TreeDensity, TreeSlope, TreeElevation, TreeKeep, TreeZones, TreeGeneratorAction, TreeSettingDown, TreeSettingUp, TreeGraphNode, TreeLeavesInput, TreeLeavesOutput, RoadMaterial, RoadSnap, RoadCurve, RoadPoint, ApplyRoad, DeleteRoad, CrossingKind, NumericTransform, NumericField, NumericMode, NumericSpace, NumericApply, NumericCancel, SelectSupportedProps, PickThrough, PickThroughRow, LockSelection, ToggleShellLock, UnlockAll, BoxSelect, BoxSelectFilter, TopView, FrontView, SideView, SceneBack, SceneForward, RenameBuilding, NumericPivot, ToggleRemoteControl, ClearRemoteLog, History, HistoryRow, TextSize, AssetCategory, AssetPack, AssetShow, AssetUsable, AssetFavorite, AssetThumbnails, CatalogTrace, CatalogOverride, CatalogSelectMembers, CatalogVariant, CatalogVariantChoice, PivotPoint, ClearPivot, MirrorCopy, MirrorAxis, MirrorApply, MirrorCancel, TerrainFalloff, TerrainStrength, TerrainLotMask, TerrainDoorways, TerrainHeightMask, TerrainLevel, TerrainMix, RoadPreset, WaterPreset, GenerationOption, GenerationWeight, NewSeed, RegionTown, RegionReach, RegionProtect, RegionApply, InteriorCheck, InteriorBack, InteriorRoom, InteriorScroll, InteriorEntrance, InteriorSetEntrance, InteriorRole, InteriorTab, InteriorPerson, InteriorPeopleScroll, InteriorJob, InteriorShiftStart, InteriorShiftEnd, PlaytestHour, PlaytestWeather, ValidateMap, ValidationBack, ValidationRescan, ValidationTab, ValidationIssue, ValidationScroll, ValidationTest, ValidationTestScroll, RunStaleTests, BakeScope, EmitterOpen, EmitterBack, EmitterColor, EmitterIntensity, EmitterReach, EmitterSchedule, EmitterSound, EmitterRadius, EmitterVolume, PreviewHour, PreviewPreset, Performance, PerformanceTab, PerformanceGroup, PerformanceScroll, TogglePanel, NumericRotation, SelectionOpen, SelectionBack, SelectionType, SelectionFloor, SelectionKeep, SelectionListed, SelectionClearFilter, SelectionSave, SelectionSet, SelectionSetAdd, SelectionSetRemove, SelectionSetRename, SelectionSetDelete, SelectionSetScroll, Measure, MaterialOpen, MaterialBack, MaterialPaint, MaterialVariant, MaterialEffect, MaterialEditEffect, PlaytestPause, PlaytestStep, PlaytestSpeed, PlaytestClock, PlaytestRestart, PlaytestSpawnPerson, PlaytestSpawnPlace, RealTimeEncounters, JumpToUser, SaveCheckpoint, AssetPackage, AssetRenameGroup, AssetPackages, AssetImport, ValidationKind, ValidationFloor, ValidationSearch, MeasureRuler, MeasureUndo, MeasureClear, DiagnosticOverlay, ScreenKey, Shortcuts, ShortcutKey, ShortcutPad, ShortcutSearch, ShortcutScroll, ShortcutReset, LogicView, LogicCommand, LogicProperty, LogicNode, LogicInput, LogicOutput, TagFolder, TagFolderBack }

    internal sealed class EditorButton
    {
        internal readonly Rectangle Bounds;
        internal readonly EditorControls Control;
        internal readonly int Value;
        internal readonly string Label;
        internal readonly bool Active;
        internal readonly bool Enabled;

        internal EditorButton(Rectangle Bounds, EditorControls Control, int Value, string Label, bool Active, bool Enabled = true)
        {
            this.Bounds = Bounds;
            this.Control = Control;
            this.Value = Value;
            this.Label = Label;
            this.Active = Active;
            this.Enabled = Enabled;
        }
    }

    internal sealed class WorldEditorUI
    {
        readonly List<EditorButton> ListButtons;
        readonly List<EditorButton> ListSceneToolButtons;
        // The open history list, drawn over the other panels and checked first for clicks.
        readonly List<EditorButton> ListHistoryButtons;
        // The buttons of the shortcut list or the on-screen keyboard. While there are any, only they take clicks.
        readonly List<EditorButton> ListModalButtons;
        readonly List<string> ListModalLines;
        Rectangle ModalBox;
        string ModalTitle = "";
        // The open performance overlay over the view's right side, checked for clicks after the history list.
        readonly List<EditorButton> ListPerformanceButtons;
        Rectangle PerformanceBox;
        int PerformanceTextTop;
        int PerformanceTextLeft;
        int PerformanceTextWidth;
        // Lines of text drawn from TextOrigin down: what a dungeon regeneration replaces, or what a Catalog source depends on.
        readonly List<string> ListTextLines;
        Point TextOrigin;
        int TextWidth;
        readonly string[] ArrayTabs;
        internal Rectangle View;
        internal Rectangle WorldMapBounds;
        // The interface size the player chose, as a multiple of the base size, shared by the admin editors for the session.
        internal static float TextScale = 1f;
        // The side panels' sizes and folds, one set for the mouse and one for the controller.
        static readonly EditorPanelLayout MousePanels;
        static readonly EditorPanelLayout PadPanels;
        const int FoldedPanel = 28;
        const int MinimumPanel = 110;
        // The controller is driving the editor, so its panel layout applies.
        internal bool PadLayout;
        bool SidebarFolded;
        bool InspectorFolded;
        // A Scene dialog sits in a dock right of the hierarchy, below the top bar, instead of replacing them. Its buttons and text are laid
        // out in the dock's own frame, then moved by DockOrigin.
        bool Docked;
        Point DockOrigin;
        int DockSidebar;
        string HierarchyTitle = "";
        // The scale this frame lays out and draws at: TextScale, lowered so the layout keeps at least 640 by 400 units.
        float LayoutScale = 1f;
        internal int VisibleRows;
        internal SceneRoute Route;
        internal ScenePlaytestBatch Playtests;
        // The run controls: how fast the world runs, the clock shown while it runs and the resident to bring in.
        internal PlaytestPace Pace;
        // Whether the encounters that start from now on play in real time.
        internal bool RealTimeEncounters;
        internal string PlaytestHourLabel = "";
        internal PlaytestSpawn Spawn;
        // Who the one selected piece of furniture belongs to right now.
        internal PieceUsers Users;
        // The asset library's packaging, renaming and import tools, and the asset or package row they act on.
        internal AssetSharing Sharing;
        internal string SharingRow = "";
        internal PlaytestEditor Steps;
        internal SavedNpcPlaytest Timeline;
        internal PlaytestCopy CopyTest;
        internal CatalogLinks Links;
        internal PropReplacement Replacement;
        internal bool MountOnDrag = true;
        internal ScenePointSnap PointTool;
        internal SceneTransformInspector TransformInspector;
        internal bool LinkOnDrop;
        internal PlaytestMarker SelectedMarker;
        internal int FirstPreviousMarker, FirstLatestMarker;
        internal string TimelineHint = "";
        internal Dictionary<int, SavedNpcPlaytest> PlaytestRows;
        internal ScenePlaySession ScenePlay;
        internal int NearbyCount = -1;
        internal Structure SceneLockHouse;
        internal bool CanGoBack;
        internal bool CanGoForward;
        internal bool HasBookmark;
        internal bool ConfirmDeleteView;
        internal int First;
        internal int FirstAssignment;
        internal bool SceneToolsOpen;
        internal bool BoxSelectOpen;
        // What the mouse and keyboard, or the gamepad, do in the current mode, on its own line under the status line.
        internal string Controls = "";
        bool ShowingSceneTools;
        internal bool CanPickThrough;
        internal bool PickThroughOpen;
        internal readonly List<string> ListPickThroughRows;
        internal int FirstPickThroughRow;
        internal int PickThroughIndex = -1;
        bool ShowingPickThrough;
        int FirstSceneToolRow;
        Rectangle AssignmentHeading;
        bool EmptyAssignments;
        ResidentInspector InspectorContent;
        Rectangle InspectorLines;
        const int LineHeight = 25;
        // Cancel is this wide in every dialog, so the button that commits always starts at the same spot.
        const int DialogCancelWidth = 84;
        int Width;
        int Height;
        int Sidebar;
        int Inspector;
        string Title;
        string Details;
        string Location;
        string Hint;
        int FooterHeight;
        DungeonFloor ShownFloor;
        Point HighlightCell;
        Rectangle PlanBounds;
        // The drawn dungeon whose first floor shows on the plan, or null.
        DungeonDrawing ShownDrawing;
        // The text field that receives the keyboard, framed so it stands out from selected buttons. Empty when no field has focus.
        Rectangle FocusBounds;
        bool SurfacePlan;
        internal string BakeLabel = "Bake Lighting";
        internal bool RemoteControlRunning;
        internal WorldEditHistory History;
        internal bool HistoryOpen;
        internal PerformanceOverlay Performance;
        internal bool Unsaved;
        internal AssetPage Assets;
        // The folders the page list is grouped in, or null when the page has none.
        internal TagFolders PageFolders;
        // The lines of folder tiles that scroll above the page rows, and how many tiles each line holds.
        int FolderLines;
        int FolderColumns;
        // The overridden and locally edited linked pieces, marked on their Scene rows.
        internal Dictionary<PlacedPiece, string> DicLinkStateByPiece;
        // The Catalog placement of the selection's reference piece, or null when it is not linked.
        internal CatalogPlacement SelectedLink;
        internal bool SelectionOverridden;
        internal bool PickingPivot;
        internal bool HasPivotPoint;
        internal SceneMirror Mirror;
        internal InteriorCheck Interior;
        internal MapValidation Validation;
        internal EmitterInspector Emitter;
        // The Materials and effects dialog: paint, catalog variants and the particle effects of the selected pieces.
        internal MaterialInspector Material;
        // The Selection dialog: the type and floor filter, the named selection sets and the selection's measurements.
        public SceneSelectionFilter SelectionFilter;
        public SceneSelectionSets SelectionSets;
        public SceneSelectionMeasure Measure;
        internal MeasureRuler Ruler;
        internal EditorShortcuts Shortcuts;
        internal ShortcutList ShortcutPanel;
        internal ScreenKeyboard Keyboard;
        internal SceneDiagnostics Diagnostics;
        // What the selected lamp's bake looks like, shown by the light and sound dialog.
        internal string EmitterBakeLabel = "";
        // The Environment tab's clock: the previewed hour or the live one.
        internal string PreviewLabel = "";
        internal EnvironmentPage EnvironmentTab;
        internal LogicPage LogicTab;
        // The Logic page's graph covers the view, with the links between the ports of its node buttons.
        bool ShowingLogicCanvas;
        readonly List<EditorCanvasLink> ListLogicLinks;
        // The tree generator's graph canvas over the bottom of the view, empty when it is not shown, and its links.
        Rectangle TreeGraphBox;
        // The shallow, middle and deep sea colors drawn side by side in the sea panel, or empty.
        Rectangle SeaSwatch;
        readonly List<EditorCanvasLink> ListTreeGraphLinks;
        internal PlaytestStaleness Staleness;
        // The held terrain brushes' settings, and the readout lines the editor fills each frame.
        internal TerrainBrushSettings TerrainBrush;
        internal readonly List<string> ListTerrainReadout;
        // The World tab's generation settings, for its generation rows.
        public GenerationPreview Generation;
        public RegionRegeneration Region;
        // The rows are assets, drawn with their marks and thumbnail frames by DrawAssetRow.
        bool ShowingAssetRows;
        // The pixel frame of each visible asset row thumbnail, which the editor fills with a 3D preview after the panels.
        internal readonly Dictionary<int, Rectangle> DicThumbnailBoundsByRow;
        // The preview frame of each visible folder tile on the Assets page, by tile index.
        internal readonly Dictionary<int, Rectangle> DicThumbnailBoundsByFolderTile;

        static WorldEditorUI()
        {
            MousePanels = new EditorPanelLayout();
            PadPanels = new EditorPanelLayout();
        }

        internal WorldEditorUI()
        {
            ListButtons = new List<EditorButton>();
            ListSceneToolButtons = new List<EditorButton>();
            ListHistoryButtons = new List<EditorButton>();
            ListModalButtons = new List<EditorButton>();
            ListModalLines = new List<string>();
            ListPerformanceButtons = new List<EditorButton>();
            ListTextLines = new List<string>();
            ListTerrainReadout = new List<string>();
            ListPickThroughRows = new List<string>();
            DicThumbnailBoundsByRow = new Dictionary<int, Rectangle>();
            DicThumbnailBoundsByFolderTile = new Dictionary<int, Rectangle>();
            ListLogicLinks = new List<EditorCanvasLink>();
            ListTreeGraphLinks = new List<EditorCanvasLink>();
            ArrayTabs = new string[] { "Assets", "Terrain", "Model", "Scene", "Characters", "World", "Environment", "Trees", "Logic", "Remote Control" };
        }

        internal void Layout(int Width, int Height, Pages Page, IList<string> ListRows, int SelectedIndex, string Search, bool Typing, int Floor, bool Grid, float Radius, string Details, string Location, string Hint, TerrainStroke Brush, WaterBrush Water, bool EditBlock, SceneLots Lots, CharacterPalette People, IList<PlayerCharacter> Assigned, WeatherEditor Weather, bool Lighting, int MapSize, long Funds, DungeonSeedEditor Entrance, bool TransformEntrance, SceneGroup Group, IList<PlacedPiece> ListScene, SceneVisibility Visibility, bool AllFloors, TreeBrush Trees, RoadBrush Roads)
        {
            LayoutMain(Width, Height, Page, ListRows, SelectedIndex, Search, Typing, Floor, Grid, Radius, Details, Location, Hint, Brush, Water, EditBlock, Lots, People, Assigned, Weather, Lighting, MapSize, Funds, Entrance, TransformEntrance, Group, ListScene, Visibility, AllFloors, Trees, Roads);
            if (Page == Pages.Scene && Group.PendingName == null && HasSceneDialog())
            {
                LayoutDock(Floor, Group);
            }
            ListModalButtons.Clear();
            ListModalLines.Clear();
            ModalBox = Rectangle.Empty;
            if (Keyboard.IsOpen())
            {
                LayoutScreenKeyboard();
            }
            else if (ShortcutPanel.Open)
            {
                LayoutShortcutList();
            }
        }

        void ModalButton(int X, int Y, int W, int H, EditorControls Control, int Value, string Label, bool Active, bool Enabled)
        {
            ListModalButtons.Add(new EditorButton(new Rectangle(X, Y, W, H), Control, Value, Label, Active, Enabled));
        }

        Rectangle GetModalBox(int BoxWidth, int BoxHeight)
        {
            int W = Math.Min(BoxWidth, Width - 20);
            int H = Math.Min(BoxHeight, Height - 20);
            return new Rectangle((Width - W) / 2, (Height - H) / 2, W, H);
        }

        // The prompt's title and text, the typed text, then the keys row by row, each row sharing the box's width.
        void LayoutScreenKeyboard()
        {
            int KeyRows = Keyboard.ListKeyRows.Count;
            ModalBox = GetModalBox(560, 120 + KeyRows * 40);
            ModalTitle = Keyboard.Title;
            ListModalLines.Add(Keyboard.Description);
            int Left = ModalBox.X + 10;
            int Span = ModalBox.Width - 20;
            ModalButton(Left, ModalBox.Y + 56, Span, 28, EditorControls.None, 0, Keyboard.Text + "_", true, false);
            int Top = ModalBox.Y + 92;
            int KeyIndex = 0;
            foreach (List<string> ListRow in Keyboard.ListKeyRows)
            {
                int KeyWidth = Span / ListRow.Count;
                for (int K = 0; K < ListRow.Count; K++)
                {
                    ModalButton(Left + K * KeyWidth, Top, KeyWidth - 3, 36, EditorControls.ScreenKey, KeyIndex, Keyboard.GetKeyLabel(ListRow[K]), false, true);
                    KeyIndex++;
                }
                Top += 40;
            }
        }

        // The search and reset buttons, then a row per shortcut with its key and gamepad columns to remap, then the fixed controls.
        void LayoutShortcutList()
        {
            ModalBox = GetModalBox(760, Height - 60);
            ModalTitle = "Shortcuts: " + ShortcutPanel.ListShownShortcuts.Count + " remappable, " + ShortcutPanel.ListShownControls.Count
                + " fixed. Highlighted names differ from the defaults.";
            int Left = ModalBox.X + 10;
            int Span = ModalBox.Width - 20;
            int Half = Span / 2;
            ModalButton(Left, ModalBox.Y + 32, Half - 2, 26, EditorControls.ShortcutSearch, 0, ShortcutPanel.GetSearchLabel(), ShortcutPanel.Typing, true);
            ModalButton(Left + Half, ModalBox.Y + 32, Span / 4 - 2, 26, EditorControls.ShortcutReset, 0, "Reset all", false, true);
            ModalButton(Left + Half + Span / 4, ModalBox.Y + 32, Span - Half - Span / 4, 26, EditorControls.Shortcuts, 0, "Close", false, true);
            int NameWidth = Span * 11 / 20;
            int KeyWidth = Span * 9 / 40;
            int Rows = GetShortcutRows();
            ShortcutPanel.Scroll(0, Rows);
            int Top = ModalBox.Y + 66;
            int ShortcutCount = ShortcutPanel.ListShownShortcuts.Count;
            int RowCount = ShortcutPanel.GetRowCount();
            for (int R = ShortcutPanel.FirstRow; R < Math.Min(RowCount, ShortcutPanel.FirstRow + Rows); R++)
            {
                if (R < ShortcutCount)
                {
                    EditorShortcut Shortcut = ShortcutPanel.ListShownShortcuts[R];
                    bool KeyWaiting = ShortcutPanel.Capture == ShortcutList.Captures.Key && ShortcutPanel.CapturedShortcut == Shortcut;
                    bool PadWaiting = ShortcutPanel.Capture == ShortcutList.Captures.PadButton && ShortcutPanel.CapturedShortcut == Shortcut;
                    string KeyLabel = EditorShortcuts.GetKeyLabel(Shortcut);
                    if (KeyWaiting)
                    {
                        KeyLabel = "Press a key";
                    }
                    string PadLabel = EditorShortcuts.GetPadLabel(Shortcut);
                    if (PadWaiting)
                    {
                        PadLabel = "Press a button";
                    }
                    else if (PadLabel.Length == 0)
                    {
                        PadLabel = "No button";
                    }
                    ModalButton(Left, Top, NameWidth - 2, 24, EditorControls.None, 0, Shortcut.Name + " - " + Shortcut.Context, !Shortcut.IsDefault(), false);
                    ModalButton(Left + NameWidth, Top, KeyWidth - 2, 24, EditorControls.ShortcutKey, R, KeyLabel, KeyWaiting, true);
                    ModalButton(Left + NameWidth + KeyWidth, Top, Span - NameWidth - KeyWidth, 24, EditorControls.ShortcutPad, R, PadLabel, PadWaiting, true);
                }
                else
                {
                    EditorControlNote FixedControl = ShortcutPanel.ListShownControls[R - ShortcutCount];
                    ModalButton(Left, Top, NameWidth - 2, 24, EditorControls.None, 0, FixedControl.Name + " - " + FixedControl.Context, false, false);
                    ModalButton(Left + NameWidth, Top, KeyWidth - 2, 24, EditorControls.None, 0, FixedControl.KeyboardText, false, false);
                    ModalButton(Left + NameWidth + KeyWidth, Top, Span - NameWidth - KeyWidth, 24, EditorControls.None, 0, FixedControl.PadText, false, false);
                }
                Top += 25;
            }
            ModalButton(Left, ModalBox.Bottom - 30, 60, 24, EditorControls.ShortcutScroll, -1, "Up", false, ShortcutPanel.FirstRow > 0);
            ModalButton(Left + 64, ModalBox.Bottom - 30, 60, 24, EditorControls.ShortcutScroll, 1, "Down", false, ShortcutPanel.FirstRow + Rows < RowCount);
        }

        internal int GetShortcutRows()
        {
            return Math.Max(1, (Math.Min(Height - 60, Height - 20) - 110) / 25);
        }

        // The centre in pane pixels of the enabled button nearest the pointer in the direction, weighing the sideways offset twice, or
        // the nearest button when the pointer is on none. Only the modal buttons count while there are any.
        internal Point GetFocusNeighbour(Point Pointer, Point Direction)
        {
            Point Units = ToUnits(Pointer);
            List<EditorButton> ListClickable = GetClickableButtons();
            bool OnButton = false;
            foreach (EditorButton ClickableButton in ListClickable)
            {
                if (ClickableButton.Enabled && ClickableButton.Bounds.Contains(Units))
                {
                    OnButton = true;
                }
            }
            EditorButton Best = null;
            float BestScore = float.MaxValue;
            foreach (EditorButton ClickableButton in ListClickable)
            {
                if (!ClickableButton.Enabled || ClickableButton.Control == EditorControls.None || ClickableButton.Bounds.Contains(Units))
                {
                    continue;
                }
                Point Center = ClickableButton.Bounds.Center;
                float DeltaX = Center.X - Units.X;
                float DeltaY = Center.Y - Units.Y;
                float Score = MathF.Sqrt(DeltaX * DeltaX + DeltaY * DeltaY);
                if (OnButton)
                {
                    float Along = DeltaX * Direction.X + DeltaY * Direction.Y;
                    float Across = MathF.Abs(DeltaX * Direction.Y - DeltaY * Direction.X);
                    if (Along <= 0f)
                    {
                        continue;
                    }
                    Score = Along + Across * 2f;
                }
                if (Score < BestScore)
                {
                    BestScore = Score;
                    Best = ClickableButton;
                }
            }
            if (Best == null)
            {
                return Pointer;
            }
            return ToPixels(new Rectangle(Best.Bounds.Center, new Point(1, 1))).Location;
        }

        // The buttons that take clicks, in layout units: only the modal ones while there are any.
        internal List<EditorButton> GetClickableButtons()
        {
            List<EditorButton> ListClickable = new List<EditorButton>();
            if (ListModalButtons.Count > 0)
            {
                ListClickable.AddRange(ListModalButtons);
                return ListClickable;
            }
            ListClickable.AddRange(ListHistoryButtons);
            ListClickable.AddRange(ListPerformanceButtons);
            ListClickable.AddRange(ListButtons);
            return ListClickable;
        }

        // The dimmed screen, the box with its title and text, and its buttons.
        void DrawModal(CustomSpriteBatch Batch, Point Pointer)
        {
            if (ModalBox.IsEmpty)
            {
                return;
            }
            Fill(Batch, new Rectangle(0, 0, Width, Height), new Color(0, 0, 0, 150));
            Fill(Batch, ModalBox, new Color(26, 34, 39));
            DrawFrame(Batch, ModalBox, new Color(114, 215, 180));
            Label(Batch, ModalTitle, ModalBox.X + 10, ModalBox.Y + 6, ModalBox.Width - 20, new Color(114, 215, 180));
            for (int L = 0; L < ListModalLines.Count; L++)
            {
                Label(Batch, ListModalLines[L], ModalBox.X + 10, ModalBox.Bottom - 28 - (ListModalLines.Count - 1 - L) * 20, ModalBox.Width - 20, Color.Silver);
            }
            if (Keyboard.IsOpen())
            {
                Label(Batch, Keyboard.Description, ModalBox.X + 10, ModalBox.Y + 30, ModalBox.Width - 20, Color.Silver);
            }
            foreach (EditorButton ShownButton in ListModalButtons)
            {
                Color Ink = Color.White;
                if (!ShownButton.Enabled && ShownButton.Control != EditorControls.None)
                {
                    Ink = new Color(146, 158, 163);
                }
                Fill(Batch, ShownButton.Bounds, GetButtonBackground(ShownButton, Pointer));
                if (ShownButton.Active)
                {
                    DrawActiveStripe(Batch, ShownButton.Bounds);
                }
                Label(Batch, ShownButton.Label, ShownButton.Bounds.X + 4, ShownButton.Bounds.Y + 3, ShownButton.Bounds.Width - 8, Ink);
            }
        }

        void LayoutMain(int Width, int Height, Pages Page, IList<string> ListRows, int SelectedIndex, string Search, bool Typing, int Floor, bool Grid, float Radius, string Details, string Location, string Hint, TerrainStroke Brush, WaterBrush Water, bool EditBlock, SceneLots Lots, CharacterPalette People, IList<PlayerCharacter> Assigned, WeatherEditor Weather, bool Lighting, int MapSize, long Funds, DungeonSeedEditor Entrance, bool TransformEntrance, SceneGroup Group, IList<PlacedPiece> ListScene, SceneVisibility Visibility, bool AllFloors, TreeBrush Trees, RoadBrush Roads)
        {
            this.Width = Width;
            this.Height = Height;
            this.Details = Details;
            Docked = false;
            ShowingSceneTools = false;
            ShowingPickThrough = Page == Pages.Scene && PickThroughOpen;
            WorldMapBounds = Rectangle.Empty;
            this.Location = Location;
            this.Hint = Hint;
            FooterHeight = 28;
            if (Controls.Length > 0)
            {
                FooterHeight = 48;
            }
            ShownFloor = null;
            ShownDrawing = null;
            SurfacePlan = false;
            Sidebar = Math.Clamp(Width / 4, 128, 274);
            Inspector = Math.Clamp(Width / 5, 110, 230);
            if (Page == Pages.World || Page == Pages.Environment || Page == Pages.Trees || Page == Pages.Logic || Page == Pages.RemoteControl || (Page == Pages.Terrain && RoadBrush.Uses(Brush)))
            {
                Inspector = Math.Min(230, Width / 3);
            }
            else if (Width < 700 && Page != Pages.Characters)
            {
                Inspector = 0;
            }
            if (Entrance != null || (Page == Pages.Scene && Group.DicSelected.Count > 1 && Group.Copies == null && Lots.Mode == SceneLots.Modes.Off && Inspector == 0))
            {
                Inspector = Math.Min(250, Width / 3);
            }
            InspectorContent = null;
            if (Page == Pages.Characters && People.Selected != null && People.Inspector.Page != ResidentInspector.Pages.Roster)
            {
                Inspector = Math.Min(415, Width / 2);
            }
            AssignmentHeading = Rectangle.Empty;
            ListButtons.Clear();
            FocusBounds = Rectangle.Empty;
            ShowingAssetRows = false;
            ShowingLogicCanvas = false;
            ListLogicLinks.Clear();
            TreeGraphBox = Rectangle.Empty;
            SeaSwatch = Rectangle.Empty;
            ListTreeGraphLinks.Clear();
            ListHistoryButtons.Clear();
            ListPerformanceButtons.Clear();
            PerformanceBox = Rectangle.Empty;
            ListTextLines.Clear();
            bool DialogOpen = Page == Pages.Scene && HasSceneDialog();
            if (DialogOpen)
            {
                Inspector = 0;
            }
            ApplyPanelLayout();
            View = new Rectangle(Sidebar, 40, Math.Max(1, Width - Sidebar - Inspector), Math.Max(1, Height - 40 - FooterHeight));
            LayoutTopBar(Page);
            if (Group.PendingName != null)
            {
                LayoutGroupName(Group.PendingName);
                return;
            }

            int Footer = Height - FooterHeight - 30;
            bool GroupTools = (Page == Pages.Scene && Lots.Mode == SceneLots.Modes.Off) || (Page == Pages.Assets && Group.Copies != null);
            LayoutPanelToggles();
            if (!SidebarFolded)
            {
                LayoutSidebar(Page, ListRows, SelectedIndex, Search, Typing, Grid, Lots, Group, ListScene, Visibility, Trees, Footer, GroupTools);
            }
            // The trail of the nested Scene tool the left panel shows, so the way back is plain.
            if (ShowingPickThrough)
            {
                Title += " > Pick through";
            }
            else if (ShowingSceneTools)
            {
                Title += " > Scene tools";
            }
            else if (Page == Pages.Scene && Lots.Mode != SceneLots.Modes.Off)
            {
                Title += " > Lot";
            }
            if (Page == Pages.Scene && !DialogOpen && Lots.Mode == SceneLots.Modes.Off)
            {
                LayoutViewToolbar(Grid, Group, GroupTools);
            }
            if (Page == Pages.Logic && LogicTab.View == LogicPage.Views.Graph)
            {
                LayoutLogicCanvas();
            }
            if (Page == Pages.Trees && Trees.Tool == TreeBrush.Tools.Generate && Trees.Generator.IsReady())
            {
                LayoutTreeGraph(Trees.Generator);
            }
            if (InspectorFolded)
            {
                return;
            }

            switch (Page)
            {
                case Pages.World:
                    LayoutWorldInspector(Details, MapSize);
                    return;

                case Pages.RemoteControl:
                    LayoutRemoteControlInspector();
                    return;

                case Pages.Environment:
                    LayoutEnvironmentInspector(Weather, Lighting, Footer);
                    return;

                case Pages.Logic:
                    LayoutLogicInspector(Footer);
                    return;

                case Pages.Characters:
                    LayoutCharacterInspector(People, Assigned, Funds);
                    return;
            }

            LayoutPageInspector(Page, Floor, Grid, Radius, Details, Brush, Water, EditBlock, Lots, Entrance, TransformEntrance, Group, AllFloors, Trees, Roads, Footer, GroupTools);
        }

        // The search field, the Scene toolbar and tools, the rows and their scroll buttons down the left panel.
        void LayoutSidebar(Pages Page, IList<string> ListRows, int SelectedIndex, string Search, bool Typing, bool Grid, SceneLots Lots, SceneGroup Group, IList<PlacedPiece> ListScene, SceneVisibility Visibility, TreeBrush Trees, int Footer, bool GroupTools)
        {
            LayoutSearch(Page, Search, Typing, Lots);
            int ListTop = 108;
            // The rows end above the Up and Down buttons, and above Bake Lighting on the Environment page.
            int ListBottom = Footer - 4;
            if (Page == Pages.Environment)
            {
                ListBottom = Footer - 34;
            }
            VisibleRows = Math.Max(1, (ListBottom - ListTop) / 25);
            if (Page == Pages.Assets)
            {
                ListTop = LayoutAssetFilters(ListTop, ListRows, SelectedIndex);
            }
            ListTop = LayoutFolderPath(ListTop);
            VisibleRows = Math.Max(1, (ListBottom - ListTop) / 25);
            if (Page == Pages.Scene)
            {
                int ToolStep = Math.Clamp((Footer - ListTop - 52) / 4, 18, 25);
                LayoutSceneToolbar(ListTop, ToolStep, Grid, Group, GroupTools);
                ListTop += ToolStep * 4 + 3;
                VisibleRows = Math.Max(0, (Footer - ListTop - 4) / 25);
                ShowingSceneTools = SceneToolsOpen;
                if (ShowingPickThrough)
                {
                    LayoutPickThrough(ListTop);
                }
                else if (ShowingSceneTools)
                {
                    LayoutSceneTools(ListTop, Group, Lots, Visibility);
                }
            }
            else if (Page == Pages.Assets)
            {
                VisibleRows = GetAssetVisibleRows(ListTop, Footer, GroupTools);
            }
            else if (GroupTools)
            {
                VisibleRows = Math.Max(1, VisibleRows - 1);
            }
            First = Math.Clamp(First, 0, Math.Max(0, FolderLines + ListRows.Count - VisibleRows));
            if (Page == Pages.Assets)
            {
                LayoutAssetRows(ListRows, SelectedIndex, ListTop);
            }
            else if (!ShowingSceneTools && !ShowingPickThrough)
            {
                LayoutRows(Page, ListRows, SelectedIndex, ListTop, Group, ListScene, Visibility, Trees);
            }
            Button(8, Footer, 42, 23, EditorControls.Scroll, -1, "Up", false);
            Button(52, Footer, 52, 23, EditorControls.Scroll, 1, "Down", false);
            if (Page == Pages.Assets && GroupTools)
            {
                int HalfWidth = (Sidebar - 16) / 2;
                Button(8, Footer - 28, HalfWidth, 24, EditorControls.RotateCopy, 0, "Rotate", false);
                Button(10 + HalfWidth, Footer - 28, HalfWidth, 24, EditorControls.Snap, 0, "Snap", Grid);
            }
        }

        // The right panel of the pages that edit pieces, brushes, lots, groups and dungeon entrances.
        void LayoutPageInspector(Pages Page, int Floor, bool Grid, float Radius, string Details, TerrainStroke Brush, WaterBrush Water, bool EditBlock, SceneLots Lots, DungeonSeedEditor Entrance, bool TransformEntrance, SceneGroup Group, bool AllFloors, TreeBrush Trees, RoadBrush Roads, int Footer, bool GroupTools)
        {
            if (Page == Pages.Scene && Lots.Mode != SceneLots.Modes.Off)
            {
                LayoutLotInspector(Lots);
                return;
            }
            if (Entrance != null && !TransformEntrance)
            {
                LayoutEntrance(Entrance, Footer);
                return;
            }
            if (Entrance != null)
            {
                LayoutEntranceTabs(TransformEntrance);
            }
            if (GroupTools && Group.Copies != null)
            {
                return;
            }
            if (Page == Pages.Scene && Group.DicSelected.Count > 1 && Lots.Mode == SceneLots.Modes.Off)
            {
                LayoutGroupInspector(Group);
                if (Group.Arranging)
                {
                    return;
                }
            }
            if (Inspector == 0)
            {
                return;
            }

            int Left = Width - Inspector + 10;
            int Half = (Inspector - 22) / 2;
            if (Page == Pages.Trees)
            {
                LayoutTreeInspector(Trees, Left, Half);
                return;
            }
            if (Page == Pages.Terrain && RoadBrush.Uses(Brush))
            {
                LayoutRoadInspector(Roads, Left, Half);
                return;
            }
            if (Page == Pages.Terrain && WaterBrush.Uses(Brush))
            {
                LayoutWaterInspector(Brush, Water, Radius, Left, Half);
                return;
            }

            LayoutPieceInspector(Page, Details, Floor, Grid, Radius, EditBlock, AllFloors, Left, Half);
            if (Page == Pages.Assets)
            {
                LayoutAssetSharing(Left, Half);
            }
            if (Page == Pages.Terrain && TerrainPage.UsesBrushSettings(Brush))
            {
                LayoutTerrainBrush(Brush, Radius, Left, Half);
            }
        }

        // Packaging and renaming the selected saved group, the package list and its import, then the dependencies of the selected group
        // or package, missing files first.
        void LayoutAssetSharing(int Left, int Half)
        {
            int Span = Inspector - 20;
            int Top = 350;
            bool IsGroup = AssetSharing.IsGroupRow(SharingRow);
            Button(Left, Top, Half, 26, EditorControls.AssetPackage, 0, "Package", false, IsGroup);
            Button(Left + Half + 2, Top, Half, 26, EditorControls.AssetRenameGroup, 0, "Rename", false, IsGroup);
            Top += 29;
            Button(Left, Top, Half, 26, EditorControls.AssetPackages, 0, "Packages", Sharing.ShowingPackages);
            Button(Left + Half + 2, Top, Half, 26, EditorControls.AssetImport, 0, "Import", false, AssetSharing.IsPackageRow(SharingRow));
            Top += 32;
            ListTextLines.AddRange(Sharing.ListReportLines);
            TextOrigin = new Point(Left, Top);
            TextWidth = Span;
        }

        // Falloff, strength, masks, level and Paint mix parts of the held terrain brushes, then the readout under the cursor.
        void LayoutTerrainBrush(TerrainStroke Brush, float Radius, int Left, int Half)
        {
            int Span = Inspector - 20;
            Location = "Radius " + Radius.ToString("0") + "   " + TerrainBrush.GetStrengthLabel();
            Button(Left, 255, Span, 26, EditorControls.TerrainFalloff, 0, TerrainBrush.GetFalloffLabel(), false);
            Button(Left, 284, Half, 26, EditorControls.TerrainStrength, -1, "Weaker", false);
            Button(Left + Half + 2, 284, Half, 26, EditorControls.TerrainStrength, 1, "Stronger", false);
            Button(Left, 313, Span, 26, EditorControls.TerrainLotMask, 0, TerrainBrush.GetLotMaskLabel(), TerrainBrush.LotMask != TerrainBrushSettings.LotMasks.Off);
            Button(Left, 342, Span, 26, EditorControls.TerrainDoorways, 0, "Keep doorways", TerrainBrush.KeepDoorways);
            Button(Left, 371, Span, 26, EditorControls.TerrainHeightMask, 0, TerrainBrush.GetHeightMaskLabel(), TerrainBrush.HeightMask != TerrainBrushSettings.HeightMasks.Off);
            Button(Left, 400, Half, 26, EditorControls.TerrainLevel, 0, "Sample level", TerrainBrush.Sampling);
            Button(Left + Half + 2, 400, Half, 26, EditorControls.TerrainLevel, 1, "Clear level", false, TerrainBrush.HasSampledLevel);
            int Top = 435;
            if (Brush == TerrainStroke.Mix)
            {
                for (int M = 0; M < TerrainBrushSettings.MaterialCount; M++)
                {
                    Button(Left, Top, Half, 26, EditorControls.TerrainMix, M * 2, TerrainBrushSettings.GetMaterialName(M) + " -", false);
                    Button(Left + Half + 2, Top, Half, 26, EditorControls.TerrainMix, M * 2 + 1, TerrainBrush.GetMixLabel(M) + " +", false);
                    Top += 29;
                }
                Top += 6;
            }
            else if (Brush == TerrainStroke.Paint)
            {
                Top = LayoutGroundBrush(TerrainBrush.Ground, Left, Top, Span, Half);
            }
            ListTextLines.AddRange(ListTerrainReadout);
            TextOrigin = new Point(Left, Top);
            TextWidth = Span;
        }

        // What the ground brush paints: grass, earth, a layer of the world or nothing, then its settings. Returns the top of what follows.
        int LayoutGroundBrush(GroundBrushSettings Ground, int Left, int Top, int Span, int Half)
        {
            List<GroundLayer> ListLayer = WorldStream.Slot.Grounds.ListLayer;
            Button(Left, Top, Half, 26, EditorControls.PaintGround, GroundBrushSettings.GrassButton, "Grass", Ground.Paint == GroundBrushSettings.Paints.Grass);
            Button(Left + Half + 2, Top, Half, 26, EditorControls.PaintGround, GroundBrushSettings.EarthButton, "Earth", Ground.Paint == GroundBrushSettings.Paints.Earth);
            Top += 29;
            for (int L = 0; L <= ListLayer.Count; L++)
            {
                int ColumnLeft = Left;
                if (L % 2 == 1)
                {
                    ColumnLeft += Half + 2;
                }

                if (L == ListLayer.Count)
                {
                    Button(ColumnLeft, Top + L / 2 * 29, Half, 26, EditorControls.PaintGround, GroundBrushSettings.EraseButton, "Erase", Ground.Paint == GroundBrushSettings.Paints.Erase);
                }
                else
                {
                    bool IsPainted = Ground.Paint == GroundBrushSettings.Paints.Layer && Ground.GetLayer() == L;
                    Button(ColumnLeft, Top + L / 2 * 29, Half, 26, EditorControls.PaintGround, L, ListLayer[L].Name, IsPainted);
                }
            }

            Top += (ListLayer.Count / 2 + 1) * 29 + 4;
            foreach (GroundBrushSettings.Settings Setting in Enum.GetValues<GroundBrushSettings.Settings>())
            {
                if (Ground.UsesSetting(Setting))
                {
                    int Value = Convert.ToInt32(Setting) * 2;
                    Button(Left, Top, 24, 24, EditorControls.PaintSetting, Value, "<", false);
                    Button(Left + 26, Top, Span - 52, 24, EditorControls.None, 0, Ground.GetSettingLabel(Setting), false, false);
                    Button(Left + Span - 24, Top, 24, 24, EditorControls.PaintSetting, Value + 1, ">", false);
                    Top += 27;
                }
            }

            return Top + 6;
        }

        // The Scene dialogs that replace the whole editor layout. Returns false when none is open.
        // The side panels' sizes for the input device in use: a width the user dragged, or a fold to a thin strip with its open button.
        void ApplyPanelLayout()
        {
            EditorPanelLayout Panels = GetPanelLayout();
            SidebarFolded = Panels.SidebarFolded;
            InspectorFolded = Panels.InspectorFolded && Inspector > 0;
            if (Panels.SidebarWidth > 0)
            {
                Sidebar = Math.Clamp(Panels.SidebarWidth, MinimumPanel, Math.Max(MinimumPanel, Width / 2));
            }
            if (Panels.InspectorWidth > 0 && Inspector > 0)
            {
                Inspector = Math.Clamp(Panels.InspectorWidth, MinimumPanel, Math.Max(MinimumPanel, Width / 2));
            }
            if (SidebarFolded)
            {
                Sidebar = FoldedPanel;
            }
            if (InspectorFolded)
            {
                Inspector = FoldedPanel;
            }
        }

        EditorPanelLayout GetPanelLayout()
        {
            if (PadLayout)
            {
                return PadPanels;
            }
            return MousePanels;
        }

        // A small button at the top corner of each side panel that folds it to a strip, or opens it again.
        void LayoutPanelToggles()
        {
            if (SidebarFolded)
            {
                Button(2, 44, FoldedPanel - 4, 28, EditorControls.TogglePanel, 0, ">", false);
            }
            else
            {
                Button(Sidebar - 26, 44, 22, 22, EditorControls.TogglePanel, 0, "<", false);
            }
            if (InspectorFolded)
            {
                Button(Width - FoldedPanel + 2, 44, FoldedPanel - 4, 28, EditorControls.TogglePanel, 1, "<", false);
            }
            else if (Inspector > 0)
            {
                Button(Width - 26, 44, 22, 22, EditorControls.TogglePanel, 1, ">", false);
            }
        }

        // Value 0 folds or opens the left panel, 1 the right panel.
        internal void TogglePanel(int Side)
        {
            EditorPanelLayout Panels = GetPanelLayout();
            if (Side == 0)
            {
                Panels.SidebarFolded = !Panels.SidebarFolded;
            }
            else
            {
                Panels.InspectorFolded = !Panels.InspectorFolded;
            }
        }

        // The panel edge under a point of the pane, in pixels, which a drag resizes.
        internal EditorPanelLayout.Edges GetPanelEdge(Point Pointer)
        {
            Point Units = ToUnits(Pointer);
            if (Units.Y < 72 || Units.Y > Height - FooterHeight)
            {
                return EditorPanelLayout.Edges.None;
            }
            if (!SidebarFolded && Math.Abs(Units.X - Sidebar) <= 3)
            {
                return EditorPanelLayout.Edges.Sidebar;
            }
            if (!Docked && !InspectorFolded && Inspector > 0 && Math.Abs(Units.X - (Width - Inspector)) <= 3)
            {
                return EditorPanelLayout.Edges.Inspector;
            }
            return EditorPanelLayout.Edges.None;
        }

        internal void DragPanelEdge(EditorPanelLayout.Edges Edge, Point Pointer)
        {
            Point Units = ToUnits(Pointer);
            EditorPanelLayout Panels = GetPanelLayout();
            if (Edge == EditorPanelLayout.Edges.Sidebar)
            {
                Panels.SidebarWidth = Math.Clamp(Units.X, MinimumPanel, Math.Max(MinimumPanel, Width / 2));
            }
            else if (Edge == EditorPanelLayout.Edges.Inspector)
            {
                Panels.InspectorWidth = Math.Clamp(Width - Units.X, MinimumPanel, Math.Max(MinimumPanel, Width / 2));
            }
        }

        // Select, transform, snap, fit and play from here, over the view's top left corner on every Scene layout.
        void LayoutViewToolbar(bool Grid, SceneGroup Group, bool GroupTools)
        {
            bool CanEdit = GroupTools && Group.DicSelected.Count > 0 && Group.Copies == null;
            int X = View.X + 6;
            int Y = View.Y + 6;
            Button(X, Y, 84, 24, EditorControls.BoxSelect, 0, "Box select", BoxSelectOpen);
            X += 86;
            if (Group.Copies != null)
            {
                Button(X, Y, 84, 24, EditorControls.RotateCopy, 0, "Rotate", false);
            }
            else
            {
                Button(X, Y, 84, 24, EditorControls.NumericTransform, 0, "Transform", false, CanEdit);
            }
            X += 86;
            Button(X, Y, 56, 24, EditorControls.Snap, 0, "Snap", Grid);
            X += 58;
            Button(X, Y, 44, 24, EditorControls.FrameScene, 0, "Fit", false, CanEdit);
            X += 46;
            Button(X, Y, 80, 24, EditorControls.PlayHere, 0, "Play here", false);
            X += 82;
            Button(X, Y, 72, 24, EditorControls.Measure, 0, "Measure", Measure.Shown);
            X += 74;
            Button(X, Y, 76, 24, EditorControls.SelectionOpen, 0, "Selection", SelectionSets.Open);
        }

        // The open dialog laid out in the dock: its own frame starts right of the hierarchy and below the top bar, its top bar becomes the
        // dock's bar of actions, and its title shows the trail back to Scene. A dialog that takes the input over dims the panels around it.
        void LayoutDock(int Floor, SceneGroup Group)
        {
            int MainButtonCount = ListButtons.Count;
            if (IsModalDialog())
            {
                for (int B = 0; B < MainButtonCount; B++)
                {
                    EditorButton MainButton = ListButtons[B];
                    ListButtons[B] = new EditorButton(MainButton.Bounds, MainButton.Control, MainButton.Value, MainButton.Label, MainButton.Active, false);
                }
            }
            int FullWidth = Width;
            int FullHeight = Height;
            int HierarchyWidth = Sidebar;
            HierarchyTitle = Title;
            Docked = true;
            DockOrigin = new Point(HierarchyWidth, 40);
            Width = FullWidth - HierarchyWidth;
            Height = FullHeight - 40;
            Sidebar = Math.Clamp(Width / 4, 128, 274);
            Inspector = 0;
            ListTextLines.Clear();
            FocusBounds = Rectangle.Empty;
            LayoutSceneDialog(Floor, Group);
            for (int B = MainButtonCount; B < ListButtons.Count; B++)
            {
                EditorButton DialogButton = ListButtons[B];
                Rectangle Bounds = DialogButton.Bounds;
                Bounds.Offset(DockOrigin);
                ListButtons[B] = new EditorButton(Bounds, DialogButton.Control, DialogButton.Value, DialogButton.Label, DialogButton.Active, DialogButton.Enabled);
            }
            View.Offset(DockOrigin);
            TextOrigin += DockOrigin;
            if (!FocusBounds.IsEmpty)
            {
                FocusBounds.Offset(DockOrigin);
            }
            Title = "Scene > " + GetDialogTrail();
            DockSidebar = Sidebar;
            Sidebar = HierarchyWidth;
            Width = FullWidth;
            Height = FullHeight;
        }

        // The open dialog's name, and the page inside it where it has one.
        string GetDialogTrail()
        {
            if (Interior != null && Interior.IsOpen())
            {
                if (Interior.ShowsPeople)
                {
                    return Title + " > People";
                }
                return Title + " > Rooms";
            }
            if (Validation != null && Validation.IsOpen())
            {
                if (Validation.ShowsTests)
                {
                    return Title + " > Playtests";
                }
                return Title + " > Issues";
            }
            return Title;
        }

        bool HasSceneDialog()
        {
            if ((ScenePlay != null && ScenePlay.Choosing) || (Interior != null && Interior.IsOpen()) || (Validation != null && Validation.IsOpen()) || (Emitter != null && Emitter.IsOpen()) || SelectionSets.Open || Material.IsOpen())
            {
                return true;
            }
            return IsModalDialog();
        }

        // The dialogs whose input the editor reads apart from the other panels.
        bool IsModalDialog()
        {
            if ((ScenePlay != null && ScenePlay.Choosing) || TransformInspector != null || PointTool != null || Replacement != null || Links != null || CopyTest != null)
            {
                return true;
            }
            return Timeline != null || (Steps != null && Steps.Test != null);
        }

        bool LayoutSceneDialog(int Floor, SceneGroup Group)
        {
            if (ScenePlay != null && ScenePlay.Choosing)
            {
                LayoutScenePlay(Floor);
                return true;
            }
            if (Interior != null && Interior.IsOpen())
            {
                LayoutInteriorCheck();
                return true;
            }
            if (Validation != null && Validation.IsOpen())
            {
                LayoutValidation(Floor);
                return true;
            }
            if (Emitter != null && Emitter.IsOpen())
            {
                LayoutEmitter();
                return true;
            }
            if (SelectionSets.Open)
            {
                LayoutSelection(Group);
                return true;
            }
            if (Material.IsOpen())
            {
                LayoutMaterial();
                return true;
            }
            if (TransformInspector != null)
            {
                LayoutNumericTransform();
                return true;
            }
            if (PointTool != null)
            {
                LayoutPointTool();
                return true;
            }
            if (Replacement != null)
            {
                LayoutReplacement();
                return true;
            }
            if (Links != null)
            {
                LayoutLinks();
                return true;
            }
            if (CopyTest != null)
            {
                LayoutCopy(Floor);
                return true;
            }
            if (Timeline != null)
            {
                LayoutTimeline();
                return true;
            }
            if (Steps != null && Steps.Test != null)
            {
                Inspector = Math.Clamp(Width / 3, 148, 252);
                View = new Rectangle(Sidebar, 40, Math.Max(1, Width - Sidebar - Inspector), Math.Max(1, Height - 68));
                LayoutSteps(Floor);
                return true;
            }

            return false;
        }

        void LayoutScenePlay(int Floor)
        {
            Title = "Play from here";
            Details = ScenePlay.ListChoices[ScenePlay.Selected].Label;
            Location = "Floor " + Floor;
            Hint = ScenePlay.Message;
            int Rows = Math.Max(1, (Height - 155) / 25);
            ScenePlay.First = Math.Clamp(ScenePlay.First, 0, Math.Max(0, ScenePlay.ListChoices.Count - Rows));
            for (int C = ScenePlay.First; C < Math.Min(ScenePlay.First + Rows, ScenePlay.ListChoices.Count); C++)
            {
                Button(8, 76 + (C - ScenePlay.First) * 25, Sidebar - 16, 24, EditorControls.PlayCharacter, C, ScenePlay.ListChoices[C].Label, C == ScenePlay.Selected);
            }
            DialogCancel(EditorControls.CancelPlayHere, 0, "Cancel");
            Button(8, Height - 58, 48, 24, EditorControls.PlayScroll, -1, "Up", false);
            Button(60, Height - 58, 52, 24, EditorControls.PlayScroll, 1, "Down", false);
        }

        // The rooms of the surveyed building by floor, the way to the selected one, and the entrance tools.
        void LayoutInteriorCheck()
        {
            Title = "Interior check";
            Inspector = 0;
            View = new Rectangle(Sidebar, 40, Math.Max(1, Width - Sidebar), Math.Max(1, Height - 68));
            Details = Interior.GetSummary();
            Location = Interior.GetEntranceLabel();
            Hint = Interior.GetRouteText();
            if (Interior.ShowsPeople)
            {
                Details = Interior.GetPeopleSummary();
                Hint = Interior.GetPeopleHint();
            }
            int TopBarX = DialogCancel(EditorControls.InteriorBack, 0, "Back to Scene");
            string ChoiceLabel = Interior.GetEntranceChoiceLabel();
            int ChoiceWidth = GetButtonWidth(ChoiceLabel);
            Button(TopBarX, 6, ChoiceWidth, 26, EditorControls.InteriorEntrance, 0, ChoiceLabel, Interior.EntranceChoice >= 0, Interior.ListOutsideDoors.Count > 0);
            Button(TopBarX + ChoiceWidth + 4, 6, GetButtonWidth("Use as entrance"), 26, EditorControls.InteriorSetEntrance, 0, "Use as entrance", false, Interior.CanSetEntrance());
            int Span = Sidebar - 16;
            int Half = Span / 2;
            Button(8, 76, Half - 1, 24, EditorControls.InteriorTab, 0, "Rooms", !Interior.ShowsPeople);
            Button(8 + Half, 76, Span - Half, 24, EditorControls.InteriorTab, 1, "People", Interior.ShowsPeople);
            if (Interior.ShowsPeople)
            {
                LayoutInteriorPeople(Span);
                return;
            }
            bool CanSetRole = Interior.CanSetRole();
            StepperRow(104, Span, EditorControls.InteriorRole, Interior.GetRoleLabel(), CanSetRole);
            int Rows = GetInteriorRows();
            Interior.Scroll(0, Rows);
            for (int R = Interior.FirstRow; R < Math.Min(Interior.FirstRow + Rows, Interior.ListShownRooms.Count); R++)
            {
                int Room = Interior.ListShownRooms[R];
                Button(8, 132 + (R - Interior.FirstRow) * 25, Span, 24, EditorControls.InteriorRoom, Room, Interior.GetRoomLabel(Room), Room == Interior.SelectedRoom);
            }
            Button(8, Height - 58, 48, 24, EditorControls.InteriorScroll, -1, "Up", false);
            Button(60, Height - 58, 52, 24, EditorControls.InteriorScroll, 1, "Down", false);
        }

        // The selected person's job and shift, then everyone who lives, works or stands in the building.
        void LayoutInteriorPeople(int Span)
        {
            bool CanEdit = Interior.CanEditSchedule();
            StepperRow(104, Span, EditorControls.InteriorJob, Interior.GetJobLabel(), CanEdit);
            StepperRow(129, Span, EditorControls.InteriorShiftStart, Interior.GetShiftLabel(false), CanEdit);
            StepperRow(154, Span, EditorControls.InteriorShiftEnd, Interior.GetShiftLabel(true), CanEdit);
            int Rows = GetInteriorPeopleRows();
            Interior.ScrollPeople(0, Rows);
            List<InteriorPerson> ListPeople = Interior.People.ListPeople;
            for (int P = Interior.FirstPersonRow; P < Math.Min(Interior.FirstPersonRow + Rows, ListPeople.Count); P++)
            {
                InteriorPerson Entry = ListPeople[P];
                Button(8, 186 + (P - Interior.FirstPersonRow) * 25, Span, 24, EditorControls.InteriorPerson, P, Interior.People.GetPersonLabel(Entry), Entry.Person.Id == Interior.SelectedPersonId);
            }
            Button(8, Height - 58, 48, 24, EditorControls.InteriorPeopleScroll, -1, "Up", false);
            Button(60, Height - 58, 52, 24, EditorControls.InteriorPeopleScroll, 1, "Down", false);
        }

        // A < button, a label and a > button. The buttons send -1 and 1.
        void StepperRow(int Top, int Span, EditorControls Control, string Label, bool Enabled)
        {
            StepperRowAt(8, Top, Span, Control, Label, Enabled);
        }

        void StepperRowAt(int Left, int Top, int Span, EditorControls Control, string Label, bool Enabled)
        {
            Button(Left, Top, 24, 24, Control, -1, "<", false, Enabled);
            Button(Left + 26, Top, Span - 52, 24, EditorControls.None, 0, Label, false, false);
            Button(Left + Span - 24, Top, 24, 24, Control, 1, ">", false, Enabled);
        }

        // The issues the map validation found, or the playtests and whether an edit made them stale, with Rescan and the button that
        // runs only the stale tests.
        void LayoutValidation(int Floor)
        {
            Title = "Map validation";
            Inspector = 0;
            View = new Rectangle(Sidebar, 40, Math.Max(1, Width - Sidebar), Math.Max(1, Height - 68));
            Details = Validation.GetSummary();
            int StaleCount = Validation.ListStaleTests.Count;
            Location = StaleCount + " stale playtests";
            Hint = Validation.GetIssueDetails();
            int TopBarX = DialogCancel(EditorControls.ValidationBack, 0, "Back to Scene");
            Button(TopBarX, 6, GetButtonWidth("Rescan"), 26, EditorControls.ValidationRescan, 0, "Rescan", false, !Validation.IsScanning());
            TopBarX += GetButtonWidth("Rescan") + 4;
            string RunLabel = "Run stale tests (" + StaleCount + ")";
            Button(TopBarX, 6, GetButtonWidth(RunLabel), 26, EditorControls.RunStaleTests, 0, RunLabel, false, StaleCount > 0 && !Playtests.RunningAll);
            int Span = Sidebar - 16;
            int Half = Span / 2;
            Button(8, 76, Half - 1, 24, EditorControls.ValidationTab, 0, "Issues (" + Validation.Filter.ListShownIssues.Count + "/" + Validation.ListIssues.Count + ")", !Validation.ShowsTests);
            Button(8 + Half, 76, Span - Half, 24, EditorControls.ValidationTab, 1, "Playtests", Validation.ShowsTests);
            int Rows = GetValidationRows();
            if (Validation.ShowsTests)
            {
                Hint = "A playtest is stale when a building it uses changed since it last ran. Undoing the edit makes it fresh again. Pick one to run it.";
                List<SavedNpcPlaytest> ListTests = WorldStream.Slot.Playtests;
                Validation.ScrollTests(0, Rows, ListTests.Count);
                for (int T = Validation.FirstTestRow; T < Math.Min(Validation.FirstTestRow + Rows, ListTests.Count); T++)
                {
                    Button(8, 104 + (T - Validation.FirstTestRow) * 25, Span, 24, EditorControls.ValidationTest, T, Staleness.GetTestLabel(ListTests[T], Playtests), Staleness.IsStale(ListTests[T]));
                }
                Button(8, Height - 58, 48, 24, EditorControls.ValidationTestScroll, -1, "Up", false);
                Button(60, Height - 58, 52, 24, EditorControls.ValidationTestScroll, 1, "Down", false);
                return;
            }
            MapIssueFilter Filter = Validation.Filter;
            StepperRow(104, Span, EditorControls.ValidationKind, Filter.GetKindLabel(Validation.ListIssues), true);
            Button(8, 129, Half - 1, 24, EditorControls.ValidationFloor, 0, "Floor " + Floor + " only", Filter.OnlyShownFloor);
            Button(8 + Half, 129, Span - Half, 24, EditorControls.ValidationSearch, 0, Filter.GetSearchLabel(), Filter.Typing);
            Rows = GetIssueRows();
            Validation.Scroll(0, Rows);
            List<MapIssue> ListIssues = Filter.ListShownIssues;
            for (int I = Validation.FirstRow; I < Math.Min(Validation.FirstRow + Rows, ListIssues.Count); I++)
            {
                Button(8, 154 + (I - Validation.FirstRow) * 25, Span, 24, EditorControls.ValidationIssue, I, ListIssues[I].Text, ListIssues[I] == Validation.SelectedIssue);
            }
            Button(8, Height - 58, 48, 24, EditorControls.ValidationScroll, -1, "Up", false);
            Button(60, Height - 58, 52, 24, EditorControls.ValidationScroll, 1, "Down", false);
        }

        // The selected piece's lamp colour, intensity, reach and schedule, then the sound it loops with its radius and volume.
        void LayoutEmitter()
        {
            Title = "Light and sound";
            Inspector = 0;
            View = new Rectangle(Sidebar, 40, Math.Max(1, Width - Sidebar), Math.Max(1, Height - 68));
            Details = Emitter.GetPieceName();
            Location = EmitterBakeLabel;
            Hint = "Light settings apply to pieces that give light. Each change can be undone. Rebake lit buildings from Environment > Bake Lighting.";
            DialogCancel(EditorControls.EmitterBack, 0, "Back to Scene");
            int Span = Sidebar - 16;
            bool IsLamp = Emitter.IsLamp();
            bool HasSound = Emitter.GetPiece().HasSound();
            StepperRow(76, Span, EditorControls.EmitterColor, Emitter.GetColorLabel(), IsLamp);
            StepperRow(101, Span, EditorControls.EmitterIntensity, Emitter.GetIntensityLabel(), IsLamp);
            StepperRow(126, Span, EditorControls.EmitterReach, Emitter.GetReachLabel(), IsLamp);
            bool NightOnly = Emitter.GetPiece().LightSchedule == FurnitureItem.LampSchedules.Night;
            Button(8, 151, Span, 24, EditorControls.EmitterSchedule, 0, Emitter.GetScheduleLabel(), NightOnly, IsLamp);
            StepperRow(186, Span, EditorControls.EmitterSound, Emitter.GetSoundLabel(), true);
            StepperRow(211, Span, EditorControls.EmitterRadius, Emitter.GetRadiusLabel(), HasSound);
            StepperRow(236, Span, EditorControls.EmitterVolume, Emitter.GetVolumeLabel(), HasSound);
        }

        // The paint of the selected pieces, then for one piece its catalog variants and the effect it plays with the button that opens
        // the effect in the animation editor.
        void LayoutMaterial()
        {
            Title = "Materials and effects";
            Inspector = 0;
            View = new Rectangle(Sidebar, 40, Math.Max(1, Width - Sidebar), Math.Max(1, Height - 68));
            Details = Material.GetSelectionName();
            Location = Material.ReloadMessage;
            Hint = "Paint multiplies the piece's colours. Variants are catalog entries that fit the same slot. Effects play in the scene; "
                + "attachments are marked in gold. Saving an effect in the animation editor reloads it here.";
            DialogCancel(EditorControls.MaterialBack, 0, "Back to Scene");
            int Span = Sidebar - 16;
            StepperRow(76, Span, EditorControls.MaterialPaint, Material.GetPaintLabel(), true);
            StepperRow(101, Span, EditorControls.MaterialVariant, Material.GetVariantLabel(), Material.HasVariants());
            StepperRow(136, Span, EditorControls.MaterialEffect, Material.GetEffectLabel(), Material.ListEffectNames.Count > 1);
            Button(8, 161, Span, 24, EditorControls.MaterialEditEffect, 0, "Open in animation editor", false, Material.HasEffects());
        }

        // The type and floor filter with what it applies to, the named sets with the actions on the chosen one, then the selection's
        // size and the distance between its last two picks.
        void LayoutSelection(SceneGroup Group)
        {
            Title = "Selection";
            Inspector = 0;
            View = new Rectangle(Sidebar, 40, Math.Max(1, Width - Sidebar), Math.Max(1, Height - 68));
            Details = Group.DicSelected.Count + " pieces selected";
            Location = "";
            Hint = "The filter limits the hierarchy and box selection. Click a set to select it, Shift-click to add it. Sets last until another save is loaded.";
            DialogCancel(EditorControls.SelectionBack, 0, "Back to Scene");
            int Span = Sidebar - 16;
            int Half = Span / 2;
            bool HasSelection = Group.DicSelected.Count > 0 && Group.Copies == null;
            bool HasChosenSet = SelectionSets.ChosenIndex >= 0 && SelectionSets.ChosenIndex < SelectionSets.ListSets.Count;
            StepperRow(76, Span, EditorControls.SelectionType, SelectionFilter.GetTypeLabel(), true);
            StepperRow(101, Span, EditorControls.SelectionFloor, SelectionFilter.GetFloorLabel(), true);
            Button(8, 126, Half - 1, 24, EditorControls.SelectionKeep, 0, "Keep matching", false, HasSelection && SelectionFilter.IsActive());
            Button(8 + Half, 126, Span - Half, 24, EditorControls.SelectionListed, 0, "Select listed", false, Group.Copies == null);
            Button(8, 151, Span, 24, EditorControls.SelectionClearFilter, 0, "Clear filter", false, SelectionFilter.IsActive());
            Button(8, 186, Span, 24, EditorControls.SelectionSave, 0, "Save selection as set", false, HasSelection);
            Button(8, 211, Half - 1, 24, EditorControls.SelectionSetAdd, 0, "Add to set", false, HasSelection && HasChosenSet);
            Button(8 + Half, 211, Span - Half, 24, EditorControls.SelectionSetRemove, 0, "Remove from set", false, HasSelection && HasChosenSet);
            Button(8, 236, Half - 1, 24, EditorControls.SelectionSetRename, 0, "Rename set", SelectionSets.IsRenaming(), HasChosenSet);
            Button(8 + Half, 236, Span - Half, 24, EditorControls.SelectionSetDelete, 0, "Delete set", false, HasChosenSet);

            int Top = 268;
            int TextHeight = 20 * Measure.ListLines.Count + 8;
            int Rows = Math.Max(1, (Height - FooterHeight - 72 - Top - TextHeight) / 25);
            if (SelectionSets.ListSets.Count > Rows)
            {
                Rows = Math.Max(1, Rows - 1);
            }
            SelectionSets.FirstRow = Math.Clamp(SelectionSets.FirstRow, 0, Math.Max(0, SelectionSets.ListSets.Count - Rows));
            for (int R = 0; R < Rows && SelectionSets.FirstRow + R < SelectionSets.ListSets.Count; R++)
            {
                int SetIndex = SelectionSets.FirstRow + R;
                Button(8, Top, Span, 24, EditorControls.SelectionSet, SetIndex, SelectionSets.GetRowLabel(SetIndex), SetIndex == SelectionSets.ChosenIndex);
                if (SetIndex == SelectionSets.RenamedIndex)
                {
                    FocusLastButton();
                }
                Top += 25;
            }
            if (SelectionSets.ListSets.Count == 0)
            {
                Button(8, Top, Span, 24, EditorControls.None, 0, "No sets yet", false, false);
                Top += 25;
            }
            if (SelectionSets.ListSets.Count > Rows)
            {
                int Last = Math.Min(SelectionSets.ListSets.Count, SelectionSets.FirstRow + Rows);
                StepperRow(Top, Span, EditorControls.SelectionSetScroll, "Sets " + (SelectionSets.FirstRow + 1) + "-" + Last + " of " + SelectionSets.ListSets.Count, true);
                Top += 25;
            }
            ListTextLines.AddRange(Measure.ListLines);
            TextOrigin = new Point(10, Top + 6);
            TextWidth = Span;
        }

        internal int GetValidationRows()
        {
            return Math.Max(1, (Height - 183) / 25);
        }

        // The issue rows under the kind, floor and search filters.
        internal int GetIssueRows()
        {
            return Math.Max(1, (Height - 233) / 25);
        }

        internal int GetInteriorRows()
        {
            return Math.Max(1, (Height - 211) / 25);
        }

        internal int GetInteriorPeopleRows()
        {
            return Math.Max(1, (Height - 265) / 25);
        }

        void LayoutPointTool()
        {
            Title = "Point-to-point snap";
            Inspector = 0;
            View = new Rectangle(Sidebar, 40, Math.Max(1, Width - Sidebar), Math.Max(1, Height - 68));
            Hint = PointTool.Message;
            int TopBarX = DialogActions(EditorControls.SnapCancel, 0, EditorControls.SnapApply, 0, "Apply", !PointTool.Choosing);
            Button(TopBarX, 6, 82, 26, EditorControls.SnapRestart, 0, "Restart", false);
            if (PointTool.Count == 2 && !PointTool.Orienting)
            {
                Button(8, 80, Sidebar - 16, 26, EditorControls.SnapHeading, 0, "Align direction", false);
            }
        }

        // The page tabs on the left and Play, Save, Redo, Undo and History on the right.
        // The bar's buttons from the right edge, each as wide as its name, then the page tabs in what is left. When the tabs' names do
        // not all fit, the tabs become < and > buttons around the current page's name.
        void LayoutTopBar(Pages Page)
        {
            int Right = Width - 6;
            EditorControls[] ArrayBarControls = new EditorControls[] { EditorControls.Play, EditorControls.Save, EditorControls.Redo, EditorControls.Undo, EditorControls.History,
                EditorControls.Performance, EditorControls.Shortcuts, EditorControls.TextSize };
            foreach (EditorControls Control in ArrayBarControls)
            {
                string ControlLabel = Control.ToString();
                if (Control == EditorControls.TextSize)
                {
                    ControlLabel = GetTextScaleLabel();
                }
                if (Control == EditorControls.Save && Unsaved)
                {
                    ControlLabel = "Save*";
                }
                if (Control == EditorControls.Performance)
                {
                    ControlLabel = "Perf";
                }
                if (Control == EditorControls.Shortcuts)
                {
                    ControlLabel = "Keys";
                }
                int W = Math.Max(40, GetLabelWidth(ControlLabel) + 14);
                if (Control == EditorControls.Save)
                {
                    W = Math.Max(40, GetLabelWidth("Save*") + 14);
                }
                Right -= W;
                bool ControlActive = Control == EditorControls.Play || (Control == EditorControls.History && HistoryOpen) || (Control == EditorControls.Performance && Performance.Open)
                    || (Control == EditorControls.Shortcuts && ShortcutPanel.Open);
                Button(Right, 6, W - 2, 28, Control, 0, ControlLabel, ControlActive);
            }

            int TabSpace = Right - 10;
            int TabsWidth = 0;
            foreach (string TabName in ArrayTabs)
            {
                TabsWidth += Math.Max(48, GetLabelWidth(TabName) + 14);
            }
            int PageIndex = Convert.ToInt32(Page);
            if (TabsWidth > TabSpace)
            {
                int PreviousIndex = (PageIndex + ArrayTabs.Length - 1) % ArrayTabs.Length;
                int NextIndex = (PageIndex + 1) % ArrayTabs.Length;
                int NameWidth = Math.Min(TabSpace - 56, GetLabelWidth(ArrayTabs[PageIndex]) + 24);
                Button(6, 6, 26, 28, EditorControls.Tab, PreviousIndex, "<", false);
                Button(34, 6, NameWidth, 28, EditorControls.None, 0, ArrayTabs[PageIndex], true);
                Button(36 + NameWidth, 6, 26, 28, EditorControls.Tab, NextIndex, ">", false);
            }
            else
            {
                int X = 6;
                foreach (Pages TabPage in Enum.GetValues<Pages>())
                {
                    int TabIndex = Convert.ToInt32(TabPage);
                    int Span = Math.Max(48, GetLabelWidth(ArrayTabs[TabIndex]) + 14);
                    Button(X, 6, Span - 2, 28, EditorControls.Tab, TabIndex, ArrayTabs[TabIndex], Page == TabPage);
                    X += Span;
                }
            }
            LayoutHistory();
            LayoutPerformance();
            Title = ArrayTabs[Convert.ToInt32(Page)];
            if (Page == Pages.Assets)
            {
                Title = "Asset library";
            }
        }

        void LayoutGroupName(string PendingName)
        {
            ListButtons.Clear();
            FocusBounds = Rectangle.Empty;
            ShowingAssetRows = false;
            ShowingLogicCanvas = false;
            ListLogicLinks.Clear();
            TreeGraphBox = Rectangle.Empty;
            SeaSwatch = Rectangle.Empty;
            ListTreeGraphLinks.Clear();
            ListHistoryButtons.Clear();
            ListPerformanceButtons.Clear();
            PerformanceBox = Rectangle.Empty;
            ListTextLines.Clear();
            Title = "Save group to Catalog";
            DialogActions(EditorControls.CancelGroup, 0, EditorControls.SaveGroup, 1, "Save group", true);
            Button(8, 75, Sidebar - 16, 26, EditorControls.None, 0, PendingName + "|", true);
            FocusLastButton();
        }

        // The search field above the rows, which box selection and pick-through replace in Scene.
        void LayoutSearch(Pages Page, string Search, bool Typing, SceneLots Lots)
        {
            string Filter = "Search...";
            if (Page == Pages.Scene)
            {
                Filter = "Search hierarchy...";
                if (SelectionFilter.IsActive())
                {
                    Filter = "Search " + SelectionFilter.GetTypeLabel() + ", " + SelectionFilter.GetFloorLabel() + "...";
                }
            }
            if (Typing || Search.Length > 0)
            {
                Filter = Search;
                if (Typing)
                {
                    Filter += "|";
                }
            }

            if (Page == Pages.Scene && BoxSelectOpen)
            {
                Button(8, 75, Sidebar - 16, 26, EditorControls.BoxSelectFilter, 0, SelectionFilter.GetTypeLabel() + "  >", true);
            }
            else if (ShowingPickThrough)
            {
                Button(8, 75, Sidebar - 16, 26, EditorControls.PickThrough, 0, "Done picking through", true);
            }
            else if (Page == Pages.Scene && Lots.Mode == SceneLots.Modes.Off)
            {
                int BackWidth = 42;
                int ForwardWidth = 60;
                string BackLabel = "Back";
                string ForwardLabel = "Forward";
                if (Sidebar < 215)
                {
                    BackWidth = 28;
                    ForwardWidth = 28;
                    BackLabel = "<";
                    ForwardLabel = ">";
                }
                int BackX = Sidebar - 8 - BackWidth - ForwardWidth;
                Button(8, 75, BackX - 10, 26, EditorControls.Search, 0, Filter, Typing);
                if (Typing)
                {
                    FocusLastButton();
                }
                Button(BackX, 75, BackWidth - 1, 26, EditorControls.SceneBack, 0, BackLabel, false, CanGoBack);
                Button(BackX + BackWidth, 75, ForwardWidth, 26, EditorControls.SceneForward, 0, ForwardLabel, false, CanGoForward);
            }
            else
            {
                Button(8, 75, Sidebar - 16, 26, EditorControls.Search, 0, Filter, Typing);
                if (Typing)
                {
                    FocusLastButton();
                }
            }
        }

        // The visible rows of the page list. Scene rows show the selection and locks, and playtest rows get their Edit and Runs buttons.
        void LayoutRows(Pages Page, IList<string> ListRows, int SelectedIndex, int ListTop, SceneGroup Group, IList<PlacedPiece> ListScene, SceneVisibility Visibility, TreeBrush Trees)
        {
            for (int R = 0; R < VisibleRows && R + First < FolderLines + ListRows.Count; R++)
            {
                int Top = ListTop + R * 25;
                if (R + First < FolderLines)
                {
                    LayoutFolderLine(R + First, Top, 24);
                    continue;
                }

                int Row = R + First - FolderLines;
                string Label = ListRows[Row];
                if (PageFolders != null)
                {
                    Label = PageFolders.GetShownLabel(Label);
                }
                bool Active = Row == SelectedIndex;
                bool Enabled = true;
                int RowWidth = Sidebar - 16;
                if (Page == Pages.Trees)
                {
                    Active = Trees.IsChosen(ListRows[Row]);
                }
                if (Page == Pages.Scene)
                {
                    PlacedPiece RowPiece = ListScene[Row];
                    if (RowPiece != null)
                    {
                        Active = Group.DicSelected.ContainsKey(RowPiece);
                        if (Group.Arranging && Group.DicSelected.Count > 1 && Group.Reference == RowPiece)
                        {
                            Label = "Ref   " + Label;
                        }
                        string LinkState;
                        if (DicLinkStateByPiece.TryGetValue(RowPiece, out LinkState))
                        {
                            Label += "   (" + LinkState + ")";
                        }
                        Enabled = Route.Mode != SceneRoute.Modes.Off || !Visibility.IsLocked(RowPiece);
                    }
                    if (PlaytestRows.ContainsKey(Row))
                    {
                        RowWidth -= 44;
                        if (Sidebar >= 200)
                        {
                            RowWidth -= 58;
                            Button(54 + RowWidth, Top, 56, 24, EditorControls.Timeline, Row, "Runs", false);
                        }
                        Button(10 + RowWidth, Top, 42, 24, EditorControls.EditPlaytest, Row, "Edit", false);
                    }
                }
                Button(8, Top, RowWidth, 24, EditorControls.Row, Row, Label, Active, Enabled);
            }
        }

        // The way back up from the open folder, fixed above the rows. Counts the lines of folder tiles that scroll with the rows, as the unit shop
        // scrolls its folders with its units. Returns the top of the rows.
        int LayoutFolderPath(int Top)
        {
            FolderLines = 0;
            if (PageFolders == null || !PageFolders.IsGrouping)
            {
                return Top;
            }

            int Span = Sidebar - 16;
            if (PageFolders.OpenPath.Length > 0)
            {
                Button(8, Top, Span, 22, EditorControls.TagFolderBack, 0, "< " + PageFolders.GetPathLabel(), true);
                Top += 24;
            }
            FolderColumns = Math.Max(2, Span / 110);
            FolderLines = (PageFolders.ListTile.Count + FolderColumns - 1) / FolderColumns;
            return Top;
        }

        // One line of folder tiles, each with how many entries it holds.
        void LayoutFolderLine(int Line, int Top, int Height)
        {
            int TileWidth = (Sidebar - 16) / FolderColumns;
            for (int C = 0; C < FolderColumns; C++)
            {
                int TileIndex = Line * FolderColumns + C;
                if (TileIndex >= PageFolders.ListTile.Count)
                {
                    return;
                }

                TagFolderTile ShownTile = PageFolders.ListTile[TileIndex];
                Button(8 + C * TileWidth, Top, TileWidth - 2, Height, EditorControls.TagFolder, TileIndex, ShownTile.Name + " (" + ShownTile.EntryCount + ")", false);
            }
        }

        // The link toggle and the filters above the asset rows. Returns the top of the rows.
        int LayoutAssetFilters(int Top, IList<string> ListRows, int SelectedIndex)
        {
            int Span = Sidebar - 16;
            int Half = Span / 2;
            Button(8, Top, Span, 24, EditorControls.CatalogLinkMode, 0, "Link houses and groups", LinkOnDrop);
            Top += 25;
            bool CategoryActive = Assets.Choosing == AssetPage.Choices.Category || Assets.Category.Length > 0;
            bool PackActive = Assets.Choosing == AssetPage.Choices.Pack || Assets.Pack.Length > 0;
            Button(8, Top, Half - 1, 24, EditorControls.AssetCategory, 0, Assets.GetCategoryLabel(), CategoryActive);
            Button(8 + Half, Top, Span - Half, 24, EditorControls.AssetPack, 0, Assets.GetPackLabel(), PackActive);
            Top += 25;
            Button(8, Top, Half - 1, 24, EditorControls.AssetShow, 0, Assets.GetShowLabel(), Assets.Show != AssetPage.Shows.All);
            Button(8 + Half, Top, Span - Half, 24, EditorControls.AssetUsable, 0, "Usable only", Assets.UsableOnly);
            Top += 25;
            bool CanFavorite = SelectedIndex >= 0 && Assets.Choosing == AssetPage.Choices.None;
            bool Favorite = CanFavorite && AssetPage.IsFavorite(ListRows[SelectedIndex]);
            Button(8, Top, Half - 1, 24, EditorControls.AssetFavorite, 0, "Favorite", Favorite, CanFavorite);
            Button(8 + Half, Top, Span - Half, 24, EditorControls.AssetThumbnails, 0, "Thumbnails", Assets.Thumbnails);
            return Top + 25;
        }

        int GetAssetVisibleRows(int ListTop, int Footer, bool GroupTools)
        {
            int Bottom = Footer - 4;
            if (GroupTools)
            {
                Bottom -= 28;
            }
            return Math.Max(1, (Bottom - ListTop) / GetAssetRowStep());
        }

        // Thumbnail rows are tall enough for a preview beside two lines of text.
        int GetAssetRowStep()
        {
            if (Assets.ShowsThumbnails())
            {
                return 50;
            }
            return 25;
        }

        // The visible asset rows, or the category and pack values while a filter is chosen.
        void LayoutAssetRows(IList<string> ListRows, int SelectedIndex, int ListTop)
        {
            ShowingAssetRows = true;
            int RowStep = GetAssetRowStep();
            for (int R = 0; R < VisibleRows && R + First < FolderLines + ListRows.Count; R++)
            {
                if (R + First < FolderLines)
                {
                    LayoutFolderLine(R + First, ListTop + R * RowStep, RowStep - 1);
                    continue;
                }

                int Row = R + First - FolderLines;
                Button(8, ListTop + R * RowStep, Sidebar - 16, RowStep - 1, EditorControls.Row, Row, ListRows[Row], Row == SelectedIndex);
            }
        }

        static Rectangle GetThumbnailBounds(Rectangle RowBounds)
        {
            return new Rectangle(RowBounds.X + 2, RowBounds.Y + 2, RowBounds.Height - 4, RowBounds.Height - 4);
        }

        // Saved views and the map for jumping, or the new map and regenerate actions.
        void LayoutWorldInspector(string Details, int MapSize)
        {
            int Left = Width - Inspector + 6;
            int Span = Inspector - 12;
            int Top = 145;
            if (WorldPage.IsSettingsRow(Details))
            {
                LayoutGenerationSettings(Details, Left, Span, Top);
                return;
            }
            if (Details == WorldPage.RegionRow)
            {
                LayoutRegionInspector(Left, Span, Top);
                return;
            }
            if (Details != WorldPage.NewMap && Details != WorldPage.Regenerate)
            {
                if (ConfirmDeleteView)
                {
                    ConfirmationRow(Left, Top, Span, 25, EditorControls.CancelDeleteView, 0, EditorControls.ConfirmDeleteView, 0, "Confirm delete");
                    return;
                }

                if (HasBookmark)
                {
                    Button(Left, Top, Span / 2 - 1, 25, EditorControls.RenameView, 0, "Rename", false);
                    Button(Left + Span / 2 + 1, Top, Span / 2 - 1, 25, EditorControls.DeleteView, 0, "Delete", false);
                    Top += 28;
                }
                Button(Left, Top, Span, 25, EditorControls.SaveView, 0, "Save named view", false);
                Top += 28;
                Button(Left, Top, Span, 25, EditorControls.SaveCheckpoint, 0, "Save map checkpoint", false);
                Button(Left, Top + 28, Span / 2 - 1, 25, EditorControls.Floor, -1, "Floor -", false);
                Button(Left + Span / 2 + 1, Top + 28, Span / 2 - 1, 25, EditorControls.Floor, 1, "Floor +", false);
                int Side = Math.Min(Span, Height - Top - 90);
                if (Side >= 8)
                {
                    WorldMapBounds = new Rectangle(Left + (Span - Side) / 2, Top + 58, Side, Side);
                    Button(WorldMapBounds.X, WorldMapBounds.Y, Side, Side, EditorControls.JumpOnMap, 0, "", false);
                }
                return;
            }

            if (Details == WorldPage.NewMap)
            {
                int Step = Math.Clamp((Height - Top - 68) / 3, 20, 30);
                int Column = Span / 2;
                for (int S = 0; S < WorldGenerator.Sizes.Length; S++)
                {
                    Button(Left + S % 2 * Column, Top + S / 2 * Step, Column - 2, Step - 2, EditorControls.MapSize, S, WorldGenerator.Sizes[S].Name, S == MapSize);
                }
                Top += (WorldGenerator.Sizes.Length + 1) / 2 * Step + 6;
                Button(Left, Top, Span, 25, EditorControls.NewSeed, 0, "New seed", false);
                Top += 31;
            }
            Button(Left, Top, Span, 28, EditorControls.Generate, 0, Details, false);
        }

        // The villages, regions or building weights a new map is generated with.
        void LayoutGenerationSettings(string Details, int Left, int Span, int Top)
        {
            if (Details == WorldPage.Villages)
            {
                GenerationPreview.Options[] ArrayVillageOptions =
                {
                    GenerationPreview.Options.Towns, GenerationPreview.Options.SmallestTier, GenerationPreview.Options.LargestTier, GenerationPreview.Options.TownGap,
                    GenerationPreview.Options.WaterClearance, GenerationPreview.Options.LotWidth, GenerationPreview.Options.Setback
                };
                foreach (GenerationPreview.Options VillageOption in ArrayVillageOptions)
                {
                    Top = GenerationRow(EditorControls.GenerationOption, Convert.ToInt32(VillageOption), Generation.GetOptionLabel(VillageOption), Left, Span, Top);
                }
                return;
            }

            if (Details == WorldPage.Regions)
            {
                int Half = Span / 2;
                Button(Left, Top, Half - 1, 25, EditorControls.GenerationOption, Convert.ToInt32(GenerationPreview.Options.AbandonedRegion) * 2, "Abandoned", Generation.Settings.HasAbandonedRegion);
                Button(Left + Half + 1, Top, Half - 1, 25, EditorControls.GenerationOption, Convert.ToInt32(GenerationPreview.Options.DemonicRegion) * 2, "Demonic", Generation.Settings.HasDemonicRegion);
                Top += 31;
                GenerationPreview.Options[] ArrayScaleOptions = { GenerationPreview.Options.TavernScale, GenerationPreview.Options.AbandonedScale, GenerationPreview.Options.DemonicScale };
                foreach (GenerationPreview.Options ScaleOption in ArrayScaleOptions)
                {
                    Top = GenerationRow(EditorControls.GenerationOption, Convert.ToInt32(ScaleOption), Generation.GetOptionLabel(ScaleOption), Left, Span, Top);
                }
                return;
            }

            int Row = 0;
            foreach (VillageTheme Theme in GenerationPreview.GetThemeOrder())
            {
                Button(Left, Top, Span, 22, EditorControls.None, 0, Theme + " buildings", false, false);
                Top += 24;
                foreach (string Work in GenerationSettings.GetThemeWorks(Theme, true))
                {
                    Top = GenerationRow(EditorControls.GenerationWeight, Row, Generation.Settings.GetWorkLabel(Work), Left, Span, Top);
                    Row++;
                }
                Top += 4;
            }
        }

        // The village and reach to rebuild, the buildings to protect, and the button that starts it.
        void LayoutRegionInspector(int Left, int Span, int Top)
        {
            Top = GenerationRow(EditorControls.RegionTown, 0, Region.GetTownLabel(), Left, Span, Top);
            Top = GenerationRow(EditorControls.RegionReach, 0, Region.GetReachLabel(), Left, Span, Top);
            Button(Left, Top, Span, 22, EditorControls.None, 0, "Protect (" + Region.GetProtectedCount() + " of " + Region.ListBuildings.Count + ")", false, false);
            Top += 24;
            int Fit = Math.Max(0, (Height - Top - 70) / 27);
            for (int B = 0; B < Region.ListBuildings.Count && B < Fit; B++)
            {
                RegionBuilding Building = Region.ListBuildings[B];
                Button(Left, Top, Span, 25, EditorControls.RegionProtect, B, Building.Name, Building.Protected);
                Top += 27;
            }
            if (Region.ListBuildings.Count > Fit)
            {
                Button(Left, Top, Span, 22, EditorControls.None, 0, "+" + (Region.ListBuildings.Count - Fit) + " more, lower the reach", false, false);
                Top += 24;
            }
            Button(Left, Top + 4, Span, 28, EditorControls.RegionApply, 0, "Regenerate region", false);
        }

        // A - button, the setting's value and a + button. Returns the top of the next row.
        int GenerationRow(EditorControls Control, int Index, string Label, int Left, int Span, int Top)
        {
            Button(Left, Top, 26, 25, Control, Index * 2, "-", false);
            Button(Left + 28, Top, Span - 56, 25, EditorControls.None, 0, Label, false, false);
            Button(Left + Span - 26, Top, 26, 25, Control, Index * 2 + 1, "+", false);
            return Top + 28;
        }

        void LayoutRemoteControlInspector()
        {
            Title = "Request log";
            int Left = Width - Inspector + 6;
            int Span = Inspector - 12;
            string ServerLabel = "Start server";
            if (RemoteControlRunning)
            {
                ServerLabel = "Stop server";
            }
            Button(Left, 145, Span, 28, EditorControls.ToggleRemoteControl, 0, ServerLabel, RemoteControlRunning);
            Button(Left, 177, Span, 25, EditorControls.ClearRemoteLog, 0, "Clear log", false);
        }

        // The weather presets, zone tools and schedule, the period panel, or the lighting bake buttons.
        void LayoutEnvironmentInspector(WeatherEditor Weather, bool Lighting, int Footer)
        {
            Title = "Weather zones";
            int Left = Width - Inspector + 6;
            int Span = Inspector - 12;
            int Column = Span / 2;
            int Top = 140;
            int Step = Math.Clamp((Height - Top - 34) / 15, 18, 30);
            if (EnvironmentTab.Sea.Open)
            {
                LayoutSeaPanel(EnvironmentTab.Sea, Left, Top, Span);
                return;
            }
            if (EnvironmentTab.Meadows.Open)
            {
                LayoutMeadowPanel(EnvironmentTab.Meadows, Left, Top, Span);
                return;
            }
            if (EnvironmentTab.Grounds.Open)
            {
                LayoutGroundPanel(EnvironmentTab.Grounds, Left, Top, Span);
                return;
            }
            if (!Lighting && Weather.ShowsPeriodPanel)
            {
                LayoutWeatherPeriodPanel(Weather, Left, Top, Span, Column);
                return;
            }

            Button(8, Footer - 30, Sidebar - 16, 25, EditorControls.Lighting, 0, BakeLabel, Lighting);
            int LooksThird = Span / 3;
            Button(Left, Top + 10 * Step, LooksThird - 2, Step - 2, EditorControls.SkyLook, 0, "Sky: " + WorldStream.Slot.SkyLook.ToString(), false);
            Button(Left + LooksThird, Top + 10 * Step, LooksThird - 2, Step - 2, EditorControls.SeaPanel, 1, "Sea...", false);
            Button(Left + LooksThird * 2, Top + 10 * Step, Span - LooksThird * 2, Step - 2, EditorControls.MeadowPanel, 1, "Zones...", false);
            Button(Left, Top + 14 * Step, Span, Step - 2, EditorControls.GroundPanel, 1, "Grounds, waters and roads...", false);
            Button(Left, Top + 8 * Step, 24, Step - 2, EditorControls.PreviewHour, -1, "<", false);
            Button(Left + 26, Top + 8 * Step, Span - 52, Step - 2, EditorControls.None, 0, PreviewLabel, false, false);
            Button(Left + Span - 24, Top + 8 * Step, 24, Step - 2, EditorControls.PreviewHour, 1, ">", false);
            int Third = Span / 3;
            Button(Left, Top + 9 * Step, Third - 2, Step - 2, EditorControls.PreviewPreset, 1, "Night", false);
            Button(Left + Third, Top + 9 * Step, Third - 2, Step - 2, EditorControls.PreviewPreset, 2, "Day", false);
            Button(Left + Third * 2, Top + 9 * Step, Span - Third * 2, Step - 2, EditorControls.PreviewPreset, 0, "Live", false);
            if (Lighting)
            {
                BakeButtons(Left, Top, Span, Step);
                return;
            }

            int Active = Weather.Preset();
            for (int P = 0; P < WorldWeather.ArrayNames.Length; P++)
            {
                Button(Left + P % 2 * Column, Top + P / 2 * Step, Column - 2, Step - 2, EditorControls.Weather, P, WorldWeather.ArrayNames[P], Active == P);
            }
            if (Weather.Selected == null)
            {
                Button(Left, Top + 4 * Step, Span, Step - 2, EditorControls.Weather, 7, "Follow forecast", Active < 0);
            }
            else
            {
                string Name = "Rename zone";
                if (Weather.Mode == WeatherEditor.Modes.Name)
                {
                    Name = Weather.Text + "|";
                }
                Button(Left, Top + 4 * Step, Span, Step - 2, EditorControls.Weather, 12, Name, Weather.Mode == WeatherEditor.Modes.Name);
                if (Weather.Mode == WeatherEditor.Modes.Name)
                {
                    FocusLastButton();
                }
                Button(Left, Top + 5 * Step, Column - 2, Step - 2, EditorControls.Weather, 10, "Move", Weather.Mode == WeatherEditor.Modes.Move);
                Button(Left + Column, Top + 5 * Step, Column - 2, Step - 2, EditorControls.Weather, 11, "Reshape", Weather.Mode == WeatherEditor.Modes.Reshape);
                Button(Left, Top + 6 * Step, Span, Step - 2, EditorControls.Weather, 13, "Delete zone", false);
            }
            Button(Left, Top + 7 * Step, Column - 2, Step - 2, EditorControls.Weather, 8, "+ Rectangle", Weather.Mode == WeatherEditor.Modes.Rectangle);
            Button(Left + Column, Top + 7 * Step, Column - 2, Step - 2, EditorControls.Weather, 9, "+ Circle", Weather.Mode == WeatherEditor.Modes.Circle);
            bool Scheduled = !Weather.IsFixed();
            Button(Left, Top + 11 * Step, 24, Step - 2, EditorControls.Weather, WeatherEditor.PreviousPeriodCommand, "<", false, Scheduled);
            Button(Left + 26, Top + 11 * Step, Span - 52, Step - 2, EditorControls.None, 0, Weather.GetScheduleLabel(), false, false);
            Button(Left + Span - 24, Top + 11 * Step, 24, Step - 2, EditorControls.Weather, WeatherEditor.NextPeriodCommand, ">", false, Scheduled);
            Button(Left, Top + 12 * Step, Column - 2, Step - 2, EditorControls.Weather, WeatherEditor.AddPeriodCommand, "+ Period", false, Scheduled);
            Button(Left + Column, Top + 12 * Step, Column - 2, Step - 2, EditorControls.Weather, WeatherEditor.DeletePeriodCommand, "Delete period", false, Scheduled);
            Button(Left, Top + 13 * Step, Span, Step - 2, EditorControls.Weather, WeatherEditor.PeriodPanelCommand, "Edit period...", false);
        }

        // One row a value of the period the schedule row shows, or of the fixed global weather: < and > change it by a step.
        void LayoutWeatherPeriodPanel(WeatherEditor Weather, int Left, int Top, int Span, int Column)
        {
            Title = "Weather period";
            WeatherEditor.PeriodFields[] ArrayFields = (WeatherEditor.PeriodFields[])Enum.GetValues(typeof(WeatherEditor.PeriodFields));
            int Step = Math.Clamp((Height - Top - 34) / (ArrayFields.Length + 3), 18, 28);
            Button(Left, Top, Span, Step - 2, EditorControls.Weather, WeatherEditor.PeriodPanelCommand, "< Back to zones", false);
            bool Scheduled = !Weather.IsFixed();
            Button(Left, Top + Step, 24, Step - 2, EditorControls.Weather, WeatherEditor.PreviousPeriodCommand, "<", false, Scheduled);
            Button(Left + 26, Top + Step, Span - 52, Step - 2, EditorControls.None, 0, Weather.GetScheduleLabel(), false, false);
            Button(Left + Span - 24, Top + Step, 24, Step - 2, EditorControls.Weather, WeatherEditor.NextPeriodCommand, ">", false, Scheduled);
            Button(Left, Top + Step * 2, Column - 2, Step - 2, EditorControls.Weather, WeatherEditor.AddPeriodCommand, "+ Period", false, Scheduled);
            Button(Left + Column, Top + Step * 2, Column - 2, Step - 2, EditorControls.Weather, WeatherEditor.DeletePeriodCommand, "Delete period", false, Scheduled);
            for (int F = 0; F < ArrayFields.Length; F++)
            {
                int Y = Top + Step * (F + 3) + 4;
                int Command = WeatherEditor.FieldCommand + F * 2;
                Button(Left, Y, 24, Step - 2, EditorControls.Weather, Command, "<", false);
                Button(Left + 26, Y, Span - 52, Step - 2, EditorControls.None, 0, Weather.GetFieldLabel(ArrayFields[F]), false, false);
                Button(Left + Span - 24, Y, 24, Step - 2, EditorControls.Weather, Command + 1, ">", false);
            }
        }

        // The sea presets, the shallow, middle and deep colors with the chosen one's hue, saturation and brightness, and the clarity.
        void LayoutSeaPanel(SeaColorEditor Sea, int Left, int Top, int Span)
        {
            Title = "Sea colors";
            if (Sea.IsOfZone())
            {
                Title = "Sea of the zone";
            }

            int Step = Math.Clamp((Height - Top - 34) / 9, 18, 28);
            int Column = Span / 2;
            int Third = Span / 3;
            Button(Left, Top, Span, Step - 2, EditorControls.SeaPanel, 0, "< Back", false);
            Button(Left, Top + Step, Column - 2, Step - 2, EditorControls.SeaPreset, 0, "Northern", Sea.IsPresetShown(SeaLooks.Northern));
            Button(Left + Column, Top + Step, Span - Column, Step - 2, EditorControls.SeaPreset, 1, "Tropical", Sea.IsPresetShown(SeaLooks.Tropical));
            for (int L = 0; L < 3; L++)
            {
                SeaColors.Layers Layer = SeaColorEditor.GetLayer(L);
                Button(Left + Third * L, Top + Step * 2, Third - 2, Step - 2, EditorControls.SeaLayer, L, Layer.ToString(), Sea.SelectedLayer == Layer);
            }
            SeaSwatch = new Rectangle(Left, Top + Step * 3, Third * 3 - 2, Step - 2);
            for (int S = 0; S < 4; S++)
            {
                int Y = Top + Step * (S + 4) + 4;
                SeaColorEditor.Settings Setting = SeaColorEditor.GetSetting(S);
                Button(Left, Y, 24, Step - 2, EditorControls.SeaSetting, S * 2, "<", false);
                Button(Left + 26, Y, Span - 52, Step - 2, EditorControls.None, 0, Sea.GetSettingLabel(Setting), false, false);
                Button(Left + Span - 24, Y, 24, Step - 2, EditorControls.SeaSetting, S * 2 + 1, ">", false);
            }
        }

        // The zones with their own ground, snow and sea: which one is chosen, the tools around the point the camera looks at, and the chosen one's settings.
        void LayoutMeadowPanel(MeadowEditor Meadows, int Left, int Top, int Span)
        {
            Title = "Ground zones";
            int Step = Math.Clamp((Height - Top - 34) / (MeadowEditor.ArraySetting.Length + 5), 18, 28);
            int Column = Span / 2;
            Button(Left, Top, Span, Step - 2, EditorControls.MeadowPanel, 0, "< Back to weather", false);
            MeadowCommandButton(Left, Top + Step, 24, Step - 2, MeadowEditor.Commands.Previous, "<", true);
            Button(Left + 26, Top + Step, Span - 52, Step - 2, EditorControls.None, 0, Meadows.GetZoneLabel(), false, false);
            MeadowCommandButton(Left + Span - 24, Top + Step, 24, Step - 2, MeadowEditor.Commands.Next, ">", true);
            MeadowCommandButton(Left, Top + Step * 2, Span, Step - 2, MeadowEditor.Commands.PickHere, "Choose the zone here", true);
            MeadowCommandButton(Left, Top + Step * 3, Column - 2, Step - 2, MeadowEditor.Commands.AddCircle, "+ Circle here", true);
            MeadowCommandButton(Left + Column, Top + Step * 3, Span - Column, Step - 2, MeadowEditor.Commands.AddSquare, "+ Rectangle here", true);
            bool HasZone = Meadows.GetSelectedZone() != null;
            MeadowCommandButton(Left, Top + Step * 4, Column - 2, Step - 2, MeadowEditor.Commands.MoveHere, "Move here", HasZone);
            MeadowCommandButton(Left + Column, Top + Step * 4, Span - Column, Step - 2, MeadowEditor.Commands.Delete, "Delete zone", HasZone);
            for (int S = 0; HasZone && S < MeadowEditor.ArraySetting.Length; S++)
            {
                int Y = Top + Step * (S + 5) + 4;
                Button(Left, Y, 24, Step - 2, EditorControls.MeadowSetting, S * 2, "<", false);
                // The sea of a zone opens the panel of the sea's colors.
                if (MeadowEditor.ArraySetting[S] == MeadowEditor.Settings.Sea && Meadows.GetSelectedZone().Sea != null)
                {
                    Button(Left + 26, Y, Span - 52, Step - 2, EditorControls.MeadowPanel, 2, Meadows.GetSettingLabel(MeadowEditor.ArraySetting[S]), false);
                }
                else
                {
                    Button(Left + 26, Y, Span - 52, Step - 2, EditorControls.None, 0, Meadows.GetSettingLabel(MeadowEditor.ArraySetting[S]), false, false);
                }

                Button(Left + Span - 24, Y, 24, Step - 2, EditorControls.MeadowSetting, S * 2 + 1, ">", false);
            }
        }

        // What the world is made of: which list, which one of it, then its picture, its size and its colors.
        void LayoutGroundPanel(GroundLooksEditor Grounds, int Left, int Top, int Span)
        {
            Title = "Grounds";
            List<GroundLooksEditor.Settings> ListSetting = Grounds.GetShownSettings();
            int Step = Math.Clamp((Height - Top - 34) / 17, 18, 28);
            int Column = Span / 2;
            Button(Left, Top, Span, Step - 2, EditorControls.GroundPanel, 0, "< Back to weather", false);
            for (int T = 0; T < 4; T++)
            {
                GroundLooksEditor.Tabs Tab = (GroundLooksEditor.Tabs)T;
                Button(Left + T % 2 * Column, Top + Step * (1 + T / 2), Column - 2, Step - 2, EditorControls.GroundTab, T, Tab.ToString(), Grounds.Tab == Tab);
            }

            bool HasEntry = Grounds.HasEntry();
            int Y = Top + Step * 3 + 4;
            Button(Left, Y, 24, Step - 2, EditorControls.GroundCommand, Convert.ToInt32(GroundLooksEditor.Commands.Previous), "<", false, HasEntry);
            Button(Left + 26, Y, Span - 52, Step - 2, EditorControls.None, 0, Grounds.GetEntryLabel(), false, false);
            Button(Left + Span - 24, Y, 24, Step - 2, EditorControls.GroundCommand, Convert.ToInt32(GroundLooksEditor.Commands.Next), ">", false, HasEntry);
            Y += Step;
            if (Grounds.HasList())
            {
                Button(Left, Y, Column - 2, Step - 2, EditorControls.GroundCommand, Convert.ToInt32(GroundLooksEditor.Commands.Add), "+ Copy", false, Grounds.HasRoom());
                Button(Left + Column, Y, Span - Column, Step - 2, EditorControls.GroundCommand, Convert.ToInt32(GroundLooksEditor.Commands.Rename), "Rename", false, HasEntry);
                Y += Step;
            }

            if (Grounds.Tab == GroundLooksEditor.Tabs.Layers)
            {
                Button(Left, Y, Span, Step - 2, EditorControls.GroundCommand, Convert.ToInt32(GroundLooksEditor.Commands.Remove), "Remove from the world", false, HasEntry);
                Y += Step;
            }
            else if (Grounds.Tab == GroundLooksEditor.Tabs.Waters)
            {
                for (int P = 0; P < 4; P++)
                {
                    GroundLooksEditor.WaterParts Part = (GroundLooksEditor.WaterParts)P;
                    Button(Left + P % 2 * Column, Y + P / 2 * Step, Column - 2, Step - 2, EditorControls.GroundWaterPart, P, Part.ToString(), Grounds.WaterPart == Part);
                }

                Y += Step * 2;
            }

            Y += 4;
            foreach (GroundLooksEditor.Settings Setting in ListSetting)
            {
                int Value = Convert.ToInt32(Setting) * 2;
                Button(Left, Y, 24, Step - 2, EditorControls.GroundSetting, Value, "<", false);
                Button(Left + 26, Y, Span - 52, Step - 2, EditorControls.None, 0, Grounds.GetSettingLabel(Setting), false, false);
                Button(Left + Span - 24, Y, 24, Step - 2, EditorControls.GroundSetting, Value + 1, ">", false);
                Y += Step;
            }
        }

        void MeadowCommandButton(int Left, int Top, int ButtonWidth, int ButtonHeight, MeadowEditor.Commands Command, string Label, bool Enabled)
        {
            Button(Left, Top, ButtonWidth, ButtonHeight, EditorControls.MeadowCommand, Array.IndexOf(MeadowEditor.ArrayCommand, Command), Label, false, Enabled);
        }

        // The Logic page's views and tools, then the selected area's tools in the Areas view or the selected node's settings in the
        // Graph view.
        void LayoutLogicInspector(int Footer)
        {
            Title = "World logic";
            int Left = Width - Inspector + 6;
            int Span = Inspector - 12;
            int Column = Span / 2;
            int Top = 140;
            int Step = Math.Clamp((Footer - Top) / 11, 20, 28);
            LogicPage Tab = LogicTab;
            LogicAreaTool.Modes Mode = Tab.AreaTool.Mode;
            int Third = Span / 3;
            Button(Left, Top, Third - 2, Step - 2, EditorControls.LogicView, 0, "Areas", Tab.View == LogicPage.Views.Areas);
            Button(Left + Third, Top, Third - 2, Step - 2, EditorControls.LogicView, 1, "Graph", Tab.View == LogicPage.Views.Graph);
            Button(Left + Third * 2, Top, Span - Third * 2, Step - 2, EditorControls.LogicView, 2, "Groups", Tab.View == LogicPage.Views.Groups);
            LogicButton(Left, Top + Step, Span + 2, Step, LogicPage.Commands.AddNode, "+ Node", Tab.Adding);
            LogicButton(Left, Top + Step * 2, Column, Step, LogicPage.Commands.Rectangle, "+ Rectangle", Mode == LogicAreaTool.Modes.Rectangle);
            LogicButton(Left + Column, Top + Step * 2, Span - Column + 2, Step, LogicPage.Commands.Circle, "+ Circle", Mode == LogicAreaTool.Modes.Circle);
            string TestLabel = "Test";
            if (Tab.Logic.IsTesting())
            {
                TestLabel = "Stop test";
            }
            LogicButton(Left, Top + Step * 3, Column, Step, LogicPage.Commands.Test, TestLabel, Tab.Logic.IsTesting());
            LogicButton(Left + Column, Top + Step * 3, Span - Column + 2, Step, LogicPage.Commands.Trace, "Trace (" + Tab.Logic.ListTrace.Count + ")", Tab.ShowsTrace);
            int Y = Top + Step * 4 + 6;
            if (Tab.View == LogicPage.Views.Areas && Tab.SelectedArea >= 0)
            {
                WorldArea Area = Tab.Logic.ListArea[Tab.SelectedArea];
                LogicButton(Left, Y, Span + 2, Step, LogicPage.Commands.Rename, "Rename " + Area.Name, false);
                LogicButton(Left, Y + Step, Column, Step, LogicPage.Commands.Move, "Move", Mode == LogicAreaTool.Modes.Move);
                LogicButton(Left + Column, Y + Step, Span - Column + 2, Step, LogicPage.Commands.Reshape, "Reshape", Mode == LogicAreaTool.Modes.Reshape);
                LogicFloorRow(Left, Y + Step * 2, Span, Step, LogicPage.Commands.LowestFloorDown, LogicPage.Commands.LowestFloorUp, "From floor " + (Area.LowestFloor + 1));
                LogicFloorRow(Left, Y + Step * 3, Span, Step, LogicPage.Commands.HighestFloorDown, LogicPage.Commands.HighestFloorUp, "To floor " + (Area.HighestFloor + 1));
                LogicButton(Left, Y + Step * 4, Column, Step, LogicPage.Commands.Role, "Role: " + Area.Role, Area.Role != WorldArea.Roles.None);
                string TeamLabel = "Team: -";
                if (Area.Role == WorldArea.Roles.Base)
                {
                    TeamLabel = "Team: " + Area.Team;
                }
                LogicButton(Left + Column, Y + Step * 4, Span - Column + 2, Step, LogicPage.Commands.Team, TeamLabel, false);
                LogicButton(Left, Y + Step * 5, Span + 2, Step, LogicPage.Commands.DeleteArea, "Delete area", false);
            }
            else if (Tab.View == LogicPage.Views.Graph && Tab.SelectedNode >= 0)
            {
                MapScript Script = Tab.Logic.ListMapScript[Tab.SelectedNode];
                PropertyDescriptorCollection ArrayProperty = LogicGraph.GetProperties(Script);
                int Rows = Math.Min(ArrayProperty.Count, Math.Max(0, (Footer - Y) / Step - 1));
                for (int P = 0; P < Rows; P++)
                {
                    string Setting = ArrayProperty[P].DisplayName + ": " + LogicGraph.GetValueText(Script, ArrayProperty[P]);
                    Button(Left, Y + P * Step, Span, Step - 2, EditorControls.LogicProperty, P, Setting, false);
                }
                Y += Rows * Step;
                LogicButton(Left, Y, Column, Step, LogicPage.Commands.UnlinkNode, "Unlink", false);
                LogicButton(Left + Column, Y, Span - Column + 2, Step, LogicPage.Commands.DeleteNode, "Delete", false);
            }
            else if (Tab.View == LogicPage.Views.Groups)
            {
                LayoutLogicGroup(Tab, Left, Y, Span, Column, Step);
            }
        }

        // The tools of the picked town or group. Towns only have points: their members are their residents.
        void LayoutLogicGroup(LogicPage Tab, int Left, int Y, int Span, int Column, int Step)
        {
            ReputationGroupTool GroupTool = Tab.GroupTool;
            LogicButton(Left, Y, Span + 2, Step, LogicPage.Commands.AddGroup, "+ Group", false);
            if (!GroupTool.HasSelection())
            {
                return;
            }
            LogicButton(Left, Y + Step, Span + 2, Step, LogicPage.Commands.GroupPoints, "Points: " + GroupTool.GetScore().Points + ", " + GroupTool.GetScore().GetTier(), false);
            if (!GroupTool.HasGroupSelected())
            {
                return;
            }
            LogicButton(Left, Y + Step * 2, Span + 2, Step, LogicPage.Commands.RenameGroup, "Rename " + GroupTool.SelectedName, false);
            LogicButton(Left, Y + Step * 3, Column, Step, LogicPage.Commands.AddMember, "+ Member", Tab.Pick == LogicPage.Picks.Member);
            LogicButton(Left + Column, Y + Step * 3, Span - Column + 2, Step, LogicPage.Commands.DeleteGroup, "Delete", false);
            if (GroupTool.SelectedMemberId.Length > 0)
            {
                LogicButton(Left, Y + Step * 4, Span + 2, Step, LogicPage.Commands.RemoveMember, "Remove " + ReputationGroupTool.GetMemberName(GroupTool.SelectedMemberId), false);
            }
        }

        void LogicButton(int X, int Y, int W, int Step, LogicPage.Commands Command, string Label, bool Active)
        {
            Button(X, Y, W - 2, Step - 2, EditorControls.LogicCommand, Convert.ToInt32(Command), Label, Active);
        }

        void LogicFloorRow(int X, int Y, int Span, int Step, LogicPage.Commands Down, LogicPage.Commands Up, string Label)
        {
            LogicButton(X, Y, 26, Step, Down, "<", false);
            Button(X + 26, Y, Span - 52, Step - 2, EditorControls.None, 0, Label, false, false);
            LogicButton(X + Span - 24, Y, 26, Step, Up, ">", false);
        }

        // The Graph view of the Logic page: each node inside the view as a title button over its input ports on the left and its
        // output ports on the right, and the links from outputs to inputs. A node partly outside the view is left out until the
        // canvas is panned to it.
        void LayoutLogicCanvas()
        {
            ShowingLogicCanvas = true;
            WorldLogic Logic = LogicTab.Logic;
            Point Origin = new Point(View.X - LogicTab.Scroll.X, View.Y - LogicTab.Scroll.Y);
            for (int N = 0; N < Logic.ListMapScript.Count; N++)
            {
                MapScript Script = Logic.ListMapScript[N];
                Rectangle Box = LogicGraph.GetNodeBounds(Script, Origin);
                if (!View.Contains(Box))
                {
                    continue;
                }
                int Half = Box.Width / 2;
                Button(Box.X, Box.Y, Box.Width, LogicGraph.TitleHeight - 2, EditorControls.LogicNode, N, LogicGraph.GetNodeLabel(Script), N == LogicTab.SelectedNode);
                for (int I = 0; I < Script.ArrayNameTrigger.Length; I++)
                {
                    Button(Box.X, GetPortTop(Box, I), Half - 1, LogicGraph.PortHeight - 2, EditorControls.LogicInput, N * LogicGraph.MaxPorts + I, "> " + Script.ArrayNameTrigger[I], false);
                }
                for (int O = 0; O < Script.ArrayNameCondition.Length; O++)
                {
                    bool Linking = N == LogicTab.LinkSourceNode && O == LogicTab.LinkSourceOutput;
                    Button(Box.X + Half + 1, GetPortTop(Box, O), Box.Width - Half - 1, LogicGraph.PortHeight - 2, EditorControls.LogicOutput, N * LogicGraph.MaxPorts + O,
                        Script.ArrayNameCondition[O] + " >", Linking);
                    foreach (EventInfo ActiveLink in Script.ArrayEvents[O])
                    {
                        Rectangle TargetBox = LogicGraph.GetNodeBounds(Logic.ListMapScript[ActiveLink.LinkedScriptIndex], Origin);
                        if (View.Contains(TargetBox))
                        {
                            Point From = new Point(Box.Right, GetPortTop(Box, O) + LogicGraph.PortHeight / 2);
                            Point To = new Point(TargetBox.X, GetPortTop(TargetBox, ActiveLink.LinkedScriptTriggerIndex) + LogicGraph.PortHeight / 2);
                            ListLogicLinks.Add(new EditorCanvasLink(From, To));
                        }
                    }
                }
            }
        }

        static int GetPortTop(Rectangle Box, int Port)
        {
            return Box.Y + LogicGraph.TitleHeight + Port * LogicGraph.PortHeight;
        }

        void DrawLogicCanvas(CustomSpriteBatch Batch)
        {
            Fill(Batch, View, new Color(12, 18, 22, 220));
            foreach (EditorCanvasLink ShownLink in ListLogicLinks)
            {
                SceneLots.Line(Batch, new Vector3(ShownLink.From.X, ShownLink.From.Y, .5f), new Vector3(ShownLink.To.X, ShownLink.To.Y, .5f), new Color(114, 215, 180));
            }
        }

        // The selected character's actions and the numbered slots, or the character sheet.
        void LayoutCharacterInspector(CharacterPalette People, IList<PlayerCharacter> Assigned, long Funds)
        {
            Title = "Character roster";
            Details = "Select a character";
            Location = "";
            int Left = Width - Inspector + 8;
            int Span = Inspector - 16;
            int Top = 146;
            int Step = 32;
            if (Height < 420)
            {
                Top = 107;
                Step = 26;
            }
            if (People.Selected != null)
            {
                Details = People.Selected.Name;
                if (Height >= 420)
                {
                    Location = People.Selected.RelativePath;
                }
                if (People.Inspector.Page != ResidentInspector.Pages.Roster)
                {
                    Location = "Level " + People.Selected.Level;
                    Hint = "";
                    InspectorContent = People.Inspector;
                    CharacterSheet(People.Selected, Funds, Left, Span);
                    return;
                }

                if (People.Selected.Movement.ResidentChunk != null)
                {
                    Button(Left, Top, Span, Step - 3, EditorControls.Character, 0, "Sheet and inventory", false);
                    Button(Left, Top + Step, Span, Step - 3, EditorControls.Character, 1, "Take control", false);
                }
                int Slot = Assigned.IndexOf(People.Selected);
                string Action = "Assign to slot " + (Assigned.Count + 1);
                if (Slot >= 0)
                {
                    Action = "Remove from slot " + (Slot + 1);
                }
                Button(Left, Top + Step * 2, Span, Step - 3, EditorControls.Character, 2, Action, false);
            }

            Button(Left, Top + Step * 3, Span, Step - 3, EditorControls.Character, 3, "Bestiary pack  " + People.PackSize, false);
            int Header = Top + Step * 4 + 4;
            AssignmentHeading = new Rectangle(Left, Header, Span, 23);
            EmptyAssignments = Assigned.Count == 0;
            int RowTop = Header + 24;
            int Available = Math.Max(0, (Height - 30 - RowTop) / 25);
            int Visible = Available;
            if (Assigned.Count > Available)
            {
                Visible = Math.Max(1, Available - 1);
                int ScrollWidth = Span / 2;
                Button(Left, RowTop + Visible * 25, ScrollWidth - 1, 23, EditorControls.ScrollAssignments, -1, "Up", false);
                Button(Left + ScrollWidth, RowTop + Visible * 25, ScrollWidth, 23, EditorControls.ScrollAssignments, 1, "Down", false);
            }
            FirstAssignment = Math.Clamp(FirstAssignment, 0, Math.Max(0, Assigned.Count - Visible));
            for (int R = 0; R < Visible && R + FirstAssignment < Assigned.Count; R++)
            {
                int Index = FirstAssignment + R;
                PlayerCharacter Member = Assigned[Index];
                Button(Left, RowTop + R * 25, Span, 24, EditorControls.AssignedSlot, Index, (Index + 1) + ".  " + Member.Name, People.Selected == Member);
            }
            if (People.DraggedAssignment != null)
            {
                Hint = "Drop on a numbered slot to move " + People.DraggedAssignment.Name + " there. Esc cancels.";
            }
        }

        // The lot being edited. Without room for the inspector, its buttons replace the rows.
        void LayoutLotInspector(SceneLots Lots)
        {
            Hint = Lots.Hint;
            int Left = Width - Inspector + 10;
            int Span = Inspector - 20;
            int Top = 146;
            if (Inspector == 0)
            {
                Left = 8;
                Span = Sidebar - 16;
                Top = 108;
                for (int B = ListButtons.Count - 1; B >= 0; B--)
                {
                    if (IsPaletteRow(ListButtons[B]))
                    {
                        ListButtons.RemoveAt(B);
                    }
                }
            }
            Details = "Lot";
            Location = "";
            if (Lots.Lot != null)
            {
                Details = Lots.Lot.Name;
                Location = "Lot " + Lots.Lot.Id + "   Rectangles " + Lots.Lot.Rects.Count;
            }
            if (Lots.Lot != null && Lots.Lot.Id > 0)
            {
                string Name = Lots.Lot.Name;
                string Price = Lots.Lot.Price.ToString();
                if (Lots.Mode == SceneLots.Modes.Name)
                {
                    Name = Lots.Text + "|";
                }
                if (Lots.Mode == SceneLots.Modes.Price)
                {
                    Price = Lots.Text + "|";
                }
                string Access = "Private";
                if (Lots.Lot.Public)
                {
                    Access = "Public";
                }
                Button(Left, Top, Span, 25, EditorControls.Lot, 0, "Name  " + Name, Lots.Mode == SceneLots.Modes.Name);
                if (Lots.Mode == SceneLots.Modes.Name)
                {
                    FocusLastButton();
                }
                Button(Left, Top + 29, Span, 25, EditorControls.Lot, 1, "Price  " + Price, Lots.Mode == SceneLots.Modes.Price);
                if (Lots.Mode == SceneLots.Modes.Price)
                {
                    FocusLastButton();
                }
                Button(Left, Top + 58, Span, 25, EditorControls.Lot, 2, "Access  " + Access, false);
                Button(Left, Top + 92, Span, 25, EditorControls.Lot, 3, "Add rectangle", false);
                Button(Left, Top + 121, Span, 25, EditorControls.Lot, 4, "Set entrance", Lots.Mode == SceneLots.Modes.Entrance);
                Button(Left, Top + 150, Span, 25, EditorControls.Lot, 5, "Delete lot and house", false);
                Top += 184;
            }
            Button(Left, Top, Span, 25, EditorControls.Lot, 6, "Done", false);
        }

        // The Dungeon and Transform tabs of a selected dungeon entrance.
        void LayoutEntranceTabs(bool TransformEntrance)
        {
            Details = "";
            int Left = Width - Inspector + 8;
            int HalfWidth = (Inspector - 16) / 2;
            Button(Left, 76, HalfWidth - 1, 26, EditorControls.EntrancePanel, 0, "Dungeon", !TransformEntrance);
            Button(Left + HalfWidth + 1, 76, HalfWidth - 1, 26, EditorControls.EntrancePanel, 1, "Transform", TransformEntrance);
        }

        // The dungeon of the selected entrance and the plan of its first floor.
        void LayoutEntrance(DungeonSeedEditor Entrance, int Footer)
        {
            LayoutEntranceTabs(false);
            int Left = Width - Inspector + 8;
            int Span = Inspector - 16;
            SurfacePlan = true;
            if (Entrance.Run.Drawing != null)
            {
                LayoutDrawnEntrance(Entrance, Left, Span, Footer);
                return;
            }

            Location = Entrance.Run.Style.Name + ", seed  " + Entrance.CurrentSeed();
            int Bottom = SeedButtons(Entrance, Left, 138, Span);
            if (!Entrance.EditingSeed && !Entrance.Confirming)
            {
                LayoutDrawingStart(Entrance, Left, Bottom + 4, Span);
                Bottom += 34;
            }

            ShownFloor = Entrance.FirstFloor;
            HighlightCell = new Point(ShownFloor.EntryX, ShownFloor.EntryY);
            PlanBounds = new Rectangle(Left, Bottom + 36, Span, Math.Max(0, Footer - Bottom - 40));
        }

        // Draws the dungeon by hand from now on: from the floors it has, or from an empty one.
        void LayoutDrawingStart(DungeonSeedEditor Entrance, int Left, int Top, int Span)
        {
            if (!Entrance.ChoosingDrawing)
            {
                Button(Left, Top, Span, 26, EditorControls.DrawDungeon, 0, "Draw my own dungeon", false);
                return;
            }

            int Third = Span / 3;
            Button(Left, Top, Third - 2, 26, EditorControls.DrawDungeon, 1, "Cancel", false);
            Button(Left + Third * 2, Top, Third, 26, EditorControls.StartDrawing, 1, "Empty", true);
            Hint = "Start from an empty floor. Opened chests and beaten creatures start over.";
            // Only halls can be drawn by hand.
            if (Entrance.FirstFloor.GetLand() == null)
            {
                Button(Left + Third, Top, Third - 2, 26, EditorControls.StartDrawing, 0, "This one", true);
                Hint = "Start from this dungeon, or from an empty floor. Opened chests and beaten creatures start over.";
            }
        }

        void LayoutDrawnEntrance(DungeonSeedEditor Entrance, int Left, int Span, int Footer)
        {
            Location = "Drawn by hand, floors: " + Entrance.Run.FloorCount;
            Button(Left, 138, Span, 26, EditorControls.OpenDrawing, 0, "Open the drawing", false);
            if (Entrance.ChoosingDrawing)
            {
                ConfirmationRow(Left, 168, Span, 26, EditorControls.DrawDungeon, 1, EditorControls.ForgetDrawing, 0, "Lose the drawing");
                Hint = "The drawing goes for good.";
            }
            else
            {
                Button(Left, 168, Span, 26, EditorControls.DrawDungeon, 0, "Back to a random dungeon", false);
            }

            ShownDrawing = Entrance.Run.Drawing;
            PlanBounds = new Rectangle(Left, 230, Span, Math.Max(0, Footer - 234));
        }

        // The Transform and Arrange tabs of a multiple selection, with the arrangement buttons.
        void LayoutGroupInspector(SceneGroup Group)
        {
            int Left = Width - Inspector + 8;
            int Span = Inspector - 16;
            int Column = Span / 2;
            Details = "";
            Button(Left, 76, Column - 1, 26, EditorControls.GroupPanel, 0, "Transform", !Group.Arranging);
            Button(Left + Column + 1, 76, Column - 1, 26, EditorControls.GroupPanel, 1, "Arrange", Group.Arranging);
            if (!Group.Arranging)
            {
                return;
            }

            int Step = Math.Clamp((Height - 175) / 5, 21, 30);
            string[] ArrayAlign = { "Left edges", "Right edges", "Front edges", "Back edges", "Mid-width", "Mid-depth" };
            for (int A = 0; A < ArrayAlign.Length; A++)
            {
                Button(Left + A % 2 * Column, 145 + A / 2 * Step, Column - 2, Step - 2, EditorControls.Arrange, A, ArrayAlign[A], false);
            }
            if (Group.DicSelected.Count >= 3)
            {
                Button(Left, 145 + 3 * Step, Span, Step - 2, EditorControls.Arrange, 6, "Equal gaps across", false);
                Button(Left, 145 + 4 * Step, Span, Step - 2, EditorControls.Arrange, 7, "Equal gaps front to back", false);
            }
        }

        void LayoutTreeInspector(TreeBrush Trees, int Left, int Half)
        {
            Details = "Tree brush";
            Location = "";
            if (Trees.Tool == TreeBrush.Tools.Grove)
            {
                Location = Trees.ListGroveModels.Count + " species, click again to weigh";
            }
            else if (Trees.Tool == TreeBrush.Tools.Plant && Trees.SingleModel != null)
            {
                Location = System.IO.Path.GetFileNameWithoutExtension(Trees.SingleModel);
            }

            string[] ArrayToolNames = { "Plant one", "Paint grove", "Remove one", "Erase brush", "Exclude zone", "Generate" };
            for (int T = 0; T < ArrayToolNames.Length; T++)
            {
                Button(Left + (T % 2) * (Half + 2), 155 + T / 2 * 29, Half, 26, EditorControls.TreeTool, T, ArrayToolNames[T], T == Convert.ToInt32(Trees.Tool));
            }

            int Top = 245;
            if (Trees.Tool == TreeBrush.Tools.Generate)
            {
                LayoutTreeGenerator(Trees.Generator, Left, Top, Half);
                return;
            }
            if (Trees.Tool == TreeBrush.Tools.Grove || Trees.Tool == TreeBrush.Tools.Erase || Trees.Tool == TreeBrush.Tools.Exclude)
            {
                Top = TreeSetting(EditorControls.TreeRadius, "Size " + Trees.Radius, Left, Top, Half);
            }
            if (!Trees.Removing && Trees.Tool != TreeBrush.Tools.Exclude)
            {
                Top = TreeSetting(EditorControls.TreeSpacing, "Gap " + Trees.Spacing, Left, Top, Half);
                if (Trees.Tool == TreeBrush.Tools.Grove)
                {
                    Top = TreeSetting(EditorControls.TreeDensity, Trees.Density + "%", Left, Top, Half);
                }
                Top = LayoutTreeFilters(Trees.Filters, Left, Top, Half);
            }
            if (Trees.Filters.ListZones.Count > 0)
            {
                Button(Left, Top, Half * 2 + 2, 26, EditorControls.TreeZones, 0, "Clear " + Trees.Filters.ListZones.Count + " zone(s)", false);
                Top += 30;
            }
            ListTextLines.AddRange(ListTerrainReadout);
            TextOrigin = new Point(Left, Top + 4);
            TextWidth = Inspector - 20;
        }

        // The species and seed of the generated tree, the settings of the node selected on the graph canvas, adding and deleting
        // nodes, and saving the tree.
        void LayoutTreeGenerator(TreeGenerator Generator, int Left, int Top, int Half)
        {
            Details = "Tree generator";
            Location = Generator.GetSpeciesLabel();
            bool Ready = Generator.IsReady();
            Button(Left, Top, Half, 26, EditorControls.TreeGeneratorAction, Convert.ToInt32(TreeGenerator.Actions.Species), Generator.GetSpeciesLabel(), false, Ready);
            Button(Left + Half + 2, Top, Half, 26, EditorControls.TreeGeneratorAction, Convert.ToInt32(TreeGenerator.Actions.NewSeed), "New seed", false, Ready);
            Top += 30;
            if (Ready)
            {
                TreeGraph Graph = Generator.Graph;
                TreeSpecies Species = Generator.GetSpecies();
                int Node = Generator.SelectedNode;
                Button(Left, Top, Half, 26, EditorControls.TreeGeneratorAction, Convert.ToInt32(TreeGenerator.Actions.PreviousSeed), "- Seed " + Graph.Seed, false);
                Button(Left + Half + 2, Top, Half, 26, EditorControls.TreeGeneratorAction, Convert.ToInt32(TreeGenerator.Actions.NextSeed), "+ Seed " + Graph.Seed, false);
                Top += 34;
                Button(Left, Top, Half * 2 + 2, 26, EditorControls.None, 0, Graph.GetTitle(Node, Species), true, false);
                Top += 30;
                for (int S = 0; S < Graph.GetSettingCount(Node); S++)
                {
                    Button(Left, Top, 26, 26, EditorControls.TreeSettingDown, S, "<", false);
                    Button(Left + 28, Top, Half * 2 - 54, 26, EditorControls.None, 0, Graph.GetSettingLabel(Node, S, Species), false, false);
                    Button(Left + Half * 2 - 24, Top, 26, 26, EditorControls.TreeSettingUp, S, ">", false);
                    Top += 30;
                }
                Top += 4;
                Button(Left, Top, Half, 26, EditorControls.TreeGeneratorAction, Convert.ToInt32(TreeGenerator.Actions.AddLimbs), "+ Limbs", false);
                Button(Left + Half + 2, Top, Half, 26, EditorControls.TreeGeneratorAction, Convert.ToInt32(TreeGenerator.Actions.AddLeaves), "+ Leaves", false, Generator.CanAddLeaves());
                Top += 30;
                Button(Left, Top, Half, 26, EditorControls.TreeGeneratorAction, Convert.ToInt32(TreeGenerator.Actions.DeleteNode), "Delete node", false, Generator.CanDeleteNode());
                Button(Left + Half + 2, Top, Half, 26, EditorControls.TreeGeneratorAction, Convert.ToInt32(TreeGenerator.Actions.Save), "Save", false);
                Top += 34;
            }
            Button(Left, Top, Half * 2 + 2, 26, EditorControls.TreeGeneratorAction, Convert.ToInt32(TreeGenerator.Actions.BakeScans), "Bake scanned trees", false, Ready);
            Top += 30;
            Generator.AddStatusLines(ListTextLines);
            TextOrigin = new Point(Left, Top + 4);
            TextWidth = Inspector - 20;
        }

        // The generator's graph over the bottom of the view, in three columns: the trunk, its Limbs nodes, and the Leaves nodes. The
        // trunk's Limbs output feeds every Limbs node; a Leaves node's input links to the Leaves output of the trunk or of one Limbs
        // node. A node past the bottom of the canvas is left out.
        void LayoutTreeGraph(TreeGenerator Generator)
        {
            TreeGraph Graph = Generator.Graph;
            TreeSpecies Species = Generator.GetSpecies();
            int RowStep = LogicGraph.TitleHeight + LogicGraph.PortHeight + 8;
            int Rows = Math.Max(2, Math.Max(Graph.ListLimbs.Count, Graph.ListLeaves.Count));
            int BoxHeight = Math.Min(View.Height / 2, 16 + Rows * RowStep);
            TreeGraphBox = new Rectangle(View.X, View.Bottom - BoxHeight, View.Width, BoxHeight);
            int NodeWidth = Math.Min(LogicGraph.NodeWidth + 40, (View.Width - 64) / 3);
            int Gap = Math.Min(90, (View.Width - 16 - NodeWidth * 3) / 2);
            int Half = NodeWidth / 2;
            int Top = TreeGraphBox.Y + 8;
            int TrunkLeft = View.X + 8;
            int LimbsLeft = TrunkLeft + NodeWidth + Gap;
            int LeavesLeft = LimbsLeft + NodeWidth + Gap;

            Rectangle TrunkBox = new Rectangle(TrunkLeft, Top, NodeWidth, LogicGraph.TitleHeight + LogicGraph.PortHeight * 2);
            Button(TrunkBox.X, TrunkBox.Y, NodeWidth, LogicGraph.TitleHeight - 2, EditorControls.TreeGraphNode, 0, Graph.GetTitle(0, Species), Generator.SelectedNode == 0);
            Button(TrunkBox.X + Half, GetPortTop(TrunkBox, 0), NodeWidth - Half, LogicGraph.PortHeight - 2, EditorControls.None, 0, "Limbs >", false, false);
            Button(TrunkBox.X + Half, GetPortTop(TrunkBox, 1), NodeWidth - Half, LogicGraph.PortHeight - 2, EditorControls.TreeLeavesOutput, 0, "Leaves >", false);
            Point LimbsOutput = new Point(TrunkBox.Right, GetPortTop(TrunkBox, 0) + LogicGraph.PortHeight / 2);
            Point[] ArrayLeavesOutputs = new Point[Graph.ListLimbs.Count + 1];
            ArrayLeavesOutputs[0] = new Point(TrunkBox.Right, GetPortTop(TrunkBox, 1) + LogicGraph.PortHeight / 2);

            for (int L = 0; L < Graph.ListLimbs.Count; L++)
            {
                int Node = TreeGraph.GetLimbsNode(L);
                Rectangle LimbsBox = new Rectangle(LimbsLeft, Top + L * RowStep, NodeWidth, LogicGraph.TitleHeight + LogicGraph.PortHeight);
                ArrayLeavesOutputs[Node] = new Point(LimbsBox.Right, GetPortTop(LimbsBox, 0) + LogicGraph.PortHeight / 2);
                if (LimbsBox.Bottom > TreeGraphBox.Bottom)
                {
                    continue;
                }

                Button(LimbsBox.X, LimbsBox.Y, NodeWidth, LogicGraph.TitleHeight - 2, EditorControls.TreeGraphNode, Node, Graph.GetTitle(Node, Species), Generator.SelectedNode == Node);
                Button(LimbsBox.X, GetPortTop(LimbsBox, 0), Half - 1, LogicGraph.PortHeight - 2, EditorControls.None, 0, "> Trunk", false, false);
                Button(LimbsBox.X + Half + 1, GetPortTop(LimbsBox, 0), NodeWidth - Half - 1, LogicGraph.PortHeight - 2, EditorControls.TreeLeavesOutput, Node, "Leaves >", false);
                ListTreeGraphLinks.Add(new EditorCanvasLink(LimbsOutput, new Point(LimbsBox.X, GetPortTop(LimbsBox, 0) + LogicGraph.PortHeight / 2)));
            }

            for (int V = 0; V < Graph.ListLeaves.Count; V++)
            {
                int Node = Graph.GetLeavesNode(V);
                Rectangle LeavesBox = new Rectangle(LeavesLeft, Top + V * RowStep, NodeWidth, LogicGraph.TitleHeight + LogicGraph.PortHeight);
                if (LeavesBox.Bottom > TreeGraphBox.Bottom)
                {
                    continue;
                }

                Button(LeavesBox.X, LeavesBox.Y, NodeWidth, LogicGraph.TitleHeight - 2, EditorControls.TreeGraphNode, Node, Graph.GetTitle(Node, Species), Generator.SelectedNode == Node);
                Button(LeavesBox.X, GetPortTop(LeavesBox, 0), Half - 1, LogicGraph.PortHeight - 2, EditorControls.TreeLeavesInput, V, "> Parent", Generator.LinkingLeaves == V);
                Point Input = new Point(LeavesBox.X, GetPortTop(LeavesBox, 0) + LogicGraph.PortHeight / 2);
                Point Output = ArrayLeavesOutputs[Graph.GetParentNode(Graph.ListLeaves[V])];
                if (Output.Y < TreeGraphBox.Bottom)
                {
                    ListTreeGraphLinks.Add(new EditorCanvasLink(Output, Input));
                }
            }
        }

        internal bool IsOverTreeGraph(Point Pointer)
        {
            return TreeGraphBox.Contains(ToUnits(Pointer));
        }

        void DrawTreeGraph(CustomSpriteBatch Batch)
        {
            Fill(Batch, TreeGraphBox, new Color(12, 18, 22, 220));
            foreach (EditorCanvasLink ShownLink in ListTreeGraphLinks)
            {
                SceneLots.Line(Batch, new Vector3(ShownLink.From.X, ShownLink.From.Y, .5f), new Vector3(ShownLink.To.X, ShownLink.To.Y, .5f), new Color(114, 215, 180));
            }
        }

        // The slope and elevation filters and what planting keeps clear. Returns the top of the next row.
        int LayoutTreeFilters(TreeFilters Filters, int Left, int Top, int Half)
        {
            Top = TreeSetting(EditorControls.TreeSlope, Filters.GetSlopeLabel(), Left, Top, Half);
            Button(Left, Top, Half, 26, EditorControls.TreeElevation, 0, Filters.GetElevationLabel(), Filters.ElevationMode != TreeFilters.ElevationModes.Any);
            Button(Left + Half + 2, Top, Half, 26, EditorControls.TreeElevation, 1, "Sample level", Filters.Sampling);
            Top += 30;
            Button(Left, Top, Half, 26, EditorControls.TreeKeep, 0, "Roads clear", Filters.KeepRoadsClear);
            Button(Left + Half + 2, Top, Half, 26, EditorControls.TreeKeep, 1, "Doors clear", Filters.KeepDoorsClear);
            Top += 29;
            Button(Left, Top, Half * 2 + 2, 26, EditorControls.TreeKeep, 2, "Keep out of lots", Filters.KeepOutOfLots);
            return Top + 30;
        }

        // A pair of - and + buttons for one tree brush setting. Returns the top of the next pair.
        int TreeSetting(EditorControls Control, string Label, int Left, int Top, int Half)
        {
            Button(Left, Top, Half, 26, Control, -1, "- " + Label, false);
            Button(Left + Half + 2, Top, Half, 26, Control, 1, "+ " + Label, false);
            return Top + 30;
        }

        void LayoutRoadInspector(RoadBrush Roads, int Left, int Half)
        {
            Details = "Draw road";
            string ApplyLabel = "Build road  (Enter)";
            if (Roads.Editing)
            {
                Details = "Edit road";
                if (Roads.Selection == null)
                {
                    Location = RoadBrush.PickHint;
                    AddPathReadout(Left, 150);
                    return;
                }

                ApplyLabel = "Apply road  (Enter)";
                Button(Left, 329, Inspector - 20, 26, EditorControls.DeleteRoad, 0, "Delete branch", false);
            }
            if (Roads.Crossing != RoadCrossing.CrossingKinds.Automatic)
            {
                Details = Roads.Crossing.ToString();
                Location = Roads.PreviewProblem;
                if (string.IsNullOrEmpty(Location))
                {
                    Location = "Banks " + Roads.ListPoints.Count + " / 2";
                }
                if (Roads.Editing)
                {
                    Button(Left, 174, Half, 26, EditorControls.CrossingKind, 0, "Use bridge", Roads.Crossing == RoadCrossing.CrossingKinds.Bridge);
                    Button(Left + Half + 2, 174, Half, 26, EditorControls.CrossingKind, 1, "Use ford", Roads.Crossing == RoadCrossing.CrossingKinds.Ford);
                }
                Button(Left, 206, Inspector - 20, 26, EditorControls.RoadSnap, 0, "Snap to roads", Roads.Snap);
                Button(Left, 238, Inspector - 20, 26, EditorControls.ApplyRoad, 0, "Apply crossing  (Enter)", Roads.ListPoints.Count == 2);
                AddPathReadout(Left, 272);
                return;
            }

            Location = "Width " + Roads.Width.ToString("0") + "   Points " + Roads.ListPoints.Count;
            Button(Left, 174, Half, 26, EditorControls.RoadMaterial, 0, "Dirt road", !Roads.Paved && !Roads.Rutted);
            Button(Left + Half + 2, 174, Half, 26, EditorControls.RoadMaterial, 1, "Stone road", Roads.Paved);
            Button(Left, 205, Half, 26, EditorControls.RoadMaterial, 2, "Cart track", !Roads.Paved && Roads.Rutted);
            string Mode = "Straight";
            if (Roads.Curved)
            {
                Mode = "Curved";
            }
            Button(Left + Half + 2, 205, Half, 26, EditorControls.RoadCurve, 0, Mode + "  (C)", Roads.Curved);
            Button(Left, 236, Inspector - 20, 26, EditorControls.RoadSnap, 0, "Snap to roads", Roads.Snap);
            Button(Left, 267, Inspector - 20, 26, EditorControls.RoadPoint, 0, "Remove point", Roads.ListPoints.Count > 0);
            Button(Left, 298, Inspector - 20, 26, EditorControls.ApplyRoad, 0, ApplyLabel, Roads.ListPoints.Count > 1);
            Button(Left, 143, Inspector - 20, 26, EditorControls.RoadPreset, 0, Roads.GetProfileLabel(), false);
            int ReadoutTop = 330;
            if (Roads.Editing)
            {
                ReadoutTop = 362;
            }
            AddPathReadout(Left, ReadoutTop);
        }

        // The road or water readout lines the editor filled this frame, from Top down.
        void AddPathReadout(int Left, int Top)
        {
            ListTextLines.AddRange(ListTerrainReadout);
            TextOrigin = new Point(Left, Top);
            TextWidth = Inspector - 20;
        }

        void LayoutWaterInspector(TerrainStroke Brush, WaterBrush Water, float Radius, int Left, int Half)
        {
            Details = Brush.ToString();
            if (Brush == TerrainStroke.Drain)
            {
                Location = "Pick a water surface";
                if (Water.Picker.Selected != null)
                {
                    Location = Water.Picker.Selected.Kind.ToString();
                }
                return;
            }

            Location = "Radius " + Radius.ToString("0") + "   Level " + Water.LevelOffset.ToString("+0;-0;0");
            Button(Left, 150, Half * 2 + 2, 26, EditorControls.WaterLook, 0, WorldWater.GetCurrent().ListLook[Water.Look].Name + "  (L)", false);
            if (Brush != TerrainStroke.Waterfall)
            {
                Button(Left, 182, Half, 26, EditorControls.WaterLevel, -1, "Level -", false);
                Button(Left + Half + 2, 182, Half, 26, EditorControls.WaterLevel, 1, "Level +", false);
                Button(Left, 214, Half, 26, EditorControls.Radius, -1, "Smaller", false);
                Button(Left + Half + 2, 214, Half, 26, EditorControls.Radius, 1, "Larger", false);
            }
            else
            {
                Location = "Opposite corners";
            }
            if (Brush == TerrainStroke.River)
            {
                string Mode = "Straight reach";
                if (Water.Curved)
                {
                    Mode = "Curved reach";
                }
                Button(Left, 246, Half, 26, EditorControls.LeftGravel, -1, "Left gravel -", false);
                Button(Left + Half + 2, 246, Half, 26, EditorControls.LeftGravel, 1, "Left gravel +", false);
                Button(Left, 278, Half, 26, EditorControls.RightGravel, -1, "Right gravel -", false);
                Button(Left + Half + 2, 278, Half, 26, EditorControls.RightGravel, 1, "Right gravel +", false);
                Button(Left, 316, Inspector - 20, 26, EditorControls.RiverMode, 0, Mode + "  (C)", Water.Curved);
                Button(Left, 348, Inspector - 20, 26, EditorControls.RemovePoint, 0, "Remove point", false);
                Button(Left, 380, Inspector - 20, 26, EditorControls.ApplyRiver, 0, "Apply river  (Enter)", Water.ListPoints.Count >= 2);
            }
            if (Brush == TerrainStroke.Pool || Brush == TerrainStroke.River)
            {
                int ProfileTop = 246;
                if (Brush == TerrainStroke.River)
                {
                    ProfileTop = 412;
                }
                Button(Left, ProfileTop, Inspector - 20, 26, EditorControls.WaterPreset, 0, Water.GetProfileLabel(Radius), false);
                AddPathReadout(Left, ProfileTop + 32);
            }
        }

        // Floor and snap, the terrain brush radius or the move buttons of the selected piece, and the size buttons of a Model block.
        // PieceDetails is the selected piece's name as the editor gave it, before an inspector tab cleared the shown details.
        void LayoutPieceInspector(Pages Page, string PieceDetails, int Floor, bool Grid, float Radius, bool EditBlock, bool AllFloors, int Left, int Half)
        {
            if (Page != Pages.Scene)
            {
                Button(Left, 150, Half, 26, EditorControls.Floor, -1, "Floor -", false);
                Button(Left + Half + 2, 150, Half, 26, EditorControls.Floor, 1, "Floor +", false);
                string GridLabel = "Snap off";
                if (Grid)
                {
                    GridLabel = "Snap on";
                }
                Button(Left, 181, Inspector - 20, 26, EditorControls.Snap, 0, GridLabel, Grid);
            }
            if (Page == Pages.Terrain)
            {
                Button(Left, 224, Half, 26, EditorControls.Radius, -1, "Smaller", false);
                Button(Left + Half + 2, 224, Half, 26, EditorControls.Radius, 1, "Larger", false);
                Location = "Brush radius  " + Radius.ToString("0");
            }
            else if (!string.IsNullOrEmpty(PieceDetails))
            {
                string[] ArrayDirections = { "Move X -", "Move X +", "Move Y -", "Move Y +", "Move Z -", "Move Z +", "Turn left", "Turn right" };
                for (int D = 0; D < ArrayDirections.Length; D++)
                {
                    Button(Left + D % 2 * (Half + 2), 224 + D / 2 * 29, Half, 26, EditorControls.Transform, D, ArrayDirections[D], false);
                }
            }
            if (EditBlock)
            {
                string[] ArraySize = { "Width -", "Width +", "Depth -", "Depth +", "Height -", "Height +" };
                for (int S = 0; S < ArraySize.Length; S++)
                {
                    Button(Left + S % 2 * (Half + 2), 350 + S / 2 * 29, Half, 26, EditorControls.Resize, S, ArraySize[S], false);
                }
                Button(Left, 446, Half, 26, EditorControls.Duplicate, 0, "Duplicate", false);
                Button(Left + Half + 2, 446, Half, 26, EditorControls.Delete, 0, "Delete", false);
                return;
            }

            if (AllFloors)
            {
                Location += "   All floors";
            }
            else
            {
                Location += "   Floor " + Floor;
            }
        }

        void LayoutSceneToolbar(int Top, int Step, bool Grid, SceneGroup Group, bool GroupTools)
        {
            int Span = Sidebar - 16;
            int Half = Span / 2;
            int Third = Span / 3;
            bool CanEdit = GroupTools && Group.DicSelected.Count > 0 && Group.Copies == null;
            bool SinglePiece = CanEdit && Group.DicSelected.Count == 1;
            Button(8, Top, Half - 1, Step - 1, EditorControls.Floor, -1, "Floor -", false);
            Button(8 + Half, Top, Span - Half, Step - 1, EditorControls.Floor, 1, "Floor +", false);
            Top += Step;
            Button(8, Top, Half - 1, Step - 1, EditorControls.Duplicate, 0, "Copy", false, CanEdit);
            Button(8 + Half, Top, Span - Half, Step - 1, EditorControls.Delete, 0, "Delete", false, SinglePiece);
            Top += Step;
            Button(8, Top, Third - 1, Step - 1, EditorControls.Hide, 0, "Hide", false);
            Button(8 + Third, Top, Third - 1, Step - 1, EditorControls.Isolate, 0, "Isolate", false);
            Button(8 + Third * 2, Top, Span - Third * 2, Step - 1, EditorControls.ShowAll, 0, "Show All", false);
            Top += Step;
            Button(8, Top, Half - 1, Step - 1, EditorControls.MultiSelect, 0, "Multi-select", Group.Additive, GroupTools && Group.Copies == null);
            if (BoxSelectOpen)
            {
                Button(8 + Half, Top, Span - Half, Step - 1, EditorControls.BoxSelect, 0, "Cancel box", true);
            }
            else
            {
                Button(8 + Half, Top, Span - Half, Step - 1, EditorControls.SceneTools, 0, "Scene tools", SceneToolsOpen);
            }
        }

        // Under its button: the state before the kept edits, then each edit, oldest first, scrolled to keep the current one in view.
        // Undone edits stay listed until a new edit replaces them.
        void LayoutHistory()
        {
            if (!HistoryOpen)
            {
                return;
            }

            int PanelWidth = Math.Min(300, Width - 12);
            int Left = Width - 6 - PanelWidth;
            int Visible = Math.Max(1, (Height - 52 - FooterHeight) / 25);
            int RowCount = History.GetCount() + 1;
            int FirstRow = Math.Max(0, Math.Min(History.Position - Visible / 2, RowCount - Visible));
            for (int R = FirstRow; R < RowCount && R < FirstRow + Visible; R++)
            {
                string RowLabel = "Before these edits";
                if (R > 0)
                {
                    RowLabel = R + ".  " + History.GetLabel(R - 1);
                }
                ListHistoryButtons.Add(new EditorButton(new Rectangle(Left, 44 + (R - FirstRow) * 25, PanelWidth, 24), EditorControls.HistoryRow, R, RowLabel, R == History.Position));
            }
        }

        // The overlay's tabs, then the costliest groups as rows to jump to, or the Frame and Streaming text, over the view's right side.
        void LayoutPerformance()
        {
            if (!Performance.Open)
            {
                return;
            }

            int PanelWidth = Math.Min(360, View.Width - 12);
            int Left = View.Right - PanelWidth - 6;
            int Top = 44;
            int TabWidth = PanelWidth / 3;
            foreach (PerformanceOverlay.Tabs ShownTab in Enum.GetValues<PerformanceOverlay.Tabs>())
            {
                int TabIndex = Convert.ToInt32(ShownTab);
                Rectangle TabBounds = new Rectangle(Left + TabIndex * TabWidth, Top, TabWidth - 2, 24);
                ListPerformanceButtons.Add(new EditorButton(TabBounds, EditorControls.PerformanceTab, TabIndex, ShownTab.ToString(), Performance.Tab == ShownTab));
            }
            PerformanceTextTop = Top + 30;
            PerformanceTextLeft = Left + 4;
            PerformanceTextWidth = PanelWidth - 8;
            int Bottom = PerformanceTextTop + Performance.ListLines.Count * 20;
            if (Performance.Tab == PerformanceOverlay.Tabs.Groups)
            {
                int Rows = Math.Clamp((Height - FooterHeight - PerformanceTextTop - 34) / 25, 1, 16);
                Performance.FirstGroup = Math.Clamp(Performance.FirstGroup, 0, Math.Max(0, Performance.ListSortedGroups.Count - Rows));
                int Row = 0;
                for (int G = Performance.FirstGroup; G < Performance.ListSortedGroups.Count && G < Performance.FirstGroup + Rows; G++)
                {
                    Rectangle RowBounds = new Rectangle(Left, PerformanceTextTop + Row * 25, PanelWidth, 24);
                    ListPerformanceButtons.Add(new EditorButton(RowBounds, EditorControls.PerformanceGroup, G, Performance.GetGroupLabel(G), Performance.IsSelected(G)));
                    Row++;
                }
                int ScrollTop = PerformanceTextTop + Rows * 25 + 4;
                ListPerformanceButtons.Add(new EditorButton(new Rectangle(Left, ScrollTop, 52, 24), EditorControls.PerformanceScroll, -Rows, "Up", false));
                ListPerformanceButtons.Add(new EditorButton(new Rectangle(Left + 56, ScrollTop, 62, 24), EditorControls.PerformanceScroll, Rows, "Down", false));
                Bottom = ScrollTop + 24;
            }
            PerformanceBox = new Rectangle(Left - 3, Top - 3, PanelWidth + 6, Bottom - Top + 6);
        }

        // Whether a point of the pane, in pixels, is over the open performance overlay, so clicks there stay off the world.
        internal bool IsOverPerformance(Point Pointer)
        {
            return PerformanceBox.Contains(ToUnits(Pointer));
        }

        void LayoutPickThrough(int Top)
        {
            FirstPickThroughRow = Math.Clamp(FirstPickThroughRow, 0, Math.Max(0, ListPickThroughRows.Count - VisibleRows));
            for (int R = FirstPickThroughRow; R < ListPickThroughRows.Count && R < FirstPickThroughRow + VisibleRows; R++)
            {
                Button(8, Top + (R - FirstPickThroughRow) * 25, Sidebar - 16, 24, EditorControls.PickThroughRow, R, ListPickThroughRows[R], R == PickThroughIndex);
            }
        }

        void LayoutSceneTools(int Top, SceneGroup Group, SceneLots Lots, SceneVisibility Visibility)
        {
            ListSceneToolButtons.Clear();
            int Row = AddSceneWideTools(0, Group, Lots, Visibility);
            Row = AddSelectionTools(Row, Group, Lots);
            Row = AddPlaytestTools(Row);
            Row = AddRouteTools(Row, Visibility);
            FirstSceneToolRow = Math.Clamp(FirstSceneToolRow, 0, Math.Max(0, Row - VisibleRows));
            foreach (EditorButton SceneTool in ListSceneToolButtons)
            {
                Rectangle Bounds = SceneTool.Bounds;
                int VisibleRow = Bounds.Y - FirstSceneToolRow;
                if (VisibleRow >= 0 && VisibleRow < VisibleRows)
                {
                    Button(Bounds.X, Top + VisibleRow * 25, Bounds.Width, Bounds.Height, SceneTool.Control, SceneTool.Value, SceneTool.Label, SceneTool.Active, SceneTool.Enabled);
                }
            }
        }

        // Adds a Scene tool at a list row. The rows scroll, so the button keeps its row in place of its screen top.
        void AddSceneTool(int X, int Row, int Width, EditorControls Control, string Label, bool Active, bool Enabled)
        {
            ListSceneToolButtons.Add(new EditorButton(new Rectangle(X, Row, Width, 24), Control, 0, Label, Active, Enabled));
        }

        void AddSceneToolValue(int X, int Row, int Width, EditorControls Control, int Value, string Label, bool Active, bool Enabled)
        {
            ListSceneToolButtons.Add(new EditorButton(new Rectangle(X, Row, Width, 24), Control, Value, Label, Active, Enabled));
        }

        // A row with the label between buttons that step it down and up.
        void AddSceneStepper(int Row, int Span, EditorControls Control, string Label, bool Enabled)
        {
            AddSceneToolValue(8, Row, 24, Control, -1, "<", false, Enabled);
            AddSceneToolValue(34, Row, Span - 52, EditorControls.None, 0, Label, false, false);
            AddSceneToolValue(8 + Span - 24, Row, 24, Control, 1, ">", false, Enabled);
        }

        // The tools that do not depend on the selection: building rename, camera views, box selection, pick-through, locks, lots, Catalog
        // and Play Here. Returns the next row.
        int AddSceneWideTools(int Row, SceneGroup Group, SceneLots Lots, SceneVisibility Visibility)
        {
            int Span = Sidebar - 16;
            int Half = Span / 2;
            int Third = Span / 3;
            AddSceneTool(8, Row, Span, EditorControls.RenameBuilding, "Rename building", false, SceneLockHouse != null);
            Row++;
            AddSceneTool(8, Row, Span, EditorControls.InteriorCheck, "Interior check", false, SceneLockHouse != null);
            Row++;
            AddSceneTool(8, Row, Span, EditorControls.ValidateMap, "Validate map", false, true);
            Row++;
            Row = AddMeasureTools(Row, Span, Half);
            AddSceneStepper(Row, Span, EditorControls.DiagnosticOverlay, Diagnostics.GetLabel(), true);
            Row++;
            foreach (string LegendLine in Diagnostics.ListLegend)
            {
                AddSceneTool(8, Row, Span, EditorControls.None, LegendLine, false, false);
                Row++;
            }
            AddSceneTool(8, Row, Third - 1, EditorControls.TopView, "Top", false, true);
            AddSceneTool(8 + Third, Row, Third - 1, EditorControls.FrontView, "Front", false, true);
            AddSceneTool(8 + Third * 2, Row, Span - Third * 2, EditorControls.SideView, "Side", false, true);
            Row++;
            string PivotLabel = "Set pivot";
            if (PickingPivot)
            {
                PivotLabel = "Click a surface";
            }
            AddSceneTool(8, Row, Half - 1, EditorControls.PivotPoint, PivotLabel, PickingPivot || HasPivotPoint, true);
            AddSceneTool(8 + Half, Row, Span - Half, EditorControls.ClearPivot, "Clear pivot", false, HasPivotPoint);
            Row++;
            AddSceneTool(8, Row, Span, EditorControls.BoxSelect, "Box select", false, CanPickThrough);
            Row++;
            if (CanPickThrough)
            {
                AddSceneTool(8, Row, Span, EditorControls.PickThrough, "Pick through", false, true);
                Row++;
            }

            bool CanLock = Group.Copies == null && Lots.Mode == SceneLots.Modes.Off;
            AddSceneTool(8, Row, Span, EditorControls.LockSelection, "Lock selection", false, CanLock && Group.DicSelected.Count > 0);
            Row++;
            string ShellLockLabel = "Lock building shell";
            if (SceneLockHouse != null && Visibility.ShellLocked(SceneLockHouse))
            {
                ShellLockLabel = "Unlock building shell";
            }
            AddSceneTool(8, Row, Span, EditorControls.ToggleShellLock, ShellLockLabel, false, CanLock && SceneLockHouse != null);
            Row++;
            AddSceneTool(8, Row, Span, EditorControls.UnlockAll, "Unlock all", false, CanLock && Visibility.HasLocks);
            Row++;
            AddSceneTool(8, Row, Half - 1, EditorControls.NewSceneLot, "New lot", false, true);
            AddSceneTool(8 + Half, Row, Span - Half, EditorControls.EditSceneLot, "Edit lot", false, true);
            Row++;
            if (Route.Mode != SceneRoute.Modes.Running && !Playtests.RunningAll)
            {
                AddSceneTool(8, Row, Span, EditorControls.CatalogScan, "Check map for Catalog updates", false, true);
                Row++;
                AddSceneTool(8, Row, Span, EditorControls.CatalogLinks, "Catalog links", false, true);
                Row++;
                AddSceneTool(8, Row, Span, EditorControls.PlayHere, "Play from here", false, true);
                Row++;
                AddSceneTool(8, Row, Span, EditorControls.RealTimeEncounters, "Real-time fights", RealTimeEncounters, true);
                Row++;
            }
            return Row;
        }

        // The ruler button, then while it is open the buttons that take back its last point or clear it and what it measured. Returns the
        // next row.
        int AddMeasureTools(int Row, int Span, int Half)
        {
            string RulerLabel = "Measure";
            if (Ruler.Active)
            {
                RulerLabel = "Measuring: click points";
            }
            AddSceneTool(8, Row, Span, EditorControls.MeasureRuler, RulerLabel, Ruler.Active, true);
            Row++;
            if (!Ruler.Active && Ruler.ListPoints.Count == 0)
            {
                return Row;
            }
            AddSceneTool(8, Row, Half - 1, EditorControls.MeasureUndo, "Undo point", false, Ruler.ListPoints.Count > 0);
            AddSceneTool(8 + Half, Row, Span - Half, EditorControls.MeasureClear, "Clear", false, Ruler.ListPoints.Count > 0);
            Row++;
            foreach (string MeasuredLine in Ruler.ListLines)
            {
                AddSceneTool(8, Row, Span, EditorControls.None, MeasuredLine, false, false);
                Row++;
            }
            return Row;
        }

        // The tools for the selected pieces: supported props, saving, prop replacement and how dragging moves them. Returns the next row.
        int AddSelectionTools(int Row, SceneGroup Group, SceneLots Lots)
        {
            if (Group.DicSelected.Count == 0 || Group.Copies != null || Lots.Mode != SceneLots.Modes.Off)
            {
                return Row;
            }

            int Span = Sidebar - 16;
            int Half = Span / 2;
            if (Group.CanSelectSupportedProps())
            {
                AddSceneTool(8, Row, Span, EditorControls.SelectSupportedProps, "Select supported props", false, true);
                Row++;
            }
            AddSceneTool(8, Row, Span, EditorControls.SaveGroup, "Save to Catalog", false, true);
            Row++;
            AddSceneTool(8, Row, Span, EditorControls.MaterialOpen, "Materials and effects", false, true);
            Row++;
            if (Mirror.Open)
            {
                int Third = Span / 3;
                AddSceneTool(8, Row, Third - 1, EditorControls.MirrorAxis, Mirror.GetAxisLabel(), true, true);
                AddSceneTool(8 + Third, Row, Third - 1, EditorControls.MirrorApply, "Apply", false, true);
                AddSceneTool(8 + Third * 2, Row, Span - Third * 2, EditorControls.MirrorCancel, "Cancel", false, true);
            }
            else
            {
                AddSceneTool(8, Row, Span, EditorControls.MirrorCopy, "Mirror copy", false, true);
            }
            Row++;
            if (SelectedLink != null)
            {
                string OverrideLabel = "Override";
                if (SelectionOverridden)
                {
                    OverrideLabel = "Clear override";
                }
                AddSceneTool(8, Row, Half - 1, EditorControls.CatalogTrace, "Open source", false, true);
                AddSceneTool(8 + Half, Row, Span - Half, EditorControls.CatalogOverride, OverrideLabel, SelectionOverridden, true);
                Row++;
            }
            if (Group.DicSelected.Count == 1 && Group.Reference is FurnitureItem && Group.Reference.Interaction != "Dungeon Gate")
            {
                AddSceneTool(8, Row, Half - 1, EditorControls.FindProps, "Find props", false, true);
                AddSceneTool(8 + Half, Row, Span - Half, EditorControls.ReplaceProp, "Replace prop", false, true);
                Row++;
                AddSceneTool(8, Row, Span, EditorControls.EmitterOpen, "Light and sound", false, true);
                Row++;
                for (int U = 0; U < Math.Min(4, Users.ListPeople.Count); U++)
                {
                    AddSceneToolValue(8, Row, Span, EditorControls.JumpToUser, U, "Jump to " + Users.GetLabel(U), false, true);
                    Row++;
                }
            }
            if (Route.Mode == SceneRoute.Modes.Off)
            {
                string DragMode = "Free drag";
                if (MountOnDrag)
                {
                    DragMode = "Surface drag";
                }
                AddSceneTool(8, Row, Half - 1, EditorControls.SurfaceDrag, DragMode, MountOnDrag, true);
                AddSceneTool(8 + Half, Row, Span - Half, EditorControls.PointSnap, "Point snap", false, true);
                Row++;
            }
            return Row;
        }

        // Running the saved playtests, or stopping them. Returns the next row.
        int AddPlaytestTools(int Row)
        {
            int Span = Sidebar - 16;
            if (WorldStream.Slot.Playtests.Count > 0)
            {
                if (Playtests.RunningAll)
                {
                    AddSceneTool(8, Row, Span, EditorControls.StopPlaytests, "Stop playtests", true, true);
                }
                else
                {
                    if (NearbyCount >= 0)
                    {
                        AddSceneTool(8, Row, Span, EditorControls.RunNearbyPlaytests, "Run nearby playtests (" + NearbyCount + ")", false, true);
                        Row++;
                    }
                    AddSceneTool(8, Row, Span, EditorControls.RunAllPlaytests, "Run All Playtests", false, true);
                }
                Row++;
            }
            if (Playtests.Inspected != null)
            {
                AddSceneTool(8, Row, Span, EditorControls.RerunPlaytest, "Rerun this playtest", false, true);
                Row++;
            }
            return Row;
        }

        // Recording an NPC route, running it, saving it as a playtest, and selecting what blocked it. Returns the next row.
        int AddRouteTools(int Row, SceneVisibility Visibility)
        {
            int Span = Sidebar - 16;
            int Half = Span / 2;
            AddSceneTool(8, Row, Span, EditorControls.RouteStart, SceneRoute.Tool, Route.Mode != SceneRoute.Modes.Off, true);
            Row++;
            if (Route.Mode == SceneRoute.Modes.Start || Route.Mode == SceneRoute.Modes.Ground)
            {
                AddSceneTool(8, Row, Half - 1, EditorControls.RouteGround, "Pick ground", Route.Mode == SceneRoute.Modes.Ground, true);
            }
            else if (Route.Mode != SceneRoute.Modes.Off)
            {
                AddSceneTool(8, Row, Half - 1, EditorControls.RouteSolids, "Collision", Route.ShowSolids, true);
            }

            if (Route.Mode == SceneRoute.Modes.Running)
            {
                AddSceneTool(8 + Half, Row, Span - Half, EditorControls.StopRoute, "Stop", false, true);
                Row++;
                AddSceneTool(8, Row, Span, EditorControls.FollowRoute, "Follow camera", Route.Following, true);
                Row++;
                string PauseLabel = "Pause";
                if (Pace.Paused)
                {
                    PauseLabel = "Resume";
                }
                AddSceneTool(8, Row, Half - 1, EditorControls.PlaytestPause, PauseLabel, Pace.Paused, true);
                AddSceneTool(8 + Half, Row, Span - Half, EditorControls.PlaytestStep, "Step", false, true);
                Row++;
                AddSceneStepper(Row, Span, EditorControls.PlaytestSpeed, Pace.GetSpeedLabel(), true);
                Row++;
                AddSceneStepper(Row, Span, EditorControls.PlaytestClock, PlaytestHourLabel, true);
                Row++;
                AddSceneStepper(Row, Span, EditorControls.PlaytestSpawnPerson, Spawn.GetPersonLabel(), true);
                Row++;
                AddSceneTool(8, Row, Half - 1, EditorControls.PlaytestSpawnPlace, "Place", Spawn.Placing, true);
                AddSceneTool(8 + Half, Row, Span - Half, EditorControls.PlaytestRestart, "Restart", false, Playtests.Current != null && !Playtests.RunningAll);
                Row++;
            }
            else if (Route.Mode != SceneRoute.Modes.Off)
            {
                AddSceneTool(8 + Half, Row, Span - Half, EditorControls.RouteClear, SceneRoute.ClearTool, false, true);
                Row++;
                if (Route.CanRun)
                {
                    if (Route.CanSave)
                    {
                        AddSceneTool(8, Row, Half - 1, EditorControls.RunRoute, "Run route", false, true);
                        AddSceneTool(8 + Half, Row, Span - Half, EditorControls.SavePlaytest, "Save playtest", false, true);
                    }
                    else
                    {
                        AddSceneTool(8, Row, Span, EditorControls.RunRoute, "Run route", false, true);
                    }
                    Row++;
                }
            }

            if (Route.Diagnostics.Blocker != null)
            {
                string BlockerLabel = "Select blocking prop";
                if (Visibility.IsLocked(Route.Diagnostics.Blocker.Piece))
                {
                    BlockerLabel = "Show locked blocking prop";
                }
                AddSceneTool(8, Row, Span, EditorControls.SelectBlocker, BlockerLabel, false, true);
                Row++;
            }
            return Row;
        }

        internal void ScrollRows(int Rows)
        {
            if (ShowingPickThrough)
            {
                FirstPickThroughRow += Rows;
            }
            else if (ShowingSceneTools)
            {
                FirstSceneToolRow += Rows;
            }
            else
            {
                First += Rows;
            }
        }

        void BakeButtons(int Left, int Top, int Span, int Step)
        {
            Button(Left, Top, Span, Step - 2, EditorControls.Bake, 0, "Fast (direct light)", false);
            Button(Left, Top + Step, Span, Step - 2, EditorControls.Bake, 1, EnvironmentTab.GetBakeButtonLabel(1, "Quality"), false);
            Button(Left, Top + 2 * Step, Span, Step - 2, EditorControls.Bake, 2, EnvironmentTab.GetBakeButtonLabel(2, "Ultra"), false);
            Button(Left, Top + 3 * Step, Span, Step - 2, EditorControls.Bake, 3, EnvironmentTab.GetBakeButtonLabel(3, "Max (lightmaps)"), false);
            Button(Left, Top + 4 * Step, 24, Step - 2, EditorControls.BakeScope, -1, "<", false);
            Button(Left + 26, Top + 4 * Step, Span - 52, Step - 2, EditorControls.None, 0, EnvironmentTab.GetScopeLabel(), false, false);
            Button(Left + Span - 24, Top + 4 * Step, 24, Step - 2, EditorControls.BakeScope, 1, ">", false);
        }

        // One button for each style there is: the mixed one on a row of its own, and the others two in a row. Returns where the next control goes.
        int StyleButtons(DungeonSeedEditor Tools, int Left, int Top, int Span)
        {
            const int StylesPerRow = 2;
            const int RowHeight = 28;
            List<DungeonStyle> ListStyle = DungeonStyle.GetStyles();
            Button(Left, Top, Span, 26, EditorControls.DungeonStyle, 0, ListStyle[0].Name, ListStyle[0] == Tools.ChosenStyle);
            int ButtonWidth = Span / StylesPerRow;
            int NextTop = Top + RowHeight;
            for (int S = 1; S < ListStyle.Count; S++)
            {
                int Column = (S - 1) % StylesPerRow;
                NextTop = Top + RowHeight * (1 + (S - 1) / StylesPerRow);
                Button(Left + Column * ButtonWidth, NextTop, ButtonWidth - 2, 26, EditorControls.DungeonStyle, S, ListStyle[S].Name, ListStyle[S] == Tools.ChosenStyle);
            }

            return NextTop + RowHeight + 2;
        }

        int SeedButtons(DungeonSeedEditor Tools, int Left, int StyleTop, int Span)
        {
            int Top = StyleButtons(Tools, Left, StyleTop, Span);
            string SeedLabel = "Seed  " + Tools.SeedText;
            if (Tools.EditingSeed)
            {
                SeedLabel += "|";
            }
            Button(Left, Top, Span, 26, EditorControls.Seed, 0, SeedLabel, Tools.EditingSeed);
            if (Tools.EditingSeed)
            {
                FocusLastButton();
            }
            int Bottom = Top + 86;
            if (Tools.EditingSeed)
            {
                Bottom = Top + 158;
                int Cell = Span / 3;
                for (int D = 0; D < 13; D++)
                {
                    string Label = D.ToString();
                    if (D == 10)
                    {
                        Label = "Erase";
                    }
                    else if (D == 11)
                    {
                        Label = "Done";
                    }
                    else if (D == 12)
                    {
                        Label = "+/-";
                    }
                    Button(Left + D % 3 * Cell, Top + 30 + D / 3 * 26, Cell - 2, 24, EditorControls.SeedDigit, D, Label, false);
                }
            }
            else
            {
                Button(Left, Top + 30, Span, 26, EditorControls.Seed, 1, "Random seed", false);
                if (Tools.Confirming)
                {
                    ConfirmationRow(Left, Top + 60, Span, 26, EditorControls.RegenerateDungeon, 1, EditorControls.RegenerateDungeon, 0, "Regenerate");
                }
                else
                {
                    Button(Left, Top + 60, Span, 26, EditorControls.RegenerateDungeon, 0, "Regenerate dungeon", false);
                }
                ListTextLines.AddRange(Tools.ListScope);
                TextOrigin = new Point(Left + 4, Bottom);
                TextWidth = Span - 8;
                Bottom += ListTextLines.Count * 20;
            }
            if (Tools.Message.Length > 0)
            {
                Hint = Tools.Message;
            }
            else if (Hint.Length == 0)
            {
                Hint = "The kind and the seed apply when you regenerate this entrance's dungeon.";
            }
            return Bottom;
        }

        void CharacterSheet(PlayerCharacter Character, long Funds, int Left, int Span)
        {
            int Top = 144;
            if (Height < 420)
            {
                Top = 109;
                this.Location = "";
            }
            int Column = Span / 3;
            foreach (ResidentInspector.Pages Page in Enum.GetValues<ResidentInspector.Pages>())
            {
                if (Page == ResidentInspector.Pages.Roster)
                {
                    continue;
                }
                int Index = Convert.ToInt32(Page) - 1;
                Button(Left + Index % 3 * Column, Top + Index / 3 * 26, Column - 2, 24, EditorControls.InspectPage, Index + 1, Page.ToString(), InspectorContent.Page == Page);
            }
            int Bottom = Height - 58;
            int Start = Top + 58;
            InspectorLines = new Rectangle(Left + 4, Start, Span - 8, Math.Max(0, Bottom - Start));
            InspectorContent.Read(Character, Funds, InspectorLines.Width - 4);
            InspectorContent.Visible = Math.Max(0, InspectorLines.Height / LineHeight);
            InspectorContent.First = Math.Clamp(InspectorContent.First, 0, Math.Max(0, InspectorContent.ListRows.Count - InspectorContent.Visible));
            for (int R = InspectorContent.First; R < InspectorContent.ListRows.Count && R < InspectorContent.First + InspectorContent.Visible; R++)
            {
                ResidentInspector.Entry Row = InspectorContent.ListRows[R];
                if (Row.IsButton())
                {
                    Button(Left, Start + (R - InspectorContent.First) * LineHeight, Span, LineHeight - 2, EditorControls.InspectUse, R, Row.Text, false);
                }
            }
            Button(Left, Bottom, Column, 24, EditorControls.InspectPage, 0, "Back", false);
            if (InspectorContent.ListRows.Count > InspectorContent.Visible)
            {
                Button(Left + Column + 2, Bottom, Column - 2, 24, EditorControls.InspectScroll, -1, "Up", false);
                Button(Left + Column * 2 + 2, Bottom, Column - 2, 24, EditorControls.InspectScroll, 1, "Down", false);
            }
        }

        static bool IsPaletteRow(EditorButton Button)
        {
            return Button.Control == EditorControls.Row || Button.Control == EditorControls.Scroll;
        }

        void StepButton(int X, int Y, int W, PlaytestEditor.Commands Command, string Text, bool Active = false)
        {
            Button(X, Y, W, 24, EditorControls.StepCommand, Convert.ToInt32(Command), Text, Active);
        }

        void LayoutPropLocations()
        {
            int Left = Width - Inspector + 6;
            int Span = Inspector - 12;
            Details = Replacement.IncludedCount + " selected of " + Replacement.ListLocations.Count;
            Location = "Choose props to replace";
            if (Replacement.Scanning)
            {
                Location = "Searching the map...";
            }
            int Column = Span / 3;
            Button(Left, 140, Column - 1, 24, EditorControls.PropScope, 1, "Floor", Replacement.Scope == PropReplacement.Scopes.Floor);
            if (Replacement.Building != null)
            {
                Button(Left + Column, 140, Column - 1, 24, EditorControls.PropScope, 2, "Building", Replacement.Scope == PropReplacement.Scopes.Building);
            }
            Button(Left + 2 * Column, 140, Column, 24, EditorControls.PropScope, 3, "Map", Replacement.Scope == PropReplacement.Scopes.Map);
            if (!Replacement.Scanning)
            {
                Button(Left, 168, Span / 2 - 1, 24, EditorControls.PropIncludeAll, 1, "Select all", false);
                Button(Left + Span / 2, 168, Span / 2, 24, EditorControls.PropIncludeAll, 0, "Clear", false);
            }
            int Rows = Math.Max(1, (Height - 255) / 25);
            Replacement.FirstLocation = Math.Clamp(Replacement.FirstLocation, 0, Math.Max(0, Replacement.ListLocations.Count - Rows));
            for (int L = Replacement.FirstLocation; L < Replacement.ListLocations.Count && L < Replacement.FirstLocation + Rows; L++)
            {
                PropLocation Where = Replacement.ListLocations[L];
                int Y = 196 + (L - Replacement.FirstLocation) * 25;
                string Mark = "[ ] ";
                if (Where.Included)
                {
                    Mark = "[x] ";
                }
                Button(Left, Y, Span - 47, 24, EditorControls.PropInclude, L, Mark + Where.Label(), Where.Included);
                Button(Left + Span - 45, Y, 45, 24, EditorControls.PropView, L, "View", false);
            }
            if (Replacement.ListLocations.Count > Rows)
            {
                Button(Left, Height - 54, 58, 24, EditorControls.PropScroll, -Rows, "Up", false);
                Button(Left + 62, Height - 54, 58, 24, EditorControls.PropScroll, Rows, "Down", false);
            }
        }

        void LayoutNumericTransform()
        {
            Title = "Exact transform";
            Sidebar = Math.Min(Width, Math.Clamp(Width / 3, 200, 320));
            Inspector = 0;
            View = new Rectangle(Sidebar, 40, Math.Max(1, Width - Sidebar), Math.Max(1, Height - 68));
            Hint = TransformInspector.Message;
            DialogActions(EditorControls.NumericCancel, 0, EditorControls.NumericApply, 0, "Apply transform", true);
            int Span = Sidebar - 16;
            int Column = Span / 2;
            int FieldRow = 2;
            if (TransformInspector.GroupSelected)
            {
                FieldRow++;
            }
            int RotationRow = FieldRow;
            if (TransformInspector.SupportsFullRotation())
            {
                FieldRow++;
            }
            int Step = Math.Clamp((Height - 100 - FooterHeight) / (FieldRow + TransformInspector.FieldCount), 12, 29);
            Button(8, 97, Column - 2, Step - 2, EditorControls.NumericMode, 0, "Offset", !TransformInspector.Absolute);
            Button(8 + Column, 97, Span - Column, Step - 2, EditorControls.NumericMode, 1, "Absolute", TransformInspector.Absolute);
            Button(8, 97 + Step, Column - 2, Step - 2, EditorControls.NumericSpace, 0, "World", !TransformInspector.Local);
            Button(8 + Column, 97 + Step, Span - Column, Step - 2, EditorControls.NumericSpace, 1, "Local", TransformInspector.Local);
            if (TransformInspector.GroupSelected)
            {
                Button(8, 97 + 2 * Step, Column - 2, Step - 2, EditorControls.NumericPivot, 0, "Group center", !TransformInspector.ReferencePivot);
                Button(8 + Column, 97 + 2 * Step, Span - Column, Step - 2, EditorControls.NumericPivot, 1, "Last picked", TransformInspector.ReferencePivot);
            }
            if (TransformInspector.SupportsFullRotation())
            {
                Button(8, 97 + RotationRow * Step, Column - 2, Step - 2, EditorControls.NumericRotation, 0, "Heading", !TransformInspector.FullRotation);
                Button(8 + Column, 97 + RotationRow * Step, Span - Column, Step - 2, EditorControls.NumericRotation, 1, "Full 3D", TransformInspector.FullRotation);
            }
            for (int F = 0; F < TransformInspector.FieldCount; F++)
            {
                Button(8, 97 + (FieldRow + F) * Step, Span, Step - 2, EditorControls.NumericField, F, TransformInspector.FieldText(F), TransformInspector.Field == F);
                if (TransformInspector.Field == F)
                {
                    FocusLastButton();
                }
            }
        }

        void LayoutReplacement()
        {
            Sidebar = Math.Min(Width / 2, 300);
            Inspector = 0;
            if (Replacement.Scope != PropReplacement.Scopes.Single)
            {
                Inspector = Math.Min(Width / 3, 360);
                Sidebar = Math.Min(Width / 3, 300);
                LayoutPropLocations();
            }
            View = new Rectangle(Sidebar, 40, Math.Max(1, Width - Sidebar - Inspector), Math.Max(1, Height - 68));
            Title = "Replace " + Replacement.Original.Interaction;
            string Filter = "All props";
            if (Replacement.SeatsOnly)
            {
                Filter = "Seats only";
            }
            string SearchText = Replacement.Search;
            if (Replacement.Searching)
            {
                SearchText += "|";
            }
            string Apply = "Apply";
            if (Replacement.Scope != PropReplacement.Scopes.Single)
            {
                Apply += " (" + Replacement.IncludedCount + ")";
            }
            bool CanReplace = Replacement.Chosen != null && Replacement.IncludedCount > 0 && !Replacement.Scanning && !Replacement.Failed;
            int TopBarX = DialogActions(EditorControls.ReplaceCancel, 0, EditorControls.ReplaceApply, 0, Apply, CanReplace);
            if (Replacement.Scope == PropReplacement.Scopes.Single)
            {
                Button(TopBarX, 6, 124, 26, EditorControls.FindProps, 0, "Find matching", false);
            }
            Button(8, 80, Sidebar - 16, 24, EditorControls.ReplaceSearch, 0, "Search " + SearchText, Replacement.Searching);
            if (Replacement.Searching)
            {
                FocusLastButton();
            }
            Button(8, 107, Sidebar - 16, 24, EditorControls.ReplaceFilter, 0, Filter, Replacement.SeatsOnly);
            int Rows = Math.Max(1, (Height - 191) / 25);
            Replacement.First = Math.Clamp(Replacement.First, 0, Math.Max(0, Replacement.ListChoices.Count - Rows));
            for (int C = Replacement.First; C < Replacement.ListChoices.Count && C < Replacement.First + Rows; C++)
            {
                CatalogItem Item = Replacement.ListChoices[C];
                Button(8, 135 + (C - Replacement.First) * 25, Sidebar - 16, 24, EditorControls.ReplaceChoice, C, Item.Name, Item == Replacement.Chosen);
            }
            if (Replacement.ListChoices.Count > Rows)
            {
                Button(8, Height - 54, 60, 24, EditorControls.ReplaceScroll, -Rows, "Up", false);
                Button(74, Height - 54, 60, 24, EditorControls.ReplaceScroll, Rows, "Down", false);
            }
            Hint = Replacement.Message;
            if (Replacement.ListChoices.Count == 0)
            {
                Hint = "No matching props.";
            }
            else if (Replacement.Chosen == null && !Replacement.Failed)
            {
                Hint = "Choose a prop to preview it here.";
            }
        }

        void LayoutLinks()
        {
            Sidebar = Math.Min(Width / 3, 350);
            Inspector = Math.Min(Width / 3, 410);
            View = new Rectangle(Sidebar, 40, Width - Sidebar - Inspector, Math.Max(1, Height - 68));
            Title = "Catalog sources";
            Details = "";
            Location = "";
            Hint = Links.Message;
            int TopBarX = DialogCancel(EditorControls.CatalogBack, 0, "Back to Scene");
            bool Choose = Links.Source == null && !Links.MapUpdates;
            int LeftTop = 78;
            if (Links.MapUpdates)
            {
                Title = "Map Catalog updates (" + Links.Placements.Count + ")";
                Button(TopBarX, 6, 100, 26, EditorControls.CatalogScan, 1, "Refresh", false);
                if (Links.ListQueued.Count > 0)
                {
                    Button(8, LeftTop, Sidebar - 16, 24, EditorControls.CatalogBatch, 0, "Apply selected (" + Links.ListQueued.Count + ")", true);
                    LeftTop += 28;
                }
                if (Links.Selected != null && Links.Selected.HouseId >= 0)
                {
                    Button(8, LeftTop, Sidebar - 16, 24, EditorControls.CatalogTest, 0, "Run nearby playtests", false);
                    LeftTop += 28;
                }
            }
            else if (!Choose)
            {
                Title = Links.Source;
                Button(TopBarX, 6, 128, 26, EditorControls.CatalogBack, 1, "Other source", false);
                Button(8, LeftTop, Sidebar - 16, 24, EditorControls.CatalogAdopt, 0, "Link selected pieces", false);
                Button(8, LeftTop + 26, Sidebar - 16, 24, EditorControls.CatalogAdopt, 1, "Link existing building", false);
                LeftTop += 56;
            }
            int Rows = Math.Max(1, (Height - LeftTop - 65) / 25);
            List<string> Names = Links.PlacementLabels;
            EditorControls ListControl = EditorControls.CatalogInstance;
            if (Choose)
            {
                ListControl = EditorControls.CatalogSource;
                Names = Links.Sources;
            }
            Links.First = Math.Clamp(Links.First, 0, Math.Max(0, Names.Count - Rows));
            for (int P = Links.First; P < Names.Count && P < Links.First + Rows; P++)
            {
                bool Active = !Choose && Links.Placements[P] == Links.Selected;
                string Label = Names[P];
                if (Links.MapUpdates && Links.IsQueued(Links.Placements[P]))
                {
                    Label = "[+] " + Label;
                }
                Button(8, LeftTop + (P - Links.First) * 25, Sidebar - 16, 24, ListControl, P, Label, Active);
            }
            int Footer = Height - 56;
            if (Names.Count > Rows)
            {
                Button(8, Footer, 55, 24, EditorControls.CatalogScroll, -1, "Up", false);
                Button(67, Footer, 60, 24, EditorControls.CatalogScroll, 1, "Down", false);
            }
            CatalogUpdate Plan = Links.Preview;
            int X = Width - Inspector + 8;
            int W = Inspector - 16;
            if (Plan == null)
            {
                if (!Choose && !Links.MapUpdates)
                {
                    Details = "Dependencies";
                    int MaxLines = Math.Max(0, (Height - 212) / 20);
                    for (int L = 0; L < Links.ListDependencies.Count && L < MaxLines; L++)
                    {
                        ListTextLines.Add(Links.ListDependencies[L]);
                    }
                    TextOrigin = new Point(X + 4, 142);
                    TextWidth = W - 8;
                }
                return;
            }
            Details = Links.PlacementName(Plan.Placement);
            Location = Plan.Changes.Count + " pieces in preview";
            int Y = 142;
            if (Links.Publishing)
            {
                ConfirmationRow(X, Y, W, 26, EditorControls.CatalogPublish, 2, EditorControls.CatalogPublish, 1, "Publish " + Links.PublishCount + " pieces");
                return;
            }
            if (Links.PendingVariantName != null)
            {
                Button(X, Y, W, 26, EditorControls.None, 0, "Variant name: " + Links.PendingVariantName + "|", true);
                FocusLastButton();
                ConfirmationRow(X, Y + 30, W, 26, EditorControls.CatalogVariant, 2, EditorControls.CatalogVariant, 1, "Save variant");
                return;
            }
            Button(X, Y, W, 26, EditorControls.CatalogApply, 0, "Apply to this placement", false);
            Y += 28;
            if (Links.MapUpdates)
            {
                string Label = "Include in batch";
                bool Included = Links.ListQueued.Contains(Plan);
                if (Included)
                {
                    Label = "Remove from batch";
                }
                Button(X, Y, W, 26, EditorControls.CatalogQueue, 0, Label, Included);
                Y += 28;
            }
            else if (Links.Selected != null)
            {
                Button(X, Y, W, 26, EditorControls.CatalogDetach, 0, "Unlink and keep pieces", false);
                Y += 28;
            }
            if (Links.OtherAlignment())
            {
                Button(X, Y, W, 26, EditorControls.CatalogAdopt, 2, "Next alignment", false);
                Y += 28;
            }
            if (!Links.MapUpdates && Links.Selected != null && CatalogLayout.SourcePath(Links.Source) != null)
            {
                Button(X, Y, W, 26, EditorControls.CatalogPublish, 0, "Publish layout to Catalog", false);
                Y += 28;
            }
            if (!Links.MapUpdates && Links.Selected != null)
            {
                Button(X, Y, W, 26, EditorControls.CatalogSelectMembers, 0, "Select pieces in Scene", false);
                Y += 28;
                Y = LayoutVariants(Plan, X, Y, W);
            }
            Rows = Math.Max(1, (Footer - Y - 4) / 25);
            Links.FirstDetail = Math.Clamp(Links.FirstDetail, 0, Math.Max(0, Plan.Changes.Count - Rows));
            for (int C = Links.FirstDetail; C < Plan.Changes.Count && C < Links.FirstDetail + Rows; C++)
            {
                CatalogChange Change = Plan.Changes[C];
                string Name = Change.Name;
                if (Change.Conflict)
                {
                    Name = "Keep / " + Name;
                    if (Change.UseSource)
                    {
                        Name = "Update / " + Change.Name;
                        if (Change.After == null)
                        {
                            Name = "Remove / " + Change.Name;
                        }
                        else if (!Change.HadPiece)
                        {
                            Name = "Add / " + Change.Name;
                        }
                    }
                }
                Button(X, Y + (C - Links.FirstDetail) * 25, W, 24, EditorControls.CatalogReview, C, Name, Change.UseSource);
            }
            if (Plan.Changes.Count > Rows)
            {
                Button(X, Footer, 55, 24, EditorControls.CatalogDetailScroll, -1, "Up", false);
                Button(X + 59, Footer, 60, 24, EditorControls.CatalogDetailScroll, 1, "Down", false);
            }
        }

        // The variants of the reviewed placement's source: the current one, the one previewed, and saving the layout as a new variant.
        int LayoutVariants(CatalogUpdate Plan, int X, int Y, int W)
        {
            for (int V = 0; V < Links.ListVariants.Count; V++)
            {
                string VariantSource = Links.ListVariants[V];
                string VariantLabel = "Variant: " + CatalogLayout.GetVariantName(VariantSource);
                bool Current = VariantSource == Links.Selected.Source;
                bool Previewed = VariantSource == Plan.NewSource;
                if (Current)
                {
                    VariantLabel += "  (current)";
                }
                if (Previewed)
                {
                    VariantLabel += "  (preview)";
                }
                Button(X, Y, W, 24, EditorControls.CatalogVariantChoice, V, VariantLabel, Current || Previewed, !Current);
                Y += 25;
            }
            Button(X, Y, W, 26, EditorControls.CatalogVariant, 0, "Save layout as variant", false);
            return Y + 28;
        }

        void LayoutCopy(int Floor)
        {
            PlaytestCopy Draft = CopyTest;
            Sidebar = Inspector = Math.Min(Width / 3, 342);
            View = new Rectangle(Sidebar, 40, Width - Sidebar - Inspector, Math.Max(1, Height - 68));
            Title = "Destination building";
            Details = Draft.Source.Name;
            Location = "";
            Hint = "Click a building in the world or choose a named lot.";
            int TopBarX = DialogActions(EditorControls.CopyBack, 0, EditorControls.CopySave, 0, "Save copy", Draft.Destination != null);
            VisibleRows = Math.Max(1, (Height - 188) / 25);
            int Count = Draft.ListBuildings.Count;
            if (Draft.Destination != null)
            {
                Title = PlaytestCopy.BuildingName(Draft.Destination);
                Count = Draft.ListBindings.Count;
                Hint = "Review each target before saving the copy.";
                Button(TopBarX, 6, 145, 26, EditorControls.CopyBuilding, -1, "Change building", false);
                int X = Width - Inspector + 8;
                PlaytestCopy.Binding Row = Draft.ListBindings[Draft.Selected];
                Details = Row.Name;
                Location = Row.Selection();
                if (Row.Kind == PlaytestCopy.Targets.Counter && Row.Piece is FurnitureItem Counter)
                {
                    PlayerCharacter Keeper = TavernLife.InnkeeperAt(Counter);
                    Location = "No innkeeper on duty";
                    if (Keeper != null)
                    {
                        Location = "Served by " + Keeper.Name;
                    }
                }
                int Options = Draft.OptionCount(Row);
                Draft.FirstOption = Math.Clamp(Draft.FirstOption, 0, Math.Max(0, Options - VisibleRows));
                for (int O = Draft.FirstOption; O < Options && O < Draft.FirstOption + VisibleRows; O++)
                {
                    string Label = Draft.OptionLabel(Row, O);
                    Button(X, 138 + (O - Draft.FirstOption) * 25, Inspector - 16, 24, EditorControls.CopyOption, O, Label, Label == Row.Selection());
                }
                if (Options > VisibleRows)
                {
                    Button(X, Height - 56, 62, 24, EditorControls.CopyOptionScroll, -1, "Up", false);
                    Button(X + 66, Height - 56, 62, 24, EditorControls.CopyOptionScroll, 1, "Down", false);
                }
                if (Row.Kind == PlaytestCopy.Targets.Start || Row.Kind == PlaytestCopy.Targets.Walk)
                {
                    Hint = "Click a walkable spot for " + Row.Name + ".";
                }
                else if (Options == 0)
                {
                    Hint = "No eligible option for " + Row.Name + " in this building.";
                }
                Button(Width / 2 - 55, Height - 56, 52, 24, EditorControls.Floor, -1, "Floor -", false);
                Button(Width / 2 + 1, Height - 56, 52, 24, EditorControls.Floor, 1, "Floor +", false);
            }
            Draft.First = Math.Clamp(Draft.First, 0, Math.Max(0, Count - VisibleRows));
            for (int R = Draft.First; R < Count && R < Draft.First + VisibleRows; R++)
            {
                int Y = 78 + (R - Draft.First) * 25;
                if (Draft.Destination == null)
                {
                    Button(8, Y, Sidebar - 16, 24, EditorControls.CopyBuilding, R, PlaytestCopy.BuildingName(Draft.ListBuildings[R]), false);
                }
                else
                {
                    PlaytestCopy.Binding Row = Draft.ListBindings[R];
                    Button(8, Y, Sidebar - 16, 24, EditorControls.CopyRow, R, Row.Name + " / " + Row.Selection(), R == Draft.Selected);
                }
            }
            if (Count > VisibleRows)
            {
                Button(8, Height - 56, 62, 24, EditorControls.CopyScroll, -1, "Up", false);
                Button(74, Height - 56, 62, 24, EditorControls.CopyScroll, 1, "Down", false);
            }
            if (!string.IsNullOrEmpty(Draft.Message))
            {
                Hint = Draft.Message;
            }
        }

        void LayoutTimeline()
        {
            Sidebar = Inspector = Math.Min(Width / 2, Math.Clamp(Width / 3, 180, 420));
            View = new Rectangle(Sidebar, 40, Math.Max(0, Width - Sidebar - Inspector), Math.Max(1, Height - 68));
            Title = "Previous run";
            Details = "";
            Location = "";
            Hint = TimelineHint;
            if (Hint.Length == 0)
            {
                Hint = "Pick a marker to visit it. Pick a door crossing, ale handoff or seat to add a check for every participant.";
            }
            string Back = "Back to Scene";
            if (Steps.Test != null)
            {
                Back = "Back to steps";
            }
            int TopBarX = DialogCancel(EditorControls.TimelineBack, 0, Back);
            Button(TopBarX, 6, 158, 26, EditorControls.CopyTest, 0, "Copy to building", false);
            if (SelectedMarker != null && SelectedMarker.CheckLabel().Length > 0)
            {
                Button(TopBarX + 162, 6, Math.Min(Math.Max(1, Width - TopBarX - 170), 370), 26, EditorControls.RequireMarker, 0, "+ Check / " + SelectedMarker.CheckLabel(), false);
            }
            int Footer = Height - 60;
            int CheckTop = Footer - Timeline.ListChecks.Count * 25;
            VisibleRows = Math.Max(1, (CheckTop - 106) / 25);
            for (int C = 0; C < Timeline.ListChecks.Count; C++)
            {
                Button(8, CheckTop + C * 25, Sidebar - 16, 24, EditorControls.RemoveCheck, C, "Remove check / " + Timeline.ListChecks[C].CheckLabel(), false);
            }
            for (int R = 0; R < Timeline.ListRuns.Count; R++)
            {
                PlaytestTimeline Run = Timeline.ListRuns[R];
                bool Latest = R == Timeline.ListRuns.Count - 1;
                int Left = 8;
                EditorControls Control = EditorControls.PreviousMarker;
                if (Latest)
                {
                    Left = Width - Inspector + 8;
                    Control = EditorControls.LatestMarker;
                }
                int FirstMarker;
                int LastStart = Math.Max(0, Run.ListMarkers.Count - VisibleRows);
                EditorControls Scroll = EditorControls.PreviousScroll;
                if (Latest)
                {
                    Scroll = EditorControls.LatestScroll;
                    FirstLatestMarker = Math.Clamp(FirstLatestMarker, 0, LastStart);
                    FirstMarker = FirstLatestMarker;
                }
                else
                {
                    FirstPreviousMarker = Math.Clamp(FirstPreviousMarker, 0, LastStart);
                    FirstMarker = FirstPreviousMarker;
                }
                if (LastStart > 0)
                {
                    Button(Left, Footer, 58, 24, Scroll, -1, "Up", false);
                    Button(Left + 62, Footer, 58, 24, Scroll, 1, "Down", false);
                }
                for (int M = FirstMarker; M < Run.ListMarkers.Count && M < FirstMarker + VisibleRows; M++)
                {
                    PlaytestMarker Entry = Run.ListMarkers[M];
                    string Label = Entry.Seconds.ToString("0.0") + "s  " + Entry.PersonName + "  " + Entry.Description();
                    Button(Left, 103 + (M - FirstMarker) * 25, Sidebar - 16, 24, Control, M, Label, SelectedMarker == Entry);
                }
            }
        }

        void LayoutSteps(int Floor)
        {
            Title = Steps.Test.Name;
            Details = Steps.Test.PersonName;
            foreach (PlaytestStart Partner in Steps.ListPartners)
            {
                Details += ", " + Partner.PersonName;
            }
            if (Steps.Roster)
            {
                Title = "Playtest NPCs";
                Location = Steps.Test.PersonName + " leads";
                Hint = "Add an NPC and click their start in the world. All NPCs run the steps together.";
                if (Steps.PendingPerson != null)
                {
                    Hint = "Click the starting spot for " + Steps.PendingPerson.PersonName + ".";
                }
                if (Steps.Message.Length > 0)
                {
                    Hint = Steps.Message;
                }
                DialogCancel(EditorControls.PlaytestRoster, 0, "Back to steps");
                VisibleRows = Math.Max(1, (Height - 155) / 26);
                Steps.FirstPerson = Math.Clamp(Steps.FirstPerson, 0, Math.Max(0, Steps.ListPeople.Count - VisibleRows));
                for (int P = Steps.FirstPerson; P < Math.Min(Steps.FirstPerson + VisibleRows, Steps.ListPeople.Count); P++)
                {
                    PlaytestStart Member = Steps.ListPeople[P];
                    bool Joined = Steps.ListPartners.Contains(Member);
                    string Verb = "Add ";
                    if (Joined)
                    {
                        Verb = "Remove ";
                    }
                    Button(8, 76 + (P - Steps.FirstPerson) * 26, Sidebar - 16, 24, EditorControls.PlaytestPerson, P, Verb + Member.PersonName, Joined || Member == Steps.PendingPerson);
                }
                Button(8, Height - 58, 55, 24, EditorControls.RosterScroll, -1, "Up", false);
                Button(66, Height - 58, 55, 24, EditorControls.RosterScroll, 1, "Down", false);
                return;
            }
            Location = "View floor " + Floor;
            Hint = Steps.Hint();
            int TopBarX = DialogActions(EditorControls.StepCommand, Convert.ToInt32(PlaytestEditor.Commands.Cancel), EditorControls.StepCommand, Convert.ToInt32(PlaytestEditor.Commands.Save), "Save steps", true);
            Button(TopBarX, 6, 110, 26, EditorControls.PlaytestRoster, 0, "NPCs (" + (1 + Steps.ListPartners.Count) + ")", false);
            Button(TopBarX + 114, 6, 78, 26, EditorControls.Timeline, -1, "Runs", false);
            int W = Sidebar - 16;
            int Half = W / 2;
            StepButton(8, 76, Half - 1, PlaytestEditor.Commands.AddWalk, "+ Walk");
            StepButton(8 + Half, 76, Half, PlaytestEditor.Commands.AddOrder, "+ Order ale");
            StepButton(8, 102, Half - 1, PlaytestEditor.Commands.AddSit, "+ Sit");
            StepButton(8 + Half, 102, Half, PlaytestEditor.Commands.AddDrink, "+ Drink");
            VisibleRows = Math.Max(1, (Height - 224) / 26);
            Steps.First = Math.Clamp(Steps.First, 0, Math.Max(0, Steps.ListSteps.Count - VisibleRows));
            for (int S = Steps.First; S < Steps.ListSteps.Count && S < Steps.First + VisibleRows; S++)
            {
                Button(8, 138 + (S - Steps.First) * 26, W, 24, EditorControls.StepRow, S, (S + 1) + ". " + Steps.ListSteps[S].Label(), Steps.Selected == S);
            }
            int Footer = Height - 84;
            if (Steps.ListSteps.Count > VisibleRows)
            {
                StepButton(8, Footer, Half - 1, PlaytestEditor.Commands.ScrollUp, "Scroll up");
                StepButton(8 + Half, Footer, Half, PlaytestEditor.Commands.ScrollDown, "Scroll down");
            }
            if (Steps.Current != null)
            {
                int Third = W / 3;
                StepButton(8, Footer + 27, Third - 1, PlaytestEditor.Commands.Up, "Move up");
                StepButton(8 + Third, Footer + 27, Third - 1, PlaytestEditor.Commands.Down, "Move down");
                StepButton(8 + Third * 2, Footer + 27, W - Third * 2, PlaytestEditor.Commands.Remove, "Remove");
            }
            int X = Width - Inspector + 8;
            W = Inspector - 16;
            Half = W / 2;
            StepperRowAt(X, 76, W, EditorControls.PlaytestHour, "Starts at " + TownPerson.GetHourLabel(Steps.StartHour), true);
            StepperRowAt(X, 102, W, EditorControls.PlaytestWeather, SavedNpcPlaytest.GetWeatherLabel(Steps.WeatherPreset), true);
            Button(X, 138, Half - 1, 24, EditorControls.Floor, -1, "View floor -", false);
            Button(X + Half, 138, Half, 24, EditorControls.Floor, 1, "View floor +", false);
            PlaytestStep Step = Steps.Current;
            if (Step == null)
            {
                return;
            }
            if (Step.Kind == PlaytestStep.Kinds.Sit)
            {
                StepButton(X, 174, W, PlaytestEditor.Commands.AnySeat, "Any free seat", Step.Seat == PlaytestStep.Seats.Any);
                StepButton(X, 200, W, PlaytestEditor.Commands.FloorSeat, "Seat on floor " + Floor, Step.Seat == PlaytestStep.Seats.Floor && Step.Floor == Floor);
                StepButton(X, 226, W, PlaytestEditor.Commands.PickSeat, "Pick specific chair", Step.Seat == PlaytestStep.Seats.Chair);
                if (Step.Seat == PlaytestStep.Seats.Floor)
                {
                    StepButton(X, 260, Half - 1, PlaytestEditor.Commands.FloorDown, "Seat floor -");
                    StepButton(X + Half, 260, Half, PlaytestEditor.Commands.FloorUp, "Seat floor +");
                }
            }
            else if (Step.Kind == PlaytestStep.Kinds.Order || Step.Kind == PlaytestStep.Kinds.Walk)
            {
                string Label = "Pick walk point";
                if (Step.Kind == PlaytestStep.Kinds.Order)
                {
                    Label = "Pick bar counter";
                }
                StepButton(X, 174, W, PlaytestEditor.Commands.PickTarget, Label, Steps.Picking);
            }
        }

        void Button(int X, int Y, int W, int H, EditorControls Control, int Value, string Label, bool Active, bool Enabled = true)
        {
            ListButtons.Add(new EditorButton(new Rectangle(X, Y, W, H), Control, Value, Label, Active, Enabled));
        }

        // A dialog that replaces the top bar starts it with Cancel at the left edge and the button that commits right beside it, in the
        // same place in every dialog. The commit button stays in place, disabled, until it can be used. Returns where the dialog's other
        // top bar buttons start.
        int DialogActions(EditorControls CancelControl, int CancelValue, EditorControls ApplyControl, int ApplyValue, string ApplyLabel, bool CanApply)
        {
            Button(8, 6, DialogCancelWidth, 26, CancelControl, CancelValue, "Cancel", false);
            int ApplyWidth = GetButtonWidth(ApplyLabel);
            Button(12 + DialogCancelWidth, 6, ApplyWidth, 26, ApplyControl, ApplyValue, ApplyLabel, CanApply, CanApply);
            return 16 + DialogCancelWidth + ApplyWidth;
        }

        // The top bar of a dialog that has nothing to commit: its way out sits where Cancel does. Returns where the other buttons start.
        int DialogCancel(EditorControls CancelControl, int CancelValue, string CancelLabel)
        {
            int CancelWidth = Math.Max(DialogCancelWidth, GetButtonWidth(CancelLabel));
            Button(8, 6, CancelWidth, 26, CancelControl, CancelValue, CancelLabel, false);
            return 12 + CancelWidth;
        }

        // A confirmation inside a panel: Cancel on the left half, the button that confirms on the right half.
        void ConfirmationRow(int X, int Y, int W, int H, EditorControls CancelControl, int CancelValue, EditorControls ConfirmControl, int ConfirmValue, string ConfirmLabel)
        {
            int Half = W / 2;
            Button(X, Y, Half - 1, H, CancelControl, CancelValue, "Cancel", false);
            Button(X + Half + 1, Y, W - Half - 1, H, ConfirmControl, ConfirmValue, ConfirmLabel, true);
        }

        static int GetButtonWidth(string Label)
        {
            return Math.Max(DialogCancelWidth, Convert.ToInt32(TextHelper.fntShadowFont.MeasureString(Label).X * .92f) + 14);
        }

        // Starts a layout at the chosen interface size. Returns the pane's size in interface units, which the layout works in.
        internal Point BeginScaledLayout(int PixelWidth, int PixelHeight)
        {
            LayoutScale = Math.Max(1f, Math.Min(TextScale, Math.Min(PixelWidth / 640f, PixelHeight / 400f)));
            return ToUnits(new Point(PixelWidth, PixelHeight));
        }

        // Hands the world view and the island map back in pane pixels, which the editor's camera, picking and overlays use.
        internal void EndScaledLayout()
        {
            View = ToPixels(View);
            WorldMapBounds = ToPixels(WorldMapBounds);
            DicThumbnailBoundsByRow.Clear();
            DicThumbnailBoundsByFolderTile.Clear();
            if (ShowingAssetRows && Assets.ShowsThumbnails())
            {
                foreach (EditorButton AssetRow in ListButtons)
                {
                    if (AssetRow.Control == EditorControls.Row)
                    {
                        DicThumbnailBoundsByRow[AssetRow.Value] = ToPixels(GetThumbnailBounds(AssetRow.Bounds));
                    }
                    else if (AssetRow.Control == EditorControls.TagFolder)
                    {
                        DicThumbnailBoundsByFolderTile[AssetRow.Value] = ToPixels(GetThumbnailBounds(AssetRow.Bounds));
                    }
                }
            }
        }

        Rectangle ToPixels(Rectangle Units)
        {
            int Left = Convert.ToInt32(Units.X * LayoutScale);
            int Top = Convert.ToInt32(Units.Y * LayoutScale);
            int Right = Convert.ToInt32(Units.Right * LayoutScale);
            int Bottom = Convert.ToInt32(Units.Bottom * LayoutScale);
            return new Rectangle(Left, Top, Right - Left, Bottom - Top);
        }

        internal Point ToUnits(Point Pixel)
        {
            return new Point(Convert.ToInt32(MathF.Floor(Pixel.X / LayoutScale)), Convert.ToInt32(MathF.Floor(Pixel.Y / LayoutScale)));
        }

        // Steps the interface size through 100% to 200% by quarters, then back to 100%.
        internal static void CycleTextScale()
        {
            TextScale += .25f;
            if (TextScale > 2.01f)
            {
                TextScale = 1f;
            }
        }

        // How wide Label draws the text, in layout units.
        static int GetLabelWidth(string Text)
        {
            return Convert.ToInt32(MathF.Ceiling(TextHelper.fntShadowFont.MeasureString(Text).X * .92f));
        }

        internal static string GetTextScaleLabel()
        {
            return "Aa " + Convert.ToInt32(TextScale * 100f) + "%";
        }

        // The button under a point of the pane, in pixels.
        internal EditorButton At(Point Pointer)
        {
            Point Units = ToUnits(Pointer);
            if (ListModalButtons.Count > 0)
            {
                foreach (EditorButton ModalRow in ListModalButtons)
                {
                    if (ModalRow.Enabled && ModalRow.Bounds.Contains(Units))
                    {
                        return ModalRow;
                    }
                }
                return null;
            }
            foreach (EditorButton HistoryRow in ListHistoryButtons)
            {
                if (HistoryRow.Bounds.Contains(Units))
                {
                    return HistoryRow;
                }
            }
            foreach (EditorButton PerformanceButton in ListPerformanceButtons)
            {
                if (PerformanceButton.Bounds.Contains(Units))
                {
                    return PerformanceButton;
                }
            }
            foreach (EditorButton Button in ListButtons)
            {
                if (Button.Enabled && Button.Bounds.Contains(Units))
                {
                    return Button;
                }
            }
            return null;
        }

        // Draws the panels at the layout's scale, smoothing the scaled text, with the pointer given in pane pixels.
        internal void Draw(CustomSpriteBatch Batch, Point Pointer)
        {
            if (LayoutScale == 1f)
            {
                DrawPanels(Batch, Pointer);
                return;
            }

            Matrix PreviousScale = Batch.Scale;
            Batch.End();
            Batch.Scale = Matrix.CreateScale(LayoutScale);
            Batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise);
            DrawPanels(Batch, ToUnits(Pointer));
            Batch.End();
            Batch.Scale = PreviousScale;
            Batch.Begin();
        }

        void DrawPanels(CustomSpriteBatch Batch, Point Pointer)
        {
            Color Panel = new Color(26, 34, 39);
            Color Bar = new Color(15, 22, 26);
            Color Accent = new Color(114, 215, 180);
            Fill(Batch, new Rectangle(0, 0, Width, 40), Bar);
            Fill(Batch, new Rectangle(0, 40, Sidebar, Height - 40), Panel);
            if (Docked)
            {
                DrawDock(Batch, Panel, Bar, Accent);
            }
            else
            {
                Fill(Batch, new Rectangle(Width - Inspector, 40, Inspector, Height - 40), Panel);
                if (!SidebarFolded)
                {
                    Label(Batch, Title, 12, 48, Sidebar - 40, Accent);
                }
                if (TransformInspector != null)
                {
                    Label(Batch, TransformInspector.Context(), 12, 73, Sidebar - 24, Color.Silver);
                }
                if (Inspector > 0 && !InspectorFolded)
                {
                    DrawInspectorText(Batch, Accent, 0, 0);
                }
            }
            Fill(Batch, new Rectangle(0, Height - FooterHeight, Width, FooterHeight), Bar);
            if (ShownFloor != null)
            {
                DrawFloorPlan(Batch);
            }
            if (ShownDrawing != null)
            {
                Label(Batch, "Floor 1", PlanBounds.X, PlanBounds.Y - 24, PlanBounds.Width, Color.White);
                int SheetSize = Math.Min(PlanBounds.Width, PlanBounds.Height);
                new DungeonSheet(new Rectangle(PlanBounds.X, PlanBounds.Y, PlanBounds.Width, SheetSize)).DrawFloor(Batch, ShownDrawing.ListFloor[0]);
            }
            if (InspectorContent != null)
            {
                DrawResidentLines(Batch, Accent);
            }
            if (AssignmentHeading.Width > 0)
            {
                Label(Batch, "Assigned to player", AssignmentHeading.X, AssignmentHeading.Y, AssignmentHeading.Width, Accent);
                if (EmptyAssignments)
                {
                    Label(Batch, "No one assigned", AssignmentHeading.X, AssignmentHeading.Bottom + 2, AssignmentHeading.Width, Color.Silver);
                }
            }
            if (ShowingLogicCanvas)
            {
                DrawLogicCanvas(Batch);
            }
            if (TreeGraphBox.Width > 0)
            {
                DrawTreeGraph(Batch);
            }
            if (SeaSwatch.Width > 0)
            {
                DrawSeaSwatch(Batch);
            }
            foreach (EditorButton ShownButton in ListButtons)
            {
                Color Ink = Color.White;
                if (!ShownButton.Enabled)
                {
                    Ink = new Color(146, 158, 163);
                }
                Fill(Batch, ShownButton.Bounds, GetButtonBackground(ShownButton, Pointer));
                if (ShownButton.Active)
                {
                    DrawActiveStripe(Batch, ShownButton.Bounds);
                }
                if (ShowingAssetRows && ShownButton.Control == EditorControls.Row)
                {
                    DrawAssetRow(Batch, ShownButton, Ink);
                }
                else if (ShowingAssetRows && ShownButton.Control == EditorControls.TagFolder && Assets.ShowsThumbnails())
                {
                    DrawFolderTile(Batch, ShownButton, Ink);
                }
                else
                {
                    Label(Batch, ShownButton.Label, ShownButton.Bounds.X + 4, ShownButton.Bounds.Y + 3, ShownButton.Bounds.Width - 8, Ink);
                }
            }
            if (!FocusBounds.IsEmpty)
            {
                DrawFrame(Batch, FocusBounds, Color.White);
            }
            for (int L = 0; L < ListTextLines.Count; L++)
            {
                Label(Batch, ListTextLines[L], TextOrigin.X, TextOrigin.Y + L * 20, TextWidth, Color.White);
            }
            DrawHistory(Batch, Pointer);
            DrawPerformance(Batch, Pointer);
            Label(Batch, Hint, 10, Height - FooterHeight + 3, Width - 20, Color.White);
            if (FooterHeight == 48)
            {
                Label(Batch, Controls, 10, Height - 25, Width - 20, Color.Silver);
            }
            DrawModal(Batch, Pointer);
        }

        // The three sea colors under their buttons, the chosen one framed.
        void DrawSeaSwatch(CustomSpriteBatch Batch)
        {
            SeaColors Sea = EnvironmentTab.Sea.GetSea();
            int Third = (SeaSwatch.Width + 2) / 3;
            for (int L = 0; L < 3; L++)
            {
                SeaColors.Layers Layer = SeaColorEditor.GetLayer(L);
                Rectangle Patch = new Rectangle(SeaSwatch.X + Third * L, SeaSwatch.Y, Third - 2, SeaSwatch.Height);
                Fill(Batch, Patch, new Color(Sea.GetLayer(Layer)));
                if (EnvironmentTab.Sea.SelectedLayer == Layer)
                {
                    DrawFrame(Batch, Patch, Color.White);
                }
            }
        }

        // A folder tile of the Assets page: the preview frame of its first asset, then its name and how many assets it holds.
        void DrawFolderTile(CustomSpriteBatch Batch, EditorButton FolderButton, Color Ink)
        {
            TagFolderTile ShownTile = PageFolders.ListTile[FolderButton.Value];
            Rectangle Thumbnail = GetThumbnailBounds(FolderButton.Bounds);
            Fill(Batch, Thumbnail, new Color(15, 22, 26));
            int TextLeft = Thumbnail.Right + 6;
            int TextWidth = FolderButton.Bounds.Right - TextLeft - 4;
            Label(Batch, ShownTile.Name, TextLeft, FolderButton.Bounds.Y + 5, TextWidth, Ink);
            Label(Batch, ShownTile.EntryCount + " assets", TextLeft, FolderButton.Bounds.Y + 26, TextWidth, Color.Silver);
        }

        // An asset row: its name, then its pack and marks on a second line beside the thumbnail frame, or at the right of a short row.
        void DrawAssetRow(CustomSpriteBatch Batch, EditorButton AssetRow, Color Ink)
        {
            Rectangle Bounds = AssetRow.Bounds;
            string RowDetails = Assets.ListRowDetails[AssetRow.Value];
            if (Assets.ShowsThumbnails())
            {
                Rectangle Thumbnail = GetThumbnailBounds(Bounds);
                Fill(Batch, Thumbnail, new Color(15, 22, 26));
                int TextLeft = Thumbnail.Right + 6;
                int TextWidth = Bounds.Right - TextLeft - 4;
                Label(Batch, AssetRow.Label, TextLeft, Bounds.Y + 5, TextWidth, Ink);
                Label(Batch, RowDetails, TextLeft, Bounds.Y + 26, TextWidth, Color.Silver);
                return;
            }

            int DetailsWidth = 0;
            if (RowDetails.Length > 0)
            {
                DetailsWidth = Math.Min(Convert.ToInt32(TextHelper.fntShadowFont.MeasureString(RowDetails).X * .92f) + 8, Bounds.Width * 2 / 5);
            }
            Label(Batch, AssetRow.Label, Bounds.X + 4, Bounds.Y + 3, Bounds.Width - 8 - DetailsWidth, Ink);
            Label(Batch, RowDetails, Bounds.Right - DetailsWidth, Bounds.Y + 3, DetailsWidth - 4, Color.Silver);
        }

        // The inspector heading, the selection's details and location, and the run outcomes of an open playtest timeline.
        // The hierarchy's title in its panel, then the dock's bar, panels and trail, all moved by the dock's origin.
        void DrawDock(CustomSpriteBatch Batch, Color Panel, Color Bar, Color Accent)
        {
            if (!SidebarFolded)
            {
                Label(Batch, HierarchyTitle, 12, 48, Sidebar - 40, Accent);
            }
            Fill(Batch, new Rectangle(DockOrigin.X, DockOrigin.Y, Width - DockOrigin.X, 40), Bar);
            Fill(Batch, new Rectangle(DockOrigin.X, DockOrigin.Y + 40, DockSidebar, Height - DockOrigin.Y - 40), Panel);
            Fill(Batch, new Rectangle(Width - Inspector, DockOrigin.Y + 40, Inspector, Height - DockOrigin.Y - 40), Panel);
            Fill(Batch, new Rectangle(DockOrigin.X, DockOrigin.Y, 2, Height - DockOrigin.Y), new Color(114, 215, 180, 120));
            Label(Batch, Title, DockOrigin.X + 12, DockOrigin.Y + 48, DockSidebar - 24, Accent);
            if (TransformInspector != null)
            {
                Label(Batch, TransformInspector.Context(), DockOrigin.X + 12, DockOrigin.Y + 73, DockSidebar - 24, Color.Silver);
            }
            if (Inspector > 0)
            {
                DrawInspectorText(Batch, Accent, DockOrigin.X, DockOrigin.Y);
            }
        }

        // The inspector's heading, details and location. ShiftX and ShiftY move the lines that a dialog places in its left panel and the
        // rows under the heading when the dialog sits in the dock.
        void DrawInspectorText(CustomSpriteBatch Batch, Color Accent, int ShiftX, int ShiftY)
        {
            int X = Width - Inspector + 12;
            string Heading = "Inspector";
            if (Timeline != null && CopyTest == null)
            {
                Heading = "Latest run";
                string Previous = "No previous run";
                string Latest = "No completed run";
                if (Timeline.ListRuns.Count == 2)
                {
                    Previous = Timeline.ListRuns[0].Outcome;
                }
                if (Timeline.ListRuns.Count > 0)
                {
                    Latest = Timeline.ListRuns[Timeline.ListRuns.Count - 1].Outcome;
                }
                Label(Batch, Previous, ShiftX + 12, ShiftY + 77, DockSidebar - 24, Color.White);
                Label(Batch, Latest, X, ShiftY + 77, Inspector - 20, Color.White);
            }
            if (SurfacePlan)
            {
                Heading = "Dungeon entrance";
            }
            Label(Batch, Heading, X, ShiftY + 48, Inspector - 40, Accent);
            Label(Batch, Details, X, ShiftY + 84, Inspector - 20, Color.White);
            Label(Batch, Location, X, ShiftY + 112, Inspector - 20, Color.Silver);
        }

        // The text lines of the character sheet; its item and capability lines are buttons.
        void DrawResidentLines(CustomSpriteBatch Batch, Color Accent)
        {
            for (int R = InspectorContent.First; R < InspectorContent.ListRows.Count && R < InspectorContent.First + InspectorContent.Visible; R++)
            {
                ResidentInspector.Entry Row = InspectorContent.ListRows[R];
                if (!Row.IsButton())
                {
                    Color Ink = Color.White;
                    if (Row.Heading)
                    {
                        Ink = Accent;
                    }
                    Label(Batch, Row.Text, InspectorLines.X, InspectorLines.Y + (R - InspectorContent.First) * LineHeight + 3, InspectorLines.Width, Ink);
                }
            }
        }

        // A playtest row shows its last outcome; other buttons show whether they are active or hovered.
        Color GetButtonBackground(EditorButton ShownButton, Point Pointer)
        {
            ScenePlaytestResult Result = null;
            SavedNpcPlaytest Test;
            if (ShownButton.Control == EditorControls.Row && PlaytestRows != null && PlaytestRows.TryGetValue(ShownButton.Value, out Test))
            {
                Result = Playtests.ResultOf(Test);
            }
            if (Result != null)
            {
                switch (Result.Outcome)
                {
                    case ScenePlaytestResult.Outcomes.Passed:
                        return new Color(35, 96, 69);

                    case ScenePlaytestResult.Outcomes.Failed:
                        return new Color(124, 54, 49);

                    default:
                        return new Color(109, 81, 41);
                }
            }
            if (ShownButton.Active)
            {
                return new Color(38, 102, 83);
            }
            if (ShownButton.Enabled && ShownButton.Bounds.Contains(Pointer))
            {
                return new Color(62, 78, 85);
            }

            return new Color(44, 56, 62);
        }

        // Undone edits are dimmed; the current state is highlighted.
        void DrawHistory(CustomSpriteBatch Batch, Point Pointer)
        {
            if (ListHistoryButtons.Count == 0)
            {
                return;
            }

            Rectangle First = ListHistoryButtons[0].Bounds;
            Rectangle Last = ListHistoryButtons[ListHistoryButtons.Count - 1].Bounds;
            Fill(Batch, new Rectangle(First.X - 3, First.Y - 3, First.Width + 6, Last.Bottom - First.Y + 6), new Color(15, 22, 26));
            foreach (EditorButton HistoryRow in ListHistoryButtons)
            {
                Color Background = new Color(44, 56, 62);
                if (HistoryRow.Active)
                {
                    Background = new Color(38, 102, 83);
                }
                else if (HistoryRow.Bounds.Contains(Pointer))
                {
                    Background = new Color(62, 78, 85);
                }
                Color Ink = Color.White;
                string RowLabel = HistoryRow.Label;
                if (HistoryRow.Value > History.Position)
                {
                    Ink = new Color(146, 158, 163);
                    RowLabel += "  (undone)";
                }
                Fill(Batch, HistoryRow.Bounds, Background);
                if (HistoryRow.Active)
                {
                    DrawActiveStripe(Batch, HistoryRow.Bounds);
                }
                Label(Batch, RowLabel, HistoryRow.Bounds.X + 4, HistoryRow.Bounds.Y + 3, HistoryRow.Bounds.Width - 8, Ink);
            }
        }

        void DrawPerformance(CustomSpriteBatch Batch, Point Pointer)
        {
            if (PerformanceBox.IsEmpty)
            {
                return;
            }

            Fill(Batch, PerformanceBox, new Color(15, 22, 26, 225));
            foreach (EditorButton PerformanceButton in ListPerformanceButtons)
            {
                Fill(Batch, PerformanceButton.Bounds, GetButtonBackground(PerformanceButton, Pointer));
                if (PerformanceButton.Active)
                {
                    DrawActiveStripe(Batch, PerformanceButton.Bounds);
                }
                Label(Batch, PerformanceButton.Label, PerformanceButton.Bounds.X + 4, PerformanceButton.Bounds.Y + 3, PerformanceButton.Bounds.Width - 8, Color.White);
            }
            for (int L = 0; L < Performance.ListLines.Count; L++)
            {
                Label(Batch, Performance.ListLines[L], PerformanceTextLeft, PerformanceTextTop + L * 20, PerformanceTextWidth, Color.White);
            }
        }

        void DrawFloorPlan(CustomSpriteBatch Batch)
        {
            int Cell = Math.Min(PlanBounds.Width / Math.Max(1, ShownFloor.Width), PlanBounds.Height / Math.Max(1, ShownFloor.Height));
            if (Cell < 1)
            {
                return;
            }
            Label(Batch, "Floor 1", PlanBounds.X, PlanBounds.Y - 24, PlanBounds.Width, Color.White);
            int Left = PlanBounds.X + (PlanBounds.Width - ShownFloor.Width * Cell) / 2;
            foreach (DungeonCell FloorCell in ShownFloor.Cells)
            {
                bool IsSea = FloorCell != null && FloorCell.Role == DungeonRole.Sea;
                if (FloorCell == null || (!FloorCell.Walkable() && !IsSea))
                {
                    continue;
                }
                Color Tile = new Color(102, 112, 119);
                if (IsSea)
                {
                    Tile = new Color(48, 92, 118);
                }
                if (FloorCell.Role == DungeonRole.StairUp || FloorCell.Role == DungeonRole.StairDown)
                {
                    Tile = Color.Gold;
                }
                Fill(Batch, new Rectangle(Left + FloorCell.X * Cell, PlanBounds.Y + FloorCell.Y * Cell, Cell, Cell), Tile);
            }
            Fill(Batch, new Rectangle(Left + HighlightCell.X * Cell, PlanBounds.Y + HighlightCell.Y * Cell, Cell, Cell), Color.Aquamarine);
            int Bottom = PlanBounds.Y + 4 + ShownFloor.Height * Cell;
            Label(Batch, "Entrance", PlanBounds.X, Bottom, 72, Color.Aquamarine);
            Label(Batch, "Stairs", PlanBounds.X + 76, Bottom, PlanBounds.Width - 76, Color.Gold);
        }

        internal static Vector3 WorldPixel(Vector3 Ground, Viewport Pane, Matrix Camera, Matrix Lens)
        {
            return Pane.Project(WorldAnchor.Render(new Vector3(Ground.X, Ground.Z, Ground.Y)), Lens, Camera, Matrix.Identity);
        }

        internal static void WorldLine(CustomSpriteBatch Batch, Viewport Pane, Matrix Camera, Matrix Lens, Vector3 A, Vector3 B, Color Ink)
        {
            Vector3 First = WorldPixel(A, Pane, Camera, Lens);
            Vector3 Last = WorldPixel(B, Pane, Camera, Lens);
            if (First.Z <= 0 || Last.Z <= 0 || First.Z >= 1 || Last.Z >= 1)
            {
                return;
            }
            Vector2 From = new Vector2(First.X, First.Y);
            Vector2 Delta = new Vector2(Last.X - First.X, Last.Y - First.Y);
            Batch.Draw(GameScreen.sprPixel, From, null, Ink, MathF.Atan2(Delta.Y, Delta.X), Vector2.Zero, new Vector2(Delta.Length() + 1f, 2f), SpriteEffects.None, 0f);
        }

        internal static void WorldCircle(CustomSpriteBatch Batch, Viewport Pane, Matrix Camera, Matrix Lens, Vector3 At, float Radius, Color Ink)
        {
            Vector3 Previous = At + Vector3.UnitX * Radius;
            for (int S = 1; S <= 48; S++)
            {
                float Angle = MathHelper.TwoPi * S / 48f;
                Vector3 Next = At + new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f) * Radius;
                WorldLine(Batch, Pane, Camera, Lens, Previous, Next, Ink);
                Previous = Next;
            }
        }

        internal void DrawBoxSelection(CustomSpriteBatch Batch, Rectangle Box)
        {
            Color Border = new Color(114, 215, 180);
            Fill(Batch, Box, new Color(38, 102, 83, 84));
            Fill(Batch, new Rectangle(Box.Left, Box.Top, Box.Width, 1), Border);
            Fill(Batch, new Rectangle(Box.Left, Box.Bottom - 1, Box.Width, 1), Border);
            Fill(Batch, new Rectangle(Box.Left, Box.Top, 1, Box.Height), Border);
            Fill(Batch, new Rectangle(Box.Right - 1, Box.Top, 1, Box.Height), Border);
        }

        // The text field just laid out takes the keyboard.
        void FocusLastButton()
        {
            FocusBounds = ListButtons[ListButtons.Count - 1].Bounds;
        }

        // A bright bar down the left edge of a selected button, so selection does not rely on the background color alone.
        static void DrawActiveStripe(CustomSpriteBatch Batch, Rectangle Bounds)
        {
            Fill(Batch, new Rectangle(Bounds.X, Bounds.Y, 3, Bounds.Height), new Color(196, 255, 228));
        }

        // A two-pixel outline just outside the box.
        static void DrawFrame(CustomSpriteBatch Batch, Rectangle Box, Color Color)
        {
            Fill(Batch, new Rectangle(Box.X - 2, Box.Y - 2, Box.Width + 4, 2), Color);
            Fill(Batch, new Rectangle(Box.X - 2, Box.Bottom, Box.Width + 4, 2), Color);
            Fill(Batch, new Rectangle(Box.X - 2, Box.Y, 2, Box.Height), Color);
            Fill(Batch, new Rectangle(Box.Right, Box.Y, 2, Box.Height), Color);
        }

        internal static void Fill(CustomSpriteBatch Batch, Rectangle Box, Color Color)
        {
            if (Box.Width > 0 && Box.Height > 0)
            {
                Batch.Draw(GameScreen.sprPixel, Box, Color);
            }
        }

        internal static void Label(CustomSpriteBatch Batch, string Text, int X, int Y, int Width, Color Color)
        {
            if (string.IsNullOrEmpty(Text) || Width < 4)
            {
                return;
            }
            const float Scale = .92f;
            if (TextHelper.fntShadowFont.MeasureString(Text).X * Scale > Width)
            {
                int Length = Text.Length;
                while (Length > 0 && TextHelper.fntShadowFont.MeasureString(Text.Substring(0, Length) + "...").X * Scale > Width)
                {
                    Length--;
                }
                Text = Text.Substring(0, Length) + "...";
            }
            TextHelper.DrawText(Batch, Text, new Vector2(X, Y), Color, Scale);
        }
    }
}
