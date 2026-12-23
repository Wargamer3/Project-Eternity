using System;
using System.Collections;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A small list of plain values with its Add and Remove buttons. It takes the whole width of its group, whose title names it.
    /// </summary>
    public abstract class ValueListRow : FieldRow
    {
        private const int ListHeight = 95;
        private const int ButtonWidth = 80;
        private const int ButtonHeight = 23;
        private const int ButtonSpacing = 6;

        private readonly ListBox lstValue;
        private readonly Button btnAdd;
        private readonly Button btnRemove;

        protected int SelectedIndex
        {
            get
            {
                return lstValue.SelectedIndex;
            }
        }

        protected ValueListRow(string Title, string PropertyPath)
            : base(Title, PropertyPath)
        {
            lstValue = new ListBox();
            lstValue.IntegralHeight = false;
            lstValue.SelectedIndexChanged += lstValue_SelectedIndexChanged;
            btnAdd = CreateButton("Add");
            btnAdd.Click += btnAdd_Click;
            btnRemove = CreateButton("Remove");
            btnRemove.Click += btnRemove_Click;
        }

        public override int AddControls(GroupBox gbOwner, int RowTop, int FieldLeft, int FieldWidth)
        {
            int ButtonLeft = FieldLeft + FieldWidth - ButtonWidth;
            AddField(gbOwner, lstValue, LabelLeft, RowTop, ButtonLeft - ButtonSpacing - LabelLeft);
            lstValue.Height = ListHeight;
            AddField(gbOwner, btnAdd, ButtonLeft, RowTop, ButtonWidth);
            AddField(gbOwner, btnRemove, ButtonLeft, RowTop + ButtonHeight + ButtonSpacing, ButtonWidth);
            return ListHeight + ButtonSpacing;
        }

        /// <summary>
        /// The value Add puts in the list, or null for none.
        /// </summary>
        protected abstract object CreateValue();

        /// <summary>
        /// Another line of the list is selected, or none.
        /// </summary>
        protected abstract void ShowSelectedValue();

        protected override void ShowValue(object ShownValue)
        {
            int ShownIndex = lstValue.SelectedIndex;
            lstValue.Items.Clear();
            if (ShownValue != null)
            {
                foreach (object ActiveValue in (IList)ShownValue)
                {
                    lstValue.Items.Add(ActiveValue);
                }
            }

            lstValue.SelectedIndex = Math.Min(Math.Max(ShownIndex, 0), lstValue.Items.Count - 1);
            btnRemove.Enabled = lstValue.Items.Count > 0;
            ShowSelectedValue();
        }

        private static Button CreateButton(string Title)
        {
            Button NewButton = new Button();
            NewButton.Text = Title;
            NewButton.Height = ButtonHeight;
            NewButton.UseVisualStyleBackColor = true;
            return NewButton;
        }

        private void lstValue_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!IsFilling)
            {
                IsFilling = true;
                ShowSelectedValue();
                IsFilling = false;
            }
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            object AddedValue = CreateValue();
            if (AddedValue == null)
            {
                return;
            }

            int AddedIndex = lstValue.SelectedIndex + 1;
            GetList().Insert(AddedIndex, AddedValue);
            RefreshValue();
            lstValue.SelectedIndex = AddedIndex;
            TellChanged();
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            GetList().RemoveAt(lstValue.SelectedIndex);
            RefreshValue();
            TellChanged();
        }
    }
}
