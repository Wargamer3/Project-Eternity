using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// Edits everything that is said or written in Dark Cloud 2. Its search goes through all the files of a tab.
    /// </summary>
    public partial class DarkCloud2DialogueEditor : BaseEditor
    {
        private const string GUIRootPath = "Bright Sky 2/Dialogues";
        private const string ListedName = "Dialogues";
        private const string TableExtension = ".cfg";
        private const int NumberWidth = 60;
        private const int TextWidth = 420;
        private const int FieldWidth = 460;
        private const int LabelWidth = 50;
        private const int TextHeight = 130;

        private DarkCloud2DialogueFiles ActiveFiles;

        public DarkCloud2DialogueEditor()
        {
            InitializeComponent();
        }

        public DarkCloud2DialogueEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            LoadDialogues();
        }

        /// <summary>
        /// One entry: a search goes through every scene.
        /// </summary>
        public override EditorInfo[] LoadEditors()
        {
            string TableFolder = "Bright Sky 2/Data/";
            Directory.CreateDirectory("Content/" + TableFolder);

            EditorInfo DialogueInfo = new EditorInfo(new string[] { GUIRootPath }, TableFolder, new string[] { TableExtension }, typeof(DarkCloud2DialogueEditor), false);
            Dictionary<string, string> DicPathByName = new Dictionary<string, string>();
            DicPathByName.Add(ListedName, "Content/" + TableFolder);
            DialogueInfo.ItemContainer = new ItemContainer(GUIRootPath + "/", "Content/" + TableFolder, DicPathByName);
            return new EditorInfo[] { DialogueInfo };
        }

        private void LoadDialogues()
        {
            List<string> ListLoadError = new List<string>();
            ActiveFiles = new DarkCloud2DialogueFiles(ListLoadError);
            Text = "Dialogues - Dark Cloud 2 Dialogue Editor";
            if (ListLoadError.Count > 0)
            {
                MessageBox.Show(string.Join("\n", ListLoadError));
            }

            tcDialogue.TabPages.Clear();
            tcDialogue.TabPages.Add(CreateLinePage("Scenes", "What is said in the scenes of the story, in the order of the game's files.", ActiveFiles.ListScene));
            tcDialogue.TabPages.Add(CreateLinePage("Townspeople", "What people say when the party talks to them, in each chapter.", ActiveFiles.ListTalk));
            tcDialogue.TabPages.Add(CreateLinePage("Monsters", "What the monsters of each dungeon say to Monica in her monster forms.", ActiveFiles.ListMonsterTalk));
            tcDialogue.TabPages.Add(CreateMessagePage());
        }

        private static ElementPage CreateLinePage(string Title, string Description, List<DialogueGroup> ListGroup)
        {
            List<ElementSource> ListSource = new List<ElementSource>();
            foreach (DialogueGroup ActiveGroup in ListGroup)
            {
                ListSource.Add(new ElementSource(ActiveGroup.Title, ActiveGroup.ListLine, true));
            }

            FieldPanel pnlFields = new FieldPanel(typeof(StoryLineEntry));
            pnlFields.StartColumn(FieldWidth);
            FieldGroup gbLine = pnlFields.AddGroup("Line", LabelWidth);
            gbLine.AddLongText("Text", nameof(StoryLineEntry.Text), TextHeight);
            gbLine.AddSound("Voice", nameof(StoryLineEntry.VoicePath));
            return new ElementPage(Title, Description, CreateList("Lines", nameof(StoryLineEntry.Number), nameof(StoryLineEntry.ShownText)), ListSource,
                new ElementSection(new List<FieldPanel> { pnlFields }));
        }

        private ElementPage CreateMessagePage()
        {
            List<ElementSource> ListSource = new List<ElementSource>();
            foreach (MessageGroup ActiveGroup in ActiveFiles.ListMessage)
            {
                ListSource.Add(new ElementSource(ActiveGroup.Title, ActiveGroup.ListEntry, true));
            }

            FieldPanel pnlFields = new FieldPanel(typeof(MessageEntry));
            pnlFields.StartColumn(FieldWidth);
            FieldGroup gbText = pnlFields.AddGroup("Text", LabelWidth);
            gbText.AddLongText("Text", nameof(MessageEntry.Text), TextHeight);
            return new ElementPage("Texts", "The texts of the menus and the notices of the game. Those of the items are in the item editor.",
                CreateList("Texts", nameof(MessageEntry.Number), nameof(MessageEntry.ShownText)), ListSource, new ElementSection(new List<FieldPanel> { pnlFields }));
        }

        private static ElementList CreateList(string Title, string NumberName, string TextName)
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("No.", ElementColumn.ColumnKinds.Property, NumberName, NumberWidth));
            ListColumn.Add(new ElementColumn("Text", ElementColumn.ColumnKinds.Property, TextName, TextWidth));
            return new ElementList(Title, ListColumn, false, true);
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            // Clicking the menu does not leave the field being typed in.
            Validate();
            ActiveFiles.Save();
        }
    }
}
