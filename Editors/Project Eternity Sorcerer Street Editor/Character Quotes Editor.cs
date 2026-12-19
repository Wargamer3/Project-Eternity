using System;
using System.Collections.Generic;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.AnimationScreen;
using QuoteSet = ProjectEternity.GameScreens.SorcererStreetScreen.QuoteSet;
using ProjectEternity.Core.Characters;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.Editors.SorcererStreetCharacterEditor
{
    public partial class CharacterQuotesEditor : BaseEditor
    {
        private enum ItemSelectionChoices { Pilot, Portrait };

        private ItemSelectionChoices ItemSelectionChoice;

        public readonly List<QuoteSet> ListBaseQuoteSet;
        private readonly QuoteMediaEditor QuoteMedia;

        public CharacterQuotesEditor()
        {
            QuoteMedia = new QuoteMediaEditor();
            InitializeComponent();
            QuoteMedia.Location = new System.Drawing.Point(6, gbQuoteEditor.ClientSize.Height);
            QuoteMedia.Width = gbQuoteEditor.ClientSize.Width - 12;
            gbQuoteEditor.Controls.Add(QuoteMedia);
            gbQuoteEditor.Height += 90;
            ClientSize = new System.Drawing.Size(ClientSize.Width, ClientSize.Height + 90);
            ListBaseQuoteSet = new List<QuoteSet>();

            AddQuoteCategory("Introduction");
            AddQuoteCategory("Alliance Introduction");
            AddQuoteCategory("Banter");
            AddQuoteCategory("Alliance Banter");
            AddQuoteCategory("Winning Banter");
            AddQuoteCategory("Winning Alliance Banter");
            AddQuoteCategory("Losing Banter");
            AddQuoteCategory("Major Losing Banter");
            AddQuoteCategory("Losing Alliance Banter");
            AddQuoteCategory("Territory claiming");
            AddQuoteCategory("Small chain");
            AddQuoteCategory("Large chain");
            AddQuoteCategory("Territory Level Up");
            AddQuoteCategory("Territory High Level Up");
            AddQuoteCategory("Successful Invasion");
            AddQuoteCategory("Failed Invasion");
            AddQuoteCategory("Successful Defense");
            AddQuoteCategory("Failed Defense");
            AddQuoteCategory("Small Money Loss");
            AddQuoteCategory("Medium Money Loss");
            AddQuoteCategory("Large Money Loss");
            AddQuoteCategory("Small Money Gains");
            AddQuoteCategory("Big Money Gains");
            AddQuoteCategory("Opponent Achieve Objective");
            AddQuoteCategory("Opponent Achieve Objective Alliance");
            AddQuoteCategory("Achieve Objective");
            AddQuoteCategory("Achieve Objective Alliance");
            AddQuoteCategory("Won the match");
            AddQuoteCategory("Won Alliance match");
            AddQuoteCategory("Medium Money Gains");
        }

        public override EditorInfo[] LoadEditors()
        {
            return null;
        }

        private void AddQuoteCategory(string CategoryName)
        {
            lvBaseQuotes.Items.Add(new ListViewItem(CategoryName));
            ListBaseQuoteSet.Add(new QuoteSet());
        }

        private void lvBaseQuotes_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateQuotes();
        }

        private void UpdateQuotes()
        {
            lstQuotes.Items.Clear();

            txtQuoteEditor.Text = "";
            txtQuoteEditor.Enabled = false;

            if (lvBaseQuotes.SelectedIndices.Count == 1)
            {
                int MapIndex = Math.Max(0, lsMapQuotes.SelectedIndex);
                int VersusIndex = Math.Max(0, lsVersusQuotes.SelectedIndex);

                lstQuotes.Items.Clear();

                txtQuoteEditor.Text = "";
                txtQuoteEditor.Enabled = false;

                QuoteSet BaseQuote = ListBaseQuoteSet[lvBaseQuotes.SelectedIndices[0]];

                for (int I = 0; I < BaseQuote.ListMapQuote[MapIndex].ListQuoteVersus[VersusIndex].ListQuote.Count; I++)
                {
                    lstQuotes.Items.Add(BaseQuote.ListMapQuote[MapIndex].ListQuoteVersus[VersusIndex].ListQuote[I].Text);
                }
            }
        }

        #region Versus Quotes

        private void lsVersusQuotes_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateQuotes();
        }

        private void btnAddVersusQuote_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Pilot;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathCharacters));
        }

        private void btnDeleteVersusQuote_Click(object sender, EventArgs e)
        {
            if (lsVersusQuotes.SelectedIndex >= 1)
            {
                lsVersusQuotes.Items.RemoveAt(lsVersusQuotes.SelectedIndex);
            }
        }

        #endregion

        #region Quote interaction

        private void lstQuotes_SelectedIndexChanged(object sender, EventArgs e)
        {
            QuoteMedia.SetQuote(null);
            txtPortraitPath.Clear();
            if (lstQuotes.SelectedIndex >= 0)
            {
                int MapIndex = Math.Max(0, lsMapQuotes.SelectedIndex);
                int VersusIndex = Math.Max(0, lsVersusQuotes.SelectedIndex);
                QuoteSet BaseQuote = ListBaseQuoteSet[lvBaseQuotes.SelectedIndices[0]];
                CharacterQuote SelectedQuote = BaseQuote.ListMapQuote[MapIndex].ListQuoteVersus[VersusIndex].ListQuote[lstQuotes.SelectedIndex];
                txtQuoteEditor.Enabled = true;
                txtQuoteEditor.Text = SelectedQuote.Text;
                txtPortraitPath.Text = SelectedQuote.PortraitPath;
                QuoteMedia.SetQuote(SelectedQuote);
            }
        }

        private void btnAddQuote_Click(object sender, EventArgs e)
        {
            if (lvBaseQuotes.SelectedIndices.Count == 1)
            {
                int MapIndex = Math.Max(0, lsMapQuotes.SelectedIndex);
                int VersusIndex = Math.Max(0, lsVersusQuotes.SelectedIndex);
                QuoteSet BaseQuote = ListBaseQuoteSet[lvBaseQuotes.SelectedIndices[0]];

                lstQuotes.Items.Add("New Quote");
                BaseQuote.ListMapQuote[MapIndex].ListQuoteVersus[VersusIndex].ListQuote.Add(new CharacterQuote("New Quote"));
                lstQuotes.SelectedIndex = lstQuotes.Items.Count - 1;
            }
        }

        private void btnAddBatchQuote_Click(object sender, EventArgs e)
        {
            if (lvBaseQuotes.SelectedIndices.Count == 1)
            {
                int MapIndex = Math.Max(0, lsMapQuotes.SelectedIndex);
                int VersusIndex = Math.Max(0, lsVersusQuotes.SelectedIndex);
                QuoteSet BaseQuote = ListBaseQuoteSet[lvBaseQuotes.SelectedIndices[0]];

                BatchQuoteForm AddBatchQuoteForm = new BatchQuoteForm();
                if (AddBatchQuoteForm.ShowDialog() == DialogResult.OK)
                {
                    foreach (string ActiveLine in AddBatchQuoteForm.txtQuotesToAdd.Lines)
                    {
                        lstQuotes.Items.Add(ActiveLine);
                        BaseQuote.ListMapQuote[MapIndex].ListQuoteVersus[VersusIndex].ListQuote.Add(new CharacterQuote(ActiveLine));
                    }

                    lstQuotes.SelectedIndex = lstQuotes.Items.Count - 1;
                }
            }
        }

        private void btnRemoveQuote_Click(object sender, EventArgs e)
        {
            if (lvBaseQuotes.SelectedIndices.Count == 1 && lstQuotes.SelectedIndex >= 0)
            {
                int MapIndex = Math.Max(0, lsMapQuotes.SelectedIndex);
                int VersusIndex = Math.Max(0, lsVersusQuotes.SelectedIndex);
                QuoteSet BaseQuote = ListBaseQuoteSet[lvBaseQuotes.SelectedIndices[0]];

                BaseQuote.ListMapQuote[MapIndex].ListQuoteVersus[VersusIndex].ListQuote.RemoveAt(lstQuotes.SelectedIndex);
                lstQuotes.Items.RemoveAt(lstQuotes.SelectedIndex);
            }
        }

        private void txtQuoteEditor_TextChanged(object sender, EventArgs e)
        {
            if (lvBaseQuotes.SelectedIndices.Count == 1 && lstQuotes.SelectedIndex >= 0)
            {
                int MapIndex = Math.Max(0, lsMapQuotes.SelectedIndex);
                int VersusIndex = Math.Max(0, lsVersusQuotes.SelectedIndex);
                QuoteSet BaseQuote = ListBaseQuoteSet[lvBaseQuotes.SelectedIndices[0]];

                lstQuotes.Items[lstQuotes.SelectedIndex] = txtQuoteEditor.Text;
                BaseQuote.ListMapQuote[MapIndex].ListQuoteVersus[VersusIndex].ListQuote[lstQuotes.SelectedIndex].Text = txtQuoteEditor.Text;
            }
        }

        #endregion

        private void btnSelectPortrait_Click(object sender, EventArgs e)
        {
            if (lstQuotes.SelectedIndex >= 0)
            {
                ItemSelectionChoice = ItemSelectionChoices.Portrait;
                ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathVisualNovelPortraits));
            }
        }

        private void btnAddVersusQuote_Click_1(object sender, EventArgs e)
        {

        }

        protected void ListMenuItemsSelected(List<string> Items)
        {
            if (Items == null)
            {
                return;
            }

            string Name;
            for (int I = 0; I < Items.Count; I++)
            {
                switch (ItemSelectionChoice)
                {
                    case ItemSelectionChoices.Pilot:
                        Name = Items[I].Substring(0, Items[0].Length - 4).Substring(Items[0].LastIndexOf("Characters") + 11);
                        if (Name != null)
                        {
                            if (lsVersusQuotes.Items.Contains(Name))
                            {
                                MessageBox.Show("This pilot is already listed.\r\n" + Name);
                                return;
                            }

                            lsVersusQuotes.Items.Add(Name);
                        }

                        break;

                    case ItemSelectionChoices.Portrait:
                        Name = System.IO.Path.ChangeExtension(Items[I].Substring(8), null);
                        QuoteSet BaseQuotes = ListBaseQuoteSet[lvBaseQuotes.SelectedIndices[0]];
                        int MapIndex = Math.Max(0, lsMapQuotes.SelectedIndex);
                        int OpponentIndex = Math.Max(0, lsVersusQuotes.SelectedIndex);
                        QuoteSetVersus OpponentQuotes = BaseQuotes.ListMapQuote[MapIndex].ListQuoteVersus[OpponentIndex];
                        OpponentQuotes.ListQuote[lstQuotes.SelectedIndex].PortraitPath = Name;
                        txtPortraitPath.Text = Name;
                        break;
                }
            }
        }
    }
}
