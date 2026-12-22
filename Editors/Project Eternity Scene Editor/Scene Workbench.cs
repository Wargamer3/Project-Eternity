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
        private const string NoSelectionCaption = "Select a timeline entry (Ctrl + click or Shift + drag for several)";
        private const int PreviewReloadDelay = 350;
        private const int DefaultPageLength = 120;
        // Listing the common settings of more entries takes too long.
        private const int MostEntriesWithSettings = 3000;
        private CinematicScene Scene;
        private readonly CinematicPreview Preview;
        private readonly TabControl TimelineTabs;
        // The scene as a line of boxes, and the tab that shows it.
        private readonly SceneBoxes Boxes;
        private readonly SceneBoxView BoxView;
        private readonly TabPage BoxTab;
        // Every track of the whole scene.
        private readonly SceneWorkbenchTimeline MainTimeline;
        private readonly TabPage TracksTab;
        private readonly ContextMenuStrip BoxMenu;
        private readonly ToolStripMenuItem OpenBoxMenuItem;
        private readonly ToolStripMenuItem CutBoxMenuItem;
        private readonly ToolStripMenuItem RemoveCutMenuItem;
        private readonly Button RemoveCutButton;
        private readonly ContextMenuStrip CameraMenu;
        private readonly ToolStripMenuItem CameraMenuFrameLabel;
        private readonly ToolStripMenuItem AddCameraMenuItem;
        private readonly ToolStripMenuItem SwitchCameraMenu;
        private readonly Dictionary<TabPage, SceneWorkbenchTimeline> DicTimelineByTab;
        private readonly Dictionary<object, TabPage> DicTabByClip;
        private readonly PropertyGrid Inspector;
        private readonly Label SelectionTitle;
        private readonly ToolStripStatusLabel PlaybackStatus;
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
        private string PreviewPlayerModelPath;
        private string PreviewPlayerPortraitPath;
        private SceneWorkbenchTimeline SelectedTimeline;
        private SceneDialogue SelectedDialogue;
        private SceneDialoguePage SelectedPage;
        private readonly Dictionary<SceneDialoguePage, SceneDialogue> DicDialogueByOpenPage;
        // The dialogue page whose timeline tab is shown; null on any other tab.
        private SceneDialoguePage OpenPage;
        // The box whose tab is shown; null on any other tab.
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
        private readonly ContextMenuStrip NameMenu;
        // What the mouse moves in the preview, from the press of the button to its release: an object, its rotation or the camera.
        private SceneObjectDrag ObjectDrag;
        private SceneObjectTurn ObjectTurn;
        private SceneCameraDrag CameraDrag;
        private string DraggedObjectName;
        private Point DragStart;
        private bool DragMoved;
        // The copied timeline entry, alone in a scene; every open workbench can paste it.
        private static byte[] ArrayCopiedSnapshot;
        private static readonly HashSet<string> SetCopiedEventType = new HashSet<string>();
        private int CurrentFrame;
        private int CameraMenuFrame;
        private string NewCameraName;

        public SceneWorkbench()
        {
            Scene = new CinematicScene();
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

            BoxMenu = new ContextMenuStrip();
            OpenBoxMenuItem = new ToolStripMenuItem("Open");
            OpenBoxMenuItem.Click += OpenSelectedBox;
            BoxMenu.Items.Add(OpenBoxMenuItem);
            CutBoxMenuItem = new ToolStripMenuItem();
            CutBoxMenuItem.Click += CutBox;
            BoxMenu.Items.Add(CutBoxMenuItem);
            RemoveCutMenuItem = new ToolStripMenuItem("Remove cut");
            RemoveCutMenuItem.Click += RemoveCut;
            BoxMenu.Items.Add(RemoveCutMenuItem);
            Panel BoxScroll = CreateTimelineScroll();
            BoxView = new SceneBoxView(BoxScroll);
            BoxScroll.Controls.Add(BoxView);
            BoxTab = new TabPage("Main Timeline");
            BoxTab.Controls.Add(BoxScroll);
            FlowLayoutPanel BoxCommands = CreateCommandBar();
            AddButton(BoxCommands, "Open box", OpenSelectedBox);
            AddButton(BoxCommands, "Cut here", CutBox);
            RemoveCutButton = AddButton(BoxCommands, "Remove cut", RemoveCut);
            RemoveCutButton.Enabled = false;
            BoxTab.Controls.Add(BoxCommands);
            TimelineTabs.TabPages.Add(BoxTab);
            Boxes = new SceneBoxes(Scene);
            BoxView.ShowBoxes(Boxes);
            BoxView.BoxSelected += SelectBox;
            BoxView.BoxOpened += OpenSelectedBox;
            BoxView.FrameChanged += ScrubBoxes;
            BoxView.BoxStretched += StretchBox;
            BoxView.MenuRequested += ShowBoxMenu;

            Panel MainTimelineScroll = CreateTimelineScroll();
            MainTimeline = new SceneWorkbenchTimeline(GetSceneTracks(), Scene.FrameCount, null, MainTimelineScroll);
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
            Toolbar.Controls.Add(CreateBarLabel("Frames", 12));
            SceneLength = new NumericUpDown();
            SceneLength.Minimum = 1;
            SceneLength.Maximum = Math.Max(36000, Scene.FrameCount);
            SceneLength.Value = Scene.FrameCount;
            SceneLength.Width = 72;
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
            PlaybackStatusStrip.Items.Add(PlaybackStatus);
            Controls.Add(PlaybackStatusStrip);
            TimelineTabs.SelectedIndexChanged += ChangeTimelineTab;
        }

        public SceneWorkbench(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                Scene.ListCameraCut.Add(new SceneCameraCut());
                SaveItem(FilePath, FilePath);
            }

            ShowScene(new CinematicScene(FilePath));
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
            PreviewClock.Start();
            PreviewTimer.Start();
        }

        private void ShowScene(CinematicScene ShownScene)
        {
            CloseBoxTabs();
            ReplaceScene(ShownScene);
            History = new SceneHistory(Scene, DicSceneEventByType);
            TypingRecorded = true;
            HasUnsavedEdits = false;
            ShowHistoryButtons();
            Preview.ForgetFreeView();
            ShowFreeViewButton();
        }

        private void ReplaceScene(CinematicScene ShownScene)
        {
            Scene = ShownScene;
            SceneLength.Maximum = Math.Max(SceneLength.Maximum, Scene.FrameCount);
            Text = Path.GetFileNameWithoutExtension(FilePath) + " — Scene Workbench";
            foreach (object Clip in new List<object>(DicTabByClip.Keys))
            {
                if (!(Clip is SceneBox))
                {
                    CloseClipTab(Clip);
                }
            }

            MainTimeline.ReplaceTracks(GetSceneTracks());
            RefreshBoxes();
            RefreshStageList();
            if (SelectedTimeline == null)
            {
                SelectStageModel(this, EventArgs.Empty);
            }
            else
            {
                ShowSelection(null, NoSelectionCaption);
            }

            SceneLength.Value = Scene.FrameCount;
            NextSceneBox.Text = Scene.NextScene.ScenePath;
        }

        private List<SceneWorkbenchTrack> GetSceneTracks()
        {
            List<SceneWorkbenchTrack> ListSceneTrack = new List<SceneWorkbenchTrack>();
            ListSceneTrack.Add(new SceneWorkbenchTrack("Camera changes", Scene.ListCameraCut, typeof(SceneCameraCut), Color.SkyBlue, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Dialogue", Scene.ListDialogue, typeof(SceneDialogue), Color.Goldenrod, nameof(SceneDialogue.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Audio", Scene.ListAudio, typeof(SceneAudio), Color.LightGreen, nameof(SceneAudio.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Videos", Scene.ListVideo, typeof(SceneVideo), Color.SteelBlue, string.Empty));
            AddStageObjectTracks(ListSceneTrack);
            AddCameraTracks(ListSceneTrack, Scene);
            ListSceneTrack.Add(new SceneWorkbenchTrack("Lighting", Scene.ListLight, typeof(SceneLight), Color.Khaki, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Point lights", Scene.ListPointLight, typeof(ScenePointLight), Color.Orange, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Fades", Scene.ListFade, typeof(SceneFade), Color.Gainsboro, nameof(SceneFade.Duration)));
            ListSceneTrack.Add(CreateColorTrack(Scene));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Camera shake", Scene.ListShake, typeof(SceneShake), Color.Salmon, nameof(SceneShake.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Light dimming", Scene.ListLightingTransition, typeof(SceneLightingTransition), Color.Khaki, nameof(SceneLightingTransition.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Signal waits", Scene.ListSignalWait, typeof(SceneSignalWait), Color.Cyan, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Transparency", Scene.ListTransparency, typeof(SceneTransparency), Color.MediumPurple, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Box cuts", Scene.ListSection, typeof(SceneSection), Color.CornflowerBlue, string.Empty));
            return ListSceneTrack;
        }

        private List<CinematicScene> GetPageMotions()
        {
            List<CinematicScene> ListPageMotion = new List<CinematicScene>();
            foreach (SceneDialogue Dialogue in Scene.ListDialogue)
            {
                foreach (SceneDialoguePage Page in Dialogue.ListPage)
                {
                    if (Page.Motion != null)
                    {
                        ListPageMotion.Add(Page.Motion);
                    }
                }
            }

            return ListPageMotion;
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

            foreach (SceneVectorKey PositionKey in Scene.ListPosition)
            {
                SetStageObjectName.Add(PositionKey.ObjectName);
            }

            foreach (SceneRotation RotationKey in Scene.ListRotation)
            {
                SetStageObjectName.Add(RotationKey.ObjectName);
            }

            foreach (SceneVectorKey ScaleKey in Scene.ListScale)
            {
                SetStageObjectName.Add(ScaleKey.ObjectName);
            }

            foreach (CinematicScene PageMotion in GetPageMotions())
            {
                foreach (SceneVectorKey PositionKey in PageMotion.ListPosition)
                {
                    SetStageObjectName.Add(PositionKey.ObjectName);
                }

                foreach (SceneRotation RotationKey in PageMotion.ListRotation)
                {
                    SetStageObjectName.Add(RotationKey.ObjectName);
                }

                foreach (SceneVectorKey ScaleKey in PageMotion.ListScale)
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

            AddFaceModelNames(SetStageModelName, Scene);
            foreach (SceneMouthTexture MouthTexture in Scene.ListMouthTexture)
            {
                SetStageModelName.Add(MouthTexture.ModelName);
            }

            foreach (SceneMaterialUvKey MaterialUvKey in Scene.ListMaterialUv)
            {
                SetStageModelName.Add(MaterialUvKey.ModelName);
            }

            AddMovedModelNames(SetStageModelName, Scene);
            foreach (SceneObjectFog ObjectFogKey in Scene.ListObjectFog)
            {
                SetStageModelName.Add(ObjectFogKey.ModelName);
            }

            foreach (SceneShadow ShadowKey in Scene.ListShadow)
            {
                SetStageModelName.Add(ShadowKey.ModelName);
            }

            foreach (CinematicScene PageMotion in GetPageMotions())
            {
                AddFaceModelNames(SetStageModelName, PageMotion);
                AddMovedModelNames(SetStageModelName, PageMotion);
            }

            return SetStageModelName;
        }

        private static void AddMovedModelNames(HashSet<string> SetModelName, CinematicScene NamedScene)
        {
            foreach (SceneModelClip ModelClip in NamedScene.ListModelClip)
            {
                SetModelName.Add(ModelClip.ModelName);
            }

            foreach (SceneGesture Gesture in NamedScene.ListGesture)
            {
                SetModelName.Add(Gesture.ModelName);
            }
        }

        private static void AddFaceModelNames(HashSet<string> SetModelName, CinematicScene NamedScene)
        {
            foreach (SceneTexture TextureKey in NamedScene.ListTexture)
            {
                SetModelName.Add(TextureKey.ModelName);
            }

            foreach (SceneMouthKey MouthKey in NamedScene.ListMouthKey)
            {
                SetModelName.Add(MouthKey.ModelName);
            }
        }

        private HashSet<string> GetAnimationNames()
        {
            HashSet<string> SetAnimationName = new HashSet<string>(StringComparer.Ordinal);
            foreach (SceneAnimation AnimationClip in Scene.ListAnimation)
            {
                SetAnimationName.Add(AnimationClip.Name);
            }

            return SetAnimationName;
        }

        private HashSet<string> GetOverlayNames()
        {
            HashSet<string> SetOverlayName = new HashSet<string>(StringComparer.Ordinal);
            foreach (SceneOverlay OverlayPlacement in Scene.ListOverlay)
            {
                SetOverlayName.Add(OverlayPlacement.Name);
            }

            return SetOverlayName;
        }

        private HashSet<string> GetOpacityTargetNames()
        {
            HashSet<string> SetOpacityTargetName = new HashSet<string>(StringComparer.Ordinal);
            foreach (SceneOpacity OpacityKey in Scene.ListOpacity)
            {
                SetOpacityTargetName.Add(OpacityKey.ObjectName);
            }

            return SetOpacityTargetName;
        }

        private void AddStageObjectTracks(List<SceneWorkbenchTrack> ListSceneTrack)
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
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Animation clips", Scene.ListAnimation, typeof(SceneAnimation), Color.Plum, nameof(SceneAnimation.StopFrame), Group, ObjectGroupName, nameof(SceneAnimation.Name)));
                }

                if (SetOverlayName.Contains(ObjectGroupName))
                {
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Overlay placements", Scene.ListOverlay, typeof(SceneOverlay), Color.LightSkyBlue, string.Empty, Group, ObjectGroupName, nameof(SceneOverlay.Name)));
                }

                if (SetStageObjectName.Contains(ObjectGroupName))
                {
                    AddTransformTracks(ListSceneTrack, Scene, ObjectGroupName);
                }

                ListSceneTrack.Add(new SceneWorkbenchTrack("Opacity", Scene.ListOpacity, typeof(SceneOpacity), Color.MediumVioletRed, string.Empty, Group, ObjectGroupName, nameof(SceneOpacity.ObjectName)));
                if (SetStageModelName.Contains(ObjectGroupName))
                {
                    AddFaceTracks(ListSceneTrack, Scene, ObjectGroupName);
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Mouth textures", Scene.ListMouthTexture, typeof(SceneMouthTexture), Color.Pink, string.Empty, Group, ObjectGroupName, nameof(SceneMouthTexture.ModelName)));
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Material UV", Scene.ListMaterialUv, typeof(SceneMaterialUvKey), Color.Aqua, string.Empty, Group, ObjectGroupName, nameof(SceneMaterialUvKey.ModelName)));
                    AddModelClipTrack(ListSceneTrack, Scene, ObjectGroupName);
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Object fog", Scene.ListObjectFog, typeof(SceneObjectFog), Color.LightSlateGray, string.Empty, Group, ObjectGroupName, nameof(SceneObjectFog.ModelName)));
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Shadow", Scene.ListShadow, typeof(SceneShadow), Color.DimGray, string.Empty, Group, ObjectGroupName, nameof(SceneShadow.ModelName)));
                }
            }
        }

        private SortedSet<string> GetCameraNames()
        {
            SortedSet<string> SetCameraName = new SortedSet<string>(StringComparer.Ordinal);
            foreach (SceneCameraCut CameraChange in Scene.ListCameraCut)
            {
                SetCameraName.Add(CameraChange.CameraName);
            }

            foreach (SceneVectorKey PositionKey in Scene.ListCameraPosition)
            {
                SetCameraName.Add(PositionKey.ObjectName);
            }

            foreach (SceneVectorKey TargetKey in Scene.ListCameraTarget)
            {
                SetCameraName.Add(TargetKey.ObjectName);
            }

            foreach (SceneCameraLens LensKey in Scene.ListCameraLens)
            {
                SetCameraName.Add(LensKey.CameraName);
            }

            foreach (SceneCameraRoll RollKey in Scene.ListCameraRoll)
            {
                SetCameraName.Add(RollKey.CameraName);
            }

            foreach (SceneCameraFollow FollowCue in Scene.ListCameraFollow)
            {
                SetCameraName.Add(FollowCue.CameraName);
            }

            foreach (SceneCameraFocus FocusCue in Scene.ListCameraFocus)
            {
                SetCameraName.Add(FocusCue.CameraName);
            }

            foreach (CinematicScene PageMotion in GetPageMotions())
            {
                foreach (SceneCameraCut CameraChange in PageMotion.ListCameraCut)
                {
                    SetCameraName.Add(CameraChange.CameraName);
                }

                foreach (SceneVectorKey PositionKey in PageMotion.ListCameraPosition)
                {
                    SetCameraName.Add(PositionKey.ObjectName);
                }

                foreach (SceneVectorKey TargetKey in PageMotion.ListCameraTarget)
                {
                    SetCameraName.Add(TargetKey.ObjectName);
                }

                foreach (SceneCameraLens LensKey in PageMotion.ListCameraLens)
                {
                    SetCameraName.Add(LensKey.CameraName);
                }

                foreach (SceneCameraRoll RollKey in PageMotion.ListCameraRoll)
                {
                    SetCameraName.Add(RollKey.CameraName);
                }

                foreach (SceneCameraFollow FollowCue in PageMotion.ListCameraFollow)
                {
                    SetCameraName.Add(FollowCue.CameraName);
                }

                foreach (SceneCameraFocus FocusCue in PageMotion.ListCameraFocus)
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
            CameraMenuFrameLabel.Text = "Frame " + CameraMenuFrame;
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
            CinematicScene EditedScene = GetEditedScene();
            ShowEditedFrame(Frame);
            ReloadPreview();
            ScrubPreview();
            SceneCameraPose ShownPose = Preview.CameraPose;
            Vector3 Position = ShownPose.Position;
            Vector3 Target = ShownPose.Target;
            SceneCameraPositionKey PositionKey = new SceneCameraPositionKey();
            PositionKey.Frame = Frame;
            PositionKey.ObjectName = CameraName;
            PositionKey.Coordinates = FormattableString.Invariant($"{Position.X}, {Position.Y}, {Position.Z}");
            EditedScene.ListCameraPosition.Add(PositionKey);
            SceneCameraTargetKey TargetKey = new SceneCameraTargetKey();
            TargetKey.Frame = Frame;
            TargetKey.ObjectName = CameraName;
            TargetKey.Coordinates = FormattableString.Invariant($"{Target.X}, {Target.Y}, {Target.Z}");
            EditedScene.ListCameraTarget.Add(TargetKey);
            SceneCameraLens LensKey = new SceneCameraLens();
            LensKey.Frame = Frame;
            LensKey.CameraName = CameraName;
            LensKey.FieldOfView = ShownPose.FieldOfView;
            EditedScene.ListCameraLens.Add(LensKey);
            if (ShownPose.Roll != 0)
            {
                SceneCameraRoll RollKey = new SceneCameraRoll();
                RollKey.Frame = Frame;
                RollKey.CameraName = CameraName;
                RollKey.Roll = ShownPose.Roll;
                EditedScene.ListCameraRoll.Add(RollKey);
            }

            SetCameraChange(CameraName, Frame);
        }

        private void SetCameraChange(string CameraName, int Frame)
        {
            CinematicScene EditedScene = GetEditedScene();
            SceneCameraCut CameraChange = EditedScene.GetCameraCut(Frame);
            if (CameraChange == null || CameraChange.Frame != Frame)
            {
                CameraChange = new SceneCameraCut();
                CameraChange.Frame = Frame;
                EditedScene.ListCameraCut.Add(CameraChange);
            }

            CameraChange.CameraName = CameraName;

            MainTimeline.ReplaceTracks(GetSceneTracks());
            List<SceneWorkbenchTrack> ListSceneTrack = GetEditedTracks();
            SelectedTimeline.ReplaceTracks(ListSceneTrack);
            foreach (SceneWorkbenchTrack SceneTrack in ListSceneTrack)
            {
                if (SceneTrack.IsCameraChangeTrack)
                {
                    SelectedTimeline.SelectEntry(SceneTrack, CameraChange);
                }
            }

            ShowEditedFrame(Frame);
            MarkEdited();
            ReloadPreview();
        }

        // The scene the shown timeline edits: the scene itself, or the timeline of the open dialogue page.
        private CinematicScene GetEditedScene()
        {
            if (OpenPage != null)
            {
                return OpenPage.Motion;
            }

            return Scene;
        }

        private List<SceneWorkbenchTrack> GetEditedTracks()
        {
            if (OpenPage != null)
            {
                return GetPageTracks(OpenPage.Motion);
            }

            return GetSceneTracks();
        }

        private void ShowEditedFrame(int Frame)
        {
            if (OpenPage != null)
            {
                PageFrame = Frame;
            }
            else
            {
                CurrentFrame = Frame;
            }
        }

        private void RefreshTimelineTracks()
        {
            List<SceneWorkbenchTrack> ListSceneTrack = GetSceneTracks();
            MainTimeline.ReplaceTracks(ListSceneTrack);
            if (OpenPage != null)
            {
                SelectedTimeline.ReplaceTracks(GetEditedTracks());
            }
            else if (OpenBox != null)
            {
                SelectedTimeline.ReplaceTracks(ListSceneTrack);
            }
        }

        /// <summary>
        /// Reads the boxes again after an edit, with the tabs open on them.
        /// </summary>
        private void RefreshBoxes()
        {
            Boxes.Read(Scene);
            foreach (object Clip in new List<object>(DicTabByClip.Keys))
            {
                SceneBox Box = Clip as SceneBox;
                if (Box == null)
                {
                    continue;
                }

                if (!Boxes.ListBox.Contains(Box) || Box.Stop != null || Box.Hidden)
                {
                    CloseClipTab(Box);
                }
                else
                {
                    TabPage OpenBoxTab = DicTabByClip[Box];
                    OpenBoxTab.Text = Box.Title;
                    DicTimelineByTab[OpenBoxTab].ShowBox(Box);
                }
            }

            BoxView.ShowBoxes(Boxes);
            ShowCutButton();
            SceneBox InspectedBox = Inspector.SelectedObject as SceneBox;
            if (InspectedBox != null)
            {
                if (InspectedBox == BoxView.SelectedBox && InspectedBox.Stop == null)
                {
                    ShowSelection(InspectedBox, InspectedBox.Title);
                }
                else
                {
                    ShowSelection(null, NoSelectionCaption);
                }
            }
        }

        private void ShowCutButton()
        {
            RemoveCutButton.Enabled = StartsWithCut(BoxView.SelectedBox);
        }

        // A name given to a box that follows a dialogue isn't a cut.
        private static bool StartsWithCut(SceneBox Box)
        {
            return Box != null && Box.Stop == null && Box.Section != null && Box.Anchor == Box.Section;
        }

        private void CloseBoxTabs()
        {
            foreach (object Clip in new List<object>(DicTabByClip.Keys))
            {
                if (Clip is SceneBox)
                {
                    CloseClipTab(Clip);
                }
            }

            BoxView.SelectedBox = null;
        }

        private void SelectBox(object sender, EventArgs e)
        {
            SceneBox Box = BoxView.SelectedBox;
            if (Box.Stop != null)
            {
                MainTimeline.SelectEntry(Box.Stop);
            }
            else
            {
                MainTimeline.SelectEntry(null, null);
            }
        }

        /// <summary>
        /// Opens the tracks of a box in a tab of its own, or the page timeline of a dialogue.
        /// </summary>
        private void OpenSelectedBox(object sender, EventArgs e)
        {
            SceneBox Box = BoxView.SelectedBox;
            if (Box == null)
            {
                PlaybackStatus.Text = "Select a box first.";
                return;
            }

            if (Box.Stop is SceneDialogue)
            {
                OpenPageTimeline(sender, e);
                return;
            }

            if (Box.Stop != null)
            {
                PlaybackStatus.Text = "The scene waits here for the signal " + Box.Detail + ".";
                return;
            }

            if (!DicTabByClip.ContainsKey(Box))
            {
                Panel BoxTimelineScroll = CreateTimelineScroll();
                SceneWorkbenchTimeline BoxTimeline = new SceneWorkbenchTimeline(GetSceneTracks(), Scene.FrameCount, null, BoxTimelineScroll);
                AddTimelineTab(Box.Title, BoxTimeline, BoxTimelineScroll, Box);
                BoxTimeline.ShowBox(Box);
            }

            TimelineTabs.SelectedTab = DicTabByClip[Box];
        }

        private void ScrubBoxes(object sender, EventArgs e)
        {
            CurrentFrame = BoxView.Frame;
            ScrubToEditedFrame();
        }

        private void StretchBox(object sender, EventArgs e)
        {
            ChangeBoxLength(BoxView.SelectedBox, BoxView.StretchedLength);
        }

        private void ChangeBoxLength(SceneBox Box, int Length)
        {
            Boxes.SetLength(Box, Length);
            ShowBoxLength(Box);
            MarkEdited();
            ShowFrame();
            PlaybackStatus.Text = Box.Title + " now lasts " + Box.Length + " frames.";
            if (Box.Length > Length)
            {
                PlaybackStatus.Text += " It can't be shorter than its last entry.";
            }
        }

        // The scene is as much longer or shorter as the box.
        private void ShowBoxLength(SceneBox Box)
        {
            CurrentFrame = Math.Min(CurrentFrame, Scene.FrameCount - 1);
            SceneLength.Maximum = Math.Max(SceneLength.Maximum, Scene.FrameCount);
            SceneLength.Value = Scene.FrameCount;
            RefreshTimelineTracks();
            BoxView.SelectedBox = Box;
        }

        private void CutBox(object sender, EventArgs e)
        {
            SceneSection Section = Boxes.CutAt(CurrentFrame);
            if (Section == null)
            {
                PlaybackStatus.Text = "Click inside an animation box to choose where to cut it.";
                return;
            }

            BoxView.ShowBoxes(Boxes);
            BoxView.SelectedBox = Boxes.GetPlayingBox(CurrentFrame);
            RefreshTimelineTracks();
            SelectBox(sender, e);
            MarkEdited();
            ShowFrame();
        }

        private void RemoveCut(object sender, EventArgs e)
        {
            Boxes.RemoveCut(BoxView.SelectedBox);
            RefreshTimelineTracks();
            MarkEdited();
            ShowFrame();
        }

        private void ShowBoxMenu(object sender, MouseEventArgs e)
        {
            SceneBox Box = BoxView.SelectedBox;
            OpenBoxMenuItem.Visible = !(Box.Stop is SceneSignalWait);
            CutBoxMenuItem.Visible = Box.Stop == null;
            CutBoxMenuItem.Text = "Cut at frame " + CurrentFrame;
            RemoveCutMenuItem.Visible = StartsWithCut(Box);
            BoxMenu.Show(BoxView, e.Location);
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
                SceneWorkbenchTimeline PageTimeline = new SceneWorkbenchTimeline(GetPageTracks(Page.Motion), Page.Motion.FrameCount, null, PageTimelineScroll);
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
            foreach (SceneTexture TextureCue in Scene.ListTexture)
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
            return "Dialogue at " + Dialogue.Frame + " — Page " + (Dialogue.ListPage.IndexOf(Page) + 1);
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

        private static FlowLayoutPanel CreateCommandBar()
        {
            FlowLayoutPanel CommandBar = new FlowLayoutPanel();
            CommandBar.Dock = DockStyle.Top;
            CommandBar.AutoSize = true;
            return CommandBar;
        }

        private static Label CreateBarLabel(string Caption, int LeftPadding)
        {
            Label BarLabel = new Label();
            BarLabel.Text = Caption;
            BarLabel.AutoSize = true;
            BarLabel.Padding = new Padding(LeftPadding, 7, 0, 0);
            return BarLabel;
        }

        private static Button AddButton(FlowLayoutPanel CommandBar, string Caption, EventHandler Click)
        {
            Button Command = new Button();
            Command.Text = Caption;
            Command.AutoSize = true;
            Command.Click += Click;
            CommandBar.Controls.Add(Command);
            return Command;
        }

        private static Panel CreateTimelineScroll()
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
            Timeline.TimelineEdited += TimelineEdited;
            Timeline.MouseDoubleClick += OpenSelectedClipTab;
            DicTimelineByTab.Add(TimelineTab, Timeline);
            TimelineTabs.TabPages.Add(TimelineTab);
            return TimelineTab;
        }

        private void ChangeTimelineTab(object sender, EventArgs e)
        {
            SceneDialoguePage PreviousPage = OpenPage;
            OpenPage = null;
            OpenBox = null;
            foreach (KeyValuePair<object, TabPage> ClipTab in DicTabByClip)
            {
                if (ClipTab.Value == TimelineTabs.SelectedTab)
                {
                    OpenBox = ClipTab.Key as SceneBox;
                }
            }

            foreach (SceneDialoguePage Page in DicDialogueByOpenPage.Keys)
            {
                if (DicTabByClip[Page] == TimelineTabs.SelectedTab)
                {
                    OpenPage = Page;
                }
            }

            bool FrameOutsideBox = OpenBox != null && !Playing && (CurrentFrame < OpenBox.FirstFrame || CurrentFrame > OpenBox.GetLastFrame());
            if (FrameOutsideBox)
            {
                CurrentFrame = OpenBox.FirstFrame;
            }

            if (OpenPage != PreviousPage || FrameOutsideBox)
            {
                PageFrame = 0;
                SceneLength.Value = GetEditedScene().FrameCount;
                if (!Playing)
                {
                    ScrubPreview();
                }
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

                if (OpenPage != null || OpenBox != null)
                {
                    ShownTimeline.ReplaceTracks(GetEditedTracks());
                }

                ShowFrame();
                ShowTimelineSelection(sender, e);
            }
            else
            {
                SelectedTimeline = null;
                RefreshStageList();
                SelectStageModel(sender, e);
            }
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

                Caption += " at frame " + SelectedEntryTrack.GetFrame(Entry);
            }

            ShowSelection(Entry, Caption);
            foreach (SceneDialogue Dialogue in Scene.ListDialogue)
            {
                if (Dialogue == Entry)
                {
                    SelectedDialogue = Dialogue;
                }
            }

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
        /// Shows the settings the selected entries have in common: changing one changes it in all of them.
        /// </summary>
        private void ShowSeveralEntries(SceneTimelineSelection Selection)
        {
            ShowSelection(null, Selection.Count + " entries from frame " + Selection.GetFirstFrame() + " to " + Selection.GetLastFrame());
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
        /// Marks the box of the selected dialogue or signal, or shows the settings of the selected box.
        /// </summary>
        private void ShowSelectedBox(object Entry)
        {
            SceneBox Box = BoxView.SelectedBox;
            if (Entry != null || (Box != null && Box.Stop != null))
            {
                BoxView.SelectedBox = Boxes.GetStopBox(Entry);
            }
            else if (Box != null)
            {
                ShowSelection(Box, Box.Title);
            }

            ShowCutButton();
        }

        private void ShowSelection(object Entry, string Caption)
        {
            SelectionTitle.Text = Caption;
            Inspector.SelectedObject = Entry;
            SelectionCommands.Visible = Entry != null && !(Entry is SceneBox);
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
            if ((Playing && !MovesFreeView) || ObjectDrag != null || ObjectTurn != null || CameraDrag != null)
            {
                return;
            }

            RecordTyping();
            ReloadPreview();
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
            foreach (SceneRotation RotationKey in Scene.ListRotation)
            {
                if (RotationKey.ObjectName == ObjectName)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasPositionKey(string ObjectName)
        {
            foreach (SceneVectorKey PositionKey in Scene.ListPosition)
            {
                if (PositionKey.ObjectName == ObjectName)
                {
                    return true;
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
            if (OpenPage != null || OpenBox != null)
            {
                MainTimeline.ReplaceTracks(GetSceneTracks());
            }

            List<SceneWorkbenchTrack> ListEditedTrack = GetEditedTracks();
            SelectedTimeline.ReplaceTracks(ListEditedTrack);
            foreach (SceneWorkbenchTrack EditedTrack in ListEditedTrack)
            {
                if (EditedTrack.HoldsKeysOf(KeyType, ObjectName))
                {
                    SelectedTimeline.ExpandGroup(EditedTrack);
                    SelectedTimeline.SelectEntry(EditedTrack, ShownKey);
                    return;
                }
            }
        }

        private int GetEditedFrame()
        {
            if (OpenPage != null)
            {
                return PageFrame;
            }

            return CurrentFrame;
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
            AnimationClip.Frame = CurrentFrame;
            AnimationClip.Name = GetAvailableObjectName("Animation", 1);
            Scene.ListAnimation.Add(AnimationClip);
            SelectAddedObjectEntry(AnimationClip);
        }

        private void AddOverlay(object sender, EventArgs e)
        {
            SceneOverlay OverlayPlacement = new SceneOverlay();
            OverlayPlacement.Frame = CurrentFrame;
            OverlayPlacement.Name = GetAvailableObjectName("Overlay", 1);
            Scene.ListOverlay.Add(OverlayPlacement);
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
            SceneWorkbenchTimeline EditedTimeline = MainTimeline;
            if (OpenPage != null || OpenBox != null)
            {
                MainTimeline.ReplaceTracks(GetSceneTracks());
                EditedTimeline = SelectedTimeline;
            }

            EditedTimeline.ReplaceTracks(GetEditedTracks());
            EditedTimeline.SelectEntries(SetAddedEntry, null);
            foreach (SceneWorkbenchTrack AddedEntryTrack in EditedTimeline.Selection.GetTracks())
            {
                if (AddedEntryTrack.GroupName != null)
                {
                    EditedTimeline.ExpandGroup(AddedEntryTrack);
                }
            }

            MarkEdited();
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

            SceneWorkbenchTrack ClipTrack = SelectedTimeline.SelectedTrack;
            List<SceneWorkbenchTrack> ListClipTrack = new List<SceneWorkbenchTrack>();
            ListClipTrack.Add(ClipTrack);
            Panel ClipTimelineScroll = CreateTimelineScroll();
            SceneWorkbenchTimeline ClipTimeline = new SceneWorkbenchTimeline(ListClipTrack, Scene.FrameCount, Clip, ClipTimelineScroll);
            ClipTimeline.SelectEntry(ClipTrack, Clip);
            AddTimelineTab(GetClipTabName(Clip, ClipTrack.Name), ClipTimeline, ClipTimelineScroll, Clip);
            TimelineTabs.SelectedTab = DicTabByClip[Clip];
        }

        private string GetClipTabName(object Clip, string TrackName)
        {
            string ClipTabName = TrackName;
            foreach (SceneAnimation AnimationClip in Scene.ListAnimation)
            {
                if (AnimationClip == Clip && AnimationClip.AnimationPath.Length > 0)
                {
                    ClipTabName = Path.GetFileNameWithoutExtension(AnimationClip.AnimationPath);
                }
            }

            foreach (SceneModelClip ModelClip in Scene.ListModelClip)
            {
                if (ModelClip == Clip)
                {
                    ClipTabName = ModelClip.ModelName + " — " + ModelClip.Clip;
                }
            }

            return ClipTabName;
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
            foreach (SceneAnimation AnimationClip in Scene.ListAnimation)
            {
                if (AnimationClip == SelectedTimeline.SelectedEntry)
                {
                    OpenAnimationFile(AnimationClip.AnimationPath);
                }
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
            SceneBox ChangedBox = Inspector.SelectedObject as SceneBox;
            if (sender == Inspector && ChangedBox != null)
            {
                ShowBoxLength(ChangedBox);
                MarkEdited();
                ShowFrame();
                return;
            }

            if (SelectedPage != null && sender == PageProperties && PropertyName == nameof(SceneDialoguePage.Text))
            {
                PageText.Text = SelectedPage.Text;
            }

            bool StageModelSelected = Inspector.SelectedObject is SceneModel || Inspector.SelectedObject is SceneWorldModel;
            if (SelectedTimeline == null && StageModelSelected && PropertyName == nameof(SceneModel.Name))
            {
                MainTimeline.ReplaceTracks(GetSceneTracks());
                RefreshStageList();
            }

            if (sender == Inspector && SelectedTimeline != null && SelectedTimeline.SelectedTrack != null)
            {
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

            MarkEdited();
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
            HashSet<object> SetDeletedEntry = SelectedTimeline.Selection.GetEntries();
            bool DeletedGroupedEntry = false;
            foreach (SceneWorkbenchTrack EntryTrack in SelectedTimeline.Selection.GetTracks())
            {
                if (EntryTrack.IsCameraChangeTrack || EntryTrack.GroupName != null)
                {
                    DeletedGroupedEntry = true;
                }
            }

            SelectedTimeline.DeleteSelection();
            if (DeletedGroupedEntry)
            {
                RefreshTimelineTracks();
            }

            foreach (SceneDialoguePage Page in new List<SceneDialoguePage>(DicDialogueByOpenPage.Keys))
            {
                if (SetDeletedEntry.Contains(DicDialogueByOpenPage[Page]))
                {
                    ClosePageTab(Page);
                }
            }

            foreach (object Clip in new List<object>(DicTabByClip.Keys))
            {
                if (SetDeletedEntry.Contains(Clip))
                {
                    CloseClipTab(Clip);
                }
            }
        }

        private void TimelineEdited(object sender, EventArgs e)
        {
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

        private void ChangeSceneLength(object sender, EventArgs e)
        {
            int FrameCount = Convert.ToInt32(SceneLength.Value);
            CinematicScene EditedScene = GetEditedScene();
            if (FrameCount == EditedScene.FrameCount)
            {
                return;
            }

            EditedScene.FrameCount = FrameCount;
            CurrentFrame = Math.Min(CurrentFrame, Scene.FrameCount - 1);
            if (OpenPage != null)
            {
                PageFrame = Math.Min(PageFrame, FrameCount - 1);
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
            Playing = false;
            PreviewNeedsReload = true;
            EditClock.Restart();
            ShowFrame();
        }

        private void LoadPreview(int Frame)
        {
            Preview.LoadScene(Scene, Frame, PreviewPlayerName.Text, PreviewPlayerModelPath, PreviewPlayerPortraitPath);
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

            string NextScenePath = Path.Combine("Content", Scene.NextScene.ScenePath);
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
            TypingRecorded = true;
            History.Record(Scene);
            ShowHistoryButtons();
            RefreshBoxes();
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
            Playing = false;
            int DialogueIndex = -1;
            int PageIndex = -1;
            int ShownPageFrame = PageFrame;
            if (OpenPage != null)
            {
                SceneDialogue Dialogue = DicDialogueByOpenPage[OpenPage];
                DialogueIndex = Scene.ListDialogue.IndexOf(Dialogue);
                PageIndex = Dialogue.ListPage.IndexOf(OpenPage);
            }

            SceneWorkbenchTrack SelectedTrack = null;
            int SelectedEntryIndex = -1;
            Dictionary<SceneWorkbenchTrack, List<int>> DicListSelectedIndexByTrack = new Dictionary<SceneWorkbenchTrack, List<int>>();
            if (SelectedTimeline != null && SelectedTimeline.SelectedTrack != null)
            {
                SelectedTrack = SelectedTimeline.SelectedTrack;
                SelectedEntryIndex = SelectedTrack.ListEntry.IndexOf(SelectedTimeline.SelectedEntry);
                DicListSelectedIndexByTrack = SelectedTimeline.Selection.GetIndexes();
            }

            int DialoguePageIndex = PagePicker.SelectedIndex;
            CurrentFrame = Math.Clamp(CurrentFrame, 0, RestoredScene.FrameCount - 1);
            ReplaceScene(RestoredScene);
            if (DialogueIndex >= 0 && DialogueIndex < Scene.ListDialogue.Count && PageIndex < Scene.ListDialogue[DialogueIndex].ListPage.Count)
            {
                OpenPageTab(Scene.ListDialogue[DialogueIndex], Scene.ListDialogue[DialogueIndex].ListPage[PageIndex]);
                PageFrame = Math.Min(ShownPageFrame, OpenPage.Motion.FrameCount - 1);
            }

            if (SelectedTimeline != null)
            {
                SelectRestoredEntries(SelectedTrack, SelectedEntryIndex, DicListSelectedIndexByTrack);
                if (SelectedDialogue != null)
                {
                    LoadDialoguePages(DialoguePageIndex);
                }
            }

            if (TimelineTabs.SelectedTab == BoxTab && SelectedTimeline.SelectedEntry == null)
            {
                ShowSelectedBox(null);
            }

            HasUnsavedEdits = !History.IsSaved;
            ShowHistoryButtons();
            MarkPreviewChanged();
        }

        private void SelectRestoredEntries(SceneWorkbenchTrack MainTrack, int MainEntryIndex, Dictionary<SceneWorkbenchTrack, List<int>> DicListIndexByTrack)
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
                if (EditedTrack.IsSameTrack(MainTrack))
                {
                    if (MainEntryIndex >= 0 && MainEntryIndex < EditedTrack.ListEntry.Count)
                    {
                        MainEntry = EditedTrack.ListEntry[MainEntryIndex];
                    }

                    SelectedTimeline.SelectEntry(EditedTrack, MainEntry);
                }

                foreach (KeyValuePair<SceneWorkbenchTrack, List<int>> PreviousTrack in DicListIndexByTrack)
                {
                    if (EditedTrack.IsSameTrack(PreviousTrack.Key))
                    {
                        foreach (int EntryIndex in PreviousTrack.Value)
                        {
                            if (EntryIndex < EditedTrack.ListEntry.Count)
                            {
                                SetRestoredEntry.Add(EditedTrack.ListEntry[EntryIndex]);
                            }
                        }
                    }
                }
            }

            if (SetRestoredEntry.Count > 1)
            {
                SelectedTimeline.SelectEntries(SetRestoredEntry, MainEntry);
            }
        }

        private void CopyEntry(object sender, EventArgs e)
        {
            if (SelectedTimeline == null || SelectedTimeline.SelectedEntry == null)
            {
                PlaybackStatus.Text = "Select a timeline entry to copy.";
                return;
            }

            SceneTimelineSelection Selection = SelectedTimeline.Selection;
            CinematicScene CopiedScene = new CinematicScene();
            SetCopiedEventType.Clear();
            foreach (SceneEvent SceneEntry in GetEditedScene().GetSceneEvents())
            {
                if (Selection.Contains(SceneEntry))
                {
                    SceneEntry.AddToScene(CopiedScene);
                    SetCopiedEventType.Add(SceneEntry.SceneEventType);
                }
            }

            ArrayCopiedSnapshot = SceneSnapshot.Write(CopiedScene);
            PlaybackStatus.Text = "Copied " + Selection.MainTrack.GetDisplayName() + " from frame " + Selection.GetFirstFrame();
            if (Selection.Count > 1)
            {
                PlaybackStatus.Text = "Copied " + Selection.Count + " entries from frame " + Selection.GetFirstFrame() + " to " + Selection.GetLastFrame();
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

            foreach (string CopiedEventType in SetCopiedEventType)
            {
                if (OpenPage != null && !SceneDialogueMotion.CanHold(CopiedEventType))
                {
                    PlaybackStatus.Text = "A page timeline can't hold this kind of entry.";
                    return;
                }
            }

            List<SceneEvent> ListPastedEntry = new List<SceneEvent>();
            int FirstFrame = int.MaxValue;
            int LastFrame = 0;
            // The settings saved beside the entries are read with them, only the entries themselves are pasted.
            foreach (SceneEvent CopiedEvent in SceneSnapshot.Read(ArrayCopiedSnapshot, DicSceneEventByType).GetSceneEvents())
            {
                if (SetCopiedEventType.Contains(CopiedEvent.SceneEventType))
                {
                    ListPastedEntry.Add(CopiedEvent);
                    FirstFrame = Math.Min(FirstFrame, CopiedEvent.Frame);
                    LastFrame = Math.Max(LastFrame, CopiedEvent.Frame);
                }
            }

            CinematicScene EditedScene = GetEditedScene();
            if (LastFrame - FirstFrame >= EditedScene.FrameCount)
            {
                PlaybackStatus.Text = "The copied entries cover " + (LastFrame - FirstFrame + 1) + " frames, more than this timeline has.";
                return;
            }

            SceneWorkbenchTrack TargetTrack = SelectedTimeline.SelectedTrack;
            int TargetFrame = PageFrame;
            if (OpenPage == null)
            {
                TargetFrame = CurrentFrame;
                ShowSceneTimeline();
            }

            HashSet<object> SetPastedEntry = new HashSet<object>();
            foreach (SceneEvent PastedEntry in ListPastedEntry)
            {
                PastedEntry.AddToScene(EditedScene);
                SetPastedEntry.Add(PastedEntry);
            }

            List<SceneWorkbenchTrack> ListEditedTrack = GetEditedTracks();
            SceneTimelineSelection PastedSelection = new SceneTimelineSelection();
            PastedSelection.SelectAll(ListEditedTrack, SetPastedEntry, null);
            if (TargetTrack != null && TargetTrack.GroupName != null)
            {
                PastedSelection.GiveToObject(TargetTrack, ListEditedTrack);
            }

            // Everything moves back together when the end of the scene is too close.
            int MovedFrameCount = Math.Min(TargetFrame - FirstFrame, PastedSelection.GetLargestMove(EditedScene.FrameCount));
            PastedSelection.Move(Math.Max(MovedFrameCount, -FirstFrame));
            SelectAddedEntries(SetPastedEntry);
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
            List<CinematicScene> ListTexturedScene = GetPageMotions();
            ListTexturedScene.Add(Scene);
            foreach (CinematicScene TexturedScene in ListTexturedScene)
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
            foreach (SceneDialogue Dialogue in Scene.ListDialogue)
            {
                foreach (SceneDialoguePage Page in Dialogue.ListPage)
                {
                    if (Page.SpeakerSource == SceneDialoguePage.SpeakerSources.FixedName && Page.Speaker.Length > 0)
                    {
                        SetSpeakerName.Add(Page.Speaker);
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

            bool TimelineFocused = SelectedTimeline != null && (SelectedTimeline.Focused || BoxView.Focused);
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
                        if (SelectedTimeline.SelectedEntry != null)
                        {
                            DeleteEntry(this, EventArgs.Empty);
                        }
                        else if (BoxView.Focused && StartsWithCut(BoxView.SelectedBox))
                        {
                            RemoveCut(this, EventArgs.Empty);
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
            ShowEditedFrame(Math.Clamp(SelectedTimeline.Frame + Step, 0, GetEditedScene().FrameCount - 1));
            Playing = false;
            ReloadPreview();
            ScrubPreview();
            ShowFrame();
        }

        private void ShowFrame()
        {
            ShowMarkedObject();
            PlaybackStatus.Text = "Frame " + CurrentFrame;
            if (OpenPage != null)
            {
                PlaybackStatus.Text += "   Page frame " + PageFrame;
            }

            if (Preview.WaitingForConfirm || Preview.PendingSignal.Length > 0)
            {
                PlaybackStatus.Text += "   Waiting for Continue";
            }

            foreach (SceneWorkbenchTimeline ShownTimeline in DicTimelineByTab.Values)
            {
                if (OpenPage != null && ShownTimeline == SelectedTimeline)
                {
                    ShownTimeline.ShowFrame(PageFrame, OpenPage.Motion.FrameCount);
                }
                else
                {
                    ShownTimeline.ShowFrame(CurrentFrame, Scene.FrameCount);
                }
            }

            BoxView.ShowFrame(CurrentFrame, Boxes);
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
        /// Shows the frame of the open timeline: that of the scene, or that of the open dialogue page.
        /// </summary>
        private void ScrubPreview()
        {
            if (OpenPage != null)
            {
                SceneDialogue Dialogue = DicDialogueByOpenPage[OpenPage];
                Preview.ScrubToPage(Dialogue, Dialogue.ListPage.IndexOf(OpenPage), PageFrame);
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
                if (OpenPage != null)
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
            Playing = false;
            ReloadPreview();
            ScrubPreview();
            ShowMarkedObject();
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

            if (Playing)
            {
                Preview.Advance(ElapsedSeconds, false);
                if (Preview.PlayingScene != Scene)
                {
                    FollowPlayingScene();
                }

                CurrentFrame = Math.Clamp(Preview.Frame, 0, Scene.FrameCount - 1);
                if (OpenPage != null && Preview.MovingPage == OpenPage)
                {
                    PageFrame = Preview.PageFrame;
                }

                Playing = !Preview.Finished;
                ShowFrame();
            }
            else if (Preview.WaitingForVideoFrame)
            {
                Preview.Invalidate();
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
                    CurrentFrame = Scene.FrameCount - 1;
                    LoadPreview(CurrentFrame);
                    PreviewNeedsReload = false;
                    return;
                }
            }

            FilePath = NextScenePath;
            PreviewNeedsReload = false;
            // Closing the page tabs of the scene that ended must not scrub the one now playing.
            Playing = true;
            ShowScene(Preview.PlayingScene);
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

            RecordTyping();
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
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
                CameraMenu.Dispose();
                BoxMenu.Dispose();
                NameMenu.Dispose();
                PreviewTimer.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
