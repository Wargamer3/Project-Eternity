using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Vector3 = Microsoft.Xna.Framework.Vector3;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Scene;
using ProjectEternity.Editors.AnimationEditor;

namespace ProjectEternity.Editors.SceneEditor
{
    public sealed class SceneWorkbench : BaseEditor
    {
        private const string DefaultPreviewPlayerName = "Story Player";
        private const string NoSelectionCaption = "Select a timeline entry";
        private const int PreviewReloadDelay = 350;
        private CinematicScene Scene;
        private readonly CinematicPreview Preview;
        private readonly TabControl TimelineTabs;
        private readonly SceneWorkbenchTimeline MainTimeline;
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
        private bool Playing;
        private bool PreviewNeedsReload;
        private bool HasUnsavedEdits;
        private int CurrentFrame;
        private int CameraMenuFrame;
        private string NewCameraName;

        public SceneWorkbench()
        {
            Scene = new CinematicScene();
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
            TimelineTabs = new TabControl();
            TimelineTabs.Dock = DockStyle.Fill;
            DicTimelineByTab = new Dictionary<TabPage, SceneWorkbenchTimeline>();
            DicTabByClip = new Dictionary<object, TabPage>();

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

            Panel MainTimelineScroll = CreateTimelineScroll();
            MainTimeline = new SceneWorkbenchTimeline(GetSceneTracks(), Scene.FrameCount, null, MainTimelineScroll);
            MainTimeline.CameraMenuRequested += ShowCameraMenu;
            AddTimelineTab("Main Timeline", MainTimeline, MainTimelineScroll, null);
            SelectedTimeline = MainTimeline;

            StageModels = new ListBox();
            StageModels.Dock = DockStyle.Fill;
            StageModels.SelectedIndexChanged += SelectStageModel;
            TabPage StageTab = new TabPage("Stage");
            StageTab.Controls.Add(StageModels);
            FlowLayoutPanel StageCommands = CreateCommandBar();
            AddButton(StageCommands, "Add model", AddStageModel);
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
            AddButton(SelectionCommands, "Browse asset", BrowseInspectorAsset);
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
            AddButton(Toolbar, "Play", Play);
            AddButton(Toolbar, "Pause", Pause);
            AddButton(Toolbar, "Continue", Continue);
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
            Scene = ShownScene;
            HasUnsavedEdits = false;
            Text = Path.GetFileNameWithoutExtension(FilePath) + " — Scene Workbench";
            foreach (object Clip in new List<object>(DicTabByClip.Keys))
            {
                CloseClipTab(Clip);
            }

            MainTimeline.ReplaceTracks(GetSceneTracks());
            RefreshStageList();
            if (SelectedTimeline == null)
            {
                SelectStageModel(this, EventArgs.Empty);
            }
            else
            {
                ShowSelection(null, NoSelectionCaption);
            }

            SceneLength.Maximum = Math.Max(36000, Scene.FrameCount);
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
            AddCameraTracks(ListSceneTrack);
            ListSceneTrack.Add(new SceneWorkbenchTrack("Lighting", Scene.ListLight, typeof(SceneLight), Color.Khaki, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Point lights", Scene.ListPointLight, typeof(ScenePointLight), Color.Orange, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Fades", Scene.ListFade, typeof(SceneFade), Color.Gainsboro, nameof(SceneFade.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Camera shake", Scene.ListShake, typeof(SceneShake), Color.Salmon, nameof(SceneShake.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Light dimming", Scene.ListLightingTransition, typeof(SceneLightingTransition), Color.Khaki, nameof(SceneLightingTransition.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Signal waits", Scene.ListSignalWait, typeof(SceneSignalWait), Color.Cyan, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Transparency", Scene.ListTransparency, typeof(SceneTransparency), Color.MediumPurple, string.Empty));
            return ListSceneTrack;
        }

        private SortedSet<string> GetStageObjectNames()
        {
            SortedSet<string> SetStageObjectName = new SortedSet<string>(StringComparer.Ordinal);
            foreach (SceneModel StageModel in Scene.ListModel)
            {
                SetStageObjectName.Add(StageModel.Name);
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

            return SetStageObjectName;
        }

        private HashSet<string> GetStageModelNames()
        {
            HashSet<string> SetStageModelName = new HashSet<string>(StringComparer.Ordinal);
            foreach (SceneModel StageModel in Scene.ListModel)
            {
                SetStageModelName.Add(StageModel.Name);
            }

            foreach (SceneTexture TextureKey in Scene.ListTexture)
            {
                SetStageModelName.Add(TextureKey.ModelName);
            }

            foreach (SceneMaterialUvKey MaterialUvKey in Scene.ListMaterialUv)
            {
                SetStageModelName.Add(MaterialUvKey.ModelName);
            }

            foreach (SceneModelClip ModelClip in Scene.ListModelClip)
            {
                SetStageModelName.Add(ModelClip.ModelName);
            }

            foreach (SceneObjectFog ObjectFogKey in Scene.ListObjectFog)
            {
                SetStageModelName.Add(ObjectFogKey.ModelName);
            }

            return SetStageModelName;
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
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Position", Scene.ListPosition, typeof(ScenePositionKey), Color.LightSkyBlue, string.Empty, Group, ObjectGroupName, nameof(SceneVectorKey.ObjectName)));
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Rotation", Scene.ListRotation, typeof(SceneRotation), Color.Coral, string.Empty, Group, ObjectGroupName, nameof(SceneRotation.ObjectName)));
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Scale", Scene.ListScale, typeof(SceneScaleKey), Color.LightBlue, string.Empty, Group, ObjectGroupName, nameof(SceneVectorKey.ObjectName)));
                }

                ListSceneTrack.Add(new SceneWorkbenchTrack("Opacity", Scene.ListOpacity, typeof(SceneOpacity), Color.MediumVioletRed, string.Empty, Group, ObjectGroupName, nameof(SceneOpacity.ObjectName)));
                if (SetStageModelName.Contains(ObjectGroupName))
                {
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Textures", Scene.ListTexture, typeof(SceneTexture), Color.PaleGreen, string.Empty, Group, ObjectGroupName, nameof(SceneTexture.ModelName)));
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Material UV", Scene.ListMaterialUv, typeof(SceneMaterialUvKey), Color.Aqua, string.Empty, Group, ObjectGroupName, nameof(SceneMaterialUvKey.ModelName)));
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Model clips", Scene.ListModelClip, typeof(SceneModelClip), Color.MediumAquamarine, nameof(SceneModelClip.EndFrame), Group, ObjectGroupName, nameof(SceneModelClip.ModelName)));
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Object fog", Scene.ListObjectFog, typeof(SceneObjectFog), Color.LightSlateGray, string.Empty, Group, ObjectGroupName, nameof(SceneObjectFog.ModelName)));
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

            return SetCameraName;
        }

        private void AddCameraTracks(List<SceneWorkbenchTrack> ListSceneTrack)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.Camera;
            foreach (string CameraName in GetCameraNames())
            {
                ListSceneTrack.Add(new SceneWorkbenchTrack(Group, CameraName));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Position", Scene.ListCameraPosition, typeof(SceneCameraPositionKey), Color.MediumAquamarine, string.Empty, Group, CameraName, nameof(SceneVectorKey.ObjectName)));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Target", Scene.ListCameraTarget, typeof(SceneCameraTargetKey), Color.MediumOrchid, string.Empty, Group, CameraName, nameof(SceneVectorKey.ObjectName)));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Lens", Scene.ListCameraLens, typeof(SceneCameraLens), Color.Khaki, string.Empty, Group, CameraName, nameof(SceneCameraLens.CameraName)));
            }
        }

