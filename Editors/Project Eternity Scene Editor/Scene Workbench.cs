using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Vector2 = Microsoft.Xna.Framework.Vector2;
using Vector3 = Microsoft.Xna.Framework.Vector3;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Scene;
using ProjectEternity.Editors.AnimationEditor;

namespace ProjectEternity.Editors.SceneEditor
{
    public sealed class SceneWorkbench : BaseEditor
    {
        private const string DefaultPreviewPlayerName = "Story Player";
        private const string FreeViewCaption = "Free view";
        private const string GameCaption = "Show in game";
        private const string NoSelectionCaption = "Select a timeline entry (Ctrl + click or Shift + drag for several)";
        private const int PreviewReloadDelay = 350;
        private const int FileCheckDelay = 1000;
        private const int DefaultPageLength = 120;
        // Listing the common settings of more entries takes too long.
        private const int MostEntriesWithSettings = 3000;
        private CinematicScene Scene;
        private readonly CinematicPreview Preview;
        private readonly TabControl TimelineTabs;
        // The boxes of the scene and of its answers.
        private readonly SceneBoxTab BoxTab;
        // Every track of the whole scene.
        private readonly SceneWorkbenchTimeline MainTimeline;
        private readonly TabPage TracksTab;
        // The answers of the player the scene is shown through. The current frame is counted along them.
        private readonly SceneShownPath ShownPath;
        // The scene the preview went on to, as its file holds it, while it still plays that one; null once it plays the open scene.
        private SceneShownPath PlayedPath;
        private readonly ContextMenuStrip CameraMenu;
        private readonly ToolStripMenuItem CameraMenuFrameLabel;
        private readonly ToolStripMenuItem AddCameraMenuItem;
        private readonly ToolStripMenuItem SwitchCameraMenu;
        private readonly Dictionary<TabPage, SceneWorkbenchTimeline> DicTimelineByTab;
        private readonly Dictionary<object, TabPage> DicTabByClip;
        private readonly PropertyGrid Inspector;
        private readonly Label SelectionTitle;
        private readonly ToolStripStatusLabel PlaybackStatus;
        private readonly ToolStripStatusLabel GameStatus;
        private readonly Label LengthCaption;
        private readonly NumericUpDown SceneLength;
        private readonly TextBox NextSceneBox;
        private readonly TextBox PreviewPlayerName;
        private readonly Label PreviewPlayerAppearance;
        private readonly FlowLayoutPanel SelectionCommands;
        private readonly Button OpenClipButton;
        private readonly Button DeleteEntryButton;
        private readonly Button BrowseEntryButton;
        private readonly Panel DialoguePanel;
        private readonly ComboBox PagePicker;
        private readonly TextBox PageText;
        private readonly PropertyGrid PageProperties;
        private readonly ListBox StageModels;
        private readonly Timer PreviewTimer;
        private readonly Stopwatch PreviewClock;
        private readonly Stopwatch EditClock;
        private readonly Stopwatch FileClock;
        // When the file was written as the workbench last read or saved it, and as it last looked at it.
        private DateTime ReadFileTime;
        private DateTime SeenFileTime;
        private string PreviewPlayerModelPath;
        private string PreviewPlayerPortraitPath;
        private SceneWorkbenchTimeline SelectedTimeline;
        private SceneDialogue SelectedDialogue;
        private SceneDialoguePage SelectedPage;
        private readonly Dictionary<SceneDialoguePage, SceneDialogue> DicDialogueByOpenPage;
        // What the shown tab was opened for: a dialogue page, a box or a clip. Null on the tabs that are always there.
        private object OpenClip;
        // The same when it is a page or a box; null otherwise.
        private SceneDialoguePage OpenPage;
        private SceneBox OpenBox;
        private int PageFrame;
        private SceneWorkbenchTimeline CameraMenuTimeline;
        private bool Playing;
        private bool PreviewNeedsReload;
        private bool HasUnsavedEdits;
        // Undo steps of the open scene. Typing waits for a pause so one step holds more than a letter.
        private SceneHistory History;
        private bool TypingRecorded;
        private readonly Dictionary<string, SceneEvent> DicSceneEventByType;
        private readonly Button UndoButton;
        private readonly Button RedoButton;
        private readonly Button ChooseNameButton;
        private readonly Button FreeViewButton;
        private readonly Button GameButton;
        // The game only shows one scene at a time: that of the workbench that asked for it last.
        private static SceneWorkbench WorkbenchInGame;
        private readonly ContextMenuStrip NameMenu;
        // What the mouse moves in the preview, from the press of the button to its release: an object, its rotation or the camera.
        private SceneObjectDrag ObjectDrag;
        private SceneObjectTurn ObjectTurn;
        private SceneCameraDrag CameraDrag;
        private string DraggedObjectName;
        private Point DragStart;
        private bool DragMoved;
        // The copied timeline entries or box, alone in a scene; every open workbench can paste them.
        private static byte[] ArrayCopiedSnapshot;
        private static readonly HashSet<string> SetCopiedEventType = new HashSet<string>();
        private int CurrentFrame;
        private int CameraMenuFrame;
        private string NewCameraName;

        public SceneWorkbench()
        {
            Scene = SceneBoxSplitter.CreateBoxedScene(new CinematicScene());
            ShownPath = new SceneShownPath(Scene);
            DicSceneEventByType = CinematicScene.LoadAllSceneEvents();
            History = new SceneHistory(Scene, DicSceneEventByType);
            TypingRecorded = true;
            NameMenu = new ContextMenuStrip();
            PreviewPlayerModelPath = string.Empty;
            PreviewPlayerPortraitPath = string.Empty;
            NewCameraName = string.Empty;
            Text = "Scene Workbench";
            ClientSize = new Size(1390, 850);
            MinimumSize = new Size(980, 680);

            PreviewClock = new Stopwatch();
            EditClock = new Stopwatch();
            FileClock = new Stopwatch();
            PreviewTimer = new Timer();
            PreviewTimer.Interval = 16;
            PreviewTimer.Tick += UpdatePreview;
            Preview = new CinematicPreview();
            Preview.Dock = DockStyle.Fill;
            Preview.MouseDown += PressPreview;
            Preview.MouseMove += MovePreviewMouse;
            Preview.MouseUp += ReleasePreview;
            Preview.MouseCaptureChanged += ReleasePreviewCapture;
            Preview.MouseWheel += TurnPreviewWheel;
            TimelineTabs = new TabControl();
            TimelineTabs.Dock = DockStyle.Fill;
            DicTimelineByTab = new Dictionary<TabPage, SceneWorkbenchTimeline>();
            DicTabByClip = new Dictionary<object, TabPage>();
            DicDialogueByOpenPage = new Dictionary<SceneDialoguePage, SceneDialogue>();

            CameraMenu = new ContextMenuStrip();
            CameraMenuFrameLabel = new ToolStripMenuItem();
            CameraMenuFrameLabel.Enabled = false;
            CameraMenu.Items.Add(CameraMenuFrameLabel);
            AddCameraMenuItem = new ToolStripMenuItem();
            AddCameraMenuItem.Click += AddCameraFromMenu;
            CameraMenu.Items.Add(AddCameraMenuItem);
            SwitchCameraMenu = new ToolStripMenuItem("Switch to existing camera");
            SwitchCameraMenu.DropDownItemClicked += SwitchCameraFromMenu;
            CameraMenu.Items.Add(SwitchCameraMenu);

            BoxTab = new SceneBoxTab(ShownPath);
            BoxTab.SelectionChanged += SelectBox;
            BoxTab.FrameChanged += ScrubBoxes;
            BoxTab.BoxOpened += OpenSelectedBox;
            BoxTab.TracksOpened += OpenSelectedTracks;
            BoxTab.BoxStretched += StretchBox;
            BoxTab.BoxesEdited += ShowEditedBoxes;
            BoxTab.CuePressed += SelectCue;
            BoxTab.CueOpened += OpenCue;
            BoxTab.DeleteRequested += DeleteBoxOrCue;
            BoxTab.CopyRequested += CopyEntry;
            BoxTab.PasteRequested += PasteEntry;
            BoxTab.SceneOpened += OpenAnswerScene;
            BoxTab.LineRequested += AddLine;
            BoxTab.StartFixRequested += FixBoxStart;
            BoxTab.AnswerRequested += AddAnswer;
            BoxTab.SceneRequested += ChooseAnswerScene;
            BoxTab.StoryAnswerRequested += ChooseStoryAnswer;
            BoxTab.StoryChanged += ChangeStory;
            BoxTab.AnswersEdited += MarkAnswersEdited;
            BoxTab.AnswerTyped += MarkAnswerTyped;
            TimelineTabs.TabPages.Add(BoxTab);

            Panel MainTimelineScroll = CreateTimelineScroll();
            MainTimeline = new SceneWorkbenchTimeline(GetSceneTracks(), ShownPath.Route.FrameCount, null, MainTimelineScroll, ShownPath);
            TracksTab = AddTimelineTab("All tracks", MainTimeline, MainTimelineScroll, null);
            // The boxes and the tracks of the whole scene share one selection.
            DicTimelineByTab.Add(BoxTab, MainTimeline);
            SelectedTimeline = MainTimeline;

            StageModels = new ListBox();
            StageModels.Dock = DockStyle.Fill;
            StageModels.SelectedIndexChanged += SelectStageModel;
            TabPage StageTab = new TabPage("Stage");
            StageTab.Controls.Add(StageModels);
            FlowLayoutPanel StageCommands = CreateCommandBar();
            AddButton(StageCommands, "Add model", AddStageModel);
            AddButton(StageCommands, "Add world model", AddWorldModel);
            AddButton(StageCommands, "Remove model", RemoveStageModel);
            AddButton(StageCommands, "Fog settings", ShowFog);
            FlowLayoutPanel PreviewPlayerCommands = CreateCommandBar();
            PreviewPlayerCommands.Controls.Add(CreateBarLabel("Preview player", 0));
            PreviewPlayerName = new TextBox();
            PreviewPlayerName.Text = DefaultPreviewPlayerName;
            PreviewPlayerName.Width = 150;
            PreviewPlayerName.TextChanged += ChangePreviewPlayerName;
            PreviewPlayerCommands.Controls.Add(PreviewPlayerName);
            AddButton(PreviewPlayerCommands, "Model", ChoosePreviewPlayerModel);
            AddButton(PreviewPlayerCommands, "Portrait", ChoosePreviewPlayerPortrait);
            AddButton(PreviewPlayerCommands, "Reset", ResetPreviewPlayer);
            PreviewPlayerAppearance = CreateBarLabel(string.Empty, 6);
            PreviewPlayerCommands.Controls.Add(PreviewPlayerAppearance);
            ShowPreviewPlayerAppearance();
            StageTab.Controls.Add(PreviewPlayerCommands);
            StageTab.Controls.Add(StageCommands);
            TimelineTabs.TabPages.Add(StageTab);

            SplitContainer PreviewLayout = new SplitContainer();
            PreviewLayout.Dock = DockStyle.Fill;
            PreviewLayout.Orientation = Orientation.Horizontal;
            PreviewLayout.Size = new Size(1020, 790);
            PreviewLayout.SplitterDistance = 482;
            PreviewLayout.Panel1.Controls.Add(Preview);
            PreviewLayout.Panel2.Controls.Add(TimelineTabs);

            SelectionTitle = new Label();
            SelectionTitle.Text = NoSelectionCaption;
            SelectionTitle.Dock = DockStyle.Top;
            SelectionTitle.Height = 39;
            SelectionTitle.Padding = new Padding(10, 10, 0, 0);
            Inspector = new PropertyGrid();
            Inspector.Dock = DockStyle.Fill;
            Inspector.ToolbarVisible = false;
            Inspector.PropertyValueChanged += ChangeProperty;
            SelectionCommands = CreateCommandBar();
            SelectionCommands.Visible = false;
            BrowseEntryButton = AddButton(SelectionCommands, "Browse asset", BrowseInspectorAsset);
            ChooseNameButton = AddButton(SelectionCommands, "Choose name", ShowNameMenu);
            OpenClipButton = AddButton(SelectionCommands, "Open clip tab", OpenSelectedClipTab);
            DeleteEntryButton = AddButton(SelectionCommands, "Delete entry", DeleteEntry);

            DialoguePanel = new Panel();
            DialoguePanel.Dock = DockStyle.Top;
            DialoguePanel.Height = 330;
            DialoguePanel.Visible = false;
            FlowLayoutPanel PageCommands = CreateCommandBar();
            PagePicker = new ComboBox();
            PagePicker.Width = 82;
            PagePicker.DropDownStyle = ComboBoxStyle.DropDownList;
            PagePicker.SelectedIndexChanged += SelectDialoguePage;
            PageCommands.Controls.Add(PagePicker);
            AddButton(PageCommands, "Add page", AddDialoguePage);
            AddButton(PageCommands, "Remove page", RemoveDialoguePage);
            AddButton(PageCommands, "Page timeline", OpenPageTimeline);
            PageText = new TextBox();
            PageText.Dock = DockStyle.Top;
            PageText.Height = 122;
            PageText.Multiline = true;
            PageText.ScrollBars = ScrollBars.Vertical;
            PageText.TextChanged += ChangeDialogueText;
            PageProperties = new PropertyGrid();
            PageProperties.Dock = DockStyle.Fill;
            PageProperties.ToolbarVisible = false;
            PageProperties.HelpVisible = false;
            PageProperties.PropertyValueChanged += ChangeProperty;
            FlowLayoutPanel PageAssets = CreateCommandBar();
            AddButton(PageAssets, "Browse page asset", BrowsePageAsset);
            AddButton(PageAssets, "Mouth keys from voice", WriteMouthKeys);
            AddButton(PageAssets, "Add answer", AddAnswer);
            DialoguePanel.Controls.Add(PageProperties);
            DialoguePanel.Controls.Add(PageAssets);
            DialoguePanel.Controls.Add(PageText);
            DialoguePanel.Controls.Add(PageCommands);

            SplitContainer Workspace = new SplitContainer();
            Workspace.Dock = DockStyle.Fill;
            Workspace.Size = new Size(1390, 790);
            Workspace.SplitterDistance = 1015;
            Workspace.Panel2MinSize = 300;
            Workspace.Panel1.Controls.Add(PreviewLayout);
            Workspace.Panel2.Controls.Add(Inspector);
            Workspace.Panel2.Controls.Add(DialoguePanel);
            Workspace.Panel2.Controls.Add(SelectionCommands);
            Workspace.Panel2.Controls.Add(SelectionTitle);
            Controls.Add(Workspace);

            FlowLayoutPanel Toolbar = CreateCommandBar();
            Toolbar.Padding = new Padding(7, 4, 7, 4);
            AddButton(Toolbar, "Save", Save);
            UndoButton = AddButton(Toolbar, "Undo", Undo);
            RedoButton = AddButton(Toolbar, "Redo", Redo);
            ShowHistoryButtons();
            AddButton(Toolbar, "Play", Play);
            AddButton(Toolbar, "Pause", Pause);
            AddButton(Toolbar, "Continue", Continue);
            FreeViewButton = AddButton(Toolbar, FreeViewCaption, ToggleFreeView);
            GameButton = AddButton(Toolbar, GameCaption, ToggleGame);
            LengthCaption = CreateBarLabel(string.Empty, 12);
            Toolbar.Controls.Add(LengthCaption);
            SceneLength = new NumericUpDown();
            SceneLength.Minimum = 1;
            SceneLength.Maximum = 36000;
            SceneLength.Width = 72;
            ShowLength();
            SceneLength.ValueChanged += ChangeSceneLength;
            Toolbar.Controls.Add(SceneLength);
            Toolbar.Controls.Add(CreateBarLabel("Next scene", 12));
            NextSceneBox = new TextBox();
            NextSceneBox.Width = 280;
            NextSceneBox.ReadOnly = true;
            NextSceneBox.Text = Scene.NextScene.ScenePath;
            Toolbar.Controls.Add(NextSceneBox);
            AddButton(Toolbar, "Choose", ChooseNextScene);
            AddButton(Toolbar, "Clear", ClearNextScene);
            AddButton(Toolbar, "Open", OpenNextScene);
            Controls.Add(Toolbar);

            StatusStrip PlaybackStatusStrip = new StatusStrip();
            PlaybackStatusStrip.SizingGrip = false;
            PlaybackStatus = new ToolStripStatusLabel("Frame 0");
            PlaybackStatus.Spring = true;
            PlaybackStatus.TextAlign = ContentAlignment.MiddleLeft;
            PlaybackStatusStrip.Items.Add(PlaybackStatus);
            GameStatus = new ToolStripStatusLabel(string.Empty);
            PlaybackStatusStrip.Items.Add(GameStatus);
            Controls.Add(PlaybackStatusStrip);
            TimelineTabs.SelectedIndexChanged += ChangeTimelineTab;
        }

        public SceneWorkbench(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                Scene.ListBox[0].Timeline.ListCameraCut.Add(new SceneCameraCut());
                SaveItem(FilePath, FilePath);
            }

