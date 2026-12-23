using System;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A list of whole numbers, with a field under it for the selected one.
    /// </summary>
    public class NumberListRow : ValueListRow
    {
        private readonly NumberBox txtNumber;

        public NumberListRow(string Title, string PropertyPath)
            : base(Title, PropertyPath)
        {
            txtNumber = new NumberBox(typeof(int));
            txtNumber.ValueChanged += txtNumber_ValueChanged;
        }

        public override int AddControls(GroupBox gbOwner, int RowTop, int FieldLeft, int FieldWidth)
        {
            int ListHeight = base.AddControls(gbOwner, RowTop, FieldLeft, FieldWidth);
            AddField(gbOwner, txtNumber, LabelLeft, RowTop + ListHeight, NumberRow.NumberWidth);
            return ListHeight + RowHeight;
        }

        protected override object CreateValue()
        {
            return 0;
        }

        protected override void ShowSelectedValue()
        {
            txtNumber.Enabled = SelectedIndex >= 0;
            if (SelectedIndex >= 0)
            {
                txtNumber.ShowNumber(GetList()[SelectedIndex]);
            }
            else
            {
                txtNumber.ShowNumber(0);
            }
        }

        private void txtNumber_ValueChanged(object sender, EventArgs e)
        {
            if (IsFilling || SelectedIndex < 0)
            {
                return;
            }

            GetList()[SelectedIndex] = txtNumber.GetNumber();
            RefreshValue();
            TellChanged();
        }
    }
}