        private void ShowCameraMenu(object sender, MouseEventArgs e)
        {
            CameraMenuFrame = MainTimeline.GetCameraMenuFrame(e.X);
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
            CameraMenu.Show(MainTimeline, e.Location);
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
            SceneCameraCut ActiveCameraChange = Scene.GetCameraCut(Frame);
            string ActiveCameraName = string.Empty;
            if (ActiveCameraChange != null)
            {
                ActiveCameraName = ActiveCameraChange.CameraName;
            }

            Vector3 Position = Scene.GetCameraPosition(ActiveCameraName, Frame);
            Vector3 Target = Scene.GetCameraTarget(ActiveCameraName, Frame);
            SceneCameraPositionKey PositionKey = new SceneCameraPositionKey();
            PositionKey.Frame = Frame;
            PositionKey.ObjectName = CameraName;
            PositionKey.Coordinates = FormattableString.Invariant($"{Position.X}, {Position.Y}, {Position.Z}");
            Scene.ListCameraPosition.Add(PositionKey);
            SceneCameraTargetKey TargetKey = new SceneCameraTargetKey();
            TargetKey.Frame = Frame;
            TargetKey.ObjectName = CameraName;
            TargetKey.Coordinates = FormattableString.Invariant($"{Target.X}, {Target.Y}, {Target.Z}");
            Scene.ListCameraTarget.Add(TargetKey);
            SceneCameraLens LensKey = new SceneCameraLens();
            LensKey.Frame = Frame;
            LensKey.CameraName = CameraName;
            LensKey.FieldOfView = Scene.GetCameraFieldOfView(ActiveCameraName, Frame);
            Scene.ListCameraLens.Add(LensKey);
            SetCameraChange(CameraName, Frame);
        }

