using System;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The pages of the selected dialogue: their text, their settings and what can be asked for them.
    /// </summary>
    public sealed class SceneDialoguePanel : Panel
    {
        private readonly ComboBox PagePicker;
        private readonly TextBox PageText;
        public readonly PropertyGrid PageProperties;
        public SceneDialogue SelectedDialogue { get; private set; }
        public SceneDialoguePage SelectedPage { get; private set; }

        public event EventHandler PageTimelineRequested;
        public event EventHandler MouthKeysRequested;
        public event EventHandler AnswerRequested;
        public event EventHandler AssetRequested;
        // The selected page is about to go.
        public event EventHandler PageRemoved;
        public event EventHandler PagesEdited;
        public event EventHandler TextTyped;
        public event PropertyValueChangedEventHandler PagePropertyChanged;

        public int PageIndex
        {
            get
            {
                return PagePicker.SelectedIndex;
            }
        }

        public SceneDialoguePanel()
        {
            Dock = DockStyle.Top;
            Height = 330;
            Visible = false;
            FlowLayoutPanel PageCommands = SceneWorkbenchControls.CreateCommandBar();
            PagePicker = new ComboBox();
            PagePicker.Width = 82;
            PagePicker.DropDownStyle = ComboBoxStyle.DropDownList;
            PagePicker.SelectedIndexChanged += SelectPage;
            PageCommands.Controls.Add(PagePicker);
            SceneWorkbenchControls.AddButton(PageCommands, "Add page", AddPage);
            SceneWorkbenchControls.AddButton(PageCommands, "Remove page", RemovePage);
            SceneWorkbenchControls.AddButton(PageCommands, "Page timeline", RequestPageTimeline);
            PageText = new TextBox();
            PageText.Dock = DockStyle.Top;
            PageText.Height = 122;
            PageText.Multiline = true;
            PageText.ScrollBars = ScrollBars.Vertical;
            PageText.TextChanged += ChangeText;
            PageProperties = new PropertyGrid();
            PageProperties.Dock = DockStyle.Fill;
            PageProperties.ToolbarVisible = false;
            PageProperties.HelpVisible = false;
            PageProperties.PropertyValueChanged += ChangePageProperty;
            FlowLayoutPanel PageAssets = SceneWorkbenchControls.CreateCommandBar();
            SceneWorkbenchControls.AddButton(PageAssets, "Browse page asset", RequestAsset);
            SceneWorkbenchControls.AddButton(PageAssets, "Mouth keys from voice", RequestMouthKeys);
            SceneWorkbenchControls.AddButton(PageAssets, "Add answer", RequestAnswer);
            Controls.Add(PageProperties);
            Controls.Add(PageAssets);
            Controls.Add(PageText);
            Controls.Add(PageCommands);
        }

        public void ShowDialogue(SceneDialogue Dialogue)
        {
            SelectedDialogue = Dialogue;
            Visible = true;
            LoadPages(0);
        }

        public void HideDialogue()
        {
            Visible = false;
            SelectedDialogue = null;
            SelectedPage = null;
        }

        /// <summary>
        /// Reads the pages again and shows one of them.
        /// </summary>
        public void LoadPages(int ShownPageIndex)
        {
            SelectedPage = null;
            PagePicker.Items.Clear();
            for (int P = 0; P < SelectedDialogue.ListPage.Count; P++)
            {
                PagePicker.Items.Add("Page " + (P + 1));
            }

            if (PagePicker.Items.Count > 0)
            {
                PagePicker.SelectedIndex = Math.Clamp(ShownPageIndex, 0, PagePicker.Items.Count - 1);
            }
            else
            {
                SelectPage(this, EventArgs.Empty);
            }
        }

        private void SelectPage(object sender, EventArgs e)
        {
            int SelectedIndex = PagePicker.SelectedIndex;
            SelectedPage = null;
            PageText.Clear();
            PageText.Enabled = SelectedIndex >= 0;
            if (SelectedIndex >= 0)
            {
                SceneDialoguePage DialoguePage = SelectedDialogue.ListPage[SelectedIndex];
                PageText.Text = DialoguePage.Text;
                SelectedPage = DialoguePage;
            }

            PageProperties.SelectedObject = SelectedPage;
        }

        private void AddPage(object sender, EventArgs e)
        {
            SelectedDialogue.ListPage.Add(new SceneDialoguePage());
            LoadPages(SelectedDialogue.ListPage.Count - 1);
            PagesEdited(this, EventArgs.Empty);
        }

        private void RemovePage(object sender, EventArgs e)
        {
            int SelectedIndex = PagePicker.SelectedIndex;
            if (SelectedIndex >= 0)
            {
                PageRemoved(this, EventArgs.Empty);
                SelectedDialogue.ListPage.RemoveAt(SelectedIndex);
                LoadPages(SelectedIndex);
                PagesEdited(this, EventArgs.Empty);
            }
        }

        private void ChangeText(object sender, EventArgs e)
        {
            if (SelectedPage != null)
            {
                SelectedPage.Text = PageText.Text;
                TextTyped(this, EventArgs.Empty);
            }
        }

        private void ChangePageProperty(object sender, PropertyValueChangedEventArgs e)
        {
            if (SelectedPage != null && e.ChangedItem.PropertyDescriptor.Name == nameof(SceneDialoguePage.Text))
            {
                PageText.Text = SelectedPage.Text;
            }

            PagePropertyChanged(this, e);
        }

        private void RequestPageTimeline(object sender, EventArgs e)
        {
            PageTimelineRequested(this, EventArgs.Empty);
        }

        private void RequestMouthKeys(object sender, EventArgs e)
        {
            MouthKeysRequested(this, EventArgs.Empty);
        }

        private void RequestAnswer(object sender, EventArgs e)
        {
            AnswerRequested(this, EventArgs.Empty);
        }

        private void RequestAsset(object sender, EventArgs e)
        {
            AssetRequested(this, EventArgs.Empty);
        }
    }
}
