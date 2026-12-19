using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Characters;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.Editors.CharacterEditor
{
    public partial class CharacterQuotesEditor : BaseEditor
    {
        public readonly List<Character.QuoteSet> ListBaseQuoteSet;
        public readonly Dictionary<DataGridViewRow, Character.QuoteSet> DicAttackQuoteSetByRow;
        private readonly QuoteMediaEditor QuoteMedia;
        private CharacterQuote EditedQuote;

        public CharacterQuotesEditor()
        {
            ListBaseQuoteSet = new List<Character.QuoteSet>();
            DicAttackQuoteSetByRow = new Dictionary<DataGridViewRow, Character.QuoteSet>();
            QuoteMedia = new QuoteMediaEditor();
            InitializeComponent();

            AddQuoteCategory("Battle Start");
            AddQuoteCategory("Dodge");
            AddQuoteCategory("Damaged");
            AddQuoteCategory("Destroyed");
            AddQuoteCategory("Support Attack");
            AddQuoteCategory("Support Defend");

            QuoteMedia.Location = new System.Drawing.Point(6, groupBox3.ClientSize.Height);
            QuoteMedia.Width = groupBox3.ClientSize.Width - 12;
            groupBox3.Controls.Add(QuoteMedia);
            groupBox3.Height += 90;
            ClientSize = new System.Drawing.Size(ClientSize.Width, ClientSize.Height + 90);
        }

        public override EditorInfo[] LoadEditors()
        {
            return null;
        }

        private void AddQuoteCategory(string CategoryName)
        {
            lvBaseQuotes.Items.Add(new ListViewItem(CategoryName));
            ListBaseQuoteSet.Add(new Character.QuoteSet());
        }

        public Character.QuoteSet GetAttackQuotes(DataGridViewRow AttackRow)
        {
            if (!DicAttackQuoteSetByRow.TryGetValue(AttackRow, out Character.QuoteSet AttackQuotes))
            {
                AttackQuotes = new Character.QuoteSet();
                DicAttackQuoteSetByRow.Add(AttackRow, AttackQuotes);
            }

            return AttackQuotes;
        }

        private List<CharacterQuote> GetSelectedQuotes()
        {
            Character.QuoteSet SelectedQuoteSet;
            if (lvBaseQuotes.SelectedIndices.Count == 1)
            {
                SelectedQuoteSet = ListBaseQuoteSet[lvBaseQuotes.SelectedIndices[0]];
            }
            else if (dgvQuoteSets.CurrentRow != null && !dgvQuoteSets.CurrentRow.IsNewRow)
            {
                SelectedQuoteSet = GetAttackQuotes(dgvQuoteSets.CurrentRow);
            }
            else
            {
                return null;
            }

            if (lsVersusQuotes.SelectedIndex >= 1)
            {
                return SelectedQuoteSet.ListQuoteVersus;
            }

            return SelectedQuoteSet.ListQuote;
        }

        private void UpdateQuotes()
        {
            lstQuotes.Items.Clear();
            ShowSelectedQuote();
            List<CharacterQuote> ListSelectedQuote = GetSelectedQuotes();
            if (ListSelectedQuote != null)
            {
                foreach (CharacterQuote ListedQuote in ListSelectedQuote)
                {
                    lstQuotes.Items.Add(ListedQuote.Text);
                }
            }
        }

        private void ShowSelectedQuote()
        {
            EditedQuote = null;
            if (lstQuotes.SelectedIndex < 0)
            {
                txtQuoteEditor.Clear();
                txtPortraitPath.Clear();
                txtQuoteEditor.Enabled = false;
                QuoteMedia.SetQuote(null);
                return;
            }

            CharacterQuote SelectedQuote = GetSelectedQuotes()[lstQuotes.SelectedIndex];
            txtQuoteEditor.Text = SelectedQuote.Text;
            txtQuoteEditor.Enabled = true;
            txtPortraitPath.Text = SelectedQuote.PortraitPath;
            QuoteMedia.SetQuote(SelectedQuote);
            EditedQuote = SelectedQuote;
        }

        private void lvBaseQuotes_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lvBaseQuotes.SelectedIndices.Count == 1)
            {
                dgvQuoteSets.CurrentCell = null;
            }

            UpdateQuotes();
        }

        private void lsVersusQuotes_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateQuotes();
        }

        private void btnAddVersusQuote_Click(object sender, EventArgs e)
        {
            List<string> ListSelectedPilot = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathCharacters);
            if (ListSelectedPilot != null)
            {
                foreach (string SelectedPilotPath in ListSelectedPilot)
                {
                    if (string.IsNullOrEmpty(SelectedPilotPath))
                    {
                        continue;
                    }

                    string PilotPath = Path.GetRelativePath("Content/Deathmatch/Characters", SelectedPilotPath).Replace('\\', '/');
                    string PilotName = PilotPath.Substring(0, PilotPath.Length - Path.GetExtension(PilotPath).Length);
                    if (lsVersusQuotes.Items.Contains(PilotName))
                    {
                        MessageBox.Show("This pilot is already listed.\r\n" + PilotName);
                    }
                    else
                    {
                        lsVersusQuotes.Items.Add(PilotName);
                    }
                }
            }
        }

        private void btnDeleteVersusQuote_Click(object sender, EventArgs e)
        {
            if (lsVersusQuotes.SelectedIndex >= 1)
            {
                lsVersusQuotes.Items.RemoveAt(lsVersusQuotes.SelectedIndex);
            }
        }

        private void lstQuotes_SelectedIndexChanged(object sender, EventArgs e)
        {
            ShowSelectedQuote();
        }

        private void btnAddQuote_Click(object sender, EventArgs e)
        {
            List<CharacterQuote> ListSelectedQuote = GetSelectedQuotes();
            if (ListSelectedQuote != null)
            {
                CharacterQuote NewQuote = new CharacterQuote("New Quote");
                ListSelectedQuote.Add(NewQuote);
                lstQuotes.Items.Add(NewQuote.Text);
                lstQuotes.SelectedIndex = lstQuotes.Items.Count - 1;
            }
        }

        private void btnRemoveQuote_Click(object sender, EventArgs e)
        {
            if (lstQuotes.SelectedIndex >= 0)
            {
                int QuoteIndex = lstQuotes.SelectedIndex;
                GetSelectedQuotes().RemoveAt(QuoteIndex);
                lstQuotes.Items.RemoveAt(QuoteIndex);
                ShowSelectedQuote();
            }
        }

        private void txtQuoteEditor_TextChanged(object sender, EventArgs e)
        {
            if (EditedQuote != null)
            {
                EditedQuote.Text = txtQuoteEditor.Text;
                lstQuotes.Items[lstQuotes.SelectedIndex] = EditedQuote.Text;
            }
        }

        private void btnSelectPortrait_Click(object sender, EventArgs e)
        {
            if (EditedQuote != null)
            {
                List<string> ListSelectedPortrait = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathVisualNovelPortraits, "Select a portrait", false);
                if (ListSelectedPortrait != null && ListSelectedPortrait.Count > 0)
                {
                    string PortraitPath = Path.GetRelativePath("Content", ListSelectedPortrait[0]).Replace('\\', '/');
                    EditedQuote.PortraitPath = PortraitPath.Substring(0, PortraitPath.Length - Path.GetExtension(PortraitPath).Length);
                    txtPortraitPath.Text = EditedQuote.PortraitPath;
                }
            }
        }

        private void dgvQuoteSets_Click(object sender, EventArgs e)
        {
            if (lvBaseQuotes.SelectedItems.Count == 1)
            {
                lvBaseQuotes.SelectedItems[0].Selected = false;
            }
        }

        private void dgvQuoteSets_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            UpdateQuotes();
        }
    }
}
