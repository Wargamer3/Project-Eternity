using System;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A check box for a yes or no.
    /// </summary>
    public class CheckRow : FieldRow
    {
        private const int CheckRowHeight = 24;

        private readonly CheckBox chkValue;

        public CheckRow(string Title, string PropertyPath)
            : base(Title, PropertyPath)
        {
            chkValue = new CheckBox();
            chkValue.Text = Title;
            chkValue.CheckedChanged += chkValue_CheckedChanged;
        }

        public override int AddControls(GroupBox gbOwner, int RowTop, int FieldLeft, int FieldWidth)
        {
            AddField(gbOwner, chkValue, LabelLeft + 2, RowTop, FieldLeft + FieldWidth - LabelLeft - 2);
            return CheckRowHeight;
        }

        protected override void ShowValue(object ShownValue)
        {
            chkValue.Checked = ShownValue != null && (bool)ShownValue;
        }

        private void chkValue_CheckedChanged(object sender, EventArgs e)
        {
            if (!IsFilling)
            {
                ChangeValue(chkValue.Checked);
            }
        }
    }
}
