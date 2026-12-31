using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The main timeline: the boxes of the scene and of its answers with what can be done to them, and beside them the settings of the selected answer with what it shows.
    /// </summary>
    public sealed class SceneBoxTab : TabPage
    {
        private const int PanelWidth = 400;
        private const int CaptionWidth = 74;
        private const int LongestReturn = 600;
        private readonly SceneShownPath ShownPath;
        private readonly SceneBoxView BoxView;
        private readonly SceneAnswerNames OtherSceneNames;
        // What the conditions ask for outside of the scene, each with a box: whether the player is supposed to have given that answer, or the game to say yes to that name.
        private readonly FlowLayoutPanel StoryBar;
        private readonly List<CheckBox> ListStoryBox;
        private readonly ContextMenuStrip BoxMenu;
        private readonly ToolStripMenuItem OpenMenuItem;
        private readonly ToolStripMenuItem OpenTracksMenuItem;
        private readonly ToolStripMenuItem CutMenuItem;
        private readonly ToolStripMenuItem JoinMenuItem;
        private readonly ToolStripMenuItem AddLineMenuItem;
        private readonly ToolStripMenuItem AddPromptMenuItem;
        private readonly ToolStripMenuItem FixStartMenuItem;
        private readonly ToolStripMenuItem AddAnswerMenuItem;
        private readonly ToolStripMenuItem DeleteMenuItem;
        private readonly Button OpenButton;
        private readonly Button CutButton;
        private readonly Button JoinButton;
        private readonly Button AddLineButton;
        private readonly Button AddPromptButton;
        private readonly Button FixStartButton;
        private readonly Button AddAnswerButton;
        private readonly Button CopyButton;
        private readonly Button DeleteButton;
        private readonly Panel AnswerScroll;
        private readonly TableLayoutPanel AnswerPanel;
        private readonly FlowLayoutPanel AnswerCommands;
        private readonly Label TextCaption;
        private readonly Label ConditionCaption;
        private readonly Label FactCaption;
        private readonly TextBox AnswerText;
        private readonly ComboBox AnswerMoment;
        private readonly NumericUpDown AnswerReturn;
        private readonly FlowLayoutPanel ReturnSetting;
        private readonly Label ReturnCaption;
        private readonly ComboBox AnswerDestination;
        private readonly Button ChooseSceneButton;
        private readonly ComboBox AnswerCondition;
        private readonly ComboBox ConditionAnswer;
        // The name the game is asked for, typed or picked among those of the scene.
        private readonly ComboBox ConditionFact;
        private bool IsFactTyped;
        private readonly CheckBox AutomaticAnswer;
        // The earlier answers a condition can ask for, as the box lists them. The way to those of other scenes comes last.
        private readonly List<SceneAnswer> ListConditionAnswer;
        // The conditions on the answers of other scenes, listed after them, then those on what the game says: another one can ask for the same.
        private readonly List<SceneAnswer> ListStoryCondition;
        // The names the scene asks the game for.
        private readonly List<string> ListAskedFact;
        private readonly Label LengthText;
        private readonly Label ContentText;
        private readonly Label NextText;
        private readonly Label EndText;
        private readonly Label WarningText;
        // What the last change of places did to the starts of the boxes.
        private readonly Label StartWarning;
        private readonly Button MoveUpButton;
        private readonly Button MoveDownButton;
        // The answer the text and the number boxes write to; null while they are being filled.
        private SceneAnswer TypedAnswer;

        public event EventHandler SelectionChanged;
        public event EventHandler FrameChanged;
        public event EventHandler BoxOpened;
        public event EventHandler TracksOpened;
        public event EventHandler BoxStretched;
        public event EventHandler BoxesEdited;
        public event EventHandler CopyRequested;
        public event EventHandler PasteRequested;
        public event EventHandler SceneOpened;
        public event EventHandler CuePressed;
        public event EventHandler CueOpened;
        public event EventHandler DeleteRequested;
        public event EventHandler LineRequested;
        public event EventHandler PromptRequested;
        public event EventHandler StartFixRequested;
        public event EventHandler AnswerRequested;
        public event EventHandler SceneRequested;
        public event EventHandler StoryAnswerRequested;
        public event EventHandler StoryChanged;
        public event EventHandler AnswersEdited;
        public event EventHandler AnswerTyped;

        // The selected box; null when an answer is selected, or nothing.
        public SceneBox SelectedBox
        {
            get
            {
                return BoxView.SelectedBox;
            }
        }

        public SceneAnswer SelectedAnswer
        {
            get
            {
                return BoxView.SelectedAnswer;
            }
        }

        // Whether that answer is the success or the failure of a button, which always has both.
        public bool IsButtonAnswerSelected
        {
            get
            {
                return SelectedAnswer != null && ShownPath.Holds(SelectedAnswer) && ShownPath.GetQuestion(SelectedAnswer).Prompt != null;
            }
        }

        // The sound, the line or the button whose bar was pressed.
        public SceneLastingCue PressedCue
        {
            get
            {
                return BoxView.PressedCue;
            }
        }

        // The frame of the selected box that is shown.
        public int Frame
        {
            get
            {
                return BoxView.Frame;
            }
        }

        // The length the mouse gave to the selected box.
        public int StretchedLength
        {
            get
            {
                return BoxView.StretchedLength;
            }
        }

        public string OpenedScenePath
        {
            get
            {
                return BoxView.OpenedScenePath;
            }
        }

        public bool BoxesFocused
        {
            get
            {
                return BoxView.Focused;
            }
        }

        public SceneBoxTab(SceneShownPath ShownPath)
            : base("Main Timeline")
        {
            this.ShownPath = ShownPath;
            ListConditionAnswer = new List<SceneAnswer>();
            ListStoryCondition = new List<SceneAnswer>();
            ListAskedFact = new List<string>();
            OtherSceneNames = new SceneAnswerNames();
            ListStoryBox = new List<CheckBox>();
            Panel BoxScroll = SceneWorkbenchControls.CreateTimelineScroll();
            BoxScroll.BackColor = Color.FromArgb(25, 33, 39);
            BoxView = new SceneBoxView(ShownPath, BoxScroll);
            BoxView.SelectionChanged += ChangeSelection;
            BoxView.FrameChanged += ChangeFrame;
            BoxView.SelectionOpened += OpenSelection;
            BoxView.SceneOpened += OpenScene;
            BoxView.CuePressed += PressCue;
            BoxView.CueOpened += OpenCue;
            BoxView.BoxStretched += StretchBox;
            BoxView.BoxMoved += MoveBox;
            BoxView.MenuRequested += ShowMenu;
            BoxScroll.Controls.Add(BoxView);
            Controls.Add(BoxScroll);

            BoxMenu = new ContextMenuStrip();
            OpenMenuItem = AddMenuItem("Open", OpenSelection);
            OpenTracksMenuItem = AddMenuItem("Open its tracks", OpenTracks);
            CutMenuItem = AddMenuItem(string.Empty, CutBox);
            JoinMenuItem = AddMenuItem("Join with next", JoinNextBox);
            FixStartMenuItem = AddMenuItem("Fix starting places", RequestStartFix);
            AddMenuItem("Copy", RequestCopy);
            AddMenuItem("Paste after", RequestPaste);
            AddMenuItem("Add box after", AddBox);
            AddMenuItem("Add dialogue after", AddDialogue);
            AddLineMenuItem = AddMenuItem(string.Empty, RequestLine);
            AddPromptMenuItem = AddMenuItem(string.Empty, RequestPrompt);
            AddAnswerMenuItem = AddMenuItem("Add answer", RequestAnswer);
            DeleteMenuItem = AddMenuItem("Delete", RequestDelete);

            StartWarning = new Label();
            StartWarning.Dock = DockStyle.Bottom;
            StartWarning.AutoSize = true;
            StartWarning.UseMnemonic = false;
            StartWarning.Visible = false;
            StartWarning.BackColor = Color.Gold;
            StartWarning.ForeColor = Color.Black;
            StartWarning.Padding = new Padding(4);
            Controls.Add(StartWarning);

            StoryBar = SceneWorkbenchControls.CreateCommandBar();
            StoryBar.Visible = false;
            Controls.Add(StoryBar);

            FlowLayoutPanel BoxCommands = SceneWorkbenchControls.CreateCommandBar();
            OpenButton = SceneWorkbenchControls.AddButton(BoxCommands, "Open", OpenSelection);
            CutButton = SceneWorkbenchControls.AddButton(BoxCommands, "Cut here", CutBox);
            JoinButton = SceneWorkbenchControls.AddButton(BoxCommands, "Join with next", JoinNextBox);
            SceneWorkbenchControls.AddButton(BoxCommands, "Add box", AddBox);
            SceneWorkbenchControls.AddButton(BoxCommands, "Add dialogue", AddDialogue);
            AddLineButton = SceneWorkbenchControls.AddButton(BoxCommands, "Add line here", RequestLine);
            AddPromptButton = SceneWorkbenchControls.AddButton(BoxCommands, "Add QTE here", RequestPrompt);
            AddAnswerButton = SceneWorkbenchControls.AddButton(BoxCommands, "Add answer", RequestAnswer);
            FixStartButton = SceneWorkbenchControls.AddButton(BoxCommands, "Fix starting places", RequestStartFix);
            CopyButton = SceneWorkbenchControls.AddButton(BoxCommands, "Copy", RequestCopy);
            SceneWorkbenchControls.AddButton(BoxCommands, "Paste", RequestPaste);
            DeleteButton = SceneWorkbenchControls.AddButton(BoxCommands, "Delete", RequestDelete);
            Controls.Add(BoxCommands);

            AnswerScroll = new Panel();
            AnswerScroll.Dock = DockStyle.Right;
            AnswerScroll.Width = PanelWidth;
            AnswerScroll.AutoScroll = true;
            // As high as its rows, so none of them stretches to fill the tab.
            AnswerPanel = new TableLayoutPanel();
            AnswerPanel.Dock = DockStyle.Top;
            AnswerPanel.AutoSize = true;
            AnswerPanel.Padding = new Padding(4, 2, 4, 0);
            AnswerPanel.ColumnCount = 2;
            AnswerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, CaptionWidth));
            AnswerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            AnswerCommands = SceneWorkbenchControls.CreateCommandBar();
            MoveUpButton = SceneWorkbenchControls.AddButton(AnswerCommands, "Move up", MoveAnswerUp);
            MoveDownButton = SceneWorkbenchControls.AddButton(AnswerCommands, "Move down", MoveAnswerDown);
            AnswerText = new TextBox();
            AnswerText.TextChanged += TypeText;
            TextCaption = AddRow("Text shown", AnswerText);
            AnswerMoment = CreateList(new string[] { "Before the scene goes on", "While the scene goes on" }, ChangeMoment);
            AddRow("Plays", AnswerMoment);
            AnswerReturn = new NumericUpDown();
            AnswerReturn.Width = 60;
            AnswerReturn.Maximum = LongestReturn;
            AnswerReturn.ValueChanged += ChangeReturn;
            ReturnSetting = new FlowLayoutPanel();
            ReturnSetting.AutoSize = true;
            ReturnSetting.WrapContents = false;
            ReturnSetting.Controls.Add(SceneWorkbenchControls.CreateBarLabel("over", 0));
            ReturnSetting.Controls.Add(AnswerReturn);
            ReturnSetting.Controls.Add(SceneWorkbenchControls.CreateBarLabel("frames (0: at once)", 0));
            ReturnCaption = AddRow("Goes back", ReturnSetting);
            AnswerDestination = CreateList(new string[] { "The rest of the scene", "Another scene", "The end" }, ChangeDestination);
            AddRow("Leads to", AnswerDestination);
            ChooseSceneButton = new Button();
            ChooseSceneButton.Text = "Choose scene";
            ChooseSceneButton.Click += RequestScene;
            AddRow(string.Empty, ChooseSceneButton);
            AnswerCondition = CreateList(new string[] { "Always", "Only after an earlier answer", "Only without an earlier answer", "Only if the game says yes", "Only if the game says no" }, ChangeCondition);
            ConditionCaption = AddRow("Offered", AnswerCondition);
            ConditionAnswer = CreateList(Array.Empty<string>(), ChangeConditionAnswer);
            AddRow(string.Empty, ConditionAnswer);
            ConditionFact = CreateList(Array.Empty<string>(), PickFact);
            ConditionFact.DropDownStyle = ComboBoxStyle.DropDown;
            ConditionFact.TextChanged += TypeFact;
            ConditionFact.KeyDown += ConfirmFact;
            ConditionFact.Leave += LeaveFact;
            FactCaption = AddRow("Asked", ConditionFact);
            AutomaticAnswer = new CheckBox();
            AutomaticAnswer.Text = "Plays by itself, without asking";
            AutomaticAnswer.Click += ChangeAutomatic;
            AddRow(string.Empty, AutomaticAnswer);
            LengthText = AddTextRow("Length");
            ContentText = AddTextRow("Holds");
            NextText = AddTextRow("Then");
            EndText = AddTextRow("At the end");
            WarningText = CreateRowLabel();
            WarningText.BackColor = Color.Gold;
            WarningText.ForeColor = Color.Black;
            WarningText.Padding = new Padding(3);
            AnswerPanel.Controls.Add(WarningText, 0, AnswerPanel.RowStyles.Count);
            AnswerPanel.SetColumnSpan(WarningText, 2);
            AnswerScroll.Controls.Add(AnswerPanel);
            AnswerScroll.Controls.Add(AnswerCommands);
            Controls.Add(AnswerScroll);
            ShowAnswer();
            ShowCommands();
        }

        private ToolStripMenuItem AddMenuItem(string Caption, EventHandler Click)
        {
            ToolStripMenuItem MenuItem = new ToolStripMenuItem(Caption);
            MenuItem.Click += Click;
            BoxMenu.Items.Add(MenuItem);
            return MenuItem;
        }

        private static ComboBox CreateList(string[] ArrayChoice, EventHandler ChoiceChanged)
        {
            ComboBox ChoiceList = new ComboBox();
            ChoiceList.DropDownStyle = ComboBoxStyle.DropDownList;
            ChoiceList.Items.AddRange(ArrayChoice);
            ChoiceList.SelectionChangeCommitted += ChoiceChanged;
            return ChoiceList;
        }

        /// <summary>
        /// A text as wide as its row, on as many lines as it needs.
        /// </summary>
        private static Label CreateRowLabel()
        {
            Label RowLabel = new Label();
            RowLabel.AutoSize = true;
            RowLabel.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            RowLabel.UseMnemonic = false;
            RowLabel.Margin = new Padding(3, 2, 3, 2);
            return RowLabel;
        }

        /// <summary>
        /// Adds a setting under the others, with its caption on the left, and gives back that caption; null without any. A hidden setting keeps its row, without any height.
        /// </summary>
        private Label AddRow(string Caption, Control Setting)
        {
            Label CaptionLabel = null;
            int Row = AnswerPanel.RowStyles.Count;
            AnswerPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            if (Caption.Length > 0)
            {
                CaptionLabel = CreateRowLabel();
                CaptionLabel.Text = Caption;
                AnswerPanel.Controls.Add(CaptionLabel, 0, Row);
            }

            Setting.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            Setting.Margin = new Padding(3, 2, 3, 2);
            AnswerPanel.Controls.Add(Setting, 1, Row);
            return CaptionLabel;
        }

        private Label AddTextRow(string Caption)
        {
            Label RowText = CreateRowLabel();
            AddRow(Caption, RowText);
            return RowText;
        }

        /// <summary>
        /// Shows the boxes of the scene as an edit left them. What an answer shows is only looked at while the tab is shown.
        /// </summary>
        public void ShowScene()
        {
            ForgetLostSelection();
            StartWarning.Visible = false;
            BoxView.PlaceBoxes();
            ShowCommands();
            if (Visible)
            {
                ShowStory();
                ShowAnswer();
            }
        }

        public string GetTitle(SceneBox Box)
        {
            return BoxView.GetTitle(Box);
        }

        /// <summary>
        /// Puts the playhead on a frame of a box.
        /// </summary>
        public void ShowFrame(SceneBox Box, int Frame)
        {
            BoxView.ShowFrame(Box, Frame);
            ShowCommands();
        }

        /// <summary>
        /// Shows which answers of other scenes the path supposes given, and what it supposes the game says yes to.
        /// </summary>
        private void ShowStory()
        {
            ListStoryCondition.Clear();
            ListStoryCondition.AddRange(ShownPath.GetStoryConditions());
            bool ListsSameNames = ListStoryCondition.Count == ListStoryBox.Count;
            for (int S = 0; S < ListStoryCondition.Count && ListsSameNames; S++)
            {
                ListsSameNames = SceneShownPath.DescribeStoryAnswer(ListStoryCondition[S]) == ListStoryBox[S].Text;
            }

            if (!ListsSameNames)
            {
                FillStoryBar();
            }

            List<string> ListStoryAnswer = ShownPath.GetStoryAnswers();
            List<string> ListTrueFact = ShownPath.GetTrueFacts();
            for (int S = 0; S < ListStoryBox.Count; S++)
            {
                List<string> ListKnownName = ListStoryAnswer;
                if (ListStoryCondition[S].AsksGame())
                {
                    ListKnownName = ListTrueFact;
                }

                ListStoryBox[S].Checked = ListKnownName.Contains(ListStoryCondition[S].ConditionAnswer);
            }
        }

        private void FillStoryBar()
        {
            StoryBar.SuspendLayout();
            while (StoryBar.Controls.Count > 0)
            {
                StoryBar.Controls[0].Dispose();
            }

            ListStoryBox.Clear();
            StoryBar.Controls.Add(SceneWorkbenchControls.CreateBarLabel("Preview as if:", 0));
            foreach (SceneAnswer StoryCondition in ListStoryCondition)
            {
                CheckBox StoryBox = new CheckBox();
                StoryBox.Text = SceneShownPath.DescribeStoryAnswer(StoryCondition);
                StoryBox.UseMnemonic = false;
                StoryBox.AutoSize = true;
                StoryBox.Padding = new Padding(6, 3, 0, 0);
                StoryBox.Click += ChangeStory;
                StoryBar.Controls.Add(StoryBox);
                ListStoryBox.Add(StoryBox);
            }

            StoryBar.Visible = ListStoryCondition.Count > 0;
            StoryBar.ResumeLayout();
        }

        /// <summary>
        /// The names whose box is checked: those the game is asked for, or those of the answers of other scenes.
        /// </summary>
        public List<string> GetCheckedNames(bool AskedToGame)
        {
            List<string> ListCheckedName = new List<string>();
            for (int S = 0; S < ListStoryBox.Count; S++)
            {
                if (ListStoryBox[S].Checked && ListStoryCondition[S].AsksGame() == AskedToGame)
                {
                    ListCheckedName.Add(ListStoryCondition[S].ConditionAnswer);
                }
            }

            return ListCheckedName;
        }

        private void ChangeStory(object sender, EventArgs e)
        {
            StoryChanged(this, e);
        }

        /// <summary>
        /// Leaves the selected box or answer when the scene no longer has it.
        /// </summary>
        private void ForgetLostSelection()
        {
            bool LostBox = SelectedBox != null && !ShownPath.Holds(SelectedBox);
            bool LostAnswer = SelectedAnswer != null && !ShownPath.Holds(SelectedAnswer);
            if (LostBox || LostAnswer)
            {
                BoxView.Select(null, null);
            }
        }

        /// <summary>
        /// Selects a box or an answer, or neither.
        /// </summary>
        public void Select(SceneBox Box, SceneAnswer Answer)
        {
            BoxView.Select(Box, Answer);
            ShowCommands();
            ShowAnswer();
            BoxView.ScrollToSelection();
        }

        /// <summary>
        /// Selects a new answer, ready to be given its text.
        /// </summary>
        public void SelectNewAnswer(SceneAnswer Answer)
        {
            Select(null, Answer);
            AnswerText.Focus();
            AnswerText.SelectAll();
        }

        private void ShowAnswer()
        {
            SceneAnswer ShownAnswer = SelectedAnswer;
            AnswerScroll.Visible = ShownAnswer != null;
            if (ShownAnswer == null)
            {
                return;
            }

            // The player never reads those of a button, and only pressing it decides between them.
            bool AnswersDialogue = !IsButtonAnswerSelected;
            AnswerCommands.Visible = AnswersDialogue;
            ConditionCaption.Visible = AnswersDialogue;
            AnswerCondition.Visible = AnswersDialogue;
            AutomaticAnswer.Visible = AnswersDialogue;
            TextCaption.Text = "Label";
            if (AnswersDialogue)
            {
                TextCaption.Text = "Text shown";
            }

            List<SceneAnswer> ListQuestionAnswer = ShownPath.GetQuestion(ShownAnswer).ListAnswer;
            MoveUpButton.Enabled = ListQuestionAnswer.IndexOf(ShownAnswer) > 0;
            MoveDownButton.Enabled = ListQuestionAnswer.IndexOf(ShownAnswer) < ListQuestionAnswer.Count - 1;
            TypedAnswer = null;
            if (AnswerText.Text != ShownAnswer.Text)
            {
                AnswerText.Text = ShownAnswer.Text;
            }

            bool PlaysWithScene = ShownAnswer.PlaysWithScene();
            // An answer that leaves the scene has nothing to play over.
            AnswerMoment.Enabled = ShownAnswer.Destination == SceneAnswer.Destinations.ContinueScene;
            AnswerMoment.SelectedIndex = Convert.ToInt32(PlaysWithScene);
            ReturnCaption.Visible = PlaysWithScene;
            ReturnSetting.Visible = PlaysWithScene;
            AnswerReturn.Value = Math.Min(ShownAnswer.ReturnFrames, LongestReturn);
            TypedAnswer = ShownAnswer;
            AnswerDestination.SelectedIndex = Convert.ToInt32(ShownAnswer.Destination);
            ChooseSceneButton.Visible = ShownAnswer.Destination == SceneAnswer.Destinations.AnotherScene;
            ShowCondition(ShownAnswer);
            SceneAnswerSummary Summary = new SceneAnswerSummary(ShownPath, OtherSceneNames, ShownAnswer);
            LengthText.Text = Summary.Length;
            ContentText.Text = Summary.Content;
            NextText.Text = Summary.Next;
            EndText.Text = Summary.End;
            WarningText.Text = Summary.Warning;
            WarningText.Visible = Summary.Warning.Length > 0;
        }

        private void ShowCondition(SceneAnswer ShownAnswer)
        {
            ListConditionAnswer.Clear();
            ConditionAnswer.Items.Clear();
            int SelectedIndex = -1;
            HashSet<string> SetListedName = new HashSet<string>();
            foreach (SceneAnswer EarlierAnswer in ShownPath.GetEarlierAnswers(ShownAnswer))
            {
                if (EarlierAnswer.Name.Length > 0 && !SetListedName.Add(EarlierAnswer.Name))
                {
                    continue;
                }

                if (EarlierAnswer.Name.Length > 0 && EarlierAnswer.Name == ShownAnswer.ConditionAnswer && !ShownAnswer.AsksGame() && ShownAnswer.ConditionScene.Length == 0)
                {
                    SelectedIndex = ListConditionAnswer.Count;
                }

                ListConditionAnswer.Add(EarlierAnswer);
                ConditionAnswer.Items.Add("“" + EarlierAnswer.Text + "”, asked at frame " + ShownPath.GetAskedFrame(EarlierAnswer));
            }

            ListAskedFact.Clear();
            foreach (SceneAnswer StoryCondition in ListStoryCondition)
            {
                if (StoryCondition.AsksGame())
                {
                    ListAskedFact.Add(StoryCondition.ConditionAnswer);
                    continue;
                }

                if (StoryCondition.ConditionAnswer == ShownAnswer.ConditionAnswer && ShownAnswer.ConditionScene.Length > 0)
                {
                    SelectedIndex = ConditionAnswer.Items.Count;
                }

                ConditionAnswer.Items.Add(SceneShownPath.DescribeStoryAnswer(StoryCondition));
            }

            ConditionAnswer.Items.Add("Answer of another scene…");
            bool HasCondition = ShownAnswer.Condition != SceneAnswer.Conditions.Always;
            AnswerCondition.SelectedIndex = Convert.ToInt32(ShownAnswer.Condition);
            ConditionAnswer.Visible = HasCondition && !ShownAnswer.AsksGame();
            ConditionAnswer.SelectedIndex = SelectedIndex;
            FactCaption.Visible = ShownAnswer.AsksGame();
            ConditionFact.Visible = ShownAnswer.AsksGame();
            if (ShownAnswer.AsksGame())
            {
                ShowFact(ShownAnswer);
            }

            AutomaticAnswer.Checked = ShownAnswer.Automatic;
        }

        private void ShowFact(SceneAnswer ShownAnswer)
        {
            // Filling the box must not count as typing.
            TypedAnswer = null;
            ConditionFact.Items.Clear();
            ConditionFact.Items.AddRange(ListAskedFact.ToArray());
            if (ConditionFact.Text != ShownAnswer.ConditionAnswer)
            {
                ConditionFact.Text = ShownAnswer.ConditionAnswer;
            }

            IsFactTyped = false;
            TypedAnswer = ShownAnswer;
        }

        /// <summary>
        /// Only offers what can be done to the selected box or answer.
        /// </summary>
        private void ShowCommands()
        {
            SceneBox Box = SelectedBox;
            bool PlaysBox = Box != null && SceneBoxEdit.GetStop(Box) == null;
            bool CanCut = PlaysBox && BoxView.IsSelectedBoxShown && BoxView.Frame > 0;
            bool CanJoin = false;
            if (PlaysBox && ShownPath.Holds(Box))
            {
                List<SceneBox> ListHoldingBox = ShownPath.GetHolder(Box.Timeline).ListBox;
                int NextIndex = ListHoldingBox.IndexOf(Box) + 1;
                CanJoin = NextIndex < ListHoldingBox.Count && SceneBoxEdit.GetStop(ListHoldingBox[NextIndex]) == null;
            }

            bool ChangesAnswer = SelectedAnswer != null && !IsButtonAnswerSelected;
            bool CanAnswer = ChangesAnswer || (Box != null && SceneBoxEdit.GetStop(Box) is SceneDialogue);
            OpenButton.Enabled = Box != null || SelectedAnswer != null;
            CutButton.Enabled = CanCut;
            JoinButton.Enabled = CanJoin;
            AddLineButton.Enabled = PlaysBox && BoxView.IsSelectedBoxShown;
            AddPromptButton.Enabled = AddLineButton.Enabled;
            AddAnswerButton.Enabled = CanAnswer;
            FixStartButton.Enabled = Box != null;
            CopyButton.Enabled = Box != null;
            DeleteButton.Enabled = Box != null || ChangesAnswer;
            OpenMenuItem.Visible = Box == null || !(SceneBoxEdit.GetStop(Box) is SceneSignalWait);
            OpenTracksMenuItem.Visible = Box != null && !PlaysBox;
            CutMenuItem.Visible = CanCut;
            CutMenuItem.Text = "Cut at frame " + BoxView.Frame;
            JoinMenuItem.Visible = CanJoin;
            AddLineMenuItem.Visible = PlaysBox && BoxView.IsSelectedBoxShown;
            AddLineMenuItem.Text = "Add line at frame " + BoxView.Frame;
            AddPromptMenuItem.Visible = PlaysBox && BoxView.IsSelectedBoxShown;
            AddPromptMenuItem.Text = "Add QTE at frame " + BoxView.Frame;
            FixStartMenuItem.Visible = Box != null;
            AddAnswerMenuItem.Visible = CanAnswer;
            DeleteMenuItem.Visible = Box != null || ChangesAnswer;
        }

        private void ShowMenu(object sender, MouseEventArgs e)
        {
            BoxMenu.Show(BoxView, e.Location);
        }

        private void ChangeSelection(object sender, EventArgs e)
        {
            ShowCommands();
            ShowAnswer();
            BoxView.ScrollToSelection();
            SelectionChanged(this, e);
        }

        private void ChangeFrame(object sender, EventArgs e)
        {
            FrameChanged(this, e);
        }

        /// <summary>
        /// Opens the selected box, or the first one of the selected answer.
        /// </summary>
        private void OpenSelection(object sender, EventArgs e)
        {
            if (SelectedAnswer != null)
            {
                Select(SelectedAnswer.Timeline.ListBox[0], null);
                SelectionChanged(this, e);
            }

            BoxOpened(this, e);
        }

        private void PressCue(object sender, EventArgs e)
        {
            CuePressed(this, e);
        }

        private void OpenCue(object sender, EventArgs e)
        {
            CueOpened(this, e);
        }

        /// <summary>
        /// Marks the bar of the entry whose settings are shown; null for none.
        /// </summary>
        public void MarkEntry(SceneEvent Entry)
        {
            BoxView.MarkEntry(Entry);
        }

        private void OpenTracks(object sender, EventArgs e)
        {
            TracksOpened(this, e);
        }

        private void OpenScene(object sender, EventArgs e)
        {
            SceneOpened(this, e);
        }

        private void StretchBox(object sender, EventArgs e)
        {
            BoxStretched(this, e);
        }

        private void MoveBox(object sender, EventArgs e)
        {
            // The path then goes through the answer the box moves to: both states are read on that one.
            SceneBoxStarts EarlierStarts = new SceneBoxStarts(ShownPath, ShownPath.GetRouteTo(BoxView.DropHolder.ListBox[0]));
            if (SceneBoxEdit.Move(ShownPath.GetHolder(SelectedBox.Timeline), SelectedBox, BoxView.DropHolder, BoxView.DropIndex))
            {
                ShowEditedBox(SelectedBox, 0);
                WarnAboutStarts(EarlierStarts);
            }
        }

        /// <summary>
        /// Tells which boxes make something jump, or move it from elsewhere, since the boxes changed places.
        /// </summary>
        private void WarnAboutStarts(SceneBoxStarts EarlierStarts)
        {
            const int DescribedCount = 3;
            List<SceneBoxChange> ListChange = new SceneBoxStarts(ShownPath, ShownPath.Route).GetChanges(EarlierStarts);
            List<string> ListLine = new List<string>();
            bool StartsElsewhere = false;
            foreach (SceneBoxChange Change in ListChange)
            {
                StartsElsewhere |= Change.SetMovedName.Count > 0;
                if (ListLine.Count < DescribedCount)
                {
                    ListLine.Add(Change.Describe(GetTitle(Change.Box)));
                }
            }

            if (ListChange.Count > DescribedCount)
            {
                ListLine.Add("The same goes for " + (ListChange.Count - DescribedCount) + " more of the boxes.");
            }

            if (StartsElsewhere)
            {
                ListLine.Add("To keep the places a box starts from: undo, select it, press “Fix starting places”, then do this again.");
            }

            StartWarning.Text = string.Join(Environment.NewLine, ListLine);
            StartWarning.Visible = ListLine.Count > 0;
        }

        private void CutBox(object sender, EventArgs e)
        {
            CinematicScene Holder = ShownPath.GetHolder(SelectedBox.Timeline);
            int BoxIndex = Holder.ListBox.IndexOf(SelectedBox);
            SceneBoxEdit.Cut(ShownPath.Scene, SelectedBox, BoxView.Frame);
            ShowEditedBox(Holder.ListBox[BoxIndex + 1], 0);
        }

        private void JoinNextBox(object sender, EventArgs e)
        {
            SceneBoxSplitter.JoinNextBox(ShownPath.Scene, SelectedBox);
            ShowEditedBox(SelectedBox, BoxView.Frame);
        }

        private void AddBox(object sender, EventArgs e)
        {
            InsertBox(SceneBoxEdit.CreateBox());
        }

        private void AddDialogue(object sender, EventArgs e)
        {
            SceneBox NewBox = SceneBoxEdit.CreateDialogueBox();
            PlaceBox(NewBox);
            SceneBoxEdit.TakeBoxAnimation(ShownPath.Scene, NewBox.Timeline.ListDialogue[0]);
            ShowEditedBox(NewBox, 0);
        }

        public void PasteBox(SceneBox PastedBox)
        {
            SceneBoxStarts EarlierStarts = new SceneBoxStarts(ShownPath, ShownPath.Route);
            InsertBox(PastedBox);
            WarnAboutStarts(EarlierStarts);
        }

        private void InsertBox(SceneBox NewBox)
        {
            PlaceBox(NewBox);
            ShowEditedBox(NewBox, 0);
        }

        /// <summary>
        /// Puts a box after the selected one, before the others of the selected answer, or at the end of the scene.
        /// </summary>
        private void PlaceBox(SceneBox NewBox)
        {
            CinematicScene Holder = ShownPath.Scene;
            int BoxIndex = Holder.ListBox.Count;
            if (SelectedAnswer != null)
            {
                Holder = SelectedAnswer.Timeline;
                BoxIndex = 0;
            }
            else if (SelectedBox != null)
            {
                Holder = ShownPath.GetHolder(SelectedBox.Timeline);
                BoxIndex = Holder.ListBox.IndexOf(SelectedBox) + 1;
            }

            SceneBoxEdit.Insert(Holder, BoxIndex, NewBox);
        }

        /// <summary>
        /// Deletes the selected box, or the selected answer with its boxes.
        /// </summary>
        public void DeleteSelection()
        {
            if (SelectedAnswer != null)
            {
                RemoveAnswer();
                return;
            }

            if (SelectedBox == null)
            {
                return;
            }

            SceneBoxStarts EarlierStarts = new SceneBoxStarts(ShownPath, ShownPath.Route);
            CinematicScene Holder = ShownPath.GetHolder(SelectedBox.Timeline);
            int BoxIndex = Holder.ListBox.IndexOf(SelectedBox);
            SceneBoxEdit.Remove(Holder, SelectedBox);
            ShowEditedBox(Holder.ListBox[Math.Min(BoxIndex, Holder.ListBox.Count - 1)], 0);
            WarnAboutStarts(EarlierStarts);
        }

        /// <summary>
        /// Selects what an edit leaves to go on with, and announces the edit.
        /// </summary>
        private void ShowEditedBox(SceneBox Box, int Frame)
        {
            BoxView.Select(Box, null);
            BoxView.ShowFrame(Box, Frame);
            BoxesEdited(this, EventArgs.Empty);
            BoxView.ScrollToSelection();
        }

        private void RequestCopy(object sender, EventArgs e)
        {
            CopyRequested(this, e);
        }

        private void RequestDelete(object sender, EventArgs e)
        {
            DeleteRequested(this, e);
        }

        private void RequestPaste(object sender, EventArgs e)
        {
            PasteRequested(this, e);
        }

        private void RequestLine(object sender, EventArgs e)
        {
            LineRequested(this, e);
        }

        private void RequestPrompt(object sender, EventArgs e)
        {
            PromptRequested(this, e);
        }

        private void RequestStartFix(object sender, EventArgs e)
        {
            StartFixRequested(this, e);
        }

        private void RequestAnswer(object sender, EventArgs e)
        {
            AnswerRequested(this, e);
        }

        private void RequestScene(object sender, EventArgs e)
        {
            SceneRequested(this, e);
        }

        private void TypeText(object sender, EventArgs e)
        {
            if (TypedAnswer != null)
            {
                TypedAnswer.Text = AnswerText.Text;
                BoxView.PlaceBoxes();
                AnswerTyped(this, e);
            }
        }

        private void ChangeMoment(object sender, EventArgs e)
        {
            SelectedAnswer.Moment = SceneAnswer.Moments.BeforeSceneGoesOn;
            if (AnswerMoment.SelectedIndex > 0)
            {
                SelectedAnswer.Moment = SceneAnswer.Moments.WhileSceneGoesOn;
            }

            SelectAgain();
        }

        private void ChangeReturn(object sender, EventArgs e)
        {
            if (TypedAnswer != null)
            {
                TypedAnswer.ReturnFrames = Convert.ToInt32(AnswerReturn.Value);
                AnswersEdited(this, e);
            }
        }

        private void ChangeDestination(object sender, EventArgs e)
        {
            switch (AnswerDestination.SelectedIndex)
            {
                case 1:
                    SelectedAnswer.Destination = SceneAnswer.Destinations.AnotherScene;
                    break;

                case 2:
                    SelectedAnswer.Destination = SceneAnswer.Destinations.EndScene;
                    break;

                default:
                    SelectedAnswer.Destination = SceneAnswer.Destinations.ContinueScene;
                    break;
            }

            AnswersEdited(this, e);
            if (SelectedAnswer.Destination == SceneAnswer.Destinations.AnotherScene && SelectedAnswer.NextScenePath.Length == 0)
            {
                SceneRequested(this, e);
            }
        }

        private void ChangeCondition(object sender, EventArgs e)
        {
            bool AskedGame = SelectedAnswer.AsksGame();
            switch (AnswerCondition.SelectedIndex)
            {
                case 3:
                    SelectedAnswer.Condition = SceneAnswer.Conditions.GameSaysYes;
                    break;

                case 4:
                    SelectedAnswer.Condition = SceneAnswer.Conditions.GameSaysNo;
                    break;

                case 1:
                    SelectedAnswer.Condition = SceneAnswer.Conditions.AnswerGiven;
                    break;

                case 2:
                    SelectedAnswer.Condition = SceneAnswer.Conditions.AnswerNotGiven;
                    break;

                default:
                    SelectedAnswer.Condition = SceneAnswer.Conditions.Always;
                    SelectedAnswer.ConditionAnswer = string.Empty;
                    SelectedAnswer.ConditionScene = string.Empty;
                    break;
            }

            if (SelectedAnswer.AsksGame() != AskedGame)
            {
                // The name of an answer means nothing to the game, nor the other way around.
                SelectedAnswer.ConditionAnswer = string.Empty;
                SelectedAnswer.ConditionScene = string.Empty;
            }

            if (SelectedAnswer.AsksGame())
            {
                SelectAgain();
                ConditionFact.Focus();
                return;
            }

            if (SelectedAnswer.Condition != SceneAnswer.Conditions.Always && SelectedAnswer.ConditionAnswer.Length == 0 && ListConditionAnswer.Count > 0)
            {
                AskForAnswer(ListConditionAnswer[ListConditionAnswer.Count - 1]);
            }

            SelectAgain();
            if (SelectedAnswer.Condition != SceneAnswer.Conditions.Always && SelectedAnswer.ConditionAnswer.Length == 0)
            {
                // Nothing comes before it in this scene.
                StoryAnswerRequested(this, e);
            }
        }

        private void ChangeConditionAnswer(object sender, EventArgs e)
        {
            int StoryIndex = ConditionAnswer.SelectedIndex - ListConditionAnswer.Count;
            if (StoryIndex < 0)
            {
                AskForAnswer(ListConditionAnswer[ConditionAnswer.SelectedIndex]);
                SelectAgain();
            }
            else if (StoryIndex < ListStoryCondition.Count - ListAskedFact.Count)
            {
                AskForStoryAnswer(ListStoryCondition[StoryIndex].ConditionScene, ListStoryCondition[StoryIndex].ConditionAnswer);
            }
            else
            {
                StoryAnswerRequested(this, e);
                // The list goes back to the answer asked for when no other one was picked.
                ShowAnswer();
            }
        }

        private void TypeFact(object sender, EventArgs e)
        {
            if (TypedAnswer != null)
            {
                TypedAnswer.ConditionAnswer = ConditionFact.Text;
                IsFactTyped = true;
                BoxView.PlaceBoxes();
                AnswerTyped(this, e);
            }
        }

        private void PickFact(object sender, EventArgs e)
        {
            SelectedAnswer.ConditionAnswer = Convert.ToString(ConditionFact.SelectedItem);
            SelectAgain();
        }

        private void ConfirmFact(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LeaveFact(sender, e);
            }
        }

        // The path only asks the game for the new name once it is written.
        private void LeaveFact(object sender, EventArgs e)
        {
            if (IsFactTyped && SelectedAnswer != null)
            {
                IsFactTyped = false;
                SelectAgain();
            }
        }

        private void AskForAnswer(SceneAnswer EarlierAnswer)
        {
            EarlierAnswer.Name = ShownPath.GetAnswerName(EarlierAnswer);
            SelectedAnswer.ConditionAnswer = EarlierAnswer.Name;
            SelectedAnswer.ConditionScene = string.Empty;
        }

        /// <summary>
        /// Makes the condition of the selected answer ask for that of another scene.
        /// </summary>
        public void AskForStoryAnswer(string ScenePath, string AnswerName)
        {
            SelectedAnswer.ConditionAnswer = AnswerName;
            SelectedAnswer.ConditionScene = ScenePath;
            SelectAgain();
        }

        private void ChangeAutomatic(object sender, EventArgs e)
        {
            SelectedAnswer.Automatic = AutomaticAnswer.Checked;
            SelectAgain();
        }

        /// <summary>
        /// Selects the answer again, for the path to go through it as it is now, and through the answers its condition asks for.
        /// </summary>
        private void SelectAgain()
        {
            AnswersEdited(this, EventArgs.Empty);
            SelectionChanged(this, EventArgs.Empty);
        }

        /// <summary>
        /// Removes the selected answer. The one that takes its place gets selected, or the box of the question after the last one.
        /// </summary>
        private void RemoveAnswer()
        {
            List<SceneAnswer> ListQuestionAnswer = ShownPath.GetQuestion(SelectedAnswer).ListAnswer;
            SceneBox QuestionBox = ShownPath.GetBox(ShownPath.GetAskingTimeline(SelectedAnswer));
            int AnswerIndex = ListQuestionAnswer.IndexOf(SelectedAnswer);
            ListQuestionAnswer.RemoveAt(AnswerIndex);
            BoxView.Select(QuestionBox, null);
            if (ListQuestionAnswer.Count > 0)
            {
                BoxView.Select(null, ListQuestionAnswer[Math.Min(AnswerIndex, ListQuestionAnswer.Count - 1)]);
            }

            AnswersEdited(this, EventArgs.Empty);
            SelectionChanged(this, EventArgs.Empty);
        }

        private void MoveAnswerUp(object sender, EventArgs e)
        {
            MoveAnswer(-1);
        }

        private void MoveAnswerDown(object sender, EventArgs e)
        {
            MoveAnswer(1);
        }

        private void MoveAnswer(int Step)
        {
            SceneAnswer MovedAnswer = SelectedAnswer;
            List<SceneAnswer> ListQuestionAnswer = ShownPath.GetQuestion(MovedAnswer).ListAnswer;
            int AnswerIndex = ListQuestionAnswer.IndexOf(MovedAnswer);
            ListQuestionAnswer.RemoveAt(AnswerIndex);
            ListQuestionAnswer.Insert(AnswerIndex + Step, MovedAnswer);
            AnswersEdited(this, EventArgs.Empty);
        }

        protected override void Dispose(bool Disposing)
        {
            if (Disposing)
            {
                BoxMenu.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
