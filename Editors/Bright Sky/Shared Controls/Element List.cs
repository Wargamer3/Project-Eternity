using System;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A titled list of elements with its Add, Remove, Move Up and Move Down buttons. It shows one list of the edited file, or several as groups:
    /// Add then asks which one to add to.
    /// </summary>
    public class ElementList : GroupBox
    {
        private const string MissingText = " - not found";
        private const int ButtonWidth = 81;
        private const int ButtonHeight = 23;
        private const int ButtonSpacing = 6;
        private const int ButtonRowHeight = 29;
        private const int SearchHeight = 27;
        private const int SearchLabelWidth = 48;
        private const int ScrollBarSpace = 40;
        private const int MinimumListWidth = 200;

        private readonly ListView lvElement;
        private readonly Button btnAdd;
        private readonly Button btnRemove;
        private readonly Button btnMoveUp;
        private readonly Button btnMoveDown;
        private readonly ContextMenuStrip cmsAdd;
        private readonly TextBox txtSearch;
        private readonly List<ElementColumn> ListColumn;
        private readonly List<ElementSource> ListSource;
        private ElementRow ActiveRow;
        private bool IsFilling;

        /// <summary>
        /// The user selected an element, or came back to the list: its element is the one to edit.
        /// </summary>
        public event EventHandler ElementChosen;

        /// <summary>
        /// An element was added, removed or moved.
        /// </summary>
        public event EventHandler ListChanged;

        /// <summary>
        /// The selected line, or null. Kept here: a list on a tab not opened yet does not know its selection.
        /// </summary>
        public ElementRow SelectedRow
        {
            get
            {
                return ActiveRow;
            }
        }

        public ElementList(string Title, List<ElementColumn> ListColumn, bool IsOrdered, bool HasSearch)
        {
            this.ListColumn = ListColumn;
            ListSource = new List<ElementSource>();
            Text = Title;
            Dock = DockStyle.Left;
            Padding = new Padding(ButtonSpacing, 4, ButtonSpacing, ButtonSpacing);

            lvElement = new ListView();
            lvElement.Dock = DockStyle.Fill;
            lvElement.View = View.Details;
            lvElement.FullRowSelect = true;
            lvElement.HideSelection = false;
            lvElement.MultiSelect = false;
            lvElement.ShowItemToolTips = true;
            lvElement.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            int ListWidth = ScrollBarSpace;
            foreach (ElementColumn ActiveColumn in ListColumn)
            {
                lvElement.Columns.Add(ActiveColumn.Title, ActiveColumn.Width);
                ListWidth += ActiveColumn.Width;
            }

            Width = Math.Max(MinimumListWidth, ListWidth);
            Controls.Add(lvElement);

            Panel pnlButtons = new Panel();
            pnlButtons.Dock = DockStyle.Bottom;
            pnlButtons.Height = ButtonRowHeight;
            btnAdd = AddButton(pnlButtons, "Add", 0, 0);
            btnRemove = AddButton(pnlButtons, "Remove", 1, 0);
            btnMoveUp = AddButton(pnlButtons, "Move Up", 0, 1);
            btnMoveDown = AddButton(pnlButtons, "Move Down", 1, 1);
            btnMoveUp.Visible = IsOrdered;
            btnMoveDown.Visible = IsOrdered;
            if (IsOrdered)
            {
                pnlButtons.Height += ButtonRowHeight;
            }

            Controls.Add(pnlButtons);
            cmsAdd = new ContextMenuStrip();

            txtSearch = new TextBox();
            if (HasSearch)
            {
                AddSearch();
            }

            lvElement.SelectedIndexChanged += lvElement_SelectedIndexChanged;
            lvElement.Enter += lvElement_Enter;
            btnAdd.Click += btnAdd_Click;
            btnRemove.Click += btnRemove_Click;
            btnMoveUp.Click += btnMoveUp_Click;
            btnMoveDown.Click += btnMoveDown_Click;
            txtSearch.TextChanged += txtSearch_TextChanged;
        }

        private static Button AddButton(Panel pnlButtons, string Title, int Column, int Row)
        {
            Button NewButton = new Button();
            NewButton.Text = Title;
            NewButton.Location = new Point(Column * (ButtonWidth + ButtonSpacing), ButtonSpacing + Row * ButtonRowHeight);
            NewButton.Size = new Size(ButtonWidth, ButtonHeight);
            NewButton.UseVisualStyleBackColor = true;
            pnlButtons.Controls.Add(NewButton);
            return NewButton;
        }

        private void AddSearch()
        {
            Panel pnlSearch = new Panel();
            pnlSearch.Dock = DockStyle.Top;
            pnlSearch.Size = new Size(Width, SearchHeight);

            Label lblSearch = new Label();
            lblSearch.Text = "Search:";
            lblSearch.TextAlign = ContentAlignment.MiddleLeft;
            lblSearch.Size = new Size(SearchLabelWidth, txtSearch.Height);
            pnlSearch.Controls.Add(lblSearch);

            txtSearch.Location = new Point(SearchLabelWidth, 0);
            txtSearch.Width = pnlSearch.Width - SearchLabelWidth;
            txtSearch.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            pnlSearch.Controls.Add(txtSearch);
            Controls.Add(pnlSearch);
        }

        /// <summary>
        /// Shows other lists, the first element selected.
        /// </summary>
        public void SetSources(List<ElementSource> ListNewSource)
        {
            ListSource.Clear();
            ListSource.AddRange(ListNewSource);

            cmsAdd.Items.Clear();
            foreach (ElementSource ActiveSource in ListSource)
            {
                if (!ActiveSource.IsFixed)
                {
                    ToolStripItem AddItem = cmsAdd.Items.Add(ActiveSource.GroupName);
                    AddItem.Tag = ActiveSource;
                    AddItem.Click += tsmAddTo_Click;
                }
            }

            FillRows(null, 0);
        }

        /// <summary>
        /// How many elements the lists hold, searched or not.
        /// </summary>
        public int GetElementCount()
        {
            int ElementCount = 0;
            foreach (ElementSource ActiveSource in ListSource)
            {
                ElementCount += ActiveSource.ListElement.Count;
            }

            return ElementCount;
        }

        /// <summary>
        /// Writes the lines again after their elements changed.
        /// </summary>
        public void RefreshRows()
        {
            lvElement.BeginUpdate();
            foreach (ListViewItem ActiveItem in lvElement.Items)
            {
                FillCells(ActiveItem);
            }

            lvElement.EndUpdate();
        }

        /// <summary>
        /// Makes the lines again and selects an element, or the nearest one left in its list; the first line without a list.
        /// </summary>
        private void FillRows(ElementSource SelectedSource, int SelectedIndex)
        {
            IsFilling = true;
            lvElement.BeginUpdate();
            lvElement.Items.Clear();
            lvElement.Groups.Clear();
            lvElement.ShowGroups = ListSource.Count > 1;

            ListViewItem SelectedItem = null;
            foreach (ElementSource ActiveSource in ListSource)
            {
                ListViewGroup SourceGroup = new ListViewGroup(ActiveSource.GroupName);
                lvElement.Groups.Add(SourceGroup);
                for (int E = 0; E < ActiveSource.ListElement.Count; ++E)
                {
                    ListViewItem NewItem = new ListViewItem(new string[ListColumn.Count]);
                    NewItem.Tag = new ElementRow(ActiveSource, E);
                    NewItem.Group = SourceGroup;
                    FillCells(NewItem);
                    if (!IsFound(NewItem))
                    {
                        continue;
                    }

                    lvElement.Items.Add(NewItem);
                    if (SelectedItem == null || (ActiveSource == SelectedSource && E <= SelectedIndex))
                    {
                        SelectedItem = NewItem;
                    }
                }
            }

            ActiveRow = null;
            if (SelectedItem != null)
            {
                ActiveRow = (ElementRow)SelectedItem.Tag;
                SelectedItem.Selected = true;
                SelectedItem.Focused = true;
            }

            lvElement.EndUpdate();
            if (SelectedItem != null)
            {
                SelectedItem.EnsureVisible();
            }

            IsFilling = false;
            UpdateButtons();
        }

        private void FillCells(ListViewItem FilledItem)
        {
            ElementRow FilledRow = (ElementRow)FilledItem.Tag;
            for (int C = 0; C < ListColumn.Count; ++C)
            {
                FilledItem.SubItems[C].Text = ListColumn[C].GetText(FilledRow.ShownObject, FilledRow.ElementIndex);
            }

            if (FilledRow.Source.IsMissing(FilledRow.ShownObject))
            {
                FilledItem.ForeColor = Color.Red;
                FilledItem.SubItems[ListColumn.Count - 1].Text += MissingText;
            }
            else
            {
                FilledItem.ForeColor = Color.Empty;
            }

            FilledItem.ToolTipText = FilledItem.SubItems[ListColumn.Count - 1].Text;
        }

        private bool IsFound(ListViewItem CheckedItem)
        {
            foreach (ListViewItem.ListViewSubItem ActiveCell in CheckedItem.SubItems)
            {
                if (ActiveCell.Text.Contains(txtSearch.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private void UpdateButtons()
        {
            bool IsMovable = ActiveRow != null && !ActiveRow.Source.IsFixed;
            btnAdd.Enabled = cmsAdd.Items.Count > 0;
            btnRemove.Enabled = IsMovable;
            btnMoveUp.Enabled = IsMovable && txtSearch.Text.Length == 0 && ActiveRow.ElementIndex > 0;
            btnMoveDown.Enabled = IsMovable && txtSearch.Text.Length == 0 && ActiveRow.ElementIndex < ActiveRow.Source.ListElement.Count - 1;
        }

        /// <summary>
        /// Adds an element after the selected one, or at the end of a list without the selection.
        /// </summary>
        private void AddElement(ElementSource ChangedSource)
        {
            int AddedIndex = ChangedSource.ListElement.Count;
            if (ActiveRow != null && ActiveRow.Source == ChangedSource)
            {
                AddedIndex = ActiveRow.ElementIndex + 1;
            }

            // The new element would not be found.
            txtSearch.Clear();
            ChangedSource.ListElement.Insert(AddedIndex, ChangedSource.CreateElement());
            ShowChangedList(ChangedSource, AddedIndex);
        }

        private void MoveElement(int Distance)
        {
            ElementRow MovedRow = ActiveRow;
            object MovedElement = MovedRow.Source.ListElement[MovedRow.ElementIndex];
            MovedRow.Source.ListElement.RemoveAt(MovedRow.ElementIndex);
            MovedRow.Source.ListElement.Insert(MovedRow.ElementIndex + Distance, MovedElement);
            ShowChangedList(MovedRow.Source, MovedRow.ElementIndex + Distance);
        }

        private void ShowChangedList(ElementSource ChangedSource, int SelectedIndex)
        {
            FillRows(ChangedSource, SelectedIndex);
            if (ListChanged != null)
            {
                ListChanged(this, EventArgs.Empty);
            }

            ChooseElement();
        }

        private void ChooseElement()
        {
            if (ElementChosen != null)
            {
                ElementChosen(this, EventArgs.Empty);
            }
        }

        private void lvElement_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (IsFilling)
            {
                return;
            }

            // The list first tells that the old line is left, then that the new one is selected.
            ActiveRow = null;
            if (lvElement.SelectedItems.Count > 0)
            {
                ActiveRow = (ElementRow)lvElement.SelectedItems[0].Tag;
                ChooseElement();
            }

            UpdateButtons();
        }

        private void lvElement_Enter(object sender, EventArgs e)
        {
            if (ActiveRow != null)
            {
                ChooseElement();
            }
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (cmsAdd.Items.Count == 1)
            {
                AddElement((ElementSource)cmsAdd.Items[0].Tag);
                return;
            }

            cmsAdd.Show(btnAdd, new Point(0, btnAdd.Height));
        }

        private void tsmAddTo_Click(object sender, EventArgs e)
        {
            AddElement((ElementSource)((ToolStripItem)sender).Tag);
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            ElementRow RemovedRow = ActiveRow;
            RemovedRow.Source.ListElement.RemoveAt(RemovedRow.ElementIndex);
            ShowChangedList(RemovedRow.Source, RemovedRow.ElementIndex);
        }

        private void btnMoveUp_Click(object sender, EventArgs e)
        {
            MoveElement(-1);
        }

        private void btnMoveDown_Click(object sender, EventArgs e)
        {
            MoveElement(1);
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            FillRows(null, 0);
            ChooseElement();
        }
    }
}
