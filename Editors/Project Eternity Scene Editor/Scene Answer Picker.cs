using System;
using System.Drawing;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Shows the choices of another scene to pick the answer a condition asks for.
    /// </summary>
    public sealed class SceneAnswerPicker : Form
    {
        private readonly SceneShownPath ShownPath;
        private readonly SceneChoiceView ChoiceView;
        private readonly bool SavedAtOnce;
        private readonly Button UseButton;
        private readonly Label NameText;

        public SceneAnswer SelectedAnswer
        {
            get
            {
                return ChoiceView.SelectedAnswer;
            }
        }

        // The name the selected answer has, or the one it is given to be remembered.
        public string AnswerName
        {
            get
            {
                return ShownPath.GetAnswerName(ChoiceView.SelectedAnswer);
            }
        }

        public SceneAnswerPicker(CinematicScene Scene, string SceneName, bool SavedAtOnce)
        {
            this.SavedAtOnce = SavedAtOnce;
            ShownPath = new SceneShownPath(Scene);
            ShownPath.SceneName = SceneName;
            Text = "Choices of " + SceneName;
            ClientSize = new Size(900, 520);
            MinimumSize = new Size(520, 300);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;

            Panel TreeScroll = SceneWorkbenchControls.CreateTimelineScroll();
            TreeScroll.BackColor = Color.FromArgb(25, 33, 39);
            ChoiceView = new SceneChoiceView(ShownPath);
            ChoiceView.SelectionChanged += ShowSelection;
            ChoiceView.SelectionOpened += UseSelection;
            TreeScroll.Controls.Add(ChoiceView);
            Controls.Add(TreeScroll);

            FlowLayoutPanel Commands = SceneWorkbenchControls.CreateCommandBar();
            Commands.Dock = DockStyle.Bottom;
            UseButton = SceneWorkbenchControls.AddButton(Commands, "Use this answer", UseSelection);
            Button CancelCommand = new Button();
            CancelCommand.Text = "Cancel";
            CancelCommand.AutoSize = true;
            CancelCommand.DialogResult = DialogResult.Cancel;
            Commands.Controls.Add(CancelCommand);
            CancelButton = CancelCommand;
            NameText = SceneWorkbenchControls.CreateBarLabel(string.Empty, 8);
            NameText.UseMnemonic = false;
            Commands.Controls.Add(NameText);
            Controls.Add(Commands);
            ChoiceView.ShowScene(Scene);
            ShowSelection(this, EventArgs.Empty);
        }

        private void ShowSelection(object sender, EventArgs e)
        {
            UseButton.Enabled = SelectedAnswer != null;
            if (SelectedAnswer == null)
            {
                NameText.Text = "Select the answer the player must have given, or not.";
                return;
            }

            ShownPath.ShowAnswer(SelectedAnswer);
            ChoiceView.Invalidate();
            if (SelectedAnswer.Name.Length > 0)
            {
                NameText.Text = "The game remembers it as “" + AnswerName + "”.";
            }
            else if (SavedAtOnce)
            {
                NameText.Text = "The game will remember it as “" + AnswerName + "”. " + ShownPath.SceneName + " is saved with this name.";
            }
            else
            {
                NameText.Text = "The game will remember it as “" + AnswerName + "”. Save " + ShownPath.SceneName + " afterwards to keep this name.";
            }
        }

        private void UseSelection(object sender, EventArgs e)
        {
            if (SelectedAnswer != null)
            {
                DialogResult = DialogResult.OK;
            }
        }
    }
}