        private void SetCameraChange(string CameraName, int Frame)
        {
            SceneCameraCut CameraChange = Scene.GetCameraCut(Frame);
            if (CameraChange == null || CameraChange.Frame != Frame)
            {
                CameraChange = new SceneCameraCut();
                CameraChange.Frame = Frame;
                Scene.ListCameraCut.Add(CameraChange);
            }

            CameraChange.CameraName = CameraName;

            List<SceneWorkbenchTrack> ListSceneTrack = GetSceneTracks();
            MainTimeline.ReplaceTracks(ListSceneTrack);
            foreach (SceneWorkbenchTrack SceneTrack in ListSceneTrack)
            {
                if (SceneTrack.IsCameraChangeTrack)
                {
                    MainTimeline.SelectEntry(SceneTrack, CameraChange);
                }
            }

            CurrentFrame = Frame;
            MarkEdited();
            ReloadPreview();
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
            Panel TimelineScroll = new Panel();
            TimelineScroll.Dock = DockStyle.Fill;
            TimelineScroll.AutoScroll = true;
            return TimelineScroll;
        }

        private void AddTimelineTab(string Name, SceneWorkbenchTimeline Timeline, Panel TimelineScroll, object Clip)
        {
            TabPage TimelineTab = new TabPage(Name);
            TimelineScroll.Controls.Add(Timeline);
            TimelineTab.Controls.Add(TimelineScroll);
            FlowLayoutPanel TimelineCommands = CreateCommandBar();
            if (Clip != null)
            {
                AddButton(TimelineCommands, "Close tab", CloseSelectedClipTab);
                if (Clip is SceneAnimation)
                {
                    AddButton(TimelineCommands, "Edit .pea", OpenAnimationEditor);
                }

                DicTabByClip.Add(Clip, TimelineTab);
            }
            else
            {
                AddButton(TimelineCommands, "Add animation", AddAnimation);
                AddButton(TimelineCommands, "Add overlay", AddOverlay);
            }

            TimelineTab.Controls.Add(TimelineCommands);
            Timeline.SelectionChanged += ShowTimelineSelection;
            Timeline.FrameChanged += ScrubTimeline;
            Timeline.TimelineEdited += TimelineEdited;
            Timeline.MouseDoubleClick += OpenSelectedClipTab;
            DicTimelineByTab.Add(TimelineTab, Timeline);
            TimelineTabs.TabPages.Add(TimelineTab);
        }

