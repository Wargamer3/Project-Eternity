using System;
using System.Collections.Generic;
using System.Windows.Forms;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    internal sealed partial class LevelUpChoicesEditor : Form
    {
        private readonly PlayerCharacter Character;
        private readonly List<LevelUpChoice> ListChoice;
        private readonly Dictionary<string, string> DicSelection;
        private readonly Dictionary<string, string> DicOriginalSelection;
        private List<LevelUpChoiceOption> ListAvailableOption;
        private bool LoadingSelection;

        public LevelUpChoicesEditor()
        {
            InitializeComponent();
            ListChoice = new List<LevelUpChoice>();
            DicSelection = new Dictionary<string, string>(StringComparer.Ordinal);
            DicOriginalSelection = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        public LevelUpChoicesEditor(PlayerCharacter Character)
            : this()
        {
            this.Character = Character;
            Character.CopyLevelUpSelections(DicOriginalSelection);
            ListChoice.AddRange(Character.GetLevelUpChoices());
            foreach (LevelUpChoice ActiveChoice in ListChoice)
            {
                lsChoices.Items.Add(ActiveChoice);
                string Selection = Character.GetLevelUpSelection(ActiveChoice.Name);
                if (ActiveChoice.Allows(Selection))
                {
                    DicSelection.Add(ActiveChoice.Name, Selection);
                }
            }

            if (ListChoice.Count > 0)
            {
                lsChoices.SelectedIndex = 0;
                btnApply.Enabled = true;
            }
        }

        private void lsChoices_SelectedIndexChanged(object Sender, EventArgs Args)
        {
            cbOption.Items.Clear();
            cbOption.Enabled = false;
            cbOption.Visible = true;
            txtSelection.Visible = false;
            if (lsChoices.SelectedIndex < 0)
            {
                return;
            }

            LevelUpChoice Choice = ListChoice[lsChoices.SelectedIndex];
            DicSelection.TryGetValue(Choice.Name, out string Selection);
            if (Choice.UsesText)
            {
                cbOption.Visible = false;
                LoadingSelection = true;
                txtSelection.Text = Selection;
                LoadingSelection = false;
                txtSelection.Visible = true;
                lblAvailability.Text = "Enter a unique name.";
                lblAvailability.Visible = true;
                return;
            }

            ListAvailableOption = Choice.ListOption;
            foreach (LevelUpChoiceOption ActiveOption in ListAvailableOption)
            {
                cbOption.Items.Add(ActiveOption);
                if (ActiveOption.Value == Selection)
                {
                    cbOption.SelectedItem = ActiveOption;
                }
            }
            cbOption.Enabled = ListAvailableOption.Count > 0;
            lblAvailability.Text = GetAvailabilityText(Choice, cbOption.Enabled);
            lblAvailability.Visible = !string.IsNullOrEmpty(lblAvailability.Text);
        }

        private void txtSelection_TextChanged(object Sender, EventArgs Args)
        {
            if (LoadingSelection || lsChoices.SelectedIndex < 0)
            {
                return;
            }

            LevelUpChoice Choice = ListChoice[lsChoices.SelectedIndex];
            string Selection = txtSelection.Text.Trim();
            if (Choice.Allows(Selection))
            {
                DicSelection[Choice.Name] = Selection;
                lblAvailability.Text = "Enter a unique name.";
            }
            else
            {
                DicSelection.Remove(Choice.Name);
                lblAvailability.Text = "Choose a name that your character's other stances do not use.";
            }
        }

        private static string GetAvailabilityText(LevelUpChoice Choice, bool HasOptions)
        {
            if (!string.IsNullOrEmpty(Choice.Instruction))
            {
                return Choice.Instruction;
            }
            if (!HasOptions)
            {
                return "No eligible options for this choice.";
            }
            return string.Empty;
        }

        private void cbOption_SelectionChangeCommitted(object Sender, EventArgs Args)
        {
            if (lsChoices.SelectedIndex >= 0 && cbOption.SelectedIndex >= 0)
            {
                DicSelection[ListChoice[lsChoices.SelectedIndex].Name] = ListAvailableOption[cbOption.SelectedIndex].Value;
                string ChoiceName = ListChoice[lsChoices.SelectedIndex].Name;
                // The character receives what the selections grant, so a later choice sees it, such as the stances Fuse Stance combines.
                Character.ReplaceLevelUpSelections(DicSelection);
                Character.UpdateStats();
                // The character keeps every selection: the window drops the ones its choices no longer offer.
                List<LevelUpChoice> ListUpdatedChoice = Character.GetLevelUpChoices();
                DicSelection.Clear();
                foreach (LevelUpChoice UpdatedChoice in ListUpdatedChoice)
                {
                    string UpdatedSelection = Character.GetLevelUpSelection(UpdatedChoice.Name);
                    if (UpdatedChoice.Allows(UpdatedSelection))
                    {
                        DicSelection[UpdatedChoice.Name] = UpdatedSelection;
                    }
                }
                lsChoices.Items.Clear();
                ListChoice.Clear();
                ListChoice.AddRange(ListUpdatedChoice);
                int SelectedIndex = 0;
                foreach (LevelUpChoice ActiveChoice in ListChoice)
                {
                    int ChoiceIndex = lsChoices.Items.Add(ActiveChoice);
                    if (ActiveChoice.Name == ChoiceName)
                    {
                        SelectedIndex = ChoiceIndex;
                    }
                }
                lsChoices.SelectedIndex = SelectedIndex;
            }
        }

        private void btnApply_Click(object Sender, EventArgs Args)
        {
            Character.ReplaceLevelUpSelections(DicOriginalSelection);
            foreach (LevelUpChoice ActiveChoice in ListChoice)
            {
                DicSelection.TryGetValue(ActiveChoice.Name, out string Selection);
                Character.SetLevelUpSelection(ActiveChoice, Selection);
            }
            DialogResult = DialogResult.OK;
        }

        /// <summary>
        /// Closing without applying gives the character back the selections it had when the window opened.
        /// </summary>
        protected override void OnFormClosed(FormClosedEventArgs Args)
        {
            if (DialogResult != DialogResult.OK)
            {
                Character.ReplaceLevelUpSelections(DicOriginalSelection);
                Character.UpdateStats();
            }

            base.OnFormClosed(Args);
        }
    }
}