            ShowScene(SceneBoxSplitter.CreateBoxedScene(new CinematicScene(FilePath)));
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathScenes }, "Scenes/", new string[] { ".pes" }, typeof(SceneWorkbench))
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName)
        {
            Scene.Save(ItemPath);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Preview.Preload();
            LoadPreview(CurrentFrame);
            ShowFrame();
            PreviewClock.Start();
            FileClock.Start();
            PreviewTimer.Start();
        }

        private void ShowScene(CinematicScene ShownScene)
        {
            ShownPath.SceneName = SceneShownPath.GetSceneName(GetContentRelativePath(FilePath));
            ShownPath.Read(ShownScene);
            ReplaceScene(ShownScene);
            History = new SceneHistory(Scene, DicSceneEventByType);
            TypingRecorded = true;
            HasUnsavedEdits = false;
            ReadFileTime = File.GetLastWriteTimeUtc(FilePath);
            ShowHistoryButtons();
            Preview.ForgetFreeView();
            ShowFreeViewButton();
        }

        private void ReplaceScene(CinematicScene ShownScene)
        {
            Scene = ShownScene;
            Text = Path.GetFileNameWithoutExtension(FilePath) + " — Scene Workbench";
            ShowBoxes();
            MainTimeline.ReplaceTracks(GetSceneTracks());
            foreach (object Clip in new List<object>(DicTabByClip.Keys))
            {
                SceneBox Box = Clip as SceneBox;
                if (Box == null || !ShownPath.Holds(Box))
                {
                    CloseClipTab(Clip);
                }
            }

            RefreshStageList();
            if (SelectedTimeline == null)
            {
                SelectStageModel(this, EventArgs.Empty);
            }
            else
            {
                ShowSelection(null, NoSelectionCaption);
            }

            ShowLength();
            NextSceneBox.Text = Scene.NextScene.ScenePath;
        }

        /// <summary>
        /// The tracks of everything the scene plays, with the answers it is shown through.
        /// </summary>
        private List<SceneWorkbenchTrack> GetSceneTracks()
        {
            SceneRouteEntries RouteEntries = new SceneRouteEntries(ShownPath);
            return SceneRouteTrack.LinkTracks(ShownPath, RouteEntries, GetTimelineTracks(RouteEntries.GatheredScene, true));
        }

        /// <summary>
        /// The tracks of a box, or those of the whole scene with what sets its stage.
        /// </summary>
        private List<SceneWorkbenchTrack> GetTimelineTracks(CinematicScene TrackScene, bool WholeScene)
        {
            List<SceneWorkbenchTrack> ListSceneTrack = new List<SceneWorkbenchTrack>();
            ListSceneTrack.Add(new SceneWorkbenchTrack("Camera changes", TrackScene.ListCameraCut, typeof(SceneCameraCut), Color.SkyBlue, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Dialogue", TrackScene.ListDialogue, typeof(SceneDialogue), Color.Goldenrod, nameof(SceneDialogue.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Audio", TrackScene.ListAudio, typeof(SceneAudio), Color.LightGreen, nameof(SceneAudio.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Videos", TrackScene.ListVideo, typeof(SceneVideo), Color.SteelBlue, string.Empty));
            AddStageObjectTracks(ListSceneTrack, TrackScene, WholeScene);
            AddCameraTracks(ListSceneTrack, TrackScene);
            ListSceneTrack.Add(new SceneWorkbenchTrack("Lighting", TrackScene.ListLight, typeof(SceneLight), Color.Khaki, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Point lights", TrackScene.ListPointLight, typeof(ScenePointLight), Color.Orange, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Fades", TrackScene.ListFade, typeof(SceneFade), Color.Gainsboro, nameof(SceneFade.Duration)));
            ListSceneTrack.Add(CreateColorTrack(TrackScene));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Camera shake", TrackScene.ListShake, typeof(SceneShake), Color.Salmon, nameof(SceneShake.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Light dimming", TrackScene.ListLightingTransition, typeof(SceneLightingTransition), Color.Khaki, nameof(SceneLightingTransition.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Signal waits", TrackScene.ListSignalWait, typeof(SceneSignalWait), Color.Cyan, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Transparency", TrackScene.ListTransparency, typeof(SceneTransparency), Color.MediumPurple, string.Empty));
            return ListSceneTrack;
        }

        private List<SceneWorkbenchTrack> GetPageTracks(CinematicScene PageMotion)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.StageObject;
            List<SceneWorkbenchTrack> ListPageTrack = new List<SceneWorkbenchTrack>();
            ListPageTrack.Add(new SceneWorkbenchTrack("Camera changes", PageMotion.ListCameraCut, typeof(SceneCameraCut), Color.SkyBlue, string.Empty));
            ListPageTrack.Add(new SceneWorkbenchTrack("Audio", PageMotion.ListAudio, typeof(SceneAudio), Color.LightGreen, nameof(SceneAudio.Duration)));
            ListPageTrack.Add(CreateColorTrack(PageMotion));
            HashSet<string> SetStageModelName = GetStageModelNames();
            SortedSet<string> SetStageObjectName = GetStageObjectNames();
            SetStageObjectName.UnionWith(SetStageModelName);
            SetStageObjectName.UnionWith(GetAnimationNames());
            foreach (string StageObjectName in SetStageObjectName)
            {
                ListPageTrack.Add(new SceneWorkbenchTrack(Group, StageObjectName));
                AddTransformTracks(ListPageTrack, PageMotion, StageObjectName);
                if (SetStageModelName.Contains(StageObjectName))
                {
                    AddModelClipTrack(ListPageTrack, PageMotion, StageObjectName);
                    AddFaceTracks(ListPageTrack, PageMotion, StageObjectName);
                }
            }

            AddCameraTracks(ListPageTrack, PageMotion);
            return ListPageTrack;
        }

        private static SceneWorkbenchTrack CreateColorTrack(CinematicScene TrackScene)
        {
            return new SceneWorkbenchTrack("Colors", TrackScene.ListColorGrade, typeof(SceneColorGrade), Color.Orchid, nameof(SceneColorGrade.BlendFrames));
        }

        private static void AddTransformTracks(List<SceneWorkbenchTrack> ListTrack, CinematicScene TrackScene, string ObjectName)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.StageObject;
            ListTrack.Add(new SceneWorkbenchTrack("Position", TrackScene.ListPosition, typeof(ScenePositionKey), Color.LightSkyBlue, string.Empty, Group, ObjectName, nameof(SceneVectorKey.ObjectName)));
            ListTrack.Add(new SceneWorkbenchTrack("Rotation", TrackScene.ListRotation, typeof(SceneRotation), Color.Coral, string.Empty, Group, ObjectName, nameof(SceneRotation.ObjectName)));
            ListTrack.Add(new SceneWorkbenchTrack("Scale", TrackScene.ListScale, typeof(SceneScaleKey), Color.LightBlue, string.Empty, Group, ObjectName, nameof(SceneVectorKey.ObjectName)));
        }

        private static void AddModelClipTrack(List<SceneWorkbenchTrack> ListTrack, CinematicScene TrackScene, string ModelName)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.StageObject;
            ListTrack.Add(new SceneWorkbenchTrack("Model clips", TrackScene.ListModelClip, typeof(SceneModelClip), Color.MediumAquamarine, nameof(SceneModelClip.EndFrame), Group, ModelName, nameof(SceneModelClip.ModelName)));
            ListTrack.Add(new SceneWorkbenchTrack("Gestures", TrackScene.ListGesture, typeof(SceneGesture), Color.Khaki, nameof(SceneGesture.Duration), Group, ModelName, nameof(SceneGesture.ModelName)));
        }

        private static void AddFaceTracks(List<SceneWorkbenchTrack> ListTrack, CinematicScene TrackScene, string ModelName)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.StageObject;
            ListTrack.Add(new SceneWorkbenchTrack("Textures", TrackScene.ListTexture, typeof(SceneTexture), Color.PaleGreen, string.Empty, Group, ModelName, nameof(SceneTexture.ModelName)));
            ListTrack.Add(new SceneWorkbenchTrack("Mouth", TrackScene.ListMouthKey, typeof(SceneMouthKey), Color.HotPink, string.Empty, Group, ModelName, nameof(SceneMouthKey.ModelName)));
        }

        private SortedSet<string> GetStageObjectNames()
        {
            SortedSet<string> SetStageObjectName = new SortedSet<string>(StringComparer.Ordinal);
            foreach (SceneModel StageModel in Scene.ListModel)
            {
                SetStageObjectName.Add(StageModel.Name);
            }

            foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
            {
                SetStageObjectName.Add(WorldModel.Name);
            }

            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneVectorKey PositionKey in SceneTimeline.ListPosition)
                {
                    SetStageObjectName.Add(PositionKey.ObjectName);
                }

                foreach (SceneRotation RotationKey in SceneTimeline.ListRotation)
                {
                    SetStageObjectName.Add(RotationKey.ObjectName);
                }

                foreach (SceneVectorKey ScaleKey in SceneTimeline.ListScale)
                {
                    SetStageObjectName.Add(ScaleKey.ObjectName);
                }
            }

            return SetStageObjectName;
        }

        private HashSet<string> GetStageModelNames()
        {
            HashSet<string> SetStageModelName = new HashSet<string>(StringComparer.Ordinal);
            foreach (SceneModel StageModel in Scene.ListModel)
            {
                SetStageModelName.Add(StageModel.Name);
            }

            foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
            {
                SetStageModelName.Add(WorldModel.Name);
            }

            foreach (SceneMouthTexture MouthTexture in Scene.ListMouthTexture)
            {
                SetStageModelName.Add(MouthTexture.ModelName);
            }

            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                AddModelNames(SetStageModelName, SceneTimeline);
            }

            return SetStageModelName;
        }

        private static void AddModelNames(HashSet<string> SetModelName, CinematicScene NamedScene)
        {
            foreach (SceneTexture TextureKey in NamedScene.ListTexture)
            {
                SetModelName.Add(TextureKey.ModelName);
            }

            foreach (SceneMouthKey MouthKey in NamedScene.ListMouthKey)
            {
                SetModelName.Add(MouthKey.ModelName);
            }

            foreach (SceneMaterialUvKey MaterialUvKey in NamedScene.ListMaterialUv)
            {
                SetModelName.Add(MaterialUvKey.ModelName);
            }

            foreach (SceneModelClip ModelClip in NamedScene.ListModelClip)
            {
                SetModelName.Add(ModelClip.ModelName);
            }

            foreach (SceneGesture Gesture in NamedScene.ListGesture)
            {
                SetModelName.Add(Gesture.ModelName);
            }

            foreach (SceneObjectFog ObjectFogKey in NamedScene.ListObjectFog)
            {
                SetModelName.Add(ObjectFogKey.ModelName);
            }

            foreach (SceneShadow ShadowKey in NamedScene.ListShadow)
            {
                SetModelName.Add(ShadowKey.ModelName);
            }
        }

        private HashSet<string> GetAnimationNames()
        {
            HashSet<string> SetAnimationName = new HashSet<string>(StringComparer.Ordinal);
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneAnimation AnimationClip in SceneTimeline.ListAnimation)
                {
                    SetAnimationName.Add(AnimationClip.Name);
                }
            }

            return SetAnimationName;
        }

        private HashSet<string> GetOverlayNames()
        {
            HashSet<string> SetOverlayName = new HashSet<string>(StringComparer.Ordinal);
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneOverlay OverlayPlacement in SceneTimeline.ListOverlay)
                {
                    SetOverlayName.Add(OverlayPlacement.Name);
                }
            }

            return SetOverlayName;
        }

        private HashSet<string> GetOpacityTargetNames()
        {
            HashSet<string> SetOpacityTargetName = new HashSet<string>(StringComparer.Ordinal);
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneOpacity OpacityKey in SceneTimeline.ListOpacity)
                {
                    SetOpacityTargetName.Add(OpacityKey.ObjectName);
                }
            }

            return SetOpacityTargetName;
        }

        private void AddStageObjectTracks(List<SceneWorkbenchTrack> ListSceneTrack, CinematicScene TrackScene, bool WholeScene)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.StageObject;
            HashSet<string> SetStageModelName = GetStageModelNames();
            HashSet<string> SetAnimationName = GetAnimationNames();
            HashSet<string> SetOverlayName = GetOverlayNames();
            SortedSet<string> SetStageObjectName = GetStageObjectNames();
            SetStageObjectName.UnionWith(SetStageModelName);
            SetStageObjectName.UnionWith(SetAnimationName);
            SortedSet<string> SetObjectGroupName = new SortedSet<string>(SetStageObjectName, StringComparer.Ordinal);
            SetObjectGroupName.UnionWith(SetOverlayName);
            SetObjectGroupName.UnionWith(GetOpacityTargetNames());
            foreach (string ObjectGroupName in SetObjectGroupName)
            {
                ListSceneTrack.Add(new SceneWorkbenchTrack(Group, ObjectGroupName));
                if (SetAnimationName.Contains(ObjectGroupName))
                {
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Animation clips", TrackScene.ListAnimation, typeof(SceneAnimation), Color.Plum, nameof(SceneAnimation.StopFrame), Group, ObjectGroupName, nameof(SceneAnimation.Name)));
                }

                if (SetOverlayName.Contains(ObjectGroupName))
                {
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Overlay placements", TrackScene.ListOverlay, typeof(SceneOverlay), Color.LightSkyBlue, string.Empty, Group, ObjectGroupName, nameof(SceneOverlay.Name)));
                }

                if (SetStageObjectName.Contains(ObjectGroupName))
                {
                    AddTransformTracks(ListSceneTrack, TrackScene, ObjectGroupName);
                }

                ListSceneTrack.Add(new SceneWorkbenchTrack("Opacity", TrackScene.ListOpacity, typeof(SceneOpacity), Color.MediumVioletRed, string.Empty, Group, ObjectGroupName, nameof(SceneOpacity.ObjectName)));
                if (SetStageModelName.Contains(ObjectGroupName))
                {
                    AddFaceTracks(ListSceneTrack, TrackScene, ObjectGroupName);
                    if (WholeScene)
                    {
                        ListSceneTrack.Add(new SceneWorkbenchTrack("Mouth textures", Scene.ListMouthTexture, typeof(SceneMouthTexture), Color.Pink, string.Empty, Group, ObjectGroupName, nameof(SceneMouthTexture.ModelName)));
                    }

                    ListSceneTrack.Add(new SceneWorkbenchTrack("Material UV", TrackScene.ListMaterialUv, typeof(SceneMaterialUvKey), Color.Aqua, string.Empty, Group, ObjectGroupName, nameof(SceneMaterialUvKey.ModelName)));
                    AddModelClipTrack(ListSceneTrack, TrackScene, ObjectGroupName);
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Object fog", TrackScene.ListObjectFog, typeof(SceneObjectFog), Color.LightSlateGray, string.Empty, Group, ObjectGroupName, nameof(SceneObjectFog.ModelName)));
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Shadow", TrackScene.ListShadow, typeof(SceneShadow), Color.DimGray, string.Empty, Group, ObjectGroupName, nameof(SceneShadow.ModelName)));
                }
            }
        }

        private SortedSet<string> GetCameraNames()
        {
            SortedSet<string> SetCameraName = new SortedSet<string>(StringComparer.Ordinal);
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneCameraCut CameraChange in SceneTimeline.ListCameraCut)
                {
                    SetCameraName.Add(CameraChange.CameraName);
                }

                foreach (SceneVectorKey PositionKey in SceneTimeline.ListCameraPosition)
                {
                    SetCameraName.Add(PositionKey.ObjectName);
                }

                foreach (SceneVectorKey TargetKey in SceneTimeline.ListCameraTarget)
                {
                    SetCameraName.Add(TargetKey.ObjectName);
                }

                foreach (SceneCameraLens LensKey in SceneTimeline.ListCameraLens)
                {
                    SetCameraName.Add(LensKey.CameraName);
                }

                foreach (SceneCameraRoll RollKey in SceneTimeline.ListCameraRoll)
                {
                    SetCameraName.Add(RollKey.CameraName);
                }

                foreach (SceneCameraFollow FollowCue in SceneTimeline.ListCameraFollow)
                {
                    SetCameraName.Add(FollowCue.CameraName);
                }

                foreach (SceneCameraFocus FocusCue in SceneTimeline.ListCameraFocus)
                {
                    SetCameraName.Add(FocusCue.CameraName);
                }
            }

            return SetCameraName;
        }

        private void AddCameraTracks(List<SceneWorkbenchTrack> ListSceneTrack, CinematicScene TrackScene)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.Camera;
            foreach (string CameraName in GetCameraNames())
            {
                ListSceneTrack.Add(new SceneWorkbenchTrack(Group, CameraName));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Position", TrackScene.ListCameraPosition, typeof(SceneCameraPositionKey), Color.MediumAquamarine, string.Empty, Group, CameraName, nameof(SceneVectorKey.ObjectName)));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Target", TrackScene.ListCameraTarget, typeof(SceneCameraTargetKey), Color.MediumOrchid, string.Empty, Group, CameraName, nameof(SceneVectorKey.ObjectName)));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Lens", TrackScene.ListCameraLens, typeof(SceneCameraLens), Color.Khaki, string.Empty, Group, CameraName, nameof(SceneCameraLens.CameraName)));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Roll", TrackScene.ListCameraRoll, typeof(SceneCameraRoll), Color.LightPink, string.Empty, Group, CameraName, nameof(SceneCameraRoll.CameraName)));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Follow", TrackScene.ListCameraFollow, typeof(SceneCameraFollow), Color.LightGreen, nameof(SceneCameraFollow.BlendFrames), Group, CameraName, nameof(SceneCameraFollow.CameraName)));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Focus", TrackScene.ListCameraFocus, typeof(SceneCameraFocus), Color.LightSalmon, nameof(SceneCameraFocus.BlendFrames), Group, CameraName, nameof(SceneCameraFocus.CameraName)));
            }
        }

        private void ShowCameraMenu(object sender, MouseEventArgs e)
        {
            CameraMenuTimeline = SelectedTimeline;
            CameraMenuFrame = CameraMenuTimeline.GetCameraMenuFrame(e.X);
            SortedSet<string> SetCameraName = GetCameraNames();
            int CameraNumber = 1;
            while (SetCameraName.Contains("Camera " + CameraNumber))
            {
                CameraNumber++;
            }

            NewCameraName = "Camera " + CameraNumber;
            CameraMenuFrameLabel.Text = "Frame " + CameraMenuTimeline.GetFrameName(CameraMenuFrame);
            AddCameraMenuItem.Text = "Add camera (" + NewCameraName + ") and switch here";
            while (SwitchCameraMenu.DropDownItems.Count > 0)
            {
                SwitchCameraMenu.DropDownItems[0].Dispose();
            }

            foreach (string CameraName in SetCameraName)
            {
                string CameraLabel = CameraName;
                if (CameraLabel.Length == 0)
                {
                    CameraLabel = "Unnamed camera";
                }

                ToolStripItem SwitchCameraItem = SwitchCameraMenu.DropDownItems.Add(CameraLabel);
                SwitchCameraItem.Name = CameraName;
            }

            SwitchCameraMenu.Visible = SetCameraName.Count > 0;
            CameraMenu.Show(CameraMenuTimeline, e.Location);
        }

        private void AddCameraFromMenu(object sender, EventArgs e)
        {
            AddCamera(NewCameraName, CameraMenuFrame);
        }

        private void SwitchCameraFromMenu(object sender, ToolStripItemClickedEventArgs e)
        {
            SetCameraChange(e.ClickedItem.Name, CameraMenuFrame);
        }

        private void AddCamera(string CameraName, int Frame)
        {
            // The new camera starts from what the preview shows at that moment, the free view, page timelines and followed objects included.
            ShowEditedFrame(Frame);
            CinematicScene EditedScene = GetEditedScene();
            int EditedFrame = GetEditedFrame();
            ReloadPreview();
            ScrubPreview();
            SceneCameraPose ShownPose = Preview.CameraPose;
            Vector3 Position = ShownPose.Position;
            Vector3 Target = ShownPose.Target;
            SceneCameraPositionKey PositionKey = new SceneCameraPositionKey();
            PositionKey.Frame = EditedFrame;
            PositionKey.ObjectName = CameraName;
            PositionKey.Coordinates = FormattableString.Invariant($"{Position.X}, {Position.Y}, {Position.Z}");
            EditedScene.ListCameraPosition.Add(PositionKey);
            SceneCameraTargetKey TargetKey = new SceneCameraTargetKey();
            TargetKey.Frame = EditedFrame;
            TargetKey.ObjectName = CameraName;
            TargetKey.Coordinates = FormattableString.Invariant($"{Target.X}, {Target.Y}, {Target.Z}");
            EditedScene.ListCameraTarget.Add(TargetKey);
            SceneCameraLens LensKey = new SceneCameraLens();
            LensKey.Frame = EditedFrame;
            LensKey.CameraName = CameraName;
            LensKey.FieldOfView = ShownPose.FieldOfView;
            EditedScene.ListCameraLens.Add(LensKey);
            if (ShownPose.Roll != 0)
            {
                SceneCameraRoll RollKey = new SceneCameraRoll();
                RollKey.Frame = EditedFrame;
                RollKey.CameraName = CameraName;
                RollKey.Roll = ShownPose.Roll;
                EditedScene.ListCameraRoll.Add(RollKey);
            }

            SetCameraChange(CameraName, Frame);
        }

        private void SetCameraChange(string CameraName, int Frame)
        {
            ShowEditedFrame(Frame);
            CinematicScene EditedScene = GetEditedScene();
            int EditedFrame = GetEditedFrame();
            SceneCameraCut CameraChange = EditedScene.GetCameraCut(EditedFrame);
            if (CameraChange == null || CameraChange.Frame != EditedFrame)
            {
                CameraChange = new SceneCameraCut();
                CameraChange.Frame = EditedFrame;
                EditedScene.ListCameraCut.Add(CameraChange);
            }

            CameraChange.CameraName = CameraName;

            foreach (SceneWorkbenchTrack SceneTrack in RefreshTimelineTracks())
            {
                if (SceneTrack.IsCameraChangeTrack)
                {
                    SelectedTimeline.SelectEntry(SceneTrack, CameraChange);
                }
            }

            MarkEdited();
            ReloadPreview();
        }

        /// <summary>
        /// The timeline of a page or of a box, or the one a clip belongs to; null for a clip that is gone.
        /// </summary>
        private CinematicScene GetClipScene(object Clip)
        {
            if (Clip is SceneBox)
            {
                return ((SceneBox)Clip).Timeline;
            }

            if (Clip is SceneDialoguePage)
            {
                return ((SceneDialoguePage)Clip).Motion;
            }

            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                if (SceneTimeline.ListAnimation.Contains(Clip as SceneAnimation) || SceneTimeline.ListModelClip.Contains(Clip as SceneModelClip))
                {
                    return SceneTimeline;
                }
            }

            return null;
        }

        /// <summary>
        /// The timeline that takes what is added or moved: that of the shown tab, or of the box the playhead is on along the path.
        /// </summary>
        private CinematicScene GetEditedScene()
        {
            if (OpenClip != null)
            {
                return GetClipScene(OpenClip);
            }

            return ShownPath.Route.GetRoutePart(CurrentFrame).Timeline;
        }

        // The frame of that timeline the playhead is on.
        private int GetEditedFrame()
        {
            if (OpenPage != null)
            {
                return PageFrame;
            }

            return ShownPath.GetNearestFrame(GetEditedScene(), CurrentFrame);
        }

        private List<SceneWorkbenchTrack> GetEditedTracks()
        {
            if (OpenPage != null)
            {
                return GetPageTracks(OpenPage.Motion);
            }

            if (OpenBox != null)
            {
                List<SceneWorkbenchTrack> ListBoxTrack = GetTimelineTracks(OpenBox.Timeline, false);
                new SceneLastKeys(ShownPath, OpenBox.Timeline).GiveTo(ListBoxTrack);
                return ListBoxTrack;
            }

            if (OpenClip != null)
            {
                return GetClipTracks(OpenClip);
            }

            return GetSceneTracks();
        }

        /// <summary>
        /// The track that holds a clip, on the timeline the clip belongs to.
        /// </summary>
        private List<SceneWorkbenchTrack> GetClipTracks(object Clip)
        {
            List<SceneWorkbenchTrack> ListClipTrack = new List<SceneWorkbenchTrack>();
            CinematicScene ClipScene = GetClipScene(Clip);
            if (ClipScene != null)
            {
                foreach (SceneWorkbenchTrack ClipTrack in GetTimelineTracks(ClipScene, false))
                {
                    if (ClipTrack.ListEntry.Contains(Clip))
                    {
                        ListClipTrack.Add(ClipTrack);
                    }
                }
            }

            return ListClipTrack;
        }

        /// <summary>
        /// Moves the playhead to a frame of the shown timeline.
        /// </summary>
        private void ShowEditedFrame(int Frame)
        {
            if (OpenPage != null)
            {
                PageFrame = Frame;
            }
            else if (OpenClip != null)
            {
                ShowTimelineFrame(GetClipScene(OpenClip), Frame);
            }
            else
            {
                CurrentFrame = Frame;
            }
        }

        /// <summary>
        /// Moves the playhead to a frame of a box. The path goes through it from then on.
        /// </summary>
        private void ShowTimelineFrame(CinematicScene Timeline, int TimelineFrame)
        {
            CinematicScene PreviousRoute = ShownPath.Route;
            CurrentFrame = ShownPath.ShowFrame(Timeline, TimelineFrame);
            if (ShownPath.Route != PreviousRoute)
            {
                ShowPath();
            }
        }

        /// <summary>
        /// Opens an answer while one of its boxes is, or closes it with null: the path then goes through all its frames, even those that show nothing yet.
        /// </summary>
        private void OpenAnswer(SceneAnswer Answer)
        {
            if (ShownPath.OpenAnswer == Answer)
            {
                return;
            }

            CinematicScene PreviousRoute = ShownPath.Route;
            ShownPath.Open(Answer);
            if (!ShownPath.FollowsSameParts(PreviousRoute))
            {
                Playing = false;
                KeepPlayhead(PreviousRoute);
                ShowPath();
            }
        }

        /// <summary>
        /// Shows the scene through the answers of the path, wherever it is shown.
        /// </summary>
        private void ShowPath()
        {
            Preview.ShowAnswers(ShownPath.GetShownAnswers(), ShownPath.GetStoryAnswers(), ShownPath.OpenAnswer);
            BoxTab.ShowScene();
            MainTimeline.RefreshTracks(GetSceneTracks());
        }

        /// <summary>
        /// Keeps the playhead on the same frame of the same box once the path has changed. When it no longer goes through it, the playhead goes back to the last box it still goes through.
        /// </summary>
        private void KeepPlayhead(CinematicScene PreviousRoute)
        {
            SceneRoutePart FramePart = PreviousRoute.GetRoutePart(CurrentFrame);
            if (ShownPath.GetBox(FramePart.Timeline) == null)
            {
                // The box was cut, joined or deleted.
                CurrentFrame = Math.Clamp(CurrentFrame, 0, ShownPath.Route.FrameCount - 1);
                return;
            }

            List<SceneRoutePart> ListPart = PreviousRoute.GetRouteParts();
            int PartIndex = ListPart.IndexOf(FramePart);
            int TimelineFrame = Math.Min(FramePart.GetTimelineFrame(CurrentFrame), FramePart.Timeline.FrameCount - 1);
            CurrentFrame = ShownPath.Route.GetRouteFrame(FramePart.Timeline, TimelineFrame);
            while (CurrentFrame < 0 && PartIndex > 0)
            {
                PartIndex--;
                TimelineFrame = ListPart[PartIndex].GetTimelineFrame(ListPart[PartIndex + 1].Frame - 1);
                CurrentFrame = ShownPath.Route.GetRouteFrame(ListPart[PartIndex].Timeline, TimelineFrame);
            }

            CurrentFrame = Math.Max(0, CurrentFrame);
        }

        /// <summary>
        /// Reads the boxes and the answers again after an edit and keeps showing the scene through the same answers.
        /// </summary>
        private void RefreshShownPath()
        {
            CinematicScene PreviousRoute = ShownPath.Route;
            ShownPath.Read(Scene);
            if (!ShownPath.FollowsSameParts(PreviousRoute))
            {
                KeepPlayhead(PreviousRoute);
                ShowPath();
            }
        }

        /// <summary>
        /// Reads the tracks again, those of the whole scene and those of the shown tab, and gives back the shown ones.
        /// </summary>
        private List<SceneWorkbenchTrack> RefreshTimelineTracks()
        {
            List<SceneWorkbenchTrack> ListShownTrack = GetSceneTracks();
            MainTimeline.ReplaceTracks(ListShownTrack);
            if (OpenClip != null)
            {
                ListShownTrack = GetEditedTracks();
                SelectedTimeline.ReplaceTracks(ListShownTrack);
            }

            return ListShownTrack;
        }

        /// <summary>
        /// Shows the boxes as an edit left them, with their names on the tabs open on them.
        /// </summary>
        private void ShowBoxes()
        {
            BoxTab.ShowScene();
            foreach (KeyValuePair<object, TabPage> ClipTab in DicTabByClip)
            {
                SceneBox Box = ClipTab.Key as SceneBox;
                if (Box != null && ShownPath.Holds(Box))
                {
                    ClipTab.Value.Text = BoxTab.GetTitle(Box);
                }
            }
        }

        /// <summary>
        /// Shows the settings of the box or of the answer selected on the main timeline. The path goes through it from then on.
        /// </summary>
        private void SelectBox(object sender, EventArgs e)
        {
            SceneBox Box = BoxTab.SelectedBox;
            if (Box == null)
            {
                SelectAnswer();
                return;
            }

            OpenAnswer(ShownPath.GetAnswer(Box.Timeline));
            if (ShownPath.Route.GetRouteFrame(Box.Timeline, 0) < 0)
            {
                ShowTimelineFrame(Box.Timeline, 0);
            }

            MainTimeline.SelectEntry(null, null);
            ShowLength();
        }

        /// <summary>
        /// Shows the scene through the selected answer, on the frame it is given.
        /// </summary>
        private void SelectAnswer()
        {
            SceneAnswer Answer = BoxTab.SelectedAnswer;
            OpenAnswer(null);
            if (Answer != null)
            {
                SceneDialogue Question = ShownPath.GetQuestion(Answer);
                ShownPath.ShowAnswer(Answer);
                CurrentFrame = ShownPath.ShowFrame(ShownPath.GetTimeline(Question), Question.Frame);
                ShowPath();
            }

            MainTimeline.SelectEntry(null, null);
            ShowLength();
            ScrubToEditedFrame();
        }

        /// <summary>
        /// Opens the tracks of a box in a tab of its own, or the page timeline of a dialogue.
        /// </summary>
        private void OpenSelectedBox(object sender, EventArgs e)
        {
            SceneEvent Stop = SceneBoxEdit.GetStop(BoxTab.SelectedBox);
            if (Stop is SceneDialogue)
            {
                OpenPageTimeline(sender, e);
            }
            else if (Stop != null)
            {
                PlaybackStatus.Text = "The scene waits here for the signal " + ((SceneSignalWait)Stop).SignalName + ".";
            }
            else
            {
                OpenSelectedTracks(sender, e);
            }
        }

        private void OpenSelectedTracks(object sender, EventArgs e)
        {
            SceneBox Box = BoxTab.SelectedBox;
            if (!DicTabByClip.ContainsKey(Box))
            {
                Panel BoxTimelineScroll = CreateTimelineScroll();
                SceneWorkbenchTimeline BoxTimeline = new SceneWorkbenchTimeline(GetTimelineTracks(Box.Timeline, false), Box.Timeline.FrameCount, null, BoxTimelineScroll, null);
                BoxTimeline.ShowsBox = true;
                AddTimelineTab(BoxTab.GetTitle(Box), BoxTimeline, BoxTimelineScroll, Box);
            }

            TimelineTabs.SelectedTab = DicTabByClip[Box];
        }

        /// <summary>
        /// Shows the settings of the sound or the line whose bar was pressed, and the frame it starts on.
        /// </summary>
        private void SelectCue(object sender, EventArgs e)
        {
            SceneLastingCue Cue = BoxTab.PressedCue;
            OpenAnswer(ShownPath.GetAnswer(Cue.Box.Timeline));
            ShowTimelineFrame(Cue.Box.Timeline, Cue.Entry.Frame);
            MainTimeline.SelectEntry(Cue.Entry);
            ScrubToEditedFrame();
        }

        /// <summary>
        /// Opens the box of the pressed bar on its sound or its line. A sound of a dialogue page opens the page.
        /// </summary>
        private void OpenCue(object sender, EventArgs e)
        {
            SceneEvent CueEntry = BoxTab.PressedCue.Entry;
            OpenSelectedBox(sender, e);
            if (OpenBox != null)
            {
                SelectedTimeline.SelectEntry(CueEntry);
            }
        }

        /// <summary>
        /// Whether the main timeline shows the settings of a sound or a line of the selected box instead of those of the box.
        /// </summary>
        private bool IsCueSelected()
        {
            return TimelineTabs.SelectedTab == BoxTab && BoxTab.SelectedBox != null && MainTimeline.SelectedEntry != null
                && MainTimeline.SelectedEntry != SceneBoxEdit.GetStop(BoxTab.SelectedBox);
        }

        private void DeleteBoxOrCue(object sender, EventArgs e)
        {
            if (IsCueSelected())
            {
                DeleteEntry(sender, e);
            }
            else
            {
                BoxTab.DeleteSelection();
            }
        }

        private void ScrubBoxes(object sender, EventArgs e)
        {
            ShowTimelineFrame(BoxTab.SelectedBox.Timeline, BoxTab.Frame);
            ScrubToEditedFrame();
        }

        /// <summary>
        /// Shows what the main timeline did to the boxes, on the box it left selected.
        /// </summary>
        private void ShowEditedBoxes(object sender, EventArgs e)
        {
            int BoxFrame = BoxTab.Frame;
            MarkEdited();
            SelectBox(sender, e);
            ShowTimelineFrame(BoxTab.SelectedBox.Timeline, BoxFrame);
            ScrubToEditedFrame();
        }

        private void StretchBox(object sender, EventArgs e)
        {
            SceneBox Box = BoxTab.SelectedBox;
            SetBoxLength(Box, BoxTab.StretchedLength);
            MarkEdited();
            ShowFrame();
            PlaybackStatus.Text = BoxTab.GetTitle(Box) + " now lasts " + Box.Timeline.FrameCount + " frames.";
            if (Box.Timeline.FrameCount > BoxTab.StretchedLength)
            {
                PlaybackStatus.Text += " It can't be shorter than its last entry.";
            }
        }

        private void SetBoxLength(SceneBox Box, int Length)
        {
            SceneBoxEdit.SetLength(ShownPath.GetHolder(Box.Timeline), Box, Length);
            // The last box of the scene can be a dialogue: the frames added after it get a box of their own.
            SceneBoxEdit.SeparateStops(Scene);
            RefreshShownPath();
            ShowBoxes();
            ShowLength();
        }

        /// <summary>
        /// Lays a line on the selected animation, from the shown frame on. It goes on during the next boxes until its end or the next dialogue.
        /// </summary>
        private void AddLine(object sender, EventArgs e)
        {
            CinematicScene BoxTimeline = BoxTab.SelectedBox.Timeline;
            foreach (SceneDialogue OtherLine in BoxTimeline.ListDialogue)
            {
                if (OtherLine.Frame == BoxTab.Frame)
                {
                    PlaybackStatus.Text = "Another line already starts on this frame.";
                    return;
                }
            }

            SceneDialogue NewLine = SceneBoxEdit.CreateLine(BoxTab.Frame);
            BoxTimeline.ListDialogue.Add(NewLine);
            SceneBoxEdit.TakeBoxAnimation(Scene, NewLine);
            SelectAddedObjectEntry(NewLine);
            ScrubToEditedFrame();
        }

        /// <summary>
        /// Makes the selected box start the same wherever it is moved.
        /// </summary>
        private void FixBoxStart(object sender, EventArgs e)
        {
            SortedSet<string> SetFixedName = SceneBoxEdit.FixStart(ShownPath, BoxTab.SelectedBox);
            if (SetFixedName.Count == 0)
            {
                PlaybackStatus.Text = "Everything already has its place at the start of " + BoxTab.GetTitle(BoxTab.SelectedBox) + ".";
                return;
            }

            MarkEdited();
            RefreshTimelineTracks();
            PlaybackStatus.Text = BoxTab.GetTitle(BoxTab.SelectedBox) + " now starts with its own places for " + string.Join(", ", SetFixedName) + ".";
        }

        /// <summary>
        /// Adds an answer to the selected dialogue and shows it on the main timeline, ready to be given its text.
        /// </summary>
        private void AddAnswer(object sender, EventArgs e)
        {
            SceneDialogue Question = SelectedDialogue;
            if (TimelineTabs.SelectedTab == BoxTab && BoxTab.SelectedAnswer != null)
            {
                Question = ShownPath.GetQuestion(BoxTab.SelectedAnswer);
            }
            else if (TimelineTabs.SelectedTab == BoxTab)
            {
                Question = SceneBoxEdit.GetStop(BoxTab.SelectedBox) as SceneDialogue;
            }

            if (Question == null || !Question.WaitForConfirm || Question.ListPage.Count == 0)
            {
                PlaybackStatus.Text = "Only a dialogue that waits for Continue can have answers.";
                return;
            }

            SceneAnswer NewAnswer = new SceneAnswer();
            NewAnswer.Text = "Answer " + (Question.ListAnswer.Count + 1);
            NewAnswer.Timeline.ListBox.Add(SceneBoxEdit.CreateBox());
            Question.ListAnswer.Add(NewAnswer);
            MarkEdited();
            TimelineTabs.SelectedTab = BoxTab;
            BoxTab.SelectNewAnswer(NewAnswer);
            SelectAnswer();
        }

        private void OpenAnswerScene(object sender, EventArgs e)
        {
            OpenScene(BoxTab.OpenedScenePath);
        }

        private void ChooseAnswerScene(object sender, EventArgs e)
        {
            List<string> ListScenePath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathScenes, "Scene after the answer", false);
            if (ListScenePath != null)
            {
                BoxTab.SelectedAnswer.NextScenePath = GetContentRelativePath(ListScenePath[0]);
                MarkAnswersEdited(sender, e);
            }
        }

        private void ChooseStoryAnswer(object sender, EventArgs e)
        {
            List<string> ListScenePath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathScenes, "Scene of the earlier answer", false);
            if (ListScenePath != null)
            {
                PickStoryAnswer(ListScenePath[0]);
            }
        }

        /// <summary>
        /// Makes the condition of the selected answer ask for one of another scene. That one is given a name there when it has none.
        /// </summary>
        private void PickStoryAnswer(string StoryFilePath)
        {
            SceneWorkbench StoryWorkbench = GetOpenWorkbench(StoryFilePath);
            if (StoryWorkbench == this)
            {
                PlaybackStatus.Text = "The list already has the answers of this scene that come before this one.";
                return;
            }

            CinematicScene StoryScene;
            bool SavedAtOnce = true;
            if (StoryWorkbench != null)
            {
                StoryScene = StoryWorkbench.Scene;
                SavedAtOnce = !StoryWorkbench.HasUnsavedEdits;
            }
            else
            {
                StoryScene = new CinematicScene(StoryFilePath);
            }

            string StoryScenePath = GetContentRelativePath(StoryFilePath);
            string StorySceneName = SceneShownPath.GetSceneName(StoryScenePath);
            if (StoryScene.GetAllAnswers().Count == 0)
            {
                PlaybackStatus.Text = StorySceneName + " asks the player nothing.";
                return;
            }

            using SceneAnswerPicker Picker = new SceneAnswerPicker(StoryScene, StorySceneName, SavedAtOnce);
            if (Picker.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            SceneAnswer StoryAnswer = Picker.SelectedAnswer;
            string AnswerName = Picker.AnswerName;
            if (StoryAnswer.Name.Length == 0)
            {
                StoryAnswer.Name = AnswerName;
                if (StoryWorkbench == null)
                {
                    StoryScene.Save(StoryFilePath);
                }
                else
                {
                    StoryWorkbench.KeepAnswerName(SavedAtOnce);
                }
            }

            BoxTab.AskForStoryAnswer(StoryScenePath, AnswerName);
        }

        /// <summary>
        /// The workbench that has a scene open, or null.
        /// </summary>
        private static SceneWorkbench GetOpenWorkbench(string SceneFilePath)
        {
            foreach (Form OpenForm in Application.OpenForms)
            {
                SceneWorkbench OpenWorkbench = OpenForm as SceneWorkbench;
                if (OpenWorkbench != null && string.Equals(Path.GetFullPath(OpenWorkbench.FilePath), Path.GetFullPath(SceneFilePath), StringComparison.OrdinalIgnoreCase))
                {
                    return OpenWorkbench;
                }
            }

            return null;
        }

        /// <summary>
        /// Records the name another scene gave to an answer of this one, and saves it unless other edits wait to be saved.
        /// </summary>
        private void KeepAnswerName(bool SavedAtOnce)
        {
            Inspector.Refresh();
            MarkEdited();
            if (SavedAtOnce)
            {
                Save(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Shows the scene as if the player had given the answers of other scenes checked above the boxes.
        /// </summary>
        private void ChangeStory(object sender, EventArgs e)
        {
            CinematicScene PreviousRoute = ShownPath.Route;
            ShownPath.ShowAfter(BoxTab.GetCheckedStoryAnswers());
            KeepPlayhead(PreviousRoute);
            ShowPath();
            ScrubToEditedFrame();
        }

        private void MarkAnswersEdited(object sender, EventArgs e)
        {
            Inspector.Refresh();
            MarkEdited();
        }

        private void MarkAnswerTyped(object sender, EventArgs e)
        {
            Inspector.Refresh();
            MarkTyped();
        }

        // Clip tabs and the Stage tab can't show every entry of the scene.
        private void ShowSceneTimeline()
        {
            if (SelectedTimeline != MainTimeline && OpenBox == null)
            {
                TimelineTabs.SelectedTab = TracksTab;
            }
        }

        private void OpenPageTimeline(object sender, EventArgs e)
        {
            if (SelectedPage == null)
            {
                return;
            }

            if (!SelectedDialogue.WaitForConfirm)
            {
                PlaybackStatus.Text = "Only a dialogue that waits for Continue can have a page timeline.";
                return;
            }

            OpenPageTab(SelectedDialogue, SelectedPage);
        }

        private void OpenPageTab(SceneDialogue Dialogue, SceneDialoguePage Page)
        {
            if (!DicTabByClip.ContainsKey(Page))
            {
                if (Page.Motion == null)
                {
                    Page.Motion = new CinematicScene();
                    Page.Motion.FrameCount = DefaultPageLength;
                }

                DicDialogueByOpenPage.Add(Page, Dialogue);
                Panel PageTimelineScroll = CreateTimelineScroll();
                SceneWorkbenchTimeline PageTimeline = new SceneWorkbenchTimeline(GetPageTracks(Page.Motion), Page.Motion.FrameCount, null, PageTimelineScroll, null);
                PageTimeline.KeepsClipEnds = true;
                AddTimelineTab(GetPageTabName(Page), PageTimeline, PageTimelineScroll, Page);
            }

            TimelineTabs.SelectedTab = DicTabByClip[Page];
        }

        /// <summary>
        /// Writes the mouth movement of the page's voice as keys on its timeline, to change them by hand.
        /// </summary>
        private void WriteMouthKeys(object sender, EventArgs e)
        {
            if (SelectedPage == null)
            {
                return;
            }

            if (!SelectedDialogue.WaitForConfirm)
            {
                PlaybackStatus.Text = "Only a dialogue that waits for Continue can have a page timeline.";
                return;
            }

            ReloadPreview();
            VoiceMouthMovement MouthMovement = Preview.GetMouthMovement(SelectedPage.VoicePath);
            string ModelName = GetSpeakingModelName(SelectedPage);
            if (MouthMovement == null || ModelName.Length == 0)
            {
                PlaybackStatus.Text = "Mouth keys need a voice on the page, and a mouth texture on the model that says it.";
                return;
            }

            // Opening the timeline of the page closes its selection.
            SceneDialoguePage VoicedPage = SelectedPage;
            OpenPageTab(SelectedDialogue, VoicedPage);
            CinematicScene PageMotion = VoicedPage.Motion;
            foreach (SceneMouthKey PreviousKey in new List<SceneMouthKey>(PageMotion.ListMouthKey))
            {
                if (PreviousKey.ModelName == ModelName)
                {
                    PageMotion.ListMouthKey.Remove(PreviousKey);
                }
            }

            bool MouthOpen = false;
            int VoiceLength = MouthMovement.ArrayOpenFrame.Length;
            for (int F = 0; F < VoiceLength; F++)
            {
                if (MouthMovement.ArrayOpenFrame[F] != MouthOpen)
                {
                    MouthOpen = !MouthOpen;
                    AddMouthKey(PageMotion, ModelName, VoicedPage.VoiceDelay + F, MouthOpen);
                }
            }

            if (MouthOpen)
            {
                AddMouthKey(PageMotion, ModelName, VoicedPage.VoiceDelay + VoiceLength, false);
            }

            PageMotion.FrameCount = Math.Max(PageMotion.FrameCount, VoicedPage.VoiceDelay + VoiceLength + 1);
            SceneLength.Value = PageMotion.FrameCount;
            SelectKey(typeof(SceneMouthKey), ModelName, null);
            MarkEdited();
            ShowFrame();
        }

        private static void AddMouthKey(CinematicScene PageMotion, string ModelName, int Frame, bool Open)
        {
            SceneMouthKey MouthKey = new SceneMouthKey();
            MouthKey.Frame = Frame;
            MouthKey.ModelName = ModelName;
            MouthKey.Open = Open;
            MouthKey.AddToScene(PageMotion);
        }

        /// <summary>
        /// The model with mouth textures that says a page; empty when there is none.
        /// </summary>
        private string GetSpeakingModelName(SceneDialoguePage Page)
        {
            foreach (SceneMouthTexture MouthTexture in Scene.ListMouthTexture)
            {
                if (Scene.ModelSaysPage(MouthTexture.ModelName, Page))
                {
                    return MouthTexture.ModelName;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Starts a new mouth texture from the face its model shows on that frame.
        /// </summary>
        private void FillMouthTexture(SceneMouthTexture MouthTexture)
        {
            SceneTexture ShownTexture = null;
            foreach (SceneTexture TextureCue in ShownPath.JoinedScene.ListTexture)
            {
                if (TextureCue.ModelName == MouthTexture.ModelName && TextureCue.Frame <= MouthTexture.Frame && (ShownTexture == null || TextureCue.Frame >= ShownTexture.Frame))
                {
                    ShownTexture = TextureCue;
                }
            }

            if (ShownTexture != null)
            {
                MouthTexture.Material = ShownTexture.Material;
                MouthTexture.ClosedTexture = ShownTexture.TexturePath;
            }
        }

        private string GetPageTabName(SceneDialoguePage Page)
        {
            SceneDialogue Dialogue = DicDialogueByOpenPage[Page];
            string PageTabName = "Dialogue at " + ShownPath.GetHolderFrame(Dialogue) + " — Page " + (Dialogue.ListPage.IndexOf(Page) + 1);
            SceneAnswer HoldingAnswer = ShownPath.GetAnswer(ShownPath.GetTimeline(Dialogue));
            if (HoldingAnswer != null)
            {
                PageTabName = "“" + HoldingAnswer.Text + "” — " + PageTabName;
            }

            return PageTabName;
        }

        private void DeletePageTimeline(object sender, EventArgs e)
        {
            SceneDialoguePage Page = OpenPage;
            CloseClipTab(Page);
            Page.Motion = null;
            MainTimeline.ReplaceTracks(GetSceneTracks());
            MarkEdited();
        }

        private void ClosePageTab(SceneDialoguePage Page)
        {
            if (DicTabByClip.ContainsKey(Page))
            {
                CloseClipTab(Page);
            }
        }

        public static FlowLayoutPanel CreateCommandBar()
        {
            FlowLayoutPanel CommandBar = new FlowLayoutPanel();
            CommandBar.Dock = DockStyle.Top;
            CommandBar.AutoSize = true;
            return CommandBar;
        }

        public static Label CreateBarLabel(string Caption, int LeftPadding)
        {
            Label BarLabel = new Label();
            BarLabel.Text = Caption;
            BarLabel.AutoSize = true;
            BarLabel.Padding = new Padding(LeftPadding, 7, 0, 0);
            return BarLabel;
        }

        public static Button AddButton(FlowLayoutPanel CommandBar, string Caption, EventHandler Click)
        {
            Button Command = new Button();
            Command.Text = Caption;
            Command.AutoSize = true;
            Command.Click += Click;
            CommandBar.Controls.Add(Command);
            return Command;
        }

        public static Panel CreateTimelineScroll()
        {
            Panel TimelineScroll = new SceneWorkbenchTimelinePanel();
            TimelineScroll.Dock = DockStyle.Fill;
            TimelineScroll.AutoScroll = true;
            return TimelineScroll;
        }

        private TabPage AddTimelineTab(string Name, SceneWorkbenchTimeline Timeline, Panel TimelineScroll, object Clip)
        {
            TabPage TimelineTab = new TabPage(Name);
            TimelineScroll.Controls.Add(Timeline);
            TimelineTab.Controls.Add(TimelineScroll);
            FlowLayoutPanel TimelineCommands = CreateCommandBar();
            if (Clip != null)
            {
                AddButton(TimelineCommands, "Close tab", CloseSelectedClipTab);
                if (Clip is SceneBox)
                {
                    AddButton(TimelineCommands, "Add animation", AddAnimation);
                    AddButton(TimelineCommands, "Add overlay", AddOverlay);
                }
                else if (Clip is SceneAnimation)
                {
                    AddButton(TimelineCommands, "Edit .pea", OpenAnimationEditor);
                }
                else if (Clip is SceneDialoguePage)
                {
                    AddButton(TimelineCommands, "Delete page timeline", DeletePageTimeline);
                }

                DicTabByClip.Add(Clip, TimelineTab);
            }
            else
            {
                AddButton(TimelineCommands, "Add animation", AddAnimation);
                AddButton(TimelineCommands, "Add overlay", AddOverlay);
            }

            AddButton(TimelineCommands, "Copy", CopyEntry);
            AddButton(TimelineCommands, "Paste", PasteEntry);
            AddButton(TimelineCommands, "Zoom in", ZoomIn);
            AddButton(TimelineCommands, "Zoom out", ZoomOut);
            AddButton(TimelineCommands, "Show all", ShowWholeTimeline);
            TimelineTab.Controls.Add(Timeline.FrameScroll);
            TimelineTab.Controls.Add(TimelineCommands);
            Timeline.SelectionChanged += ShowTimelineSelection;
            Timeline.CameraMenuRequested += ShowCameraMenu;
            Timeline.FrameChanged += ScrubTimeline;
            Timeline.EntryAdded += FillAddedDialogue;
            Timeline.TimelineEdited += TimelineEdited;
            Timeline.MouseDoubleClick += OpenSelectedClipTab;
            DicTimelineByTab.Add(TimelineTab, Timeline);
            TimelineTabs.TabPages.Add(TimelineTab);
            return TimelineTab;
        }

        private void ChangeTimelineTab(object sender, EventArgs e)
        {
            SceneDialoguePage PreviousPage = OpenPage;
            OpenClip = null;
            foreach (KeyValuePair<object, TabPage> ClipTab in DicTabByClip)
            {
                if (ClipTab.Value == TimelineTabs.SelectedTab)
                {
                    OpenClip = ClipTab.Key;
                }
            }

            OpenPage = OpenClip as SceneDialoguePage;
            OpenBox = OpenClip as SceneBox;
            CinematicScene PreviousRoute = ShownPath.Route;
            int PreviousFrame = CurrentFrame;
            if (OpenPage != PreviousPage)
            {
                PageFrame = 0;
            }

            SceneBox FilledBox = OpenBox;
            if (TimelineTabs.SelectedTab == BoxTab)
            {
                FilledBox = BoxTab.SelectedBox;
                BoxTab.ShowScene();
            }

            SceneAnswer FilledAnswer = null;
            if (FilledBox != null)
            {
                FilledAnswer = ShownPath.GetAnswer(FilledBox.Timeline);
            }

            OpenAnswer(FilledAnswer);
            if (OpenClip != null && !Playing)
            {
                ShowOpenClip();
            }

            ShowLength();
            if (!Playing && (OpenPage != PreviousPage || CurrentFrame != PreviousFrame || ShownPath.Route != PreviousRoute))
            {
                ScrubPreview();
            }

            if (TimelineTabs.SelectedTab != null && DicTimelineByTab.TryGetValue(TimelineTabs.SelectedTab, out SceneWorkbenchTimeline ShownTimeline))
            {
                SelectedTimeline = ShownTimeline;
                if (TimelineTabs.SelectedTab == BoxTab && ShownTimeline.Selection.Count > 1)
                {
                    // The boxes only show one selected entry, and the others must not be deleted with it.
                    ShownTimeline.SelectEntry(ShownTimeline.SelectedTrack, ShownTimeline.SelectedEntry);
                }

                if (OpenPage != null)
                {
                    TimelineTabs.SelectedTab.Text = GetPageTabName(OpenPage);
                }

                if (OpenClip != null)
                {
                    ShownTimeline.ReplaceTracks(GetEditedTracks());
                }

                ShowFrame();
                ShowTimelineSelection(sender, e);
            }
            else
            {
                SelectedTimeline = null;
                ShowFrame();
                RefreshStageList();
                SelectStageModel(sender, e);
            }
        }

        /// <summary>
        /// Brings the path and the playhead to what the shown tab was opened for.
        /// </summary>
        private void ShowOpenClip()
        {
            if (OpenPage != null)
            {
                SceneDialogue Dialogue = DicDialogueByOpenPage[OpenPage];
                CinematicScene DialogueTimeline = ShownPath.GetTimeline(Dialogue);
                if (ShownPath.Route.GetRouteFrame(DialogueTimeline, Dialogue.Frame) < 0)
                {
                    ShowTimelineFrame(DialogueTimeline, Dialogue.Frame);
                }

                return;
            }

            CinematicScene ClipScene = GetClipScene(OpenClip);
            int ShownFrame = 0;
            if (ShownPath.Route.GetRoutePart(CurrentFrame).Timeline == ClipScene)
            {
                ShownFrame = ShownPath.GetNearestFrame(ClipScene, CurrentFrame);
            }

            ShowTimelineFrame(ClipScene, ShownFrame);
        }

        private void ShowTimelineSelection(object sender, EventArgs e)
        {
            if (sender is SceneWorkbenchTimeline && sender != SelectedTimeline)
            {
                return;
            }

            if (SelectedTimeline.Selection.Count > 1)
            {
                ShowSeveralEntries(SelectedTimeline.Selection);
                if (TimelineTabs.SelectedTab == BoxTab)
                {
                    ShowSelectedBox(SelectedTimeline.SelectedEntry);
                }

                return;
            }

            object Entry = SelectedTimeline.SelectedEntry;
            string Caption = NoSelectionCaption;
            if (Entry != null)
            {
                SceneWorkbenchTrack SelectedEntryTrack = SelectedTimeline.SelectedTrack;
                Caption = SelectedEntryTrack.GetDisplayName();
                if (SelectedEntryTrack.UsesNumberedMarkers)
                {
                    Caption += " " + SelectedEntryTrack.GetDialogueNumber(Entry) + " of " + SelectedEntryTrack.ListEntry.Count;
                }

                Caption += " at frame " + SelectedTimeline.GetFrameName(SelectedEntryTrack.GetFrame(Entry));
                SceneBox HoldingBox = GetHoldingBox(SelectedEntryTrack, Entry);
                if (HoldingBox != null && HoldingBox.Timeline.FrameCount > 1)
                {
                    // The settings give the frame of the box.
                    Caption += ", frame " + ((SceneEvent)Entry).Frame + " of " + BoxTab.GetTitle(HoldingBox);
                }
            }

            ShowSelection(Entry, Caption);
            SelectedDialogue = Entry as SceneDialogue;
            if (SelectedDialogue != null)
            {
                DialoguePanel.Visible = true;
                LoadDialoguePages(0);
            }

            if (TimelineTabs.SelectedTab == BoxTab)
            {
                ShowSelectedBox(Entry);
            }
        }

        /// <summary>
        /// The box that holds an entry of the whole scene; null for an entry of another timeline, or for one that sets the stage.
        /// </summary>
        private SceneBox GetHoldingBox(SceneWorkbenchTrack EntryTrack, object Entry)
        {
            SceneRouteTrack RouteTrack = EntryTrack as SceneRouteTrack;
            if (RouteTrack == null)
            {
                return null;
            }

            return ShownPath.GetBox(RouteTrack.GetTimeline(Entry));
        }

        /// <summary>
        /// Shows the settings the selected entries have in common: changing one changes it in all of them.
        /// </summary>
        private void ShowSeveralEntries(SceneTimelineSelection Selection)
        {
            ShowSelection(null, Selection.Count + " entries from frame " + SelectedTimeline.GetFrameName(Selection.GetFirstFrame()) + " to " + SelectedTimeline.GetFrameName(Selection.GetLastFrame()));
            SelectionCommands.Visible = true;
            BrowseEntryButton.Visible = false;
            DeleteEntryButton.Text = "Delete entries";
            DeleteEntryButton.Visible = true;
            if (Selection.Count <= MostEntriesWithSettings)
            {
                Inspector.SelectedObjects = Selection.GetShownEntries();
                ShowMarkedObject();
            }
        }

        /// <summary>
        /// Marks the box that holds the selected entry, or shows the settings of the selected box or answer. A dialogue or a signal shows its own instead of those of its box.
        /// </summary>
        private void ShowSelectedBox(object Entry)
        {
            BoxTab.MarkEntry(Entry as SceneEvent);
            SceneAnswer Answer = BoxTab.SelectedAnswer;
            if (Entry != null)
            {
                SceneBox HoldingBox = GetHoldingBox(SelectedTimeline.SelectedTrack, Entry);
                if (HoldingBox != BoxTab.SelectedBox)
                {
                    BoxTab.Select(HoldingBox, null);
                    ShowLength();
                }
            }
            else if (Answer != null)
            {
                ShowSelection(Answer, "Answer to the dialogue at frame " + ShownPath.GetHolderFrame(ShownPath.GetQuestion(Answer)));
            }
            else if (BoxTab.SelectedBox != null && SceneBoxEdit.GetStop(BoxTab.SelectedBox) != null)
            {
                MainTimeline.SelectEntry(SceneBoxEdit.GetStop(BoxTab.SelectedBox));
            }
            else if (BoxTab.SelectedBox != null)
            {
                ShowSelection(BoxTab.SelectedBox, BoxTab.GetTitle(BoxTab.SelectedBox));
            }
        }

        private void ShowSelection(object Entry, string Caption)
        {
            SelectionTitle.Text = Caption;
            Inspector.SelectedObject = Entry;
            SelectionCommands.Visible = Entry != null && !(Entry is SceneBox) && !(Entry is SceneAnswer);
            BrowseEntryButton.Visible = true;
            DeleteEntryButton.Text = "Delete entry";
            OpenClipButton.Visible = OpenPage == null && (Entry is SceneAnimation || Entry is SceneModelClip);
            DeleteEntryButton.Visible = SelectedTimeline != null && Entry != null;
            bool NamesFace = Entry is SceneTexture || Entry is SceneMouthTexture;
            bool NamesCameraObject = Entry is SceneCameraFollow || Entry is SceneCameraFocus;
            bool NamesAnimation = Entry is SceneModelClip || Entry is SceneGesture;
            ChooseNameButton.Visible = NamesFace || NamesCameraObject || NamesAnimation || Entry is ScenePointLight || Entry is SceneModel || Entry is SceneWorldModel;
            DialoguePanel.Visible = false;
            SelectedDialogue = null;
            SelectedPage = null;
            ShowMarkedObject();
        }

        /// <summary>
        /// Marks the object the mouse can move: the one whose track is selected, or the model selected on the Stage tab.
        /// </summary>
        private void ShowMarkedObject()
        {
            string MarkedObjectName = string.Empty;
            if (!Playing && SelectedTimeline == null)
            {
                MarkedObjectName = GetSelectedStageModelName();
            }
            else if (!Playing && SelectedTimeline.SelectedTrack != null && SelectedTimeline.SelectedTrack.Group == SceneWorkbenchTrack.TrackGroups.StageObject)
            {
                MarkedObjectName = SelectedTimeline.SelectedTrack.GroupName;
            }

            Preview.MarkedObjectName = MarkedObjectName;
            SceneGesture MarkedGesture = null;
            if (!Playing)
            {
                MarkedGesture = Inspector.SelectedObject as SceneGesture;
            }

            Preview.MarkGesture(MarkedGesture);
        }

        private string GetSelectedStageModelName()
        {
            int ModelIndex = StageModels.SelectedIndex;
            if (ModelIndex < 0)
            {
                return string.Empty;
            }

            if (ModelIndex < Scene.ListModel.Count)
            {
                return Scene.ListModel[ModelIndex].Name;
            }

            return Scene.ListWorldModel[ModelIndex - Scene.ListModel.Count].Name;
        }

        private int GetStageModelIndex(string ModelName)
        {
            for (int M = 0; M < Scene.ListModel.Count; M++)
            {
                if (Scene.ListModel[M].Name == ModelName)
                {
                    return M;
                }
            }

            for (int W = 0; W < Scene.ListWorldModel.Count; W++)
            {
                if (Scene.ListWorldModel[W].Name == ModelName)
                {
                    return Scene.ListModel.Count + W;
                }
            }

            return -1;
        }

        /// <summary>
        /// The first press on an object selects it; pressing on it again takes hold of it. A set is then never moved by accident.
        /// </summary>
        private void PressPreview(object sender, MouseEventArgs e)
        {
            // While the scene plays, only the free view can be moved.
            bool MovesFreeView = Preview.FreeView && e.Button != MouseButtons.Left;
            if (Playing && e.Button == MouseButtons.Left)
            {
                int PressedAnswer = Preview.GetAnswerAt(e.X, e.Y);
                if (PressedAnswer >= 0)
                {
                    Preview.ChooseAnswer(PressedAnswer);
                }
            }

            if ((Playing && !MovesFreeView) || ObjectDrag != null || ObjectTurn != null || CameraDrag != null)
            {
                return;
            }

            RecordTyping();
            ReloadPreview();
            int ShownAnswer = Preview.GetAnswerAt(e.X, e.Y);
            if (e.Button == MouseButtons.Left && ShownAnswer >= 0)
            {
                FollowAnswer(Preview.GetOfferedAnswer(ShownAnswer));
                ScrubPreview();
                ShowFrame();
                return;
            }

            DragStart = e.Location;
            DragMoved = false;
            if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Middle)
            {
                Preview.Focus();
                StartCameraDrag(e);
            }
            else if (e.Button == MouseButtons.Left)
            {
                PressObject(e);
            }
        }

        private void PressObject(MouseEventArgs e)
        {
            string PressedObjectName = Preview.GetObjectAt(e.X, e.Y);
            if (PressedObjectName.Length == 0)
            {
                Preview.Focus();
                PlaybackStatus.Text = "No object there.";
                return;
            }

            bool AlreadySelected = PressedObjectName == Preview.MarkedObjectName;
            SelectPlacedObject(PressedObjectName);
            if (!AlreadySelected)
            {
                PlaybackStatus.Text = PressedObjectName + " selected. Drag it to move it, with Shift to raise or lower it, with Ctrl to turn it.";
                return;
            }

            if (SelectedTimeline == null && Preview.IsGameCharacter(PressedObjectName))
            {
                PlaybackStatus.Text = PressedObjectName + " starts where the game has it. Open the timeline to move it from there.";
                return;
            }

            DraggedObjectName = PressedObjectName;
            if ((ModifierKeys & Keys.Control) != 0)
            {
                StartTurn(e.X);
                return;
            }

            if (SelectedTimeline == null && HasPositionKey(PressedObjectName))
            {
                PlaybackStatus.Text = PressedObjectName + " has position keys. Open the timeline to move it.";
                return;
            }

            ObjectDrag = Preview.StartDrag(PressedObjectName, e.X, e.Y);
        }

        /// <summary>
        /// Switches the preview between the scene's camera and a free view: the mouse then moves around the stage without touching the scene.
        /// </summary>
        private void ToggleFreeView(object sender, EventArgs e)
        {
            FinishPlacement();
            ReloadPreview();
            Preview.ToggleFreeView();
            ShowFreeViewButton();
            if (Preview.FreeView)
            {
                Preview.Focus();
                PlaybackStatus.Text = "Free view: the mouse moves your view, not the scene's camera. F centers it on the selected object.";
            }
            else
            {
                PlaybackStatus.Text = "Back to the scene's camera.";
            }
        }

        private void ShowFreeViewButton()
        {
            FreeViewButton.Text = FreeViewCaption;
            if (Preview.FreeView)
            {
                FreeViewButton.Text = "Scene view";
            }
        }

        /// <summary>
        /// Shows the scene in the world of the open game while it is edited, or only here again.
        /// </summary>
        private void ToggleGame(object sender, EventArgs e)
        {
            FinishPlacement();
            StopPlaying();
            ReloadPreview();
            ScrubPreview();
            Preview.ToggleGame();
            if (Preview.AsksGame)
            {
                WorkbenchInGame = this;
                GameButton.Text = "Leave game";
            }
            else
            {
                GameButton.Text = GameCaption;
            }

            ShowGameStatus();
            ShowFrame();
        }

        private void ShowGameStatus()
        {
            GameStatus.Text = string.Empty;
            if (!Preview.AsksGame)
            {
                return;
            }

            if (Preview.GameAnswer == null)
            {
                GameStatus.Text = "No game answers. Load its world and start its Remote Control.";
                return;
            }

            switch (Preview.GameAnswer.State)
            {
                case SceneViewAnswer.States.Refused:
                    GameStatus.Text = "The game can't show it: " + Preview.GameAnswer.Message.ReplaceLineEndings(" ");
                    break;

                case SceneViewAnswer.States.GettingReady:
                    GameStatus.Text = "The game gets ready: " + Preview.GameAnswer.Message;
                    break;

                case SceneViewAnswer.States.Shown:
                    GameStatus.Text = "In the game: " + Preview.GameAnswer.Message;
                    break;
            }
        }

        private void CenterFreeView()
        {
            if (Preview.MarkedObjectName.Length == 0 || !Preview.CenterFreeView(Preview.MarkedObjectName))
            {
                PlaybackStatus.Text = "Select an object on the stage to center the view on it.";
            }
        }

        private void StartTurn(int MouseX)
        {
            if (SelectedTimeline == null && HasRotationKey(DraggedObjectName))
            {
                PlaybackStatus.Text = DraggedObjectName + " has rotation keys. Open the timeline to turn it.";
                return;
            }

            SceneRotation ShownKey = null;
            if (SelectedTimeline != null)
            {
                ShownKey = GetShownRotationKey(DraggedObjectName);
            }

            if (ShownKey != null)
            {
                ObjectTurn = new SceneObjectTurn(ShownKey, MouseX);
            }
            else
            {
                ObjectTurn = new SceneObjectTurn(Preview.GetObjectRotation(DraggedObjectName), MouseX);
            }
        }

        private void StartCameraDrag(MouseEventArgs e)
        {
            CameraDrag = Preview.StartCameraDrag(e.X, e.Y);
            if (CameraDrag == null)
            {
                PlaybackStatus.Text = "The scene shows no camera on this frame. Right-click its timeline to add one.";
            }
        }

        private bool HasRotationKey(string ObjectName)
        {
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneRotation RotationKey in SceneTimeline.ListRotation)
                {
                    if (RotationKey.ObjectName == ObjectName)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool HasPositionKey(string ObjectName)
        {
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneVectorKey PositionKey in SceneTimeline.ListPosition)
                {
                    if (PositionKey.ObjectName == ObjectName)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void SelectPlacedObject(string ObjectName)
        {
            if (SelectedTimeline == null)
            {
                int ModelIndex = GetStageModelIndex(ObjectName);
                if (ModelIndex >= 0)
                {
                    StageModels.SelectedIndex = ModelIndex;
                    Preview.Focus();
                    return;
                }
            }

            if (OpenPage == null)
            {
                ShowSceneTimeline();
            }

            SelectKey(typeof(ScenePositionKey), ObjectName, GetShownKey(GetEditedScene().ListPosition, ObjectName));
            SelectedTimeline.Focus();
        }

        /// <summary>
        /// Selects the track holding that kind of key for an object or a camera, and its key on the shown frame when there is one.
        /// </summary>
        private void SelectKey(Type KeyType, string ObjectName, SceneEvent ShownKey)
        {
            foreach (SceneWorkbenchTrack EditedTrack in RefreshTimelineTracks())
            {
                if (EditedTrack.HoldsKeysOf(KeyType, ObjectName))
                {
                    SelectedTimeline.ExpandGroup(EditedTrack);
                    SelectedTimeline.SelectEntry(EditedTrack, ShownKey);
                    return;
                }
            }
        }

        private SceneVectorKey GetShownKey(List<SceneVectorKey> ListKey, string ObjectName)
        {
            int ShownFrame = GetEditedFrame();
            SceneVectorKey ShownKey = null;
            foreach (SceneVectorKey VectorKey in ListKey)
            {
                if (VectorKey.ObjectName == ObjectName && VectorKey.Frame == ShownFrame)
                {
                    ShownKey = VectorKey;
                }
            }

            return ShownKey;
        }

        private SceneRotation GetShownRotationKey(string ObjectName)
        {
            int ShownFrame = GetEditedFrame();
            SceneRotation ShownKey = null;
            foreach (SceneRotation RotationKey in GetEditedScene().ListRotation)
            {
                if (RotationKey.ObjectName == ObjectName && RotationKey.Frame == ShownFrame)
                {
                    ShownKey = RotationKey;
                }
            }

            return ShownKey;
        }

        private void MovePreviewMouse(object sender, MouseEventArgs e)
        {
            if (ObjectDrag == null && ObjectTurn == null && CameraDrag == null)
            {
                return;
            }

            Size DragSize = SystemInformation.DragSize;
            if (!DragMoved && Math.Abs(e.X - DragStart.X) < DragSize.Width && Math.Abs(e.Y - DragStart.Y) < DragSize.Height)
            {
                return;
            }

            DragMoved = true;
            bool ShiftHeld = (ModifierKeys & Keys.Shift) != 0;
            if (CameraDrag != null)
            {
                SceneCameraDrag.CameraMoves CameraMove = SceneCameraDrag.CameraMoves.Orbit;
                if (e.Button == MouseButtons.Middle)
                {
                    CameraMove = SceneCameraDrag.CameraMoves.Pan;
                }
                else if (ShiftHeld)
                {
                    CameraMove = SceneCameraDrag.CameraMoves.Look;
                }

                CameraDrag.MoveTo(new Vector2(e.X, e.Y), CameraMove);
                if (Preview.FreeView)
                {
                    Preview.MoveFreeView(CameraDrag.Position, CameraDrag.Target);
                    return;
                }

                PlaceDraggedCamera();
                return;
            }

            string PlacementText;
            if (ObjectTurn != null)
            {
                ObjectTurn.MoveTo(e.X, ShiftHeld);
                TurnDraggedObject();
                PlacementText = " turned to " + ObjectTurn.Yaw + "°";
            }
            else
            {
                ObjectDrag.MoveTo(new Vector2(e.X, e.Y), ShiftHeld);
                string Coordinates = ObjectDrag.GetCoordinates();
                PlaceDraggedObject(Coordinates);
                PlacementText = " at " + Coordinates;
            }

            Preview.ReloadPlacements();
            ScrubPreview();
            PlaybackStatus.Text = DraggedObjectName + PlacementText;
            if (SelectedTimeline != null)
            {
                PlaybackStatus.Text += " on frame " + GetEditedFrame();
            }
        }

        /// <summary>
        /// Writes the object's rotation key on the shown frame, creating it if needed. The Stage tab turns the way the object starts instead.
        /// </summary>
        private void TurnDraggedObject()
        {
            if (SelectedTimeline == null)
            {
                int ModelIndex = StageModels.SelectedIndex;
                if (ModelIndex < Scene.ListModel.Count)
                {
                    Scene.ListModel[ModelIndex].Yaw = ObjectTurn.Yaw;
                }
                else
                {
                    Scene.ListWorldModel[ModelIndex - Scene.ListModel.Count].PreviewYaw = ObjectTurn.Yaw;
                }

                return;
            }

            SceneRotation RotationKey = GetShownRotationKey(DraggedObjectName);
            if (RotationKey == null)
            {
                RotationKey = new SceneRotation();
                RotationKey.Frame = GetEditedFrame();
                RotationKey.ObjectName = DraggedObjectName;
                RotationKey.Pitch = ObjectTurn.Pitch;
                RotationKey.Roll = ObjectTurn.Roll;
                RotationKey.AddToScene(GetEditedScene());
            }

            RotationKey.Yaw = ObjectTurn.Yaw;
            if (SelectedTimeline.SelectedEntry != RotationKey)
            {
                SelectKey(typeof(SceneRotation), DraggedObjectName, RotationKey);
            }
        }

        /// <summary>
        /// Writes the keys of the camera on the shown frame, creating them if needed.
        /// </summary>
        private void PlaceDraggedCamera()
        {
            if (OpenPage == null)
            {
                ShowSceneTimeline();
            }

            Type KeyType = typeof(SceneCameraTargetKey);
            SceneVectorKey ShownKey = null;
            if (CameraDrag.TargetMoved)
            {
                ShownKey = GetShownKey(GetEditedScene().ListCameraTarget, CameraDrag.CameraName);
                if (ShownKey == null)
                {
                    ShownKey = new SceneCameraTargetKey();
                    AddCameraKey(ShownKey);
                }

                ShownKey.Coordinates = CameraDrag.GetTargetCoordinates();
            }

            if (CameraDrag.PositionMoved)
            {
                KeyType = typeof(SceneCameraPositionKey);
                ShownKey = GetShownKey(GetEditedScene().ListCameraPosition, CameraDrag.CameraName);
                if (ShownKey == null)
                {
                    ShownKey = new SceneCameraPositionKey();
                    AddCameraKey(ShownKey);
                }

                ShownKey.Coordinates = CameraDrag.GetPositionCoordinates();
            }

            if (SelectedTimeline.SelectedEntry != ShownKey)
            {
                SelectKey(KeyType, CameraDrag.CameraName, ShownKey);
            }

            Preview.ReloadPlacements();
            ScrubPreview();
            PlaybackStatus.Text = CameraDrag.CameraName + " moved on frame " + GetEditedFrame();
            SceneCameraPose ShownPose = Preview.CameraPose;
            if (Vector3.Distance(ShownPose.Target, CameraDrag.Target) > 0.01f * Vector3.Distance(ShownPose.Target, ShownPose.Position))
            {
                PlaybackStatus.Text += ". Its Follow cue decides where it aims.";
            }
        }

        private void AddCameraKey(SceneVectorKey CameraKey)
        {
            CameraKey.Frame = GetEditedFrame();
            CameraKey.ObjectName = CameraDrag.CameraName;
            CameraKey.AddToScene(GetEditedScene());
        }

        /// <summary>
        /// Brings the camera closer or farther. Turns of the wheel in a row are undone together, like typed letters.
        /// </summary>
        private void TurnPreviewWheel(object sender, MouseEventArgs e)
        {
            if ((Playing && !Preview.FreeView) || ObjectDrag != null || ObjectTurn != null || CameraDrag != null)
            {
                return;
            }

            ReloadPreview();
            StartCameraDrag(e);
            if (CameraDrag != null)
            {
                CameraDrag.Approach(e.Delta / Convert.ToSingle(SystemInformation.MouseWheelScrollDelta));
                if (Preview.FreeView)
                {
                    Preview.MoveFreeView(CameraDrag.Position, CameraDrag.Target);
                    CameraDrag = null;
                    return;
                }

                PlaceDraggedCamera();
                CameraDrag = null;
                Inspector.Refresh();
                HasUnsavedEdits = true;
                TypingRecorded = false;
                EditClock.Restart();
            }
        }

        /// <summary>
        /// Writes the object's key on the shown frame, creating it if needed. The Stage tab moves the place the object starts from instead.
        /// </summary>
        private void PlaceDraggedObject(string Coordinates)
        {
            if (SelectedTimeline == null)
            {
                int ModelIndex = StageModels.SelectedIndex;
                if (ModelIndex < Scene.ListModel.Count)
                {
                    Scene.ListModel[ModelIndex].PositionText = Coordinates;
                }
                else
                {
                    Scene.ListWorldModel[ModelIndex - Scene.ListModel.Count].PreviewPosition = Coordinates;
                }

                return;
            }

            SceneVectorKey PositionKey = GetShownKey(GetEditedScene().ListPosition, DraggedObjectName);
            if (PositionKey == null)
            {
                PositionKey = new ScenePositionKey();
                PositionKey.Frame = GetEditedFrame();
                PositionKey.ObjectName = DraggedObjectName;
                PositionKey.AddToScene(GetEditedScene());
            }

            PositionKey.Coordinates = Coordinates;
            if (SelectedTimeline.SelectedEntry != PositionKey)
            {
                SelectKey(typeof(ScenePositionKey), DraggedObjectName, PositionKey);
            }
        }

        private void ReleasePreview(object sender, MouseEventArgs e)
        {
            FinishPlacement();
        }

        private void ReleasePreviewCapture(object sender, EventArgs e)
        {
            FinishPlacement();
        }

        private void FinishPlacement()
        {
            if (ObjectDrag == null && ObjectTurn == null && CameraDrag == null)
            {
                return;
            }

            bool SceneMoved = DragMoved && (CameraDrag == null || !Preview.FreeView);
            ObjectDrag = null;
            ObjectTurn = null;
            CameraDrag = null;
            if (SceneMoved)
            {
                // The preview already shows the scene as it was left.
                Inspector.Refresh();
                HasUnsavedEdits = true;
                RecordEdit();
            }
        }

        private void RefreshStageList()
        {
            int SelectedModelIndex = StageModels.SelectedIndex;
            StageModels.Items.Clear();
            foreach (SceneModel StageModel in Scene.ListModel)
            {
                StageModels.Items.Add(StageModel.Name);
            }

            foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
            {
                StageModels.Items.Add(WorldModel.Name + " (world)");
            }

            if (StageModels.Items.Count > 0)
            {
                StageModels.SelectedIndex = Math.Clamp(SelectedModelIndex, 0, StageModels.Items.Count - 1);
            }
        }

        private void SelectStageModel(object sender, EventArgs e)
        {
            if (StageModels.SelectedIndex >= Scene.ListModel.Count)
            {
                SceneWorldModel WorldModel = Scene.ListWorldModel[StageModels.SelectedIndex - Scene.ListModel.Count];
                ShowSelection(WorldModel, WorldModel.Name);
            }
            else if (StageModels.SelectedIndex >= 0)
            {
                SceneModel StageModel = Scene.ListModel[StageModels.SelectedIndex];
                ShowSelection(StageModel, StageModel.Name);
            }
            else
            {
                ShowSelection(null, "Add a model to the stage");
            }
        }

        private string GetAvailableObjectName(string NamePrefix, int ObjectNumber)
        {
            SortedSet<string> SetObjectName = GetStageObjectNames();
            SetObjectName.UnionWith(GetStageModelNames());
            SetObjectName.UnionWith(GetAnimationNames());
            SetObjectName.UnionWith(GetOverlayNames());
            SetObjectName.UnionWith(GetOpacityTargetNames());
            string ObjectName = NamePrefix + " " + ObjectNumber;
            while (SetObjectName.Contains(ObjectName))
            {
                ObjectNumber++;
                ObjectName = NamePrefix + " " + ObjectNumber;
            }

            return ObjectName;
        }

        private void AddAnimation(object sender, EventArgs e)
        {
            SceneAnimation AnimationClip = new SceneAnimation();
            AnimationClip.Frame = GetEditedFrame();
            AnimationClip.Name = GetAvailableObjectName("Animation", 1);
            GetEditedScene().ListAnimation.Add(AnimationClip);
            SelectAddedObjectEntry(AnimationClip);
        }

        private void AddOverlay(object sender, EventArgs e)
        {
            SceneOverlay OverlayPlacement = new SceneOverlay();
            OverlayPlacement.Frame = GetEditedFrame();
            OverlayPlacement.Name = GetAvailableObjectName("Overlay", 1);
            GetEditedScene().ListOverlay.Add(OverlayPlacement);
            SelectAddedObjectEntry(OverlayPlacement);
        }

        private void SelectAddedObjectEntry(object AddedEntry)
        {
            HashSet<object> SetAddedEntry = new HashSet<object>();
            SetAddedEntry.Add(AddedEntry);
            SelectAddedEntries(SetAddedEntry);
        }

        private void SelectAddedEntries(HashSet<object> SetAddedEntry)
        {
            // A dialogue that waits gets a box for itself first.
            MarkEdited();
            SceneWorkbenchTimeline EditedTimeline = MainTimeline;
            if (OpenClip != null)
            {
                EditedTimeline = SelectedTimeline;
            }

            RefreshTimelineTracks();
            EditedTimeline.SelectEntries(SetAddedEntry, null);
            foreach (SceneWorkbenchTrack AddedEntryTrack in EditedTimeline.Selection.GetTracks())
            {
                if (AddedEntryTrack.GroupName != null)
                {
                    EditedTimeline.ExpandGroup(AddedEntryTrack);
                }
            }
        }

        private void AddStageModel(object sender, EventArgs e)
        {
            SceneModel StageModel = new SceneModel();
            StageModel.Name = GetAvailableObjectName("Model", Scene.ListModel.Count + 1);
            Scene.ListModel.Add(StageModel);
            MainTimeline.ReplaceTracks(GetSceneTracks());
            RefreshStageList();
            StageModels.SelectedIndex = Scene.ListModel.Count - 1;
            MarkEdited();
        }

        private void AddWorldModel(object sender, EventArgs e)
        {
            SceneWorldModel WorldModel = new SceneWorldModel();
            WorldModel.Name = GetAvailableObjectName("World Model", Scene.ListWorldModel.Count + 1);
            Scene.ListWorldModel.Add(WorldModel);
            MainTimeline.ReplaceTracks(GetSceneTracks());
            RefreshStageList();
            StageModels.SelectedIndex = StageModels.Items.Count - 1;
            MarkEdited();
        }

        private void RemoveStageModel(object sender, EventArgs e)
        {
            if (StageModels.SelectedIndex >= 0)
            {
                if (StageModels.SelectedIndex >= Scene.ListModel.Count)
                {
                    Scene.ListWorldModel.RemoveAt(StageModels.SelectedIndex - Scene.ListModel.Count);
                }
                else
                {
                    Scene.ListModel.RemoveAt(StageModels.SelectedIndex);
                }

                MainTimeline.ReplaceTracks(GetSceneTracks());
                RefreshStageList();
                MarkEdited();
            }
        }

        private void ShowFog(object sender, EventArgs e)
        {
            ShowSelection(Scene.Fog, "Scene fog");
        }

        private void OpenSelectedClipTab(object sender, EventArgs e)
        {
            object Clip = SelectedTimeline.SelectedEntry;
            if (OpenPage != null || SelectedTimeline.Selection.Count > 1 || (!(Clip is SceneAnimation) && !(Clip is SceneModelClip)))
            {
                return;
            }

            if (DicTabByClip.ContainsKey(Clip))
            {
                TimelineTabs.SelectedTab = DicTabByClip[Clip];
                return;
            }

            Panel ClipTimelineScroll = CreateTimelineScroll();
            SceneWorkbenchTimeline ClipTimeline = new SceneWorkbenchTimeline(GetClipTracks(Clip), GetClipScene(Clip).FrameCount, Clip, ClipTimelineScroll, null);
            ClipTimeline.SelectEntry(Clip);
            AddTimelineTab(GetClipTabName(Clip, SelectedTimeline.SelectedTrack.Name), ClipTimeline, ClipTimelineScroll, Clip);
            TimelineTabs.SelectedTab = DicTabByClip[Clip];
        }

        private static string GetClipTabName(object Clip, string TrackName)
        {
            SceneAnimation AnimationClip = Clip as SceneAnimation;
            if (AnimationClip != null && AnimationClip.AnimationPath.Length > 0)
            {
                return Path.GetFileNameWithoutExtension(AnimationClip.AnimationPath);
            }

            SceneModelClip ModelClip = Clip as SceneModelClip;
            if (ModelClip != null)
            {
                return ModelClip.ModelName + " — " + ModelClip.Clip;
            }

            return TrackName;
        }

        private void CloseSelectedClipTab(object sender, EventArgs e)
        {
            object ClosedClip = null;
            foreach (KeyValuePair<object, TabPage> ClipTab in DicTabByClip)
            {
                if (ClipTab.Value == TimelineTabs.SelectedTab)
                {
                    ClosedClip = ClipTab.Key;
                }
            }

            CloseClipTab(ClosedClip);
        }

        private void CloseClipTab(object Clip)
        {
            TabPage ClipTab = DicTabByClip[Clip];
            if (TimelineTabs.SelectedTab == ClipTab)
            {
                TimelineTabs.SelectedIndex = 0;
            }

            DicTabByClip.Remove(Clip);
            if (Clip is SceneDialoguePage)
            {
                foreach (SceneDialoguePage Page in new List<SceneDialoguePage>(DicDialogueByOpenPage.Keys))
                {
                    if (Page == Clip)
                    {
                        DicDialogueByOpenPage.Remove(Page);
                    }
                }
            }

            DicTimelineByTab.Remove(ClipTab);
            TimelineTabs.TabPages.Remove(ClipTab);
            ClipTab.Dispose();
        }

        private void OpenAnimationEditor(object sender, EventArgs e)
        {
            SceneAnimation AnimationClip = SelectedTimeline.SelectedEntry as SceneAnimation;
            if (AnimationClip != null)
            {
                OpenAnimationFile(AnimationClip.AnimationPath);
            }
        }

        private void OpenAnimationFile(string AnimationPath)
        {
            if (AnimationPath.Length == 0)
            {
                PlaybackStatus.Text = "Choose an animation file first.";
                return;
            }

            string AnimationFilePath = Path.Combine("Content", AnimationPath);
            if (!File.Exists(AnimationFilePath))
            {
                PlaybackStatus.Text = "Animation file not found.";
                return;
            }

            ProjectEternityAnimationEditor AnimationEditor = new ProjectEternityAnimationEditor(AnimationFilePath, null);
            AnimationEditor.AnimationSaved += MarkAnimationSaved;
            AnimationEditor.Show(this);
        }

        private void MarkAnimationSaved(object sender, EventArgs e)
        {
            MarkEdited();
        }

        private void LoadDialoguePages(int PageIndex)
        {
            SelectedPage = null;
            PagePicker.Items.Clear();
            for (int P = 0; P < SelectedDialogue.ListPage.Count; P++)
            {
                PagePicker.Items.Add("Page " + (P + 1));
            }

            if (PagePicker.Items.Count > 0)
            {
                PagePicker.SelectedIndex = Math.Clamp(PageIndex, 0, PagePicker.Items.Count - 1);
            }
            else
            {
                SelectDialoguePage(this, EventArgs.Empty);
            }
        }

        private void SelectDialoguePage(object sender, EventArgs e)
        {
            int PageIndex = PagePicker.SelectedIndex;
            SelectedPage = null;
            PageText.Clear();
            PageText.Enabled = PageIndex >= 0;
            if (PageIndex >= 0)
            {
                SceneDialoguePage DialoguePage = SelectedDialogue.ListPage[PageIndex];
                PageText.Text = DialoguePage.Text;
                SelectedPage = DialoguePage;
            }

            PageProperties.SelectedObject = SelectedPage;
        }

        private void AddDialoguePage(object sender, EventArgs e)
        {
            SelectedDialogue.ListPage.Add(new SceneDialoguePage());
            LoadDialoguePages(SelectedDialogue.ListPage.Count - 1);
            MarkEdited();
        }

        private void RemoveDialoguePage(object sender, EventArgs e)
        {
            int PageIndex = PagePicker.SelectedIndex;
            if (PageIndex >= 0)
            {
                ClosePageTab(SelectedDialogue.ListPage[PageIndex]);
                SelectedDialogue.ListPage.RemoveAt(PageIndex);
                LoadDialoguePages(PageIndex);
                MarkEdited();
            }
        }

        private void ChangeDialogueText(object sender, EventArgs e)
        {
            if (SelectedPage != null)
            {
                SelectedPage.Text = PageText.Text;
                MarkTyped();
            }
        }

        private void ChangeProperty(object sender, PropertyValueChangedEventArgs e)
        {
            string PropertyName = e.ChangedItem.PropertyDescriptor.Name;
            if (SelectedPage != null && sender == PageProperties && PropertyName == nameof(SceneDialoguePage.Text))
            {
                PageText.Text = SelectedPage.Text;
            }

            SceneAnswer ChangedAnswer = Inspector.SelectedObject as SceneAnswer;
            if (sender == Inspector && ChangedAnswer != null && PropertyName == nameof(SceneAnswer.Name))
            {
                ShownPath.RenameConditions(Convert.ToString(e.OldValue), ChangedAnswer.Name);
            }

            bool StageModelSelected = Inspector.SelectedObject is SceneModel || Inspector.SelectedObject is SceneWorldModel;
            if (SelectedTimeline == null && StageModelSelected && PropertyName == nameof(SceneModel.Name))
            {
                MainTimeline.ReplaceTracks(GetSceneTracks());
                RefreshStageList();
            }

            if (sender == Inspector && SelectedTimeline != null && SelectedTimeline.SelectedTrack != null)
            {
                if (PropertyName == nameof(SceneEvent.Frame))
                {
                    // Dragging an entry takes it to another box, not typing its frame.
                    SelectedTimeline.Selection.KeepInTimelines(GetShownLength());
                    Inspector.Refresh();
                }

                SceneWorkbenchTrack ChangedTrack = SelectedTimeline.SelectedTrack;
                bool CameraRenamed = PropertyName == nameof(SceneCameraCut.CameraName);
                bool ObjectKeyMoved = PropertyName == nameof(SceneVectorKey.ObjectName) && ChangedTrack.GroupName != null;
                bool ModelKeyMoved = PropertyName == nameof(SceneTexture.ModelName) && ChangedTrack.Group == SceneWorkbenchTrack.TrackGroups.StageObject;
                bool ClipObjectRenamed = SelectedTimeline.SelectedEntry is SceneAnimation || SelectedTimeline.SelectedEntry is SceneOverlay;
                bool ObjectRenamed = PropertyName == nameof(SceneAnimation.Name) && ClipObjectRenamed;
                if (SelectedTimeline.Selection.Count > 1 || CameraRenamed || ObjectKeyMoved || ModelKeyMoved || ObjectRenamed)
                {
                    RefreshTimelineTracks();
                    if (ObjectRenamed && (SelectedTimeline == MainTimeline || OpenBox != null))
                    {
                        SelectedTimeline.ExpandGroup(SelectedTimeline.SelectedTrack);
                    }
                }
            }

            if (PropertyName == nameof(SceneDialogue.WaitForConfirm))
            {
                SceneBoxEdit.JoinLostStops(Scene);
            }

            MarkEdited();
            if (sender == Inspector && ChangedAnswer != null)
            {
                SelectAnswer();
            }
            else if (TimelineTabs.SelectedTab == BoxTab)
            {
                ShowTimelineSelection(sender, e);
            }
        }

        private void BrowseInspectorAsset(object sender, EventArgs e)
        {
            BrowseAsset(Inspector);
        }

        private void BrowsePageAsset(object sender, EventArgs e)
        {
            BrowseAsset(PageProperties);
        }

        private void BrowseAsset(PropertyGrid Properties)
        {
            if (Properties.SelectedObject == null)
            {
                return;
            }

            GridItem SelectedProperty = Properties.SelectedGridItem;
            if (SelectedProperty == null || SelectedProperty.PropertyDescriptor == null)
            {
                return;
            }

            PropertyDescriptor Field = SelectedProperty.PropertyDescriptor;
            string Filter;
            switch (Field.Name)
            {
                case nameof(SceneModel.ModelPath):
                case nameof(SceneWorldModel.PreviewModelPath):
                case nameof(SceneShadow.ShadowModelPath):
                    Filter = "Models (*.glb)|*.glb";
                    break;

                case nameof(SceneTexture.TexturePath):
                case nameof(SceneMouthTexture.ClosedTexture):
                case nameof(SceneMouthTexture.OpenTexture):
                    Filter = "Compiled textures (*.xnb)|*.xnb";
                    break;

                case nameof(SceneAudio.SoundPath):
                case nameof(SceneDialoguePage.VoicePath):
                    Filter = "Audio (*.wav;*.ogg;*.mp3)|*.wav;*.ogg;*.mp3";
                    break;

                default:
                    PlaybackStatus.Text = "Select a file path in the properties.";
                    return;
            }

            string AssetPath = PickContentAsset(Filter);
            if (AssetPath.Length > 0)
            {
                if (AssetPath.EndsWith(".xnb", StringComparison.OrdinalIgnoreCase))
                {
                    AssetPath = Path.ChangeExtension(AssetPath, null);
                }

                Field.SetValue(Properties.SelectedObject, AssetPath);
                Properties.Refresh();
                MarkEdited();
            }
        }

        private void DeleteEntry(object sender, EventArgs e)
        {
            // The tracks of the whole scene show what the open box holds.
            bool ChangesOtherTracks = OpenBox != null;
            foreach (SceneWorkbenchTrack EntryTrack in SelectedTimeline.Selection.GetTracks())
            {
                if (EntryTrack.IsCameraChangeTrack || EntryTrack.GroupName != null)
                {
                    ChangesOtherTracks = true;
                }
            }

            SelectedTimeline.DeleteSelection();
            if (ChangesOtherTracks)
            {
                RefreshTimelineTracks();
            }
        }

        /// <summary>
        /// Closes the tabs of what the scene no longer has. Deleting a question deletes its answers and what they hold.
        /// </summary>
        private void CloseLostTabs()
        {
            foreach (object Clip in new List<object>(DicTabByClip.Keys))
            {
                bool Kept = GetClipScene(Clip) != null;
                if (Clip is SceneDialoguePage)
                {
                    Kept = ShownPath.Holds(DicDialogueByOpenPage[(SceneDialoguePage)Clip]);
                }
                else if (Clip is SceneBox)
                {
                    Kept = ShownPath.Holds((SceneBox)Clip);
                }

                if (!Kept)
                {
                    CloseClipTab(Clip);
                }
            }
        }

        private void FillAddedDialogue(object sender, EventArgs e)
        {
            SceneDialogue AddedDialogue = ((SceneWorkbenchTimeline)sender).SelectedEntry as SceneDialogue;
            if (AddedDialogue != null)
            {
                SceneBoxEdit.TakeBoxAnimation(Scene, AddedDialogue);
            }
        }

        private void TimelineEdited(object sender, EventArgs e)
        {
            SceneBoxEdit.JoinLostStops(Scene);
            if (sender == SelectedTimeline && SelectedTimeline.SelectedEntry is SceneCameraCut)
            {
                RefreshTimelineTracks();
            }

            SceneMouthTexture EditedMouthTexture = SelectedTimeline.SelectedEntry as SceneMouthTexture;
            if (EditedMouthTexture != null && EditedMouthTexture.Material.Length == 0)
            {
                FillMouthTexture(EditedMouthTexture);
            }

            Inspector.Refresh();
            MarkEdited();
        }

        /// <summary>
        /// The box whose length the toolbar gives: the open one, or the one selected on the main timeline; null when it gives that of a page or of the whole scene.
        /// </summary>
        private SceneBox GetMeasuredBox()
        {
            if (TimelineTabs.SelectedTab == BoxTab)
            {
                return BoxTab.SelectedBox;
            }

            if (OpenClip == null || OpenPage != null)
            {
                return null;
            }

            return ShownPath.GetBox(GetClipScene(OpenClip));
        }

        private int GetShownLength()
        {
            SceneBox MeasuredBox = GetMeasuredBox();
            if (OpenPage != null)
            {
                return OpenPage.Motion.FrameCount;
            }

            if (MeasuredBox != null)
            {
                return MeasuredBox.Timeline.FrameCount;
            }

            return Scene.GetLength();
        }

        private void ShowLength()
        {
            SceneBox MeasuredBox = GetMeasuredBox();
            // A dialogue or a signal lasts until the player or the game lets the scene go on.
            SceneLength.Enabled = MeasuredBox == null || SceneBoxEdit.GetStop(MeasuredBox) == null;
            LengthCaption.Text = "Scene frames";
            if (OpenPage != null)
            {
                LengthCaption.Text = "Page frames";
            }
            else if (MeasuredBox != null)
            {
                LengthCaption.Text = "Box frames";
            }

            int ShownLength = GetShownLength();
            SceneLength.Maximum = Math.Max(SceneLength.Maximum, ShownLength);
            SceneLength.Value = ShownLength;
        }

        /// <summary>
        /// Gives another length to what the toolbar shows. That of the scene changes with its last box.
        /// </summary>
        private void ChangeSceneLength(object sender, EventArgs e)
        {
            int AddedFrames = Convert.ToInt32(SceneLength.Value) - GetShownLength();
            if (AddedFrames == 0)
            {
                return;
            }

            if (OpenPage != null)
            {
                OpenPage.Motion.FrameCount += AddedFrames;
                PageFrame = Math.Min(PageFrame, OpenPage.Motion.FrameCount - 1);
            }
            else
            {
                SceneBox ChangedBox = GetMeasuredBox();
                if (ChangedBox == null)
                {
                    ChangedBox = Scene.ListBox[Scene.ListBox.Count - 1];
                }

                SetBoxLength(ChangedBox, ChangedBox.Timeline.FrameCount + AddedFrames);
            }

            MarkTyped();
            ShowFrame();
        }

        private static string GetContentRelativePath(string ItemPath)
        {
            return Path.GetRelativePath("Content", ItemPath).Replace('\\', '/');
        }

        private void ChooseNextScene(object sender, EventArgs e)
        {
            List<string> ListScenePath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathScenes, "Next scene", false);
            if (ListScenePath != null)
            {
                SetNextScene(GetContentRelativePath(ListScenePath[0]));
            }
        }

        private string PickContentAsset(string Filter)
        {
            string ContentRoot = Path.GetFullPath("Content");
            OpenFileDialog Picker = new OpenFileDialog();
            Picker.InitialDirectory = ContentRoot;
            Picker.Filter = Filter;
            DialogResult PickerResult = Picker.ShowDialog(this);
            string PickedFilePath = Picker.FileName;
            Picker.Dispose();
            if (PickerResult != DialogResult.OK)
            {
                return string.Empty;
            }

            string AssetPath = Path.GetRelativePath(ContentRoot, PickedFilePath).Replace('\\', '/');
            if (AssetPath.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(AssetPath))
            {
                PlaybackStatus.Text = "Choose a file inside Content.";
                return string.Empty;
            }

            return AssetPath;
        }

        private void ChangePreviewPlayerName(object sender, EventArgs e)
        {
            MarkPreviewChanged();
        }

        private void ChoosePreviewPlayerModel(object sender, EventArgs e)
        {
            string ModelPath = PickContentAsset("glTF model (*.glb)|*.glb");
            if (ModelPath.Length > 0)
            {
                PreviewPlayerModelPath = ModelPath;
                ShowPreviewPlayerAppearance();
                MarkPreviewChanged();
            }
        }

        private void ChoosePreviewPlayerPortrait(object sender, EventArgs e)
        {
            List<string> ListPortraitPath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimations, "Preview player portrait", false);
            if (ListPortraitPath != null)
            {
                PreviewPlayerPortraitPath = GetContentRelativePath(ListPortraitPath[0]);
                ShowPreviewPlayerAppearance();
                MarkPreviewChanged();
            }
        }

        private void ResetPreviewPlayer(object sender, EventArgs e)
        {
            PreviewPlayerModelPath = string.Empty;
            PreviewPlayerPortraitPath = string.Empty;
            PreviewPlayerName.Text = DefaultPreviewPlayerName;
            ShowPreviewPlayerAppearance();
            MarkPreviewChanged();
        }

        private void ShowPreviewPlayerAppearance()
        {
            string ModelName = "scene model";
            if (PreviewPlayerModelPath.Length > 0)
            {
                ModelName = Path.GetFileNameWithoutExtension(PreviewPlayerModelPath);
            }

            string PortraitName = "scene portraits";
            if (PreviewPlayerPortraitPath.Length > 0)
            {
                PortraitName = Path.GetFileNameWithoutExtension(PreviewPlayerPortraitPath);
            }

            PreviewPlayerAppearance.Text = ModelName + ", " + PortraitName;
        }

        private void MarkPreviewChanged()
        {
            StopPlaying();
            PreviewNeedsReload = true;
            EditClock.Restart();
            ShowFrame();
        }

        /// <summary>
        /// Stops the preview. It went on past the timeline of a tab opened for a part of the scene: the playhead comes back to it.
        /// </summary>
        private void StopPlaying()
        {
            if (Playing && OpenClip != null)
            {
                ShowOpenClip();
            }

            Playing = false;
        }

        private void LoadPreview(int Frame)
        {
            PlayedPath = null;
            Preview.ShowAnswers(ShownPath.GetShownAnswers(), ShownPath.GetStoryAnswers(), ShownPath.OpenAnswer);
            Preview.LoadScene(GetContentRelativePath(FilePath), Scene, Frame, PreviewPlayerName.Text, PreviewPlayerModelPath, PreviewPlayerPortraitPath);
        }

        private void ClearNextScene(object sender, EventArgs e)
        {
            SetNextScene(string.Empty);
        }

        private void SetNextScene(string ScenePath)
        {
            Scene.NextScene.ScenePath = ScenePath;
            NextSceneBox.Text = ScenePath;
            MarkEdited();
        }

        private void OpenNextScene(object sender, EventArgs e)
        {
            if (Scene.NextScene.ScenePath.Length == 0)
            {
                PlaybackStatus.Text = "This scene has no next scene.";
                return;
            }

            OpenScene(Scene.NextScene.ScenePath);
        }

        private void OpenScene(string ScenePath)
        {
            string NextScenePath = Path.Combine("Content", ScenePath);
            if (!File.Exists(NextScenePath))
            {
                PlaybackStatus.Text = "Next scene file not found.";
                return;
            }

            new SceneWorkbench(NextScenePath, null).Show();
        }

        private void MarkEdited()
        {
            HasUnsavedEdits = true;
            RecordEdit();
            MarkPreviewChanged();
        }

        private void MarkTyped()
        {
            HasUnsavedEdits = true;
            TypingRecorded = false;
            MarkPreviewChanged();
        }

        private void RecordEdit()
        {
            SceneDialogue EditedDialogue = SelectedDialogue;
            TypingRecorded = true;
            SceneBoxEdit.SeparateStops(Scene);
            History.Record(Scene);
            ShowHistoryButtons();
            RefreshShownPath();
            ShowBoxes();
            bool BoxTabOpen = OpenBox != null;
            CloseLostTabs();
            if (BoxTabOpen && OpenBox == null && EditedDialogue != null && ShownPath.Holds(EditedDialogue))
            {
                // The dialogue that was being written in a box got one for itself.
                BoxTab.Select(ShownPath.GetBox(ShownPath.GetTimeline(EditedDialogue)), null);
                SelectBox(this, EventArgs.Empty);
            }

            ShowFrame();
        }

        private void ShowHistoryButtons()
        {
            UndoButton.Enabled = History.CanUndo;
            RedoButton.Enabled = History.CanRedo;
        }

        private void Undo(object sender, EventArgs e)
        {
            FinishPlacement();
            RecordTyping();
            if (History.CanUndo)
            {
                RestoreScene(History.Undo());
            }
        }

        private void Redo(object sender, EventArgs e)
        {
            FinishPlacement();
            RecordTyping();
            if (History.CanRedo)
            {
                RestoreScene(History.Redo());
            }
        }

        private void RecordTyping()
        {
            if (!TypingRecorded)
            {
                RecordEdit();
            }
        }

        /// <summary>
        /// Shows an earlier or later state of the scene, on the same frame, page timeline and selection.
        /// </summary>
        private void RestoreScene(CinematicScene RestoredScene)
        {
            StopPlaying();
            int DialogueIndex = -1;
            int PageIndex = -1;
            int ShownPageFrame = PageFrame;
            List<int> ListOpenPlace = new List<int>();
            if (OpenPage != null)
            {
                SceneDialogue Dialogue = DicDialogueByOpenPage[OpenPage];
                CinematicScene DialogueHolder = ShownPath.GetHolder(ShownPath.GetTimeline(Dialogue));
                ListOpenPlace = ShownPath.GetPlace(ShownPath.GetAnswer(DialogueHolder));
                DialogueIndex = SceneShownPath.GetDialogues(DialogueHolder).IndexOf(Dialogue);
                PageIndex = Dialogue.ListPage.IndexOf(OpenPage);
            }

            Dictionary<SceneBox, SceneBox> DicRestoredBoxByOpenBox = new Dictionary<SceneBox, SceneBox>();
            foreach (object Clip in DicTabByClip.Keys)
            {
                SceneBox TabBox = Clip as SceneBox;
                if (TabBox != null)
                {
                    int FirstFrame = 0;
                    DicRestoredBoxByOpenBox.Add(TabBox, ShownPath.GetSameBox(TabBox, RestoredScene, ref FirstFrame));
                }
            }

            SceneBox SelectedBox = null;
            if (BoxTab.SelectedBox != null)
            {
                int FirstFrame = 0;
                SelectedBox = ShownPath.GetSameBox(BoxTab.SelectedBox, RestoredScene, ref FirstFrame);
            }

            List<int> ListSelectedPlace = ShownPath.GetPlace(BoxTab.SelectedAnswer);
            SceneRoutePart FramePart = ShownPath.Route.GetRoutePart(CurrentFrame);
            int BoxFrame = FramePart.GetTimelineFrame(CurrentFrame);
            SceneBox FrameBox = ShownPath.GetSameBox(ShownPath.GetBox(FramePart.Timeline), RestoredScene, ref BoxFrame);
            SceneWorkbenchTrack SelectedTrack = null;
            List<SceneTrackPlaces> ListTrackPlaces = new List<SceneTrackPlaces>();
            if (SelectedTimeline != null)
            {
                SelectedTrack = SelectedTimeline.SelectedTrack;
                ListTrackPlaces = SelectedTimeline.Selection.GetPlaces();
            }

            int DialoguePageIndex = PagePicker.SelectedIndex;
            ShownPath.ReadAgain(RestoredScene);
            CurrentFrame = Math.Max(0, ShownPath.Route.GetRouteFrame(FrameBox.Timeline, BoxFrame));
            KeepBoxTabs(DicRestoredBoxByOpenBox);
            BoxTab.Select(SelectedBox, ShownPath.GetAnswer(SceneShownPath.GetTimelineAt(RestoredScene, ListSelectedPlace)));
            ReplaceScene(RestoredScene);
            List<SceneDialogue> ListRestoredDialogue = SceneShownPath.GetDialogues(SceneShownPath.GetTimelineAt(Scene, ListOpenPlace));
            if (DialogueIndex >= 0 && DialogueIndex < ListRestoredDialogue.Count && PageIndex < ListRestoredDialogue[DialogueIndex].ListPage.Count)
            {
                OpenPageTab(ListRestoredDialogue[DialogueIndex], ListRestoredDialogue[DialogueIndex].ListPage[PageIndex]);
                PageFrame = Math.Min(ShownPageFrame, OpenPage.Motion.FrameCount - 1);
            }

            if (SelectedTimeline != null)
            {
                SelectRestoredEntries(SelectedTrack, ListTrackPlaces);
                if (TimelineTabs.SelectedTab == BoxTab && SelectedTimeline.SelectedEntry == null)
                {
                    ShowSelectedBox(null);
                }

                if (SelectedDialogue != null)
                {
                    LoadDialoguePages(DialoguePageIndex);
                }
            }

            HasUnsavedEdits = !History.IsSaved;
            ShowHistoryButtons();
            MarkPreviewChanged();
        }

        /// <summary>
        /// Keeps the tabs open on the boxes that stand at the same places in the restored scene. A box can only have one.
        /// </summary>
        private void KeepBoxTabs(Dictionary<SceneBox, SceneBox> DicRestoredBoxByOpenBox)
        {
            foreach (KeyValuePair<SceneBox, SceneBox> RestoredBox in DicRestoredBoxByOpenBox)
            {
                if (DicTabByClip.ContainsKey(RestoredBox.Value))
                {
                    continue;
                }

                DicTabByClip.Add(RestoredBox.Value, DicTabByClip[RestoredBox.Key]);
                DicTabByClip.Remove(RestoredBox.Key);
                if (OpenBox == RestoredBox.Key)
                {
                    OpenBox = RestoredBox.Value;
                    OpenClip = RestoredBox.Value;
                }
            }
        }

        private void SelectRestoredEntries(SceneWorkbenchTrack MainTrack, List<SceneTrackPlaces> ListTrackPlaces)
        {
            List<SceneWorkbenchTrack> ListEditedTrack = GetEditedTracks();
            SelectedTimeline.ReplaceTracks(ListEditedTrack);
            if (MainTrack == null)
            {
                return;
            }

            object MainEntry = null;
            HashSet<object> SetRestoredEntry = new HashSet<object>();
            foreach (SceneWorkbenchTrack EditedTrack in ListEditedTrack)
            {
                foreach (SceneTrackPlaces TrackPlaces in ListTrackPlaces)
                {
                    if (EditedTrack.IsSameTrack(TrackPlaces.Track))
                    {
                        List<object> ListFoundEntry = TrackPlaces.FindEntries(EditedTrack);
                        SetRestoredEntry.UnionWith(ListFoundEntry);
                        if (ListFoundEntry.Count > 0 && EditedTrack.IsSameTrack(MainTrack))
                        {
                            MainEntry = ListFoundEntry[0];
                        }
                    }
                }

                if (EditedTrack.IsSameTrack(MainTrack))
                {
                    SelectedTimeline.SelectEntry(EditedTrack, MainEntry);
                }
            }

            if (SetRestoredEntry.Count > 1)
            {
                SelectedTimeline.SelectEntries(SetRestoredEntry, MainEntry);
            }
        }

        private void CopyEntry(object sender, EventArgs e)
        {
            if (TimelineTabs.SelectedTab == BoxTab && !IsCueSelected())
            {
                CopyBox();
                return;
            }

            if (SelectedTimeline == null || SelectedTimeline.SelectedEntry == null)
            {
                PlaybackStatus.Text = "Select a timeline entry to copy.";
                return;
            }

            SceneTimelineSelection Selection = SelectedTimeline.Selection;
            CinematicScene CopiedScene = new CinematicScene();
            SetCopiedEventType.Clear();
            if (OpenClip != null)
            {
                CopyEntries(CopiedScene, GetClipScene(OpenClip));
            }
            else
            {
                foreach (SceneRoutePart RoutePart in ShownPath.Route.GetRouteParts())
                {
                    CopyRouteEntries(CopiedScene, RoutePart);
                }

                CopyEntries(CopiedScene, Scene);
            }

            ArrayCopiedSnapshot = SceneSnapshot.Write(CopiedScene);
            string FirstFrameName = SelectedTimeline.GetFrameName(Selection.GetFirstFrame());
            PlaybackStatus.Text = "Copied " + Selection.MainTrack.GetDisplayName() + " from frame " + FirstFrameName;
            if (Selection.Count > 1)
            {
                PlaybackStatus.Text = "Copied " + Selection.Count + " entries from frame " + FirstFrameName + " to " + SelectedTimeline.GetFrameName(Selection.GetLastFrame());
            }
        }

        private void CopyBox()
        {
            SceneBox CopiedBox = BoxTab.SelectedBox;
            if (CopiedBox == null)
            {
                PlaybackStatus.Text = "Select a box to copy.";
                return;
            }

            CinematicScene CopiedScene = new CinematicScene();
            CopiedScene.ListBox.Add(CopiedBox);
            SetCopiedEventType.Clear();
            SetCopiedEventType.Add(SceneBox.EventType);
            ArrayCopiedSnapshot = SceneSnapshot.Write(CopiedScene);
            PlaybackStatus.Text = "Copied " + BoxTab.GetTitle(CopiedBox) + ". It can be pasted in another scene too.";
        }

        /// <summary>
        /// Copies the selected entries a timeline holds.
        /// </summary>
        private void CopyEntries(CinematicScene CopiedScene, CinematicScene CopiedTimeline)
        {
            foreach (SceneEvent SceneEntry in CopiedTimeline.GetSceneEvents())
            {
                if (SelectedTimeline.Selection.Contains(SceneEntry))
                {
                    SceneEntry.AddToScene(CopiedScene);
                    SetCopiedEventType.Add(SceneEntry.SceneEventType);
                }
            }
        }

        /// <summary>
        /// Copies the selected entries of one part of the path on the frames it shows them, so they keep their distance from those of the other parts.
        /// </summary>
        private void CopyRouteEntries(CinematicScene CopiedScene, SceneRoutePart RoutePart)
        {
            CinematicScene PartScene = new CinematicScene();
            foreach (SceneEvent SceneEntry in RoutePart.Timeline.GetSceneEvents())
            {
                int RouteFrame = ShownPath.Route.GetRouteFrame(RoutePart.Timeline, SceneEntry.Frame);
                if (SelectedTimeline.Selection.Contains(SceneEntry) && ShownPath.Route.GetRoutePart(RouteFrame) == RoutePart)
                {
                    SceneEntry.AddToScene(PartScene);
                    SetCopiedEventType.Add(SceneEntry.SceneEventType);
                }
            }

            CinematicScene MovedScene = SceneSnapshot.Read(SceneSnapshot.Write(PartScene), DicSceneEventByType);
            foreach (SceneEvent MovedEntry in MovedScene.GetSceneEvents())
            {
                if (SetCopiedEventType.Contains(MovedEntry.SceneEventType))
                {
                    SceneMovement.MoveEvent(MovedEntry, RoutePart.Frame - RoutePart.TimelineFrame);
                    MovedEntry.AddToScene(CopiedScene);
                }
            }
        }

        /// <summary>
        /// Pastes the copied entries from the shown frame on. Those copied from one object or camera go to the one whose track is selected.
        /// </summary>
        private void PasteEntry(object sender, EventArgs e)
        {
            if (ArrayCopiedSnapshot == null || SelectedTimeline == null)
            {
                PlaybackStatus.Text = "Copy a timeline entry, then open the timeline to paste it in.";
                return;
            }

            CinematicScene CopiedScene = SceneSnapshot.Read(ArrayCopiedSnapshot, DicSceneEventByType);
            if (SetCopiedEventType.Contains(SceneBox.EventType))
            {
                TimelineTabs.SelectedTab = BoxTab;
                BoxTab.PasteBox(CopiedScene.ListBox[0]);
                return;
            }

            foreach (string CopiedEventType in SetCopiedEventType)
            {
                if (OpenPage != null && !SceneDialogueMotion.CanHold(CopiedEventType))
                {
                    PlaybackStatus.Text = "A page timeline can't hold this kind of entry.";
                    return;
                }

                if (OpenClip != null && !SceneDialogueAnswer.CanHold(CopiedEventType))
                {
                    PlaybackStatus.Text = "A box can't hold this kind of entry. Paste it on All tracks.";
                    return;
                }
            }

            List<SceneEvent> ListPastedEntry = new List<SceneEvent>();
            int FirstFrame = int.MaxValue;
            int LastFrame = 0;
            // The settings saved beside the entries are read with them, only the entries themselves are pasted.
            foreach (SceneEvent CopiedEvent in CopiedScene.GetSceneEvents())
            {
                if (SetCopiedEventType.Contains(CopiedEvent.SceneEventType))
                {
                    ListPastedEntry.Add(CopiedEvent);
                    FirstFrame = Math.Min(FirstFrame, CopiedEvent.Frame);
                    LastFrame = Math.Max(LastFrame, CopiedEvent.Frame);
                }
            }

            int TimelineLength = ShownPath.Route.FrameCount;
            if (OpenClip != null)
            {
                TimelineLength = GetClipScene(OpenClip).FrameCount;
            }

            if (LastFrame - FirstFrame >= TimelineLength)
            {
                PlaybackStatus.Text = "The copied entries cover " + (LastFrame - FirstFrame + 1) + " frames, more than this timeline has.";
                return;
            }

            SceneWorkbenchTrack TargetTrack = SelectedTimeline.SelectedTrack;
            if (OpenPage == null)
            {
                ShowSceneTimeline();
            }

            GiveToTrack(ListPastedEntry, TargetTrack);
            if (OpenClip != null)
            {
                PasteInTimeline(ListPastedEntry, FirstFrame);
            }
            else
            {
                PasteInBoxes(ListPastedEntry, FirstFrame, LastFrame);
            }

            SelectAddedEntries(new HashSet<object>(ListPastedEntry));
        }

        /// <summary>
        /// Gives the pasted entries to the object or camera whose track is selected.
        /// </summary>
        private void GiveToTrack(List<SceneEvent> ListPastedEntry, SceneWorkbenchTrack TargetTrack)
        {
            if (TargetTrack == null || TargetTrack.GroupName == null)
            {
                return;
            }

            CinematicScene EditedScene = GetEditedScene();
            foreach (SceneEvent PastedEntry in ListPastedEntry)
            {
                PastedEntry.AddToScene(EditedScene);
            }

            // Their names are known once a timeline of the scene holds them.
            List<SceneWorkbenchTrack> ListEditedTrack = GetPageOrBoxTracks(EditedScene);
            SceneTimelineSelection PastedSelection = new SceneTimelineSelection();
            PastedSelection.SelectAll(ListEditedTrack, new HashSet<object>(ListPastedEntry), null);
            PastedSelection.GiveToObject(TargetTrack, ListEditedTrack);
            PastedSelection.Delete();
        }

        // On a page or a box, everything moves back together when its end is too close.
        private void PasteInTimeline(List<SceneEvent> ListPastedEntry, int FirstFrame)
        {
            CinematicScene EditedScene = GetEditedScene();
            foreach (SceneEvent PastedEntry in ListPastedEntry)
            {
                PastedEntry.AddToScene(EditedScene);
            }

            SceneTimelineSelection PastedSelection = new SceneTimelineSelection();
            PastedSelection.SelectAll(GetPageOrBoxTracks(EditedScene), new HashSet<object>(ListPastedEntry), null);
            int MovedFrameCount = Math.Min(GetEditedFrame() - FirstFrame, PastedSelection.GetLargestMove(EditedScene.FrameCount, OpenPage != null));
            PastedSelection.Move(Math.Max(MovedFrameCount, -FirstFrame));
        }

        // On the whole scene, each entry goes to the box that plays on its frame. What sets the stage isn't in a box.
        private void PasteInBoxes(List<SceneEvent> ListPastedEntry, int FirstFrame, int LastFrame)
        {
            int PastedStart = Math.Min(CurrentFrame, ShownPath.Route.FrameCount - 1 - (LastFrame - FirstFrame));
            foreach (SceneEvent PastedEntry in ListPastedEntry)
            {
                int RouteFrame = PastedStart + PastedEntry.Frame - FirstFrame;
                SceneRoutePart FramePart = ShownPath.Route.GetRoutePart(RouteFrame);
                if (SceneDialogueAnswer.CanHold(PastedEntry.SceneEventType))
                {
                    SceneMovement.MoveEvent(PastedEntry, FramePart.GetTimelineFrame(RouteFrame) - PastedEntry.Frame);
                    PastedEntry.AddToScene(FramePart.Timeline);
                }
                else
                {
                    PastedEntry.Frame = RouteFrame;
                    PastedEntry.AddToScene(Scene);
                }
            }
        }

        // The tracks of one page or box, on its own frames.
        private List<SceneWorkbenchTrack> GetPageOrBoxTracks(CinematicScene EditedScene)
        {
            if (OpenPage != null)
            {
                return GetPageTracks(EditedScene);
            }

            return GetTimelineTracks(EditedScene, false);
        }

        private void ZoomIn(object sender, EventArgs e)
        {
            SelectedTimeline.ZoomIn();
        }

        private void ZoomOut(object sender, EventArgs e)
        {
            SelectedTimeline.ZoomOut();
        }

        private void ShowWholeTimeline(object sender, EventArgs e)
        {
            SelectedTimeline.ShowWholeScene();
        }

        private void ShowNameMenu(object sender, EventArgs e)
        {
            while (NameMenu.Items.Count > 0)
            {
                NameMenu.Items[0].Dispose();
            }

            SortedSet<string> SetObjectName = GetStageObjectNames();
            SetObjectName.UnionWith(GetAnimationNames());
            object NamedEntry = Inspector.SelectedObject;
            if (NamedEntry is SceneCameraFollow)
            {
                AddNameChoices("Followed object", nameof(SceneCameraFollow.ObjectName), SetObjectName);
            }
            else if (NamedEntry is SceneCameraFocus)
            {
                AddNameChoices("Object in focus", nameof(SceneCameraFocus.ObjectName), SetObjectName);
            }
            else if (NamedEntry is ScenePointLight)
            {
                AddNameChoices("Object holding the light", nameof(ScenePointLight.PositionNode), SetObjectName);
            }
            else if (NamedEntry is SceneModel)
            {
                AddNameChoices("Parent model", nameof(SceneModel.ParentModelName), GetStageModelNames());
                AddNameChoices("Idle animation", nameof(SceneModel.IdleClip), GetClipNames(nameof(SceneModel.Name)));
            }
            else if (NamedEntry is SceneWorldModel)
            {
                AddGameCharacterChoices();
                AddNameChoices("Idle animation", nameof(SceneWorldModel.IdleClip), GetClipNames(nameof(SceneWorldModel.Name)));
            }
            else if (NamedEntry is SceneTexture)
            {
                string ModelName = ((SceneTexture)NamedEntry).ModelName;
                AddNameChoices("Material", nameof(SceneTexture.Material), GetMaterialNames(ModelName));
                AddNameChoices("Texture", nameof(SceneTexture.TexturePath), GetFaceTexturePaths(ModelName));
            }
            else if (NamedEntry is SceneMouthTexture)
            {
                string ModelName = ((SceneMouthTexture)NamedEntry).ModelName;
                SortedSet<string> SetTexturePath = GetFaceTexturePaths(ModelName);
                AddNameChoices("Speaker", nameof(SceneMouthTexture.Speaker), GetSpeakerNames());
                AddNameChoices("Material", nameof(SceneMouthTexture.Material), GetMaterialNames(ModelName));
                AddNameChoices("Closed mouth", nameof(SceneMouthTexture.ClosedTexture), SetTexturePath);
                AddNameChoices("Open mouth", nameof(SceneMouthTexture.OpenTexture), SetTexturePath);
            }
            else if (NamedEntry is SceneGesture)
            {
                AddNameChoices("Animation", nameof(SceneGesture.Clip), GetClipNames(nameof(SceneGesture.ModelName)));
                AddBoneChoices((SceneGesture)NamedEntry);
            }
            else
            {
                AddNameChoices("Animation", nameof(SceneModelClip.Clip), GetClipNames(nameof(SceneModelClip.ModelName)));
            }

            NameMenu.Show(ChooseNameButton, new System.Drawing.Point(0, ChooseNameButton.Height));
        }

        /// <summary>
        /// The animations of the model the shown entry names in that property.
        /// </summary>
        private List<string> GetClipNames(string ModelNameProperty)
        {
            ReloadPreview();
            object NamedEntry = Inspector.SelectedObject;
            return Preview.GetModelClipNames(Convert.ToString(TypeDescriptor.GetProperties(NamedEntry)[ModelNameProperty].GetValue(NamedEntry)));
        }

        private List<string> GetMaterialNames(string ModelName)
        {
            ReloadPreview();
            return Preview.GetModelMaterialNames(ModelName);
        }

        /// <summary>
        /// The textures the scene and its pages already show on a model.
        /// </summary>
        private SortedSet<string> GetFaceTexturePaths(string ModelName)
        {
            SortedSet<string> SetTexturePath = new SortedSet<string>(StringComparer.Ordinal);
            foreach (CinematicScene TexturedScene in Scene.GetAllTimelines())
            {
                foreach (SceneTexture TextureCue in TexturedScene.ListTexture)
                {
                    if (TextureCue.ModelName == ModelName && TextureCue.TexturePath.Length > 0)
                    {
                        SetTexturePath.Add(TextureCue.TexturePath);
                    }
                }
            }

            return SetTexturePath;
        }

        private SortedSet<string> GetSpeakerNames()
        {
            SortedSet<string> SetSpeakerName = new SortedSet<string>(StringComparer.Ordinal);
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneDialogue Dialogue in SceneTimeline.ListDialogue)
                {
                    foreach (SceneDialoguePage Page in Dialogue.ListPage)
                    {
                        if (Page.SpeakerSource == SceneDialoguePage.SpeakerSources.FixedName && Page.Speaker.Length > 0)
                        {
                            SetSpeakerName.Add(Page.Speaker);
                        }
                    }
                }
            }

            return SetSpeakerName;
        }

        private void AddNameChoices(string Caption, string PropertyName, IEnumerable<string> ListName)
        {
            ToolStripMenuItem PropertyMenu = new ToolStripMenuItem(Caption);
            PropertyMenu.Name = PropertyName;
            PropertyMenu.DropDownItemClicked += ChooseName;
            PropertyMenu.DropDownItems.Add("(none)").Name = string.Empty;
            foreach (string ChoiceName in ListName)
            {
                PropertyMenu.DropDownItems.Add(ChoiceName.Replace("&", "&&")).Name = ChoiceName;
            }

            NameMenu.Items.Add(PropertyMenu);
        }

        /// <summary>
        /// Adds the characters the open game can lend where it shows the scene.
        /// </summary>
        private void AddGameCharacterChoices()
        {
            SceneViewCast GameCast = Preview.GameCast;
            if (GameCast == null)
            {
                return;
            }

            ToolStripMenuItem PropertyMenu = new ToolStripMenuItem("Character of the game");
            PropertyMenu.Name = nameof(SceneWorldModel.WorldName);
            PropertyMenu.DropDownItemClicked += ChooseName;
            PropertyMenu.DropDownItems.Add("(none)").Name = string.Empty;
            for (int N = 0; N < GameCast.ListWorldName.Count; N++)
            {
                PropertyMenu.DropDownItems.Add(GameCast.ListWorldNameLabel[N].Replace("&", "&&")).Name = GameCast.ListWorldName[N];
            }

            NameMenu.Items.Add(PropertyMenu);
        }

        /// <summary>
        /// Adds the bones a gesture can move. The menu stays open to choose several, and the preview shows the one the mouse is on.
        /// </summary>
        private void AddBoneChoices(SceneGesture Gesture)
        {
            ToolStripMenuItem BoneMenu = new ToolStripMenuItem("Parts of the body");
            BoneMenu.Name = nameof(SceneGesture.Bones);
            BoneMenu.DropDownItemClicked += ChooseBone;
            BoneMenu.DropDown.Closing += KeepBoneMenuOpen;
            List<string> ListChosenBone = Gesture.GetBoneNames();
            foreach (string BoneName in Preview.GetModelBoneNames(Gesture.ModelName))
            {
                ToolStripMenuItem BoneItem = new ToolStripMenuItem(BoneName.Replace("&", "&&"));
                BoneItem.Name = BoneName;
                BoneItem.Checked = ListChosenBone.Contains(BoneName);
                BoneItem.MouseEnter += PointAtBone;
                BoneItem.MouseLeave += LeaveBone;
                BoneMenu.DropDownItems.Add(BoneItem);
            }

            NameMenu.Items.Add(BoneMenu);
        }

        private void PointAtBone(object sender, EventArgs e)
        {
            Preview.PointAtBone(((ToolStripItem)sender).Name);
        }

        private void LeaveBone(object sender, EventArgs e)
        {
            Preview.PointAtBone(string.Empty);
        }

        private void KeepBoneMenuOpen(object sender, ToolStripDropDownClosingEventArgs e)
        {
            e.Cancel = e.CloseReason == ToolStripDropDownCloseReason.ItemClicked;
        }

        /// <summary>
        /// Adds the clicked bone to the gesture, or takes it out.
        /// </summary>
        private void ChooseBone(object sender, ToolStripItemClickedEventArgs e)
        {
            SceneGesture Gesture = (SceneGesture)Inspector.SelectedObject;
            List<string> ListChosenBone = Gesture.GetBoneNames();
            ToolStripMenuItem BoneItem = (ToolStripMenuItem)e.ClickedItem;
            BoneItem.Checked = !BoneItem.Checked;
            if (BoneItem.Checked)
            {
                ListChosenBone.Add(BoneItem.Name);
            }
            else
            {
                ListChosenBone.Remove(BoneItem.Name);
            }

            Gesture.Bones = string.Join(", ", ListChosenBone);
            Inspector.Refresh();
            MarkEdited();
        }

        private void ChooseName(object sender, ToolStripItemClickedEventArgs e)
        {
            object NamedEntry = Inspector.SelectedObject;
            TypeDescriptor.GetProperties(NamedEntry)[e.ClickedItem.OwnerItem.Name].SetValue(NamedEntry, e.ClickedItem.Name);
            Inspector.Refresh();
            MarkEdited();
        }

        /// <summary>
        /// The control being typed in keeps its own copy, paste, undo and delete keys.
        /// </summary>
        private bool IsTyping()
        {
            Control FocusedControl = ActiveControl;
            while (FocusedControl is ContainerControl && ((ContainerControl)FocusedControl).ActiveControl != null)
            {
                FocusedControl = ((ContainerControl)FocusedControl).ActiveControl;
            }

            return FocusedControl is TextBoxBase && !((TextBoxBase)FocusedControl).ReadOnly;
        }

        protected override bool ProcessCmdKey(ref Message Msg, Keys KeyData)
        {
            if (KeyData == (Keys.Control | Keys.S))
            {
                Save(this, EventArgs.Empty);
                return true;
            }

            if (IsTyping())
            {
                return base.ProcessCmdKey(ref Msg, KeyData);
            }

            switch (KeyData)
            {
                case Keys.Control | Keys.Z:
                    Undo(this, EventArgs.Empty);
                    return true;

                case Keys.Control | Keys.Y:
                case Keys.Control | Keys.Shift | Keys.Z:
                    Redo(this, EventArgs.Empty);
                    return true;

                case Keys.Control | Keys.C:
                    CopyEntry(this, EventArgs.Empty);
                    return true;

                case Keys.Control | Keys.V:
                    PasteEntry(this, EventArgs.Empty);
                    return true;
            }

            bool TimelineFocused = SelectedTimeline != null && (SelectedTimeline.Focused || BoxTab.BoxesFocused);
            if (KeyData == Keys.F && Preview.FreeView && (Preview.Focused || TimelineFocused))
            {
                CenterFreeView();
                return true;
            }

            if (TimelineFocused)
            {
                switch (KeyData)
                {
                    case Keys.Delete:
                        if (BoxTab.BoxesFocused)
                        {
                            DeleteBoxOrCue(this, EventArgs.Empty);
                        }
                        else if (SelectedTimeline.SelectedEntry != null)
                        {
                            DeleteEntry(this, EventArgs.Empty);
                        }

                        return true;

                    case Keys.Left:
                        StepFrame(-1);
                        return true;

                    case Keys.Right:
                        StepFrame(1);
                        return true;
                }
            }

            return base.ProcessCmdKey(ref Msg, KeyData);
        }

        private void StepFrame(int Step)
        {
            if (OpenClip != null)
            {
                ShowEditedFrame(Math.Clamp(SelectedTimeline.Frame + Step, 0, GetClipScene(OpenClip).FrameCount - 1));
            }
            else
            {
                CurrentFrame = Math.Clamp(CurrentFrame + Step, 0, ShownPath.Route.FrameCount - 1);
            }

            Playing = false;
            ReloadPreview();
            ScrubPreview();
            ShowFrame();
        }

        private void ShowFrame()
        {
            ShowMarkedObject();
            PlaybackStatus.Text = "Frame " + ShownPath.DescribeFrame(CurrentFrame);
            if (OpenPage != null)
            {
                PlaybackStatus.Text += "   Page frame " + PageFrame;
            }
            else if (OpenClip != null)
            {
                PlaybackStatus.Text += "   Box frame " + GetEditedFrame();
            }

            if (Preview.ChoosingAnswer)
            {
                PlaybackStatus.Text += "   Click an answer in the preview";
            }
            else if (Preview.WaitingForConfirm || Preview.PendingSignal.Length > 0)
            {
                PlaybackStatus.Text += "   Waiting for Continue";
            }

            MainTimeline.ShowFrame(CurrentFrame, ShownPath.Route.FrameCount);
            if (OpenClip != null)
            {
                SelectedTimeline.ShowFrame(GetEditedFrame(), GetClipScene(OpenClip).FrameCount);
            }

            SceneRoutePart FramePart = ShownPath.Route.GetRoutePart(CurrentFrame);
            BoxTab.ShowFrame(ShownPath.GetBox(FramePart.Timeline), FramePart.GetTimelineFrame(CurrentFrame));
        }

        private void ScrubTimeline(object sender, EventArgs e)
        {
            ShowEditedFrame(SelectedTimeline.Frame);
            ScrubToEditedFrame();
        }

        private void ScrubToEditedFrame()
        {
            Playing = false;
            if (PreviewNeedsReload)
            {
                ReloadPreview();
            }
            else
            {
                ScrubPreview();
            }

            ShowFrame();
        }

        /// <summary>
        /// Whether the preview shows the answers of the question whose answer is selected, instead of its first page.
        /// </summary>
        private bool ShowsAnswers()
        {
            if (TimelineTabs.SelectedTab != BoxTab || BoxTab.SelectedAnswer == null || !ShownPath.Holds(BoxTab.SelectedAnswer))
            {
                return false;
            }

            SceneDialogue Question = ShownPath.GetQuestion(BoxTab.SelectedAnswer);
            return Question.ListPage.Count > 0 && ShownPath.Route.GetRouteFrame(ShownPath.GetTimeline(Question), Question.Frame) == CurrentFrame;
        }

        /// <summary>
        /// Shows the frame of the open timeline: that of the scene, or that of the open dialogue page.
        /// </summary>
        private void ScrubPreview()
        {
            if (OpenPage != null)
            {
                SceneDialogue Dialogue = DicDialogueByOpenPage[OpenPage];
                Preview.ScrubToPage(Dialogue, Dialogue.ListPage.IndexOf(OpenPage), PageFrame);
            }
            else if (ShowsAnswers())
            {
                SceneDialogue Question = ShownPath.GetQuestion(BoxTab.SelectedAnswer);
                SceneDialoguePage LastPage = Question.ListPage[Question.ListPage.Count - 1];
                int LastPageFrame = 0;
                if (LastPage.HasMotion())
                {
                    LastPageFrame = LastPage.Motion.FrameCount;
                }

                Preview.ScrubToPage(Question, Question.ListPage.Count - 1, LastPageFrame);
            }
            else
            {
                Preview.ScrubTo(CurrentFrame);
            }
        }

        private void ReloadPreview()
        {
            if (PreviewNeedsReload)
            {
                LoadPreview(CurrentFrame);
                if (OpenPage != null || ShowsAnswers())
                {
                    ScrubPreview();
                }

                PreviewNeedsReload = false;
            }
        }

        private void Play(object sender, EventArgs e)
        {
            ReloadPreview();
            if (OpenPage != null)
            {
                SceneDialogue Dialogue = DicDialogueByOpenPage[OpenPage];
                Preview.PlayFromPage(Dialogue, Dialogue.ListPage.IndexOf(OpenPage), PageFrame);
            }
            else
            {
                Preview.PlayFrom(CurrentFrame);
            }

            PreviewClock.Restart();
            Playing = true;
            ShowMarkedObject();
        }

        private void Pause(object sender, EventArgs e)
        {
            StopPlaying();
            ReloadPreview();
            ScrubPreview();
            ShowFrame();
        }

        private void Continue(object sender, EventArgs e)
        {
            if (Playing)
            {
                if (Preview.PendingSignal.Length > 0)
                {
                    Preview.CompleteSignal();
                }
                else
                {
                    Preview.Advance(0, true);
                }
            }
        }

        private void UpdatePreview(object sender, EventArgs e)
        {
            double ElapsedSeconds = PreviewClock.Elapsed.TotalSeconds;
            PreviewClock.Restart();
            if (EditClock.ElapsedMilliseconds >= PreviewReloadDelay)
            {
                RecordTyping();
                ReloadPreview();
            }

            if (FileClock.ElapsedMilliseconds >= FileCheckDelay)
            {
                FileClock.Restart();
                ReadChangedFile();
            }

            if (Preview.AsksGame)
            {
                FollowGame();
            }

            if (Playing)
            {
                Preview.Advance(ElapsedSeconds, false);
                if (Preview.PlayingScene != Scene && (PlayedPath == null || Preview.PlayingScene != PlayedPath.Scene))
                {
                    FollowPlayingScene();
                }

                SceneAnswer ChosenAnswer = GetChosenAnswer();
                // The last one may have been given in a scene played before this one.
                if (ChosenAnswer != null && ShownPath.Holds(ChosenAnswer) && !ShownPath.IsOnRoute(ChosenAnswer))
                {
                    FollowAnswer(ChosenAnswer);
                }

                CurrentFrame = Math.Clamp(Preview.Frame, 0, ShownPath.Route.FrameCount - 1);
                if (OpenPage != null && Preview.MovingPage == OpenPage)
                {
                    PageFrame = Preview.PageFrame;
                }

                int LastFrame = CurrentFrame;
                if (Preview.Finished)
                {
                    StopPlaying();
                }

                // The game goes on playing until it is asked for a frame.
                if (CurrentFrame != LastFrame || (!Playing && Preview.PlaysInGame))
                {
                    ScrubPreview();
                }

                ShowFrame();
            }
            else if (Preview.WaitingForVideoFrame)
            {
                Preview.Invalidate();
            }
        }

        private void FollowGame()
        {
            if (WorkbenchInGame == this)
            {
                Preview.FollowGame();
                ShowGameStatus();
            }
            else
            {
                ToggleGame(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Shows the file again when a game or another workbench wrote it, as an edit that can be undone. Unsaved edits stay: saving them asks first.
        /// </summary>
        private void ReadChangedFile()
        {
            DateTime FileTime = File.GetLastWriteTimeUtc(FilePath);
            // It may still be being written.
            bool JustChanged = FileTime != SeenFileTime;
            SeenFileTime = FileTime;
            if (FileTime == ReadFileTime || JustChanged || Playing || HasUnsavedEdits || ObjectDrag != null || ObjectTurn != null || CameraDrag != null || !File.Exists(FilePath))
            {
                return;
            }

            ReadFileTime = FileTime;
            CinematicScene WrittenScene = SceneBoxSplitter.CreateBoxedScene(new CinematicScene(FilePath));
            History.Record(WrittenScene);
            History.MarkSaved();
            RestoreScene(WrittenScene);
            PlaybackStatus.Text = Path.GetFileName(FilePath) + " was changed outside of this workbench. It shows the new one; Undo goes back.";
        }

        /// <summary>
        /// The answer last given in the preview. In a scene it went on to, it is the one standing at the same place among the boxes.
        /// </summary>
        private SceneAnswer GetChosenAnswer()
        {
            SceneAnswer ChosenAnswer = Preview.ChosenAnswer;
            if (PlayedPath == null || ChosenAnswer == null || !PlayedPath.Holds(ChosenAnswer))
            {
                return ChosenAnswer;
            }

            return ShownPath.GetAnswer(SceneShownPath.GetTimelineAt(Scene, PlayedPath.GetPlace(ChosenAnswer)));
        }

        /// <summary>
        /// Shows the scene through an answer given in the preview.
        /// </summary>
        private void FollowAnswer(SceneAnswer Answer)
        {
            CinematicScene PreviousRoute = ShownPath.Route;
            ShownPath.ShowAnswer(Answer);
            KeepPlayhead(PreviousRoute);
            ShowPath();
            if (TimelineTabs.SelectedTab == BoxTab)
            {
                BoxTab.Select(null, Answer);
                MainTimeline.SelectEntry(null, null);
                ShowLength();
            }
        }

        private void FollowPlayingScene()
        {
            Playing = false;
            string NextScenePath = Path.Combine("Content", Preview.PlayingScenePath);
            if (HasUnsavedEdits)
            {
                string Question = "The preview reached " + Path.GetFileNameWithoutExtension(NextScenePath) + ". Save the edits to this scene before the workbench opens it?";
                DialogResult Answer = MessageBox.Show(this, Question, "Scene Workbench", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (Answer == DialogResult.Yes)
                {
                    Save(this, EventArgs.Empty);
                }

                if (Answer == DialogResult.Cancel || (Answer == DialogResult.Yes && HasUnsavedEdits))
                {
                    CurrentFrame = ShownPath.Route.FrameCount - 1;
                    LoadPreview(CurrentFrame);
                    PreviewNeedsReload = false;
                    return;
                }
            }

            FilePath = NextScenePath;
            // The player goes on from the scene it started with. This one is loaded alone once it stops.
            PreviewNeedsReload = true;
            // Closing the page tabs of the scene that ended must not scrub the one now playing.
            Playing = true;
            PlayedPath = new SceneShownPath(Preview.PlayingScene);
            ShowScene(SceneBoxSplitter.CreateBoxedScene(Preview.PlayingScene));
        }

        private void Save(object sender, EventArgs e)
        {
            FinishPlacement();
            Validate();
            if (!Scene.CuesFitLength())
            {
                PlaybackStatus.Text = "Check frame ranges before saving.";
                return;
            }

            if (File.Exists(FilePath) && File.GetLastWriteTimeUtc(FilePath) != ReadFileTime)
            {
                string Question = Path.GetFileName(FilePath) + " was changed outside of this workbench since it was read here. Replace it with the scene shown here?";
                if (MessageBox.Show(this, Question, "Scene Workbench", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                {
                    return;
                }
            }

            RecordTyping();
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
            ReadFileTime = File.GetLastWriteTimeUtc(FilePath);
            History.MarkSaved();
            HasUnsavedEdits = false;
            PlaybackStatus.Text = "Saved " + Path.GetFileName(FilePath);
            // The player leaves out a fog with such distances.
            if (Scene.Fog.Enabled && !Scene.Fog.HasValidDistances())
            {
                PlaybackStatus.Text += ". Its fog isn't drawn: it must end farther than it starts.";
            }
        }

        protected override void Dispose(bool Disposing)
        {
            if (Disposing)
            {
                if (WorkbenchInGame == this)
                {
                    WorkbenchInGame = null;
                }

                CameraMenu.Dispose();
                NameMenu.Dispose();
                PreviewTimer.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