        private void ChangeTimelineTab(object sender, EventArgs e)
        {
            if (TimelineTabs.SelectedTab != null && DicTimelineByTab.TryGetValue(TimelineTabs.SelectedTab, out SceneWorkbenchTimeline ShownTimeline))
            {
                SelectedTimeline = ShownTimeline;
                ShownTimeline.ShowFrame(CurrentFrame, Scene.FrameCount);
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
        }

        private void ShowSelection(object Entry, string Caption)
        {
            SelectionTitle.Text = Caption;
            Inspector.SelectedObject = Entry;
            SelectionCommands.Visible = Entry != null;
            OpenClipButton.Visible = Entry is SceneAnimation || Entry is SceneModelClip;
            DeleteEntryButton.Visible = SelectedTimeline != null && Entry != null;
            DialoguePanel.Visible = false;
            SelectedDialogue = null;
            SelectedPage = null;
        }

        private void RefreshStageList()
        {
            int SelectedModelIndex = StageModels.SelectedIndex;
            StageModels.Items.Clear();
            foreach (SceneModel StageModel in Scene.ListModel)
            {
                StageModels.Items.Add(StageModel.Name);
            }

            if (Scene.ListModel.Count > 0)
            {
                StageModels.SelectedIndex = Math.Clamp(SelectedModelIndex, 0, Scene.ListModel.Count - 1);
            }
        }

        private void SelectStageModel(object sender, EventArgs e)
        {
            if (StageModels.SelectedIndex >= 0)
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
            List<SceneWorkbenchTrack> ListSceneTrack = GetSceneTracks();
            MainTimeline.ReplaceTracks(ListSceneTrack);
            SceneWorkbenchTrack AddedEntryTrack = null;
            foreach (SceneWorkbenchTrack SceneTrack in ListSceneTrack)
            {
                if (AddedEntryTrack == null && SceneTrack.ListEntry.Contains(AddedEntry))
                {
                    AddedEntryTrack = SceneTrack;
                }
            }

            MainTimeline.ExpandGroup(AddedEntryTrack);
            MainTimeline.SelectEntry(AddedEntryTrack, AddedEntry);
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

        private void RemoveStageModel(object sender, EventArgs e)
        {
            if (StageModels.SelectedIndex >= 0)
            {
                Scene.ListModel.RemoveAt(StageModels.SelectedIndex);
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
            if (!(Clip is SceneAnimation) && !(Clip is SceneModelClip))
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
                MarkEdited();
            }
        }

        private void ChangeProperty(object sender, PropertyValueChangedEventArgs e)
        {
            string PropertyName = e.ChangedItem.PropertyDescriptor.Name;
            if (SelectedPage != null && sender == PageProperties && PropertyName == nameof(SceneDialoguePage.Text))
            {
                PageText.Text = SelectedPage.Text;
            }

            if (SelectedTimeline == null && Inspector.SelectedObject is SceneModel && PropertyName == nameof(SceneModel.Name))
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
                if (CameraRenamed || ObjectKeyMoved || ModelKeyMoved || ObjectRenamed)
                {
                    MainTimeline.ReplaceTracks(GetSceneTracks());
                    if (ObjectRenamed && SelectedTimeline == MainTimeline)
                    {
                        MainTimeline.ExpandGroup(MainTimeline.SelectedTrack);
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
                    Filter = "Models (*.glb)|*.glb";
                    break;

                case nameof(SceneTexture.TexturePath):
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
                if (Field.Name == nameof(SceneTexture.TexturePath))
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
            object Entry = SelectedTimeline.SelectedEntry;
            bool DeletedGroupedEntry = Entry is SceneCameraCut || Entry is SceneAnimation || Entry is SceneOverlay || SelectedTimeline.SelectedTrack.GroupName != null;
            SelectedTimeline.DeleteSelection();
            if (DeletedGroupedEntry)
            {
                MainTimeline.ReplaceTracks(GetSceneTracks());
            }

            if (DicTabByClip.ContainsKey(Entry))
            {
                CloseClipTab(Entry);
            }
        }

        private void TimelineEdited(object sender, EventArgs e)
        {
            if (sender == MainTimeline && MainTimeline.SelectedEntry is SceneCameraCut)
            {
                MainTimeline.ReplaceTracks(GetSceneTracks());
            }

            Inspector.Refresh();
            MarkEdited();
        }

        private void ChangeSceneLength(object sender, EventArgs e)
        {
            int FrameCount = Convert.ToInt32(SceneLength.Value);
            if (FrameCount == Scene.FrameCount)
            {
                return;
            }

            Scene.FrameCount = FrameCount;
            CurrentFrame = Math.Min(CurrentFrame, Scene.FrameCount - 1);
            MarkEdited();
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
            MarkPreviewChanged();
        }

        private void ShowFrame()
        {
            PlaybackStatus.Text = "Frame " + CurrentFrame;
            if (Preview.WaitingForConfirm || Preview.PendingSignal.Length > 0)
            {
                PlaybackStatus.Text += "   Waiting for Continue";
            }

            foreach (SceneWorkbenchTimeline ShownTimeline in DicTimelineByTab.Values)
            {
                ShownTimeline.ShowFrame(CurrentFrame, Scene.FrameCount);
            }
        }

        private void ScrubTimeline(object sender, EventArgs e)
        {
            CurrentFrame = SelectedTimeline.Frame;
            Playing = false;
            if (PreviewNeedsReload)
            {
                ReloadPreview();
            }
            else
            {
                Preview.ScrubTo(CurrentFrame);
            }

            ShowFrame();
        }

        private void ReloadPreview()
        {
            if (PreviewNeedsReload)
            {
                LoadPreview(CurrentFrame);
                PreviewNeedsReload = false;
            }
        }

        private void Play(object sender, EventArgs e)
        {
            ReloadPreview();
            Preview.PlayFrom(CurrentFrame);
            PreviewClock.Restart();
            Playing = true;
        }

        private void Pause(object sender, EventArgs e)
        {
            Playing = false;
            ReloadPreview();
            Preview.ScrubTo(CurrentFrame);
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
            if (PreviewNeedsReload && EditClock.ElapsedMilliseconds >= PreviewReloadDelay)
            {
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
            ShowScene(Preview.PlayingScene);
            PreviewNeedsReload = false;
            Playing = true;
        }

        private void Save(object sender, EventArgs e)
        {
            Validate();
            if (!Scene.CuesFitLength() || !Scene.Fog.HasValidDistances())
            {
                PlaybackStatus.Text = "Check frame ranges and fog distances before saving.";
                return;
            }

            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
            HasUnsavedEdits = false;
            PlaybackStatus.Text = "Saved " + Path.GetFileName(FilePath);
        }

        protected override void Dispose(bool Disposing)
        {
            if (Disposing)
            {
                CameraMenu.Dispose();
                PreviewTimer.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
