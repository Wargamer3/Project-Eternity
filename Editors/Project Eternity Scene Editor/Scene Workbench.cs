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
        private const string FreeViewCaption = "Free view";
        private const string GameCaption = "Show in game";
        private const string NoSelectionCaption = "Select a timeline entry (Ctrl + click or Shift + drag for several)";
        private const int PreviewReloadDelay = 350;
        private const int FileCheckDelay = 1000;
        private const int DefaultPageLength = 120;
        // Listing the common settings of more entries takes too long.
        private const int MostEntriesWithSettings = 3000;
        private readonly SceneEditedPlace Place;
        private readonly CinematicPreview Preview;
        private readonly TabControl TimelineTabs;
        // The boxes of the scene and of its answers.
        private readonly SceneBoxTab BoxTab;
        // Every track of the whole scene.
        private readonly SceneWorkbenchTimeline MainTimeline;
        private readonly TabPage TracksTab;
        // The scene the preview went on to, as its file holds it, while it still plays that one; null once it plays the open scene.
        private SceneShownPath PlayedPath;
        private readonly SceneCameraMenu CameraMenu;
        private readonly Dictionary<TabPage, SceneWorkbenchTimeline> DicTimelineByTab;
        private readonly Dictionary<object, TabPage> DicTabByClip;
        private readonly PropertyGrid Inspector;
        private readonly Label SelectionTitle;
        private readonly ToolStripStatusLabel PlaybackStatus;
        private readonly ToolStripStatusLabel GameStatus;
        private readonly Label LengthCaption;
        private readonly NumericUpDown SceneLength;
        private readonly TextBox NextSceneBox;
        private readonly FlowLayoutPanel SelectionCommands;
        private readonly Button OpenClipButton;
        private readonly Button DeleteEntryButton;
        private readonly Button BrowseEntryButton;
        private readonly SceneDialoguePanel DialoguePanel;
        private readonly SceneDisplayMenu DisplayMenu;
        private readonly SceneLightPanel LightPanel;
        private readonly SceneFilmPanel FilmPanel;
        private readonly SceneStageTab StageTab;
        private readonly Timer PreviewTimer;
        private readonly Stopwatch PreviewClock;
        private readonly Stopwatch EditClock;
        private readonly Stopwatch FileClock;
        // When the file was written as the workbench last read or saved it, and as it last looked at it.
        private DateTime ReadFileTime;
        private DateTime SeenFileTime;
        private SceneWorkbenchTimeline SelectedTimeline;
        private readonly Dictionary<SceneDialoguePage, SceneDialogue> DicDialogueByOpenPage;
        private bool Playing;
        private bool PreviewNeedsReload;
        private bool HasUnsavedEdits;
        // Undo steps of the open scene. Typing waits for a pause so one step holds more than a letter.
        private SceneHistory History;
        private bool TypingRecorded;
        private readonly SceneStartCamera StartCamera;
        // What the scene still needs to show something, told under the preview; empty for a scene that has it all.
        private string NextStep;
        // Whether the inspector leaves out what decides when an answer is offered: the success and the failure of a button have none of it.
        private bool InspectorHidesConditions;
        private readonly Dictionary<string, SceneEvent> DicSceneEventByType;
        private readonly Button UndoButton;
        private readonly Button RedoButton;
        private readonly Button ChooseNameButton;
        private readonly Button DisplayButton;
        private readonly Button LookAtButton;
        private readonly Button FreeViewButton;
        private readonly Button GameButton;
        // The game only shows one scene at a time: that of the workbench that asked for it last.
        private static SceneWorkbench WorkbenchInGame;
        private readonly SceneNameMenu NameMenu;
        // What the mouse moves in the preview, from the press of the button to its release: an object, its rotation or the camera.
        private SceneObjectDrag ObjectDrag;
        private SceneObjectTurn ObjectTurn;
        private SceneCameraDrag CameraDrag;
        private string DraggedObjectName;
        // The point light the mouse moves; null while it moves something else.
        private ScenePointLight DraggedLight;
        // The face the next click on the picture gives something to look at; null when a click selects and moves objects.
        private SceneFace LookingFace;
        private Point DragStart;
        private bool DragMoved;

        public SceneWorkbench()
        {
            Place = new SceneEditedPlace(SceneBoxEdit.CreateBoxedScene(new CinematicScene()));
            DicSceneEventByType = CinematicScene.LoadAllSceneEvents();
            History = new SceneHistory(Place.Scene, DicSceneEventByType);
            TypingRecorded = true;
            StartCamera = new SceneStartCamera();
            NextStep = string.Empty;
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

            CameraMenu = new SceneCameraMenu();
            CameraMenu.CameraAdded += AddCamera;
            CameraMenu.CameraChosen += SwitchCamera;

            BoxTab = new SceneBoxTab(Place.ShownPath);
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
            BoxTab.PromptRequested += AddButtonPrompt;
            BoxTab.StartFixRequested += FixBoxStart;
            BoxTab.AnswerRequested += AddAnswer;
            BoxTab.SceneRequested += ChooseAnswerScene;
            BoxTab.StoryAnswerRequested += ChooseStoryAnswer;
            BoxTab.StoryChanged += ChangeStory;
            BoxTab.AnswersEdited += MarkAnswersEdited;
            BoxTab.AnswerTyped += MarkAnswerTyped;
            TimelineTabs.TabPages.Add(BoxTab);

            Panel MainTimelineScroll = SceneWorkbenchControls.CreateTimelineScroll();
            MainTimeline = new SceneWorkbenchTimeline(Place.GetSceneTracks(), Place.ShownPath.Route.FrameCount, null, MainTimelineScroll, Place.ShownPath);
            TracksTab = AddTimelineTab("All tracks", MainTimeline, MainTimelineScroll, null);
            // The boxes and the tracks of the whole scene share one selection.
            DicTimelineByTab.Add(BoxTab, MainTimeline);
            SelectedTimeline = MainTimeline;

            StageTab = new SceneStageTab(Place.Scene);
            StageTab.SelectionChanged += SelectStageModel;
            StageTab.ModelsEdited += MarkStageEdited;
            StageTab.FogRequested += ShowFog;
            StageTab.PlayerModelRequested += ChoosePreviewPlayerModel;
            StageTab.PlayerPortraitRequested += ChoosePreviewPlayerPortrait;
            StageTab.PlayerChanged += MarkPreviewPlayerChanged;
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
            NameMenu = new SceneNameMenu(Inspector, Preview);
            NameMenu.PreviewRequested += ReloadPreviewForNames;
            NameMenu.NameChosen += MarkNameChosen;
            NameMenu.HolderChosen += GiveToHolder;
            SelectionCommands = SceneWorkbenchControls.CreateCommandBar();
            SelectionCommands.Visible = false;
            BrowseEntryButton = SceneWorkbenchControls.AddButton(SelectionCommands, "Browse asset", BrowseInspectorAsset);
            ChooseNameButton = SceneWorkbenchControls.AddButton(SelectionCommands, "Choose name", ShowNameMenu);
            DisplayButton = SceneWorkbenchControls.AddButton(SelectionCommands, "Text shown as", OpenDisplayMenu);
            LookAtButton = SceneWorkbenchControls.AddButton(SelectionCommands, "Click what to look at", StartLook);
            OpenClipButton = SceneWorkbenchControls.AddButton(SelectionCommands, "Open clip tab", OpenSelectedClipTab);
            DeleteEntryButton = SceneWorkbenchControls.AddButton(SelectionCommands, "Delete entry", DeleteEntry);

            DialoguePanel = new SceneDialoguePanel();
            DialoguePanel.PageTimelineRequested += OpenPageTimeline;
            DialoguePanel.MouthKeysRequested += WriteMouthKeys;
            DialoguePanel.AnswerRequested += AddAnswer;
            DialoguePanel.AssetRequested += BrowsePageAsset;
            DialoguePanel.PageRemoved += CloseRemovedPageTab;
            DialoguePanel.PagesEdited += MarkPagesEdited;
            DialoguePanel.TextTyped += MarkTextTyped;
            DialoguePanel.PagePropertyChanged += ChangeProperty;
            DisplayMenu = new SceneDisplayMenu();
            DisplayMenu.DisplayChosen += ShowChosenDisplay;

            LightPanel = new SceneLightPanel();
            LightPanel.LightEdited += ShowEditedLight;
            LightPanel.LightPlaced += RecordPanelEdit;
            LightPanel.HourChoice.HoursSplit += SplitLightHours;
            LightPanel.HourChoice.HoursJoined += JoinLightHours;
            LightPanel.HourChoice.HourChosen += ChooseLightHour;
            FilmPanel = new SceneFilmPanel();
            FilmPanel.LookEdited += ShowEditedLook;
            FilmPanel.LookPlaced += RecordPanelEdit;
            FilmPanel.HourChoice.HoursSplit += SplitLookHours;
            FilmPanel.HourChoice.HoursJoined += JoinLookHours;
            FilmPanel.HourChoice.HourChosen += ChooseLookHour;

            SplitContainer Workspace = new SplitContainer();
            Workspace.Dock = DockStyle.Fill;
            Workspace.Size = new Size(1390, 790);
            Workspace.SplitterDistance = 1015;
            Workspace.Panel2MinSize = 300;
            Workspace.Panel1.Controls.Add(PreviewLayout);
            Workspace.Panel2.Controls.Add(Inspector);
            Workspace.Panel2.Controls.Add(DialoguePanel);
            Workspace.Panel2.Controls.Add(LightPanel);
            Workspace.Panel2.Controls.Add(FilmPanel);
            Workspace.Panel2.Controls.Add(SelectionCommands);
            Workspace.Panel2.Controls.Add(SelectionTitle);
            Controls.Add(Workspace);

            FlowLayoutPanel Toolbar = SceneWorkbenchControls.CreateCommandBar();
            Toolbar.Padding = new Padding(7, 4, 7, 4);
            SceneWorkbenchControls.AddButton(Toolbar, "Save", Save);
            UndoButton = SceneWorkbenchControls.AddButton(Toolbar, "Undo", Undo);
            RedoButton = SceneWorkbenchControls.AddButton(Toolbar, "Redo", Redo);
            ShowHistoryButtons();
            SceneWorkbenchControls.AddButton(Toolbar, "Play", Play);
            SceneWorkbenchControls.AddButton(Toolbar, "Pause", Pause);
            SceneWorkbenchControls.AddButton(Toolbar, "Continue", Continue);
            FreeViewButton = SceneWorkbenchControls.AddButton(Toolbar, FreeViewCaption, ToggleFreeView);
            GameButton = SceneWorkbenchControls.AddButton(Toolbar, GameCaption, ToggleGame);
            LengthCaption = SceneWorkbenchControls.CreateBarLabel(string.Empty, 12);
            Toolbar.Controls.Add(LengthCaption);
            SceneLength = new NumericUpDown();
            SceneLength.Minimum = 1;
            SceneLength.Maximum = 36000;
            SceneLength.Width = 72;
            ShowLength();
            SceneLength.ValueChanged += ChangeSceneLength;
            Toolbar.Controls.Add(SceneLength);
            Toolbar.Controls.Add(SceneWorkbenchControls.CreateBarLabel("Next scene", 12));
            NextSceneBox = new TextBox();
            NextSceneBox.Width = 280;
            NextSceneBox.ReadOnly = true;
            NextSceneBox.Text = Place.Scene.NextScene.ScenePath;
            Toolbar.Controls.Add(NextSceneBox);
            SceneWorkbenchControls.AddButton(Toolbar, "Choose", ChooseNextScene);
            SceneWorkbenchControls.AddButton(Toolbar, "Clear", ClearNextScene);
            SceneWorkbenchControls.AddButton(Toolbar, "Open", OpenNextScene);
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
                SceneStartCamera.AddTo(Place.Scene.ListBox[0].Timeline);
                SaveItem(FilePath, FilePath);
            }

            ShowScene(SceneBoxEdit.CreateBoxedScene(new CinematicScene(FilePath)));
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
            Place.Scene.Save(ItemPath);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Preview.Preload();
            LoadPreview(Place.CurrentFrame);
            ShowFrame();
            PreviewClock.Start();
            FileClock.Start();
            PreviewTimer.Start();
        }

        private void ShowScene(CinematicScene ShownScene)
        {
            Place.ShownPath.SceneName = SceneShownPath.GetSceneName(SceneAssetPicker.GetContentRelativePath(FilePath));
            Place.ShownPath.Read(ShownScene);
            ReplaceScene(ShownScene);
            History = new SceneHistory(Place.Scene, DicSceneEventByType);
            TypingRecorded = true;
            HasUnsavedEdits = false;
            ReadFileTime = File.GetLastWriteTimeUtc(FilePath);
            ShowHistoryButtons();
            Preview.ForgetFreeView();
            ShowFreeViewButton();
        }

        private void ReplaceScene(CinematicScene ShownScene)
        {
            Place.Scene = ShownScene;
            Text = Path.GetFileNameWithoutExtension(FilePath) + " — Scene Workbench";
            ShowBoxes();
            MainTimeline.ReplaceTracks(Place.GetSceneTracks());
            foreach (object Clip in new List<object>(DicTabByClip.Keys))
            {
                SceneBox Box = Clip as SceneBox;
                if (Box == null || !Place.ShownPath.Holds(Box))
                {
                    CloseClipTab(Clip);
                }
            }

            StageTab.ShowScene(Place.Scene);
            if (SelectedTimeline == null)
            {
                SelectStageModel(this, EventArgs.Empty);
            }
            else
            {
                ShowSelection(null, NoSelectionCaption);
            }

            ShowLength();
            NextSceneBox.Text = Place.Scene.NextScene.ScenePath;
        }

        private void ShowCameraMenu(object sender, MouseEventArgs e)
        {
            CameraMenu.Show(SelectedTimeline, SceneNames.GetCameraNames(Place.Scene), e.Location);
        }

        private void AddCamera(object sender, EventArgs e)
        {
            // The new camera starts from what the preview shows at that moment, the free view, page timelines and followed objects included.
            ShowEditedFrame(CameraMenu.Frame);
            ReloadPreview();
            ScrubPreview();
            SceneStageKeys.AddCamera(Place, CameraMenu.CameraName, Preview.CameraPose);
            SwitchCamera(sender, e);
        }

        private void SwitchCamera(object sender, EventArgs e)
        {
            ShowEditedFrame(CameraMenu.Frame);
            SceneCameraCut CameraChange = SceneStageKeys.SetCameraChange(Place, CameraMenu.CameraName);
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
        /// Moves the playhead to a frame of the shown timeline.
        /// </summary>
        private void ShowEditedFrame(int Frame)
        {
            if (Place.OpenPage != null)
            {
                Place.PageFrame = Frame;
            }
            else if (Place.OpenClip != null)
            {
                ShowTimelineFrame(Place.GetClipScene(Place.OpenClip), Frame);
            }
            else
            {
                Place.CurrentFrame = Frame;
            }
        }

        /// <summary>
        /// Moves the playhead to a frame of a box. The path goes through it from then on.
        /// </summary>
        private void ShowTimelineFrame(CinematicScene Timeline, int TimelineFrame)
        {
            CinematicScene PreviousRoute = Place.ShownPath.Route;
            Place.CurrentFrame = Place.ShownPath.ShowFrame(Timeline, TimelineFrame);
            if (Place.ShownPath.Route != PreviousRoute)
            {
                ShowPath();
            }
        }

        /// <summary>
        /// Opens an answer while one of its boxes is, or closes it with null: the path then goes through all its frames, even those that show nothing yet.
        /// </summary>
        private void OpenAnswer(SceneAnswer Answer)
        {
            if (Place.ShownPath.OpenAnswer == Answer)
            {
                return;
            }

            CinematicScene PreviousRoute = Place.ShownPath.Route;
            Place.ShownPath.Open(Answer);
            if (!Place.ShownPath.FollowsSameParts(PreviousRoute))
            {
                Playing = false;
                Place.KeepPlayhead(PreviousRoute);
                ShowPath();
            }
        }

        /// <summary>
        /// Shows the scene through the answers of the path, wherever it is shown.
        /// </summary>
        private void ShowPath()
        {
            Preview.ShowAnswers(Place.ShownPath.GetShownAnswers(), Place.ShownPath.GetStoryAnswers(), Place.ShownPath.GetTrueFacts(), Place.ShownPath.OpenAnswer, Place.ShownPath.Route);
            BoxTab.ShowScene();
            MainTimeline.RefreshTracks(Place.GetSceneTracks());
        }

        /// <summary>
        /// Reads the boxes and the answers again after an edit and keeps showing the scene through the same answers.
        /// </summary>
        private void RefreshShownPath()
        {
            CinematicScene PreviousRoute = Place.ShownPath.Route;
            Place.ShownPath.Read(Place.Scene);
            if (!Place.ShownPath.FollowsSameParts(PreviousRoute))
            {
                Place.KeepPlayhead(PreviousRoute);
                ShowPath();
            }
        }

        /// <summary>
        /// Reads the tracks again, those of the whole scene and those of the shown tab, and gives back the shown ones.
        /// </summary>
        private List<SceneWorkbenchTrack> RefreshTimelineTracks()
        {
            List<SceneWorkbenchTrack> ListShownTrack = Place.GetSceneTracks();
            MainTimeline.ReplaceTracks(ListShownTrack);
            if (Place.OpenClip != null)
            {
                ListShownTrack = Place.GetEditedTracks();
                SelectedTimeline.ReplaceTracks(ListShownTrack);
                SelectedTimeline.ShowUnder(Place.GetTracksUnder());
            }

            return ListShownTrack;
        }

        /// <summary>
        /// Shows the boxes as an edit left them, with their names on the tabs open on them.
        /// </summary>
        private void ShowBoxes()
        {
            NextStep = SceneNextStep.Describe(Place.ShownPath);
            BoxTab.ShowScene();
            foreach (KeyValuePair<object, TabPage> ClipTab in DicTabByClip)
            {
                SceneBox Box = ClipTab.Key as SceneBox;
                if (Box != null && Place.ShownPath.Holds(Box))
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

            OpenAnswer(Place.ShownPath.GetAnswer(Box.Timeline));
            if (Place.ShownPath.Route.GetRouteFrame(Box.Timeline, 0) < 0)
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
                Place.CurrentFrame = Place.ShownPath.ShowGivenFrame(Answer);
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
                Panel BoxTimelineScroll = SceneWorkbenchControls.CreateTimelineScroll();
                SceneWorkbenchTimeline BoxTimeline = new SceneWorkbenchTimeline(SceneTracks.GetTimelineTracks(Place.Scene, Box.Timeline, false), Box.Timeline.FrameCount, null, BoxTimelineScroll, null);
                BoxTimeline.ShowsBox = true;
                AddTimelineTab(BoxTab.GetTitle(Box), BoxTimeline, BoxTimelineScroll, Box);
            }

            TimelineTabs.SelectedTab = DicTabByClip[Box];
        }

        /// <summary>
        /// Shows the settings of the sound, the line or the button whose bar was pressed, and the frame it starts on.
        /// </summary>
        private void SelectCue(object sender, EventArgs e)
        {
            SceneLastingCue Cue = BoxTab.PressedCue;
            OpenAnswer(Place.ShownPath.GetAnswer(Cue.Box.Timeline));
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
            if (Place.OpenBox != null)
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
            else if (BoxTab.IsButtonAnswerSelected)
            {
                PlaybackStatus.Text = "A QTE always has a success and a failure. Delete the QTE itself to remove them.";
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
            SceneBoxEdit.SetLength(Place.ShownPath.GetHolder(Box.Timeline), Box, Length);
            // The last box of the scene can be a dialogue: the frames added after it get a box of their own.
            SceneBoxEdit.SeparateStops(Place.Scene);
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
            SceneBoxEdit.TakeBoxAnimation(Place.Scene, NewLine);
            SelectAddedObjectEntry(NewLine);
            ScrubToEditedFrame();
        }

        /// <summary>
        /// Asks the player for something to do in time, a QTE, from the shown frame of the selected animation on. Its success and its failure come under the box, ready to be filled.
        /// </summary>
        private void AddButtonPrompt(object sender, EventArgs e)
        {
            SceneButtonPrompt NewPrompt = SceneBoxEdit.CreateButtonPrompt(BoxTab.Frame);
            BoxTab.SelectedBox.Timeline.ListButtonPrompt.Add(NewPrompt);
            SelectAddedObjectEntry(NewPrompt);
            ScrubToEditedFrame();
        }

        /// <summary>
        /// Makes the selected box start the same wherever it is moved.
        /// </summary>
        private void FixBoxStart(object sender, EventArgs e)
        {
            SortedSet<string> SetFixedName = SceneBoxEdit.FixStart(Place.ShownPath, BoxTab.SelectedBox);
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
            SceneDialogue Question = DialoguePanel.SelectedDialogue;
            if (TimelineTabs.SelectedTab == BoxTab && BoxTab.SelectedAnswer != null)
            {
                Question = Place.ShownPath.GetQuestion(BoxTab.SelectedAnswer).Dialogue;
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
                BoxTab.SelectedAnswer.NextScenePath = SceneAssetPicker.GetContentRelativePath(ListScenePath[0]);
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
                StoryScene = StoryWorkbench.Place.Scene;
                SavedAtOnce = !StoryWorkbench.HasUnsavedEdits;
            }
            else
            {
                StoryScene = new CinematicScene(StoryFilePath);
            }

            string StoryScenePath = SceneAssetPicker.GetContentRelativePath(StoryFilePath);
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
        /// Shows the scene as if what is checked above the boxes was true: the answers given in other scenes, and what the game says.
        /// </summary>
        private void ChangeStory(object sender, EventArgs e)
        {
            CinematicScene PreviousRoute = Place.ShownPath.Route;
            Place.ShownPath.ShowAfter(BoxTab.GetCheckedNames(false), BoxTab.GetCheckedNames(true));
            Place.KeepPlayhead(PreviousRoute);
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
            if (SelectedTimeline != MainTimeline && Place.OpenBox == null)
            {
                TimelineTabs.SelectedTab = TracksTab;
            }
        }

        private void OpenPageTimeline(object sender, EventArgs e)
        {
            if (DialoguePanel.SelectedPage == null)
            {
                return;
            }

            if (!CanHavePageTimeline(DialoguePanel.SelectedDialogue))
            {
                return;
            }

            OpenPageTab(DialoguePanel.SelectedDialogue, DialoguePanel.SelectedPage);
        }

        /// <summary>
        /// Whether the pages of a dialogue can move something. If they can't, the status says why.
        /// </summary>
        private bool CanHavePageTimeline(SceneDialogue Dialogue)
        {
            if (!Dialogue.WaitForConfirm)
            {
                PlaybackStatus.Text = "Only a dialogue that waits for Continue can have a page timeline.";
                return false;
            }

            SceneAnswer HoldingAnswer = Place.ShownPath.GetAnswer(Place.ShownPath.GetTimeline(Dialogue));
            if (HoldingAnswer != null && HoldingAnswer.PlaysWithScene())
            {
                PlaybackStatus.Text = "“" + HoldingAnswer.Text + "” plays while the scene goes on: put the movement in its box instead of a page timeline.";
                return false;
            }

            return true;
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
                Panel PageTimelineScroll = SceneWorkbenchControls.CreateTimelineScroll();
                SceneWorkbenchTimeline PageTimeline = new SceneWorkbenchTimeline(SceneTracks.GetPageTracks(Place.Scene, Page.Motion), Page.Motion.FrameCount, null, PageTimelineScroll, null);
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
            if (DialoguePanel.SelectedPage == null)
            {
                return;
            }

            if (!CanHavePageTimeline(DialoguePanel.SelectedDialogue))
            {
                return;
            }

            ReloadPreview();
            VoiceMouthMovement MouthMovement = Preview.GetMouthMovement(DialoguePanel.SelectedPage.VoicePath);
            string ModelName = SceneMouthEdit.GetSpeakingModelName(Place.Scene, DialoguePanel.SelectedPage);
            if (MouthMovement == null || ModelName.Length == 0)
            {
                PlaybackStatus.Text = "Mouth keys need a voice on the page, and a mouth texture on the model that says it.";
                return;
            }

            // Opening the timeline of the page closes its selection.
            SceneDialoguePage VoicedPage = DialoguePanel.SelectedPage;
            OpenPageTab(DialoguePanel.SelectedDialogue, VoicedPage);
            SceneMouthEdit.WriteKeys(VoicedPage, ModelName, MouthMovement);
            SceneLength.Value = VoicedPage.Motion.FrameCount;
            SelectKey(typeof(SceneMouthKey), ModelName, null);
            MarkEdited();
            ShowFrame();
        }

        private string GetPageTabName(SceneDialoguePage Page)
        {
            SceneDialogue Dialogue = DicDialogueByOpenPage[Page];
            string PageTabName = "Dialogue at " + Place.ShownPath.GetHolderFrame(Place.ShownPath.GetTimeline(Dialogue), Dialogue.Frame) + " — Page " + (Dialogue.ListPage.IndexOf(Page) + 1);
            SceneAnswer HoldingAnswer = Place.ShownPath.GetAnswer(Place.ShownPath.GetTimeline(Dialogue));
            if (HoldingAnswer != null)
            {
                PageTabName = "“" + HoldingAnswer.Text + "” — " + PageTabName;
            }

            return PageTabName;
        }

        private void DeletePageTimeline(object sender, EventArgs e)
        {
            SceneDialoguePage Page = Place.OpenPage;
            CloseClipTab(Page);
            Page.Motion = null;
            MainTimeline.ReplaceTracks(Place.GetSceneTracks());
            MarkEdited();
        }

        private TabPage AddTimelineTab(string Name, SceneWorkbenchTimeline Timeline, Panel TimelineScroll, object Clip)
        {
            TabPage TimelineTab = new TabPage(Name);
            TimelineScroll.Controls.Add(Timeline);
            TimelineTab.Controls.Add(TimelineScroll);
            FlowLayoutPanel TimelineCommands = SceneWorkbenchControls.CreateCommandBar();
            if (Clip != null)
            {
                SceneWorkbenchControls.AddButton(TimelineCommands, "Close tab", CloseSelectedClipTab);
                if (Clip is SceneBox)
                {
                    SceneWorkbenchControls.AddButton(TimelineCommands, "Add animation", AddAnimation);
                    SceneWorkbenchControls.AddButton(TimelineCommands, "Add overlay", AddOverlay);
                }
                else if (Clip is SceneAnimation)
                {
                    SceneWorkbenchControls.AddButton(TimelineCommands, "Edit .pea", OpenAnimationEditor);
                }
                else if (Clip is SceneDialoguePage)
                {
                    SceneWorkbenchControls.AddButton(TimelineCommands, "Delete page timeline", DeletePageTimeline);
                }

                DicTabByClip.Add(Clip, TimelineTab);
            }
            else
            {
                SceneWorkbenchControls.AddButton(TimelineCommands, "Add animation", AddAnimation);
                SceneWorkbenchControls.AddButton(TimelineCommands, "Add overlay", AddOverlay);
            }

            SceneWorkbenchControls.AddButton(TimelineCommands, "Copy", CopyEntry);
            SceneWorkbenchControls.AddButton(TimelineCommands, "Paste", PasteEntry);
            SceneWorkbenchControls.AddButton(TimelineCommands, "Zoom in", ZoomIn);
            SceneWorkbenchControls.AddButton(TimelineCommands, "Zoom out", ZoomOut);
            SceneWorkbenchControls.AddButton(TimelineCommands, "Show all", ShowWholeTimeline);
            TimelineTab.Controls.Add(Timeline.FrameScroll);
            TimelineTab.Controls.Add(TimelineCommands);
            Timeline.SelectionChanged += ShowTimelineSelection;
            Timeline.CameraMenuRequested += ShowCameraMenu;
            Timeline.FrameChanged += ScrubTimeline;
            Timeline.EntryAdded += FillAddedEntry;
            Timeline.TimelineEdited += TimelineEdited;
            Timeline.MouseDoubleClick += OpenSelectedClipTab;
            DicTimelineByTab.Add(TimelineTab, Timeline);
            TimelineTabs.TabPages.Add(TimelineTab);
            return TimelineTab;
        }

        private void ChangeTimelineTab(object sender, EventArgs e)
        {
            SceneDialoguePage PreviousPage = Place.OpenPage;
            object ShownClip = null;
            foreach (KeyValuePair<object, TabPage> ClipTab in DicTabByClip)
            {
                if (ClipTab.Value == TimelineTabs.SelectedTab)
                {
                    ShownClip = ClipTab.Key;
                }
            }

            Place.Open(ShownClip);
            CinematicScene PreviousRoute = Place.ShownPath.Route;
            int PreviousFrame = Place.CurrentFrame;
            if (Place.OpenPage != PreviousPage)
            {
                Place.PageFrame = 0;
            }

            SceneBox FilledBox = Place.OpenBox;
            if (TimelineTabs.SelectedTab == BoxTab)
            {
                FilledBox = BoxTab.SelectedBox;
                BoxTab.ShowScene();
            }

            SceneAnswer FilledAnswer = null;
            if (FilledBox != null)
            {
                FilledAnswer = Place.ShownPath.GetAnswer(FilledBox.Timeline);
            }

            OpenAnswer(FilledAnswer);
            if (Place.OpenClip != null && !Playing)
            {
                ShowOpenClip();
            }

            ShowLength();
            if (!Playing && (Place.OpenPage != PreviousPage || Place.CurrentFrame != PreviousFrame || Place.ShownPath.Route != PreviousRoute))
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

                if (Place.OpenPage != null)
                {
                    TimelineTabs.SelectedTab.Text = GetPageTabName(Place.OpenPage);
                }

                if (Place.OpenClip != null)
                {
                    ShownTimeline.ReplaceTracks(Place.GetEditedTracks());
                    ShownTimeline.ShowUnder(Place.GetTracksUnder());
                }

                ShowFrame();
                ShowTimelineSelection(sender, e);
            }
            else
            {
                SelectedTimeline = null;
                ShowFrame();
                StageTab.RefreshList();
                SelectStageModel(sender, e);
            }
        }

        /// <summary>
        /// Brings the path and the playhead to what the shown tab was opened for.
        /// </summary>
        private void ShowOpenClip()
        {
            if (Place.OpenPage != null)
            {
                SceneDialogue Dialogue = DicDialogueByOpenPage[Place.OpenPage];
                CinematicScene DialogueTimeline = Place.ShownPath.GetTimeline(Dialogue);
                if (Place.ShownPath.Route.GetRouteFrame(DialogueTimeline, Dialogue.Frame) < 0)
                {
                    ShowTimelineFrame(DialogueTimeline, Dialogue.Frame);
                }

                return;
            }

            CinematicScene ClipScene = Place.GetClipScene(Place.OpenClip);
            int ShownFrame = 0;
            if (Place.ShownPath.GetEditedPart(Place.ShownPath.Route, Place.CurrentFrame).Timeline == ClipScene)
            {
                ShownFrame = Place.ShownPath.GetNearestFrame(ClipScene, Place.CurrentFrame);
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
                SceneBox HoldingBox = Place.GetHoldingBox(SelectedEntryTrack, Entry);
                if (HoldingBox != null && HoldingBox.Timeline.FrameCount > 1)
                {
                    // The settings give the frame of the box.
                    Caption += ", frame " + ((SceneEvent)Entry).Frame + " of " + BoxTab.GetTitle(HoldingBox);
                }
            }

            ShowSelection(Entry, Caption);
            SceneDialogue Dialogue = Entry as SceneDialogue;
            if (Dialogue != null)
            {
                DialoguePanel.ShowDialogue(Dialogue);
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
                SceneBox HoldingBox = Place.GetHoldingBox(SelectedTimeline.SelectedTrack, Entry);
                if (HoldingBox != BoxTab.SelectedBox)
                {
                    BoxTab.Select(HoldingBox, null);
                    ShowLength();
                }
            }
            else if (Answer != null)
            {
                string QuestionName = "Answer to the dialogue";
                if (BoxTab.IsButtonAnswerSelected)
                {
                    QuestionName = "“" + Answer.Text + "” of the QTE";
                }

                ShowSelection(Answer, QuestionName + " at frame " + Place.ShownPath.GetAskedFrame(Answer));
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
            if (Entry != LookingFace)
            {
                EndLook();
            }

            SelectionTitle.Text = Caption;
            bool HidesConditions = Entry is SceneAnswer && BoxTab.IsButtonAnswerSelected;
            if (HidesConditions != InspectorHidesConditions)
            {
                InspectorHidesConditions = HidesConditions;
                Inspector.SelectedObject = null;
                Inspector.BrowsableAttributes = new AttributeCollection(BrowsableAttribute.Yes);
                if (HidesConditions)
                {
                    Inspector.BrowsableAttributes = new AttributeCollection(new CategoryAttribute("Answer"));
                }
            }

            Inspector.SelectedObject = Entry;
            SelectionCommands.Visible = Entry != null && !(Entry is SceneBox) && !(Entry is SceneAnswer);
            BrowseEntryButton.Visible = true;
            DeleteEntryButton.Text = "Delete entry";
            OpenClipButton.Visible = Place.OpenPage == null && (Entry is SceneAnimation || Entry is SceneModelClip);
            DeleteEntryButton.Visible = SelectedTimeline != null && Entry != null;
            bool NamesFace = Entry is SceneTexture || Entry is SceneMouthTexture;
            bool NamesCameraObject = Entry is SceneCameraFollow || Entry is SceneCameraFocus;
            bool NamesAnimation = Entry is SceneModelClip || Entry is SceneGesture;
            ChooseNameButton.Visible = NamesFace || NamesCameraObject || NamesAnimation || Entry is SceneLight || Entry is ScenePointLight || Entry is SceneModel || Entry is SceneWorldModel || Entry is SceneAttachment
                || Entry is SceneFace;
            LookAtButton.Visible = Entry is SceneFace;
            DisplayButton.Visible = Entry is SceneDialogue;
            DialoguePanel.HideDialogue();
            LightPanel.ShowEntry(Entry);
            FilmPanel.ShowEntry(Entry);
            ShowLightView();
            ShowLightHour();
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
                MarkedObjectName = SceneStageKeys.GetStageModelName(Place.Scene, StageTab.SelectedIndex);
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
                SceneAttachment ShownAttachment = Inspector.SelectedObject as SceneAttachment;
                if (ShownAttachment != null)
                {
                    MarkedGesture = SceneAttachmentEdit.GetHolderMark(Preview, ShownAttachment);
                }
            }

            Preview.MarkGesture(MarkedGesture);
            SceneFace MarkedFace = null;
            if (!Playing)
            {
                MarkedFace = Inspector.SelectedObject as SceneFace;
            }

            Preview.MarkFace(MarkedFace);
            ScenePointLight MarkedLight = null;
            if (!Playing)
            {
                MarkedLight = Inspector.SelectedObject as ScenePointLight;
            }

            Preview.MarkPointLight(MarkedLight);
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
                else if (Preview.AskedPrompt != null)
                {
                    Preview.PressAskedButton();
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
            else if (e.Button == MouseButtons.Left && LookingFace != null)
            {
                PickLook(e);
            }
            else if (e.Button == MouseButtons.Left && !StartLightDrag(e))
            {
                PressObject(e);
            }
        }

        /// <summary>
        /// Takes hold of the selected point light when the mouse presses its square.
        /// </summary>
        private bool StartLightDrag(MouseEventArgs e)
        {
            ObjectDrag = Preview.StartPointLightDrag(e.X, e.Y);
            if (ObjectDrag == null)
            {
                return false;
            }

            DraggedLight = (ScenePointLight)Inspector.SelectedObject;
            ShowLightFrame(DraggedLight);
            return true;
        }

        private void MoveDraggedLight()
        {
            DraggedLight.Position = ObjectDrag.GetCoordinates();
            Preview.ReloadPointLight(DraggedLight, GetRouteFrame(DraggedLight));
            ScrubPreview();
            PlaybackStatus.Text = "Light at " + DraggedLight.Position + ". Shift raises or lowers it.";
        }

        /// <summary>
        /// Shows a light at each step of the mouse on the light panel. The steps are undone together, like typed letters.
        /// </summary>
        private void ShowEditedLight(object sender, EventArgs e)
        {
            SceneEvent EditedLight = (SceneEvent)Inspector.SelectedObject;
            StopPlaying();
            ReloadPreview();
            ShowLightFrame(EditedLight);
            int RouteFrame = GetRouteFrame(EditedLight);
            if (EditedLight is SceneLight)
            {
                Preview.ReloadLight((SceneLight)EditedLight, RouteFrame);
            }
            else
            {
                Preview.ReloadPointLight((ScenePointLight)EditedLight, RouteFrame);
            }

            ScrubPreview();
            HasUnsavedEdits = true;
            TypingRecorded = false;
            EditClock.Restart();
        }

        /// <summary>
        /// Shows a film look at each step of the mouse on its panel, from its own frame on.
        /// </summary>
        private void ShowEditedLook(object sender, EventArgs e)
        {
            SceneFilmLook EditedLook = (SceneFilmLook)Inspector.SelectedObject;
            StopPlaying();
            ShowLookFrame(EditedLook);
            Preview.ShowEditedLook(EditedLook);
            ScrubPreview();
            HasUnsavedEdits = true;
            TypingRecorded = false;
            PreviewNeedsReload = true;
            EditClock.Restart();
        }

        /// <summary>
        /// Goes to the frame of a film look when the playhead is where it doesn't show: before it, or after the next one.
        /// </summary>
        private void ShowLookFrame(SceneFilmLook Look)
        {
            SceneWorkbenchTrack LookTrack = SelectedTimeline.SelectedTrack;
            int LookFrame = LookTrack.GetFrame(Look);
            bool IsShown = SelectedTimeline.Frame >= LookFrame;
            foreach (SceneFilmLook OtherLook in LookTrack.ListEntry)
            {
                int OtherFrame = LookTrack.GetFrame(OtherLook);
                bool SharesHour = OtherLook.Hour == Look.Hour || OtherLook.Hour == SceneLight.Hours.Always || Look.Hour == SceneLight.Hours.Always;
                if (SharesHour && OtherFrame > LookFrame && OtherFrame <= SelectedTimeline.Frame)
                {
                    IsShown = false;
                }
            }

            if (!IsShown)
            {
                ShowEntryFrame(Look);
                ShowFrame();
            }
        }

        /// <summary>
        /// Keeps what the mouse changed on a panel as one edit, once it lets go.
        /// </summary>
        private void RecordPanelEdit(object sender, EventArgs e)
        {
            Inspector.Refresh();
            RecordTyping();
        }

        /// <summary>
        /// Goes to the frame of a light when the playhead is where it doesn't shine: before it, or after the next one of its group.
        /// </summary>
        private void ShowLightFrame(SceneEvent Light)
        {
            SceneLight DirectedLight = Light as SceneLight;
            ScenePointLight PointLight = Light as ScenePointLight;
            SceneEvent ShownLight;
            if (DirectedLight != null)
            {
                ShownLight = Preview.GetShownLight(DirectedLight.LightingGroup, DirectedLight.Hour);
            }
            else
            {
                ShownLight = Preview.GetShownPointLight(PointLight.LightingGroup, PointLight.Slot);
            }

            if (ShownLight == null || ShownLight.Frame != GetRouteFrame(Light))
            {
                ShowEntryFrame(Light);
                ShowFrame();
            }
        }

        /// <summary>
        /// The frame of an entry of the selected track along the shown path; -1 when the path doesn't go through it.
        /// </summary>
        private int GetRouteFrame(SceneEvent Entry)
        {
            SceneBox HoldingBox = Place.GetHoldingBox(SelectedTimeline.SelectedTrack, Entry);
            if (HoldingBox == null)
            {
                HoldingBox = Place.OpenBox;
            }

            if (HoldingBox == null)
            {
                return -1;
            }

            return Place.ShownPath.Route.GetRouteFrame(HoldingBox.Timeline, Entry.Frame);
        }

        /// <summary>
        /// Keeps the selected light for the day, and puts another one beside it for the night.
        /// </summary>
        private void SplitLightHours(object sender, EventArgs e)
        {
            SceneLight DayLight = (SceneLight)Inspector.SelectedObject;
            SceneWorkbenchTrack LightTrack = SelectedTimeline.SelectedTrack;
            ShowEntryFrame(DayLight);
            DayLight.Hour = SceneLight.Hours.Day;
            SceneLight NightLight = (SceneLight)LightTrack.AddEntry(LightTrack.GetFrame(DayLight));
            NightLight.LightingGroup = DayLight.LightingGroup;
            NightLight.BlendFrames = DayLight.BlendFrames;
            NightLight.Hour = SceneLight.Hours.Night;
            SceneLightEdit.TakeNightLight(NightLight, Preview.GetLightView(NightLight.LightingGroup));
            MarkEdited();
            SelectedTimeline.SelectEntry(NightLight);
            PlaybackStatus.Text = "This light is for the night. The game goes from the one of the day to it as its sun sets.";
        }

        /// <summary>
        /// Keeps the selected light for every hour, without the one for the other part of the day.
        /// </summary>
        private void JoinLightHours(object sender, EventArgs e)
        {
            SceneLight KeptLight = (SceneLight)Inspector.SelectedObject;
            SceneWorkbenchTrack LightTrack = SelectedTimeline.SelectedTrack;
            SceneLight OtherLight = SceneLightEdit.GetOtherHour(LightTrack, KeptLight);
            if (OtherLight != null)
            {
                LightTrack.DeleteEntries(new HashSet<object> { OtherLight });
            }

            KeptLight.Hour = SceneLight.Hours.Always;
            MarkEdited();
            SelectedTimeline.SelectEntry(KeptLight);
        }

        private void ChooseLightHour(object sender, EventArgs e)
        {
            SceneLight ShownLight = (SceneLight)Inspector.SelectedObject;
            SceneLight OtherLight = SceneLightEdit.GetOtherHour(SelectedTimeline.SelectedTrack, ShownLight);
            if (ShownLight.Hour != LightPanel.HourChoice.ChosenHour && OtherLight != null)
            {
                SelectedTimeline.SelectEntry(OtherLight);
            }
        }

        /// <summary>
        /// Keeps the selected film look for the day, and puts the same one beside it to change for the night.
        /// </summary>
        private void SplitLookHours(object sender, EventArgs e)
        {
            SceneFilmLook DayLook = (SceneFilmLook)Inspector.SelectedObject;
            SceneWorkbenchTrack LookTrack = SelectedTimeline.SelectedTrack;
            ShowEntryFrame(DayLook);
            DayLook.Hour = SceneLight.Hours.Day;
            SceneFilmLook NightLook = (SceneFilmLook)LookTrack.AddEntry(LookTrack.GetFrame(DayLook));
            NightLook.TakeLook(DayLook);
            NightLook.BlendFrames = DayLook.BlendFrames;
            NightLook.Hour = SceneLight.Hours.Night;
            MarkEdited();
            SelectedTimeline.SelectEntry(NightLook);
            PlaybackStatus.Text = "This look is for the night. The game goes from the one of the day to it as its sun sets.";
        }

        /// <summary>
        /// Keeps the selected film look for every hour, without the one for the other part of the day.
        /// </summary>
        private void JoinLookHours(object sender, EventArgs e)
        {
            SceneFilmLook KeptLook = (SceneFilmLook)Inspector.SelectedObject;
            SceneWorkbenchTrack LookTrack = SelectedTimeline.SelectedTrack;
            SceneFilmLook OtherLook = GetOtherHour(LookTrack, KeptLook);
            if (OtherLook != null)
            {
                LookTrack.DeleteEntries(new HashSet<object> { OtherLook });
            }

            KeptLook.Hour = SceneLight.Hours.Always;
            MarkEdited();
            SelectedTimeline.SelectEntry(KeptLook);
        }

        private void ChooseLookHour(object sender, EventArgs e)
        {
            SceneFilmLook ShownLook = (SceneFilmLook)Inspector.SelectedObject;
            SceneFilmLook OtherLook = GetOtherHour(SelectedTimeline.SelectedTrack, ShownLook);
            if (ShownLook.Hour != FilmPanel.HourChoice.ChosenHour && OtherLook != null)
            {
                SelectedTimeline.SelectEntry(OtherLook);
            }
        }

        /// <summary>
        /// The film look for the other part of the day beside this one, on the same frame. Null for a look without one.
        /// </summary>
        private static SceneFilmLook GetOtherHour(SceneWorkbenchTrack LookTrack, SceneFilmLook Look)
        {
            foreach (SceneFilmLook OtherLook in LookTrack.ListEntry)
            {
                bool IsTimed = OtherLook.Hour != SceneLight.Hours.Always && Look.Hour != SceneLight.Hours.Always;
                if (IsTimed && OtherLook.Hour != Look.Hour && LookTrack.GetFrame(OtherLook) == LookTrack.GetFrame(Look))
                {
                    return OtherLook;
                }
            }

            return null;
        }

        /// <summary>
        /// Shows the scene by day while a light or a film look for the day is selected, and at night for one of the night.
        /// </summary>
        private void ShowLightHour()
        {
            SceneLight.Hours ShownHour = SceneLight.Hours.Always;
            SceneLight ShownLight = Inspector.SelectedObject as SceneLight;
            ScenePointLight ShownPointLight = Inspector.SelectedObject as ScenePointLight;
            SceneFilmLook ShownLook = Inspector.SelectedObject as SceneFilmLook;
            if (ShownLight != null)
            {
                ShownHour = ShownLight.Hour;
            }
            else if (ShownPointLight != null)
            {
                ShownHour = ShownPointLight.Hour;
            }
            else if (ShownLook != null)
            {
                ShownHour = ShownLook.Hour;
            }

            Preview.ShowHour(ShownHour);
        }

        /// <summary>
        /// Turns the ball of the light panel as the camera of the preview is.
        /// </summary>
        private void ShowLightView()
        {
            SceneLight ShownLight = Inspector.SelectedObject as SceneLight;
            if (ShownLight != null)
            {
                LightPanel.ShowView(Preview.GetLightView(ShownLight.LightingGroup));
            }
        }

        /// <summary>
        /// Waits for a click on the picture to say what the selected face looks at.
        /// </summary>
        private void StartLook(object sender, EventArgs e)
        {
            FinishPlacement();
            StopPlaying();
            LookingFace = (SceneFace)Inspector.SelectedObject;
            ShowEntryFrame(LookingFace);
            ShowMarkedObject();
            Preview.Cursor = Cursors.Cross;
            Preview.Focus();
            PlaybackStatus.Text = "Click who or what " + LookingFace.ModelName + " looks at. Escape leaves it as it is.";
        }

        private void PickLook(MouseEventArgs e)
        {
            string Refusal = SceneFaceEdit.LookAt(Place.Scene, LookingFace, Preview.GetObjectAt(e.X, e.Y));
            if (Refusal.Length > 0)
            {
                PlaybackStatus.Text = Refusal;
                return;
            }

            string Result = LookingFace.ModelName + " looks at " + LookingFace.LookAtName + ".";
            EndLook();
            MarkNameChosen(this, e);
            PlaybackStatus.Text = Result;
        }

        private void EndLook()
        {
            LookingFace = null;
            Preview.Cursor = Cursors.Default;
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

            if (SelectedTimeline == null && SceneStageKeys.HasPositionKey(Place.Scene, PressedObjectName))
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

            GameStatus.Text = Preview.GetGameStatus();
            ShowFrame();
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
            if (SelectedTimeline == null && SceneStageKeys.HasRotationKey(Place.Scene, DraggedObjectName))
            {
                PlaybackStatus.Text = DraggedObjectName + " has rotation keys. Open the timeline to turn it.";
                return;
            }

            SceneRotation ShownKey = null;
            if (SelectedTimeline != null)
            {
                ShownKey = SceneStageKeys.GetShownRotationKey(Place, DraggedObjectName);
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

        private void SelectPlacedObject(string ObjectName)
        {
            if (SelectedTimeline == null)
            {
                int ModelIndex = SceneStageKeys.GetStageModelIndex(Place.Scene, ObjectName);
                if (ModelIndex >= 0)
                {
                    StageTab.SelectModel(ModelIndex);
                    Preview.Focus();
                    return;
                }
            }

            if (Place.OpenPage == null)
            {
                ShowSceneTimeline();
            }

            SceneAttachment ShownAttachment = SceneStageKeys.GetShownAttachment(Place, ObjectName);
            if (ShownAttachment != null)
            {
                SelectKey(typeof(SceneAttachment), ObjectName, ShownAttachment);
            }
            else
            {
                SelectKey(typeof(ScenePositionKey), ObjectName, SceneStageKeys.GetKey(Place.GetEditedScene().ListPosition, ObjectName, Place.GetEditedFrame()));
            }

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
                if (DraggedLight != null)
                {
                    MoveDraggedLight();
                    return;
                }

                string Coordinates = ObjectDrag.GetCoordinates();
                PlaceDraggedObject(Coordinates);
                PlacementText = " at " + Coordinates;
            }

            Preview.ReloadPlacements();
            ScrubPreview();
            PlaybackStatus.Text = DraggedObjectName + PlacementText;
            if (SelectedTimeline != null)
            {
                PlaybackStatus.Text += " on frame " + Place.GetEditedFrame();
            }
        }

        /// <summary>
        /// Moves the dragged object on the shown frame. The Stage tab moves the place the object starts from instead.
        /// </summary>
        private void PlaceDraggedObject(string Coordinates)
        {
            if (SelectedTimeline == null)
            {
                SceneStageKeys.PlaceStageModel(Place.Scene, StageTab.SelectedIndex, Coordinates);
                return;
            }

            SelectWrittenEntry(SceneStageKeys.PlaceObject(Place, DraggedObjectName, Coordinates), DraggedObjectName);
        }

        /// <summary>
        /// Turns the dragged object on the shown frame. The Stage tab turns the way the object starts instead.
        /// </summary>
        private void TurnDraggedObject()
        {
            if (SelectedTimeline == null)
            {
                SceneStageKeys.TurnStageModel(Place.Scene, StageTab.SelectedIndex, ObjectTurn.Yaw);
                return;
            }

            SelectWrittenEntry(SceneStageKeys.TurnObject(Place, DraggedObjectName, ObjectTurn), DraggedObjectName);
        }

        private void SelectWrittenEntry(SceneEvent WrittenEntry, string ObjectName)
        {
            if (SelectedTimeline.SelectedEntry != WrittenEntry)
            {
                SelectKey(WrittenEntry.GetType(), ObjectName, WrittenEntry);
            }
        }

        private void PlaceDraggedCamera()
        {
            if (Place.OpenPage == null)
            {
                ShowSceneTimeline();
            }

            SceneVectorKey WrittenKey = SceneStageKeys.PlaceCamera(Place, CameraDrag);
            if (WrittenKey != null)
            {
                SelectWrittenEntry(WrittenKey, CameraDrag.CameraName);
            }

            Preview.ReloadPlacements();
            ScrubPreview();
            PlaybackStatus.Text = CameraDrag.CameraName + " moved on frame " + Place.GetEditedFrame();
            SceneCameraPose ShownPose = Preview.CameraPose;
            if (Vector3.Distance(ShownPose.Target, CameraDrag.Target) > 0.01f * Vector3.Distance(ShownPose.Target, ShownPose.Position))
            {
                PlaybackStatus.Text += ". Its Follow cue decides where it aims.";
            }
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
        /// Starts an attachment with what holds the object there already, where it already is: nothing changes on screen until another holder is chosen.
        /// </summary>
        private void FillAttachment(SceneAttachment NewAttachment)
        {
            string ObjectName = NewAttachment.ObjectName;
            // It must not count yet for the preview to show where the object is without it.
            NewAttachment.ObjectName = string.Empty;
            ShowEntryFrame(NewAttachment);
            SceneAttachmentEdit.TakeHolder(Preview, NewAttachment, ObjectName);
            NewAttachment.ObjectName = ObjectName;
        }

        private void FillFace(SceneFace NewFace)
        {
            string ModelName = NewFace.ModelName;
            // It must not count yet for the preview to show the face its model has without it.
            NewFace.ModelName = string.Empty;
            ShowEntryFrame(NewFace);
            SceneFaceEdit.TakeFace(Preview, NewFace, ModelName);
            NewFace.ModelName = ModelName;
        }

        /// <summary>
        /// Starts a light for whom it usually is: with the light they have there already, or in view for one placed at a point.
        /// </summary>
        private void FillLight(SceneLight NewLight)
        {
            // It must not count yet for the preview to show the light there is without it.
            NewLight.LightingGroup = string.Empty;
            ShowEntryFrame(NewLight);
            string LightingGroup = SceneLightEdit.GetUsualGroup(Place.Scene);
            SceneLightEdit.TakeLight(Preview, NewLight, LightingGroup);
            NewLight.LightingGroup = LightingGroup;
        }

        private void FillPointLight(ScenePointLight NewLight)
        {
            NewLight.LightingGroup = string.Empty;
            ShowEntryFrame(NewLight);
            string LightingGroup = SceneLightEdit.GetUsualGroup(Place.Scene);
            SceneLightEdit.PlacePointLight(Preview, NewLight, LightingGroup);
            NewLight.LightingGroup = LightingGroup;
        }

        /// <summary>
        /// Starts a film look with the one the picture has there already, or with the one of a film for the first.
        /// </summary>
        private void FillFilmLook(SceneFilmLook NewLook)
        {
            // The preview doesn't have the new cue yet: it shows the look there is without it.
            ShowEditedFrame(SelectedTimeline.SelectedTrack.GetFrame(NewLook));
            ScrubPreview();
            SceneFilmLook ShownLook = Preview.GetShownLook();
            if (ShownLook == null)
            {
                ShownLook = SceneReadyFilm.GetAll()[0].Look;
            }

            NewLook.TakeLook(ShownLook);
        }

        private void GiveToHolder(object sender, EventArgs e)
        {
            SceneAttachment Attachment = (SceneAttachment)Inspector.SelectedObject;
            ShowEntryFrame(Attachment);
            SceneAttachmentEdit.ChangeHolder(Preview, Attachment, NameMenu.HolderName, NameMenu.HolderNodeIndex);
            MarkNameChosen(sender, e);
        }

        private void ShowEntryFrame(SceneEvent Entry)
        {
            ShowEditedFrame(SelectedTimeline.SelectedTrack.GetFrame(Entry));
            ReloadPreview();
            ScrubPreview();
        }

        private void WarnOfLaterKeys(SceneAttachment Attachment)
        {
            string Warning = SceneAttachmentEdit.GetWarning(Place.GetEditedScene(), Attachment);
            if (Warning.Length > 0)
            {
                PlaybackStatus.Text = Warning;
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
            DraggedLight = null;
            if (SceneMoved)
            {
                // The preview already shows the scene as it was left.
                Inspector.Refresh();
                HasUnsavedEdits = true;
                RecordEdit();
            }
        }

        private void SelectStageModel(object sender, EventArgs e)
        {
            SceneEvent StageModel = StageTab.GetSelectedModel();
            string Caption = "Add a model to the stage";
            if (StageModel != null)
            {
                Caption = SceneStageKeys.GetStageModelName(Place.Scene, StageTab.SelectedIndex);
            }

            ShowSelection(StageModel, Caption);
        }

        /// <summary>
        /// Backs the camera of a new scene off to show everyone on the stage, unless it was moved by hand.
        /// </summary>
        private void PlaceStartCamera()
        {
            if (StartCamera.IsUntouched(Place.Scene))
            {
                PreviewNeedsReload = true;
                ReloadPreview();
                StartCamera.Place(Place.Scene, Preview.GetStagePose());
            }
        }

        private void MarkStageEdited(object sender, EventArgs e)
        {
            PlaceStartCamera();
            MainTimeline.ReplaceTracks(Place.GetSceneTracks());
            MarkEdited();
        }

        private void AddAnimation(object sender, EventArgs e)
        {
            SceneAnimation AnimationClip = new SceneAnimation();
            AnimationClip.Frame = Place.GetEditedFrame();
            AnimationClip.Name = SceneNames.GetAvailableObjectName(Place.Scene, "Animation", 1);
            Place.GetEditedScene().ListAnimation.Add(AnimationClip);
            SelectAddedObjectEntry(AnimationClip);
        }

        private void AddOverlay(object sender, EventArgs e)
        {
            SceneOverlay OverlayPlacement = new SceneOverlay();
            OverlayPlacement.Frame = Place.GetEditedFrame();
            OverlayPlacement.Name = SceneNames.GetAvailableObjectName(Place.Scene, "Overlay", 1);
            Place.GetEditedScene().ListOverlay.Add(OverlayPlacement);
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
            if (Place.OpenClip != null)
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

        private void ShowFog(object sender, EventArgs e)
        {
            ShowSelection(Place.Scene.Fog, "Scene fog");
        }

        private void OpenSelectedClipTab(object sender, EventArgs e)
        {
            object Clip = SelectedTimeline.SelectedEntry;
            if (Place.OpenPage != null || SelectedTimeline.Selection.Count > 1 || (!(Clip is SceneAnimation) && !(Clip is SceneModelClip)))
            {
                return;
            }

            if (DicTabByClip.ContainsKey(Clip))
            {
                TimelineTabs.SelectedTab = DicTabByClip[Clip];
                return;
            }

            Panel ClipTimelineScroll = SceneWorkbenchControls.CreateTimelineScroll();
            SceneWorkbenchTimeline ClipTimeline = new SceneWorkbenchTimeline(Place.GetClipTracks(Clip), Place.GetClipScene(Clip).FrameCount, Clip, ClipTimelineScroll, null);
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

        private void CloseRemovedPageTab(object sender, EventArgs e)
        {
            if (DicTabByClip.ContainsKey(DialoguePanel.SelectedPage))
            {
                CloseClipTab(DialoguePanel.SelectedPage);
            }
        }

        private void MarkPagesEdited(object sender, EventArgs e)
        {
            MarkEdited();
        }

        private void MarkTextTyped(object sender, EventArgs e)
        {
            MarkTyped();
        }

        private void ChangeProperty(object sender, PropertyValueChangedEventArgs e)
        {
            string PropertyName = e.ChangedItem.PropertyDescriptor.Name;
            SceneAnswer ChangedAnswer = Inspector.SelectedObject as SceneAnswer;
            if (sender == Inspector && ChangedAnswer != null && PropertyName == nameof(SceneAnswer.Name))
            {
                Place.ShownPath.RenameConditions(Convert.ToString(e.OldValue), ChangedAnswer.Name);
            }

            SceneAttachment ChangedAttachment = Inspector.SelectedObject as SceneAttachment;
            bool HolderChanged = PropertyName == nameof(SceneAttachment.HolderName) || PropertyName == nameof(SceneAttachment.HolderNodeIndex);
            if (sender == Inspector && ChangedAttachment != null && HolderChanged)
            {
                string HolderName = ChangedAttachment.HolderName;
                int HolderNodeIndex = ChangedAttachment.HolderNodeIndex;
                e.ChangedItem.PropertyDescriptor.SetValue(ChangedAttachment, e.OldValue);
                ShowEntryFrame(ChangedAttachment);
                SceneAttachmentEdit.ChangeHolder(Preview, ChangedAttachment, HolderName, HolderNodeIndex);
                Inspector.Refresh();
            }

            bool StageModelSelected = Inspector.SelectedObject is SceneModel || Inspector.SelectedObject is SceneWorldModel;
            if (SelectedTimeline == null && StageModelSelected && PropertyName == nameof(SceneModel.Name))
            {
                MainTimeline.ReplaceTracks(Place.GetSceneTracks());
                StageTab.RefreshList();
            }

            if (SelectedTimeline == null && StageModelSelected)
            {
                PlaceStartCamera();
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
                    if (ObjectRenamed && (SelectedTimeline == MainTimeline || Place.OpenBox != null))
                    {
                        SelectedTimeline.ExpandGroup(SelectedTimeline.SelectedTrack);
                    }
                }
            }

            if (PropertyName == nameof(SceneDialogue.WaitForConfirm))
            {
                SceneBoxEdit.JoinLostStops(Place.Scene);
            }

            MarkEdited();
            LightPanel.ShowLight();
            FilmPanel.ShowLook();
            ShowLightHour();
            if (sender == Inspector && ChangedAnswer != null)
            {
                SelectAnswer();
            }
            else if (TimelineTabs.SelectedTab == BoxTab)
            {
                ShowTimelineSelection(sender, e);
            }

            if (ChangedAttachment != null && HolderChanged)
            {
                ShowMarkedObject();
                WarnOfLaterKeys(ChangedAttachment);
            }
        }

        private void BrowseInspectorAsset(object sender, EventArgs e)
        {
            BrowseAsset(Inspector);
        }

        private void OpenDisplayMenu(object sender, EventArgs e)
        {
            DisplayMenu.Show(Place.Scene, (SceneDialogue)Inspector.SelectedObject, DisplayButton);
        }

        private void ShowChosenDisplay(object sender, EventArgs e)
        {
            Inspector.Refresh();
            MarkEdited();
        }

        private void BrowsePageAsset(object sender, EventArgs e)
        {
            BrowseAsset(DialoguePanel.PageProperties);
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
            string Filter = SceneAssetPicker.GetFilter(Field.Name);
            if (Filter.Length == 0)
            {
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
            bool ChangesOtherTracks = Place.OpenBox != null;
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
                bool Kept = Place.GetClipScene(Clip) != null;
                if (Clip is SceneDialoguePage)
                {
                    Kept = Place.ShownPath.Holds(DicDialogueByOpenPage[(SceneDialoguePage)Clip]);
                }
                else if (Clip is SceneBox)
                {
                    Kept = Place.ShownPath.Holds((SceneBox)Clip);
                }

                if (!Kept)
                {
                    CloseClipTab(Clip);
                }
            }
        }

        private void FillAddedEntry(object sender, EventArgs e)
        {
            object AddedEntry = ((SceneWorkbenchTimeline)sender).SelectedEntry;
            SceneDialogue AddedDialogue = AddedEntry as SceneDialogue;
            SceneButtonPrompt AddedPrompt = AddedEntry as SceneButtonPrompt;
            if (AddedDialogue != null)
            {
                SceneBoxEdit.TakeBoxAnimation(Place.Scene, AddedDialogue);
            }
            else if (AddedPrompt != null)
            {
                SceneBoxEdit.FillButtonPrompt(AddedPrompt);
            }
            else if (AddedEntry is SceneAttachment)
            {
                FillAttachment((SceneAttachment)AddedEntry);
            }
            else if (AddedEntry is SceneFace)
            {
                FillFace((SceneFace)AddedEntry);
            }
            else if (AddedEntry is SceneLight)
            {
                FillLight((SceneLight)AddedEntry);
            }
            else if (AddedEntry is ScenePointLight)
            {
                FillPointLight((ScenePointLight)AddedEntry);
            }
            else if (AddedEntry is SceneFilmLook)
            {
                FillFilmLook((SceneFilmLook)AddedEntry);
            }
        }

        private void TimelineEdited(object sender, EventArgs e)
        {
            SceneBoxEdit.JoinLostStops(Place.Scene);
            if (sender == SelectedTimeline && SelectedTimeline.SelectedEntry is SceneCameraCut)
            {
                RefreshTimelineTracks();
            }

            SceneMouthTexture EditedMouthTexture = SelectedTimeline.SelectedEntry as SceneMouthTexture;
            if (EditedMouthTexture != null && EditedMouthTexture.Material.Length == 0)
            {
                SceneMouthEdit.FillTexture(Place.ShownPath.JoinedScene, EditedMouthTexture);
            }

            Inspector.Refresh();
            LightPanel.ShowLight();
            FilmPanel.ShowLook();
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

            if (Place.OpenClip == null || Place.OpenPage != null)
            {
                return null;
            }

            return Place.ShownPath.GetBox(Place.GetClipScene(Place.OpenClip));
        }

        private int GetShownLength()
        {
            SceneBox MeasuredBox = GetMeasuredBox();
            if (Place.OpenPage != null)
            {
                return Place.OpenPage.Motion.FrameCount;
            }

            if (MeasuredBox != null)
            {
                return MeasuredBox.Timeline.FrameCount;
            }

            return Place.Scene.GetLength();
        }

        private void ShowLength()
        {
            SceneBox MeasuredBox = GetMeasuredBox();
            // A dialogue or a signal lasts until the player or the game lets the scene go on.
            SceneLength.Enabled = MeasuredBox == null || SceneBoxEdit.GetStop(MeasuredBox) == null;
            LengthCaption.Text = "Scene frames";
            if (Place.OpenPage != null)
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

            if (Place.OpenPage != null)
            {
                Place.OpenPage.Motion.FrameCount += AddedFrames;
                Place.PageFrame = Math.Min(Place.PageFrame, Place.OpenPage.Motion.FrameCount - 1);
            }
            else
            {
                SceneBox ChangedBox = GetMeasuredBox();
                if (ChangedBox == null)
                {
                    ChangedBox = Place.Scene.ListBox[Place.Scene.ListBox.Count - 1];
                }

                SetBoxLength(ChangedBox, ChangedBox.Timeline.FrameCount + AddedFrames);
            }

            MarkTyped();
            ShowFrame();
        }

        private void ChooseNextScene(object sender, EventArgs e)
        {
            List<string> ListScenePath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathScenes, "Next scene", false);
            if (ListScenePath != null)
            {
                SetNextScene(SceneAssetPicker.GetContentRelativePath(ListScenePath[0]));
            }
        }

        private string PickContentAsset(string Filter)
        {
            string AssetPath = SceneAssetPicker.PickAsset(this, Filter, out string Refusal);
            if (Refusal.Length > 0)
            {
                PlaybackStatus.Text = Refusal;
            }

            return AssetPath;
        }

        private void ChoosePreviewPlayerModel(object sender, EventArgs e)
        {
            string ModelPath = PickContentAsset("glTF model (*.glb)|*.glb");
            if (ModelPath.Length > 0)
            {
                StageTab.ShowPlayerModel(ModelPath);
            }
        }

        private void ChoosePreviewPlayerPortrait(object sender, EventArgs e)
        {
            List<string> ListPortraitPath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimations, "Preview player portrait", false);
            if (ListPortraitPath != null)
            {
                StageTab.ShowPlayerPortrait(SceneAssetPicker.GetContentRelativePath(ListPortraitPath[0]));
            }
        }

        private void MarkPreviewPlayerChanged(object sender, EventArgs e)
        {
            MarkPreviewChanged();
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
            if (Playing && Place.OpenClip != null)
            {
                ShowOpenClip();
            }

            Playing = false;
        }

        private void LoadPreview(int Frame)
        {
            PlayedPath = null;
            Preview.ShowAnswers(Place.ShownPath.GetShownAnswers(), Place.ShownPath.GetStoryAnswers(), Place.ShownPath.GetTrueFacts(), Place.ShownPath.OpenAnswer, Place.ShownPath.Route);
            Preview.LoadScene(SceneAssetPicker.GetContentRelativePath(FilePath), Place.Scene, Frame, StageTab.PlayerName, StageTab.PlayerModelPath, StageTab.PlayerPortraitPath);
        }

        private void ClearNextScene(object sender, EventArgs e)
        {
            SetNextScene(string.Empty);
        }

        private void SetNextScene(string ScenePath)
        {
            Place.Scene.NextScene.ScenePath = ScenePath;
            NextSceneBox.Text = ScenePath;
            MarkEdited();
        }

        private void OpenNextScene(object sender, EventArgs e)
        {
            if (Place.Scene.NextScene.ScenePath.Length == 0)
            {
                PlaybackStatus.Text = "This scene has no next scene.";
                return;
            }

            OpenScene(Place.Scene.NextScene.ScenePath);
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
            SceneDialogue EditedDialogue = DialoguePanel.SelectedDialogue;
            TypingRecorded = true;
            SceneBoxEdit.SeparateStops(Place.Scene);
            History.Record(Place.Scene);
            ShowHistoryButtons();
            RefreshShownPath();
            ShowBoxes();
            bool BoxTabOpen = Place.OpenBox != null;
            CloseLostTabs();
            if (BoxTabOpen && Place.OpenBox == null && EditedDialogue != null && Place.ShownPath.Holds(EditedDialogue))
            {
                // The dialogue that was being written in a box got one for itself.
                BoxTab.Select(Place.ShownPath.GetBox(Place.ShownPath.GetTimeline(EditedDialogue)), null);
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
            int ShownPageFrame = Place.PageFrame;
            List<int> ListOpenPlace = new List<int>();
            if (Place.OpenPage != null)
            {
                SceneDialogue Dialogue = DicDialogueByOpenPage[Place.OpenPage];
                CinematicScene DialogueHolder = Place.ShownPath.GetHolder(Place.ShownPath.GetTimeline(Dialogue));
                ListOpenPlace = Place.ShownPath.GetPlace(Place.ShownPath.GetAnswer(DialogueHolder));
                DialogueIndex = SceneShownPath.GetDialogues(DialogueHolder).IndexOf(Dialogue);
                PageIndex = Dialogue.ListPage.IndexOf(Place.OpenPage);
            }

            Dictionary<SceneBox, SceneBox> DicRestoredBoxByOpenBox = new Dictionary<SceneBox, SceneBox>();
            foreach (object Clip in DicTabByClip.Keys)
            {
                SceneBox TabBox = Clip as SceneBox;
                if (TabBox != null)
                {
                    int FirstFrame = 0;
                    DicRestoredBoxByOpenBox.Add(TabBox, Place.ShownPath.GetSameBox(TabBox, RestoredScene, ref FirstFrame));
                }
            }

            SceneBox SelectedBox = null;
            if (BoxTab.SelectedBox != null)
            {
                int FirstFrame = 0;
                SelectedBox = Place.ShownPath.GetSameBox(BoxTab.SelectedBox, RestoredScene, ref FirstFrame);
            }

            List<int> ListSelectedPlace = Place.ShownPath.GetPlace(BoxTab.SelectedAnswer);
            SceneRoutePart FramePart = Place.ShownPath.GetEditedPart(Place.ShownPath.Route, Place.CurrentFrame);
            int BoxFrame = FramePart.GetTimelineFrame(Place.CurrentFrame);
            SceneBox FrameBox = Place.ShownPath.GetSameBox(Place.ShownPath.GetBox(FramePart.Timeline), RestoredScene, ref BoxFrame);
            SceneWorkbenchTrack SelectedTrack = null;
            List<SceneTrackPlaces> ListTrackPlaces = new List<SceneTrackPlaces>();
            if (SelectedTimeline != null)
            {
                SelectedTrack = SelectedTimeline.SelectedTrack;
                ListTrackPlaces = SelectedTimeline.Selection.GetPlaces();
            }

            int DialoguePageIndex = DialoguePanel.PageIndex;
            Place.ShownPath.ReadAgain(RestoredScene);
            Place.CurrentFrame = Math.Max(0, Place.ShownPath.Route.GetRouteFrame(FrameBox.Timeline, BoxFrame));
            KeepBoxTabs(DicRestoredBoxByOpenBox);
            BoxTab.Select(SelectedBox, Place.ShownPath.GetAnswer(SceneShownPath.GetTimelineAt(RestoredScene, ListSelectedPlace)));
            ReplaceScene(RestoredScene);
            List<SceneDialogue> ListRestoredDialogue = SceneShownPath.GetDialogues(SceneShownPath.GetTimelineAt(Place.Scene, ListOpenPlace));
            if (DialogueIndex >= 0 && DialogueIndex < ListRestoredDialogue.Count && PageIndex < ListRestoredDialogue[DialogueIndex].ListPage.Count)
            {
                OpenPageTab(ListRestoredDialogue[DialogueIndex], ListRestoredDialogue[DialogueIndex].ListPage[PageIndex]);
                Place.PageFrame = Math.Min(ShownPageFrame, Place.OpenPage.Motion.FrameCount - 1);
            }

            if (SelectedTimeline != null)
            {
                SelectRestoredEntries(SelectedTrack, ListTrackPlaces);
                if (TimelineTabs.SelectedTab == BoxTab && SelectedTimeline.SelectedEntry == null)
                {
                    ShowSelectedBox(null);
                }

                if (DialoguePanel.SelectedDialogue != null)
                {
                    DialoguePanel.LoadPages(DialoguePageIndex);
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
                if (Place.OpenBox == RestoredBox.Key)
                {
                    Place.Open(RestoredBox.Value);
                }
            }
        }

        private void SelectRestoredEntries(SceneWorkbenchTrack MainTrack, List<SceneTrackPlaces> ListTrackPlaces)
        {
            List<SceneWorkbenchTrack> ListEditedTrack = Place.GetEditedTracks();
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
            SceneClipboard.CopySelection(Place, Selection, DicSceneEventByType);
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

            SceneClipboard.CopyBox(CopiedBox);
            PlaybackStatus.Text = "Copied " + BoxTab.GetTitle(CopiedBox) + ". It can be pasted in another scene too.";
        }

        /// <summary>
        /// Pastes the copied entries from the shown frame on. Those copied from one object or camera go to the one whose track is selected.
        /// </summary>
        private void PasteEntry(object sender, EventArgs e)
        {
            if (SceneClipboard.IsEmpty() || SelectedTimeline == null)
            {
                PlaybackStatus.Text = "Copy a timeline entry, then open the timeline to paste it in.";
                return;
            }

            if (SceneClipboard.HoldsBox())
            {
                TimelineTabs.SelectedTab = BoxTab;
                BoxTab.PasteBox(SceneClipboard.ReadBox(DicSceneEventByType));
                return;
            }

            List<SceneEvent> ListPastedEntry = SceneClipboard.ReadEntries(DicSceneEventByType);
            string Refusal = SceneClipboard.GetRefusal(Place, ListPastedEntry);
            if (Refusal.Length > 0)
            {
                PlaybackStatus.Text = Refusal;
                return;
            }

            SceneWorkbenchTrack TargetTrack = SelectedTimeline.SelectedTrack;
            if (Place.OpenPage == null)
            {
                ShowSceneTimeline();
            }

            SceneClipboard.Paste(Place, ListPastedEntry, TargetTrack);
            SelectAddedEntries(new HashSet<object>(ListPastedEntry));
        }

        private void ShowNameMenu(object sender, EventArgs e)
        {
            NameMenu.Show(Place.Scene, ChooseNameButton);
        }

        private void ReloadPreviewForNames(object sender, EventArgs e)
        {
            ReloadPreview();
        }

        private void MarkNameChosen(object sender, EventArgs e)
        {
            Inspector.Refresh();
            LightPanel.ShowLight();
            FilmPanel.ShowLook();
            MarkEdited();
            SceneAttachment NamedAttachment = Inspector.SelectedObject as SceneAttachment;
            if (NamedAttachment != null)
            {
                WarnOfLaterKeys(NamedAttachment);
            }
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
            if (KeyData == Keys.Escape && LookingFace != null)
            {
                PlaybackStatus.Text = LookingFace.ModelName + " looks where it did.";
                EndLook();
                return true;
            }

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
            if (Place.OpenClip != null)
            {
                ShowEditedFrame(Math.Clamp(SelectedTimeline.Frame + Step, 0, Place.GetClipScene(Place.OpenClip).FrameCount - 1));
            }
            else
            {
                Place.CurrentFrame = Math.Clamp(Place.CurrentFrame + Step, 0, Place.ShownPath.Route.FrameCount - 1);
            }

            Playing = false;
            ReloadPreview();
            ScrubPreview();
            ShowFrame();
        }

        private void ShowFrame()
        {
            ShowMarkedObject();
            PlaybackStatus.Text = "Frame " + Place.ShownPath.DescribeFrame(Place.CurrentFrame);
            if (Place.OpenPage != null)
            {
                PlaybackStatus.Text += "   Page frame " + Place.PageFrame;
            }
            else if (Place.OpenClip != null)
            {
                PlaybackStatus.Text += "   Box frame " + Place.GetEditedFrame();
                if (SelectedTimeline.ShowsUnder)
                {
                    PlaybackStatus.Text += "   In gray: what the scene plays meanwhile";
                }
            }

            if (Preview.ChoosingAnswer)
            {
                PlaybackStatus.Text += "   Click an answer in the preview";
            }
            else if (Preview.WaitingForConfirm || Preview.PendingSignal.Length > 0)
            {
                PlaybackStatus.Text += "   Waiting for Continue";
            }
            else if (Playing && Preview.AskedPrompt != null)
            {
                int DonePercent = Convert.ToInt32(Preview.PromptShare * 100);
                PlaybackStatus.Text += "   Click the preview to do it: " + SceneBoxLayout.GetPromptName(Preview.AskedPrompt) + " (" + DonePercent + "% done)";
            }
            else if (!Playing && NextStep.Length > 0)
            {
                PlaybackStatus.Text += "   " + NextStep;
            }

            MainTimeline.ShowFrame(Place.CurrentFrame, Place.ShownPath.Route.FrameCount);
            if (Place.OpenClip != null)
            {
                SelectedTimeline.ShowFrame(Place.GetEditedFrame(), Place.GetClipScene(Place.OpenClip).FrameCount);
            }

            SceneRoutePart FramePart = Place.ShownPath.GetEditedPart(Place.ShownPath.Route, Place.CurrentFrame);
            BoxTab.ShowFrame(Place.ShownPath.GetBox(FramePart.Timeline), FramePart.GetTimelineFrame(Place.CurrentFrame));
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
            if (TimelineTabs.SelectedTab != BoxTab || BoxTab.SelectedAnswer == null || !Place.ShownPath.Holds(BoxTab.SelectedAnswer))
            {
                return false;
            }

            SceneDialogue Question = Place.ShownPath.GetQuestion(BoxTab.SelectedAnswer).Dialogue;
            return Question != null && Question.ListPage.Count > 0 && Place.ShownPath.Route.GetRouteFrame(Place.ShownPath.GetTimeline(Question), Question.Frame) == Place.CurrentFrame;
        }

        /// <summary>
        /// Shows the frame of the open timeline: that of the scene, or that of the open dialogue page.
        /// </summary>
        private void ScrubPreview()
        {
            if (Place.OpenPage != null)
            {
                SceneDialogue Dialogue = DicDialogueByOpenPage[Place.OpenPage];
                Preview.ScrubToPage(Dialogue, Dialogue.ListPage.IndexOf(Place.OpenPage), Place.PageFrame);
            }
            else if (ShowsAnswers())
            {
                SceneDialogue Question = Place.ShownPath.GetQuestion(BoxTab.SelectedAnswer).Dialogue;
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
                Preview.ScrubTo(Place.CurrentFrame);
            }
        }

        private void ReloadPreview()
        {
            if (PreviewNeedsReload)
            {
                LoadPreview(Place.CurrentFrame);
                if (Place.OpenPage != null || ShowsAnswers())
                {
                    ScrubPreview();
                }

                PreviewNeedsReload = false;
            }
        }

        private void Play(object sender, EventArgs e)
        {
            ReloadPreview();
            if (Place.OpenPage != null)
            {
                SceneDialogue Dialogue = DicDialogueByOpenPage[Place.OpenPage];
                Preview.PlayFromPage(Dialogue, Dialogue.ListPage.IndexOf(Place.OpenPage), Place.PageFrame);
            }
            else
            {
                Preview.PlayFrom(Place.CurrentFrame);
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
            if (EditClock.ElapsedMilliseconds >= PreviewReloadDelay && !LightPanel.Holding && !FilmPanel.Holding)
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
                if (Preview.PlayingScene != Place.Scene && (PlayedPath == null || Preview.PlayingScene != PlayedPath.Scene))
                {
                    FollowPlayingScene();
                }

                SceneAnswer ChosenAnswer = GetChosenAnswer();
                // The last one may have been given in a scene played before this one.
                if (ChosenAnswer != null && Place.ShownPath.Holds(ChosenAnswer) && !Place.ShownPath.IsOnRoute(ChosenAnswer))
                {
                    FollowAnswer(ChosenAnswer);
                }

                Place.CurrentFrame = Math.Clamp(Preview.Frame, 0, Place.ShownPath.Route.FrameCount - 1);
                if (Place.OpenPage != null && Preview.MovingPage == Place.OpenPage)
                {
                    Place.PageFrame = Preview.PageFrame;
                }

                int LastFrame = Place.CurrentFrame;
                if (Preview.Finished)
                {
                    StopPlaying();
                }

                // The game goes on playing until it is asked for a frame.
                if (Place.CurrentFrame != LastFrame || (!Playing && Preview.PlaysInGame))
                {
                    ScrubPreview();
                }

                ShowFrame();
            }
            else if (Preview.WaitingForVideoFrame)
            {
                Preview.Invalidate();
            }

            ShowLightView();
        }

        private void FollowGame()
        {
            if (WorkbenchInGame == this)
            {
                Preview.FollowGame();
                GameStatus.Text = Preview.GetGameStatus();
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
            CinematicScene WrittenScene = SceneBoxEdit.CreateBoxedScene(new CinematicScene(FilePath));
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

            return Place.ShownPath.GetAnswer(SceneShownPath.GetTimelineAt(Place.Scene, PlayedPath.GetPlace(ChosenAnswer)));
        }

        /// <summary>
        /// Shows the scene through an answer given in the preview.
        /// </summary>
        private void FollowAnswer(SceneAnswer Answer)
        {
            CinematicScene PreviousRoute = Place.ShownPath.Route;
            Place.ShownPath.ShowAnswer(Answer);
            Place.KeepPlayhead(PreviousRoute);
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
                    Place.CurrentFrame = Place.ShownPath.Route.FrameCount - 1;
                    LoadPreview(Place.CurrentFrame);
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
            ShowScene(SceneBoxEdit.CreateBoxedScene(Preview.PlayingScene));
        }

        private void Save(object sender, EventArgs e)
        {
            FinishPlacement();
            Validate();
            if (!Place.Scene.CuesFitLength())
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
            if (Place.Scene.Fog.Enabled && !Place.Scene.Fog.HasValidDistances())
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
