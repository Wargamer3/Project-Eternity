using System;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A field for a number.
    /// </summary>
    public class NumberRow : FieldRow
    {
        public const int NumberWidth = 80;

        private readonly NumberBox txtNumber;

        public NumberRow(string Title, string PropertyPath, Type NumberType)
            : base(Title, PropertyPath)
        {
            txtNumber = new NumberBox(NumberType);
            txtNumber.ValueChanged += txtNumber_ValueChanged;
        }

        public override int AddControls(GroupBox gbOwner, int RowTop, int FieldLeft, int FieldWidth)
        {
            AddLabel(gbOwner, RowTop);
            AddField(gbOwner, txtNumber, FieldLeft, RowTop, Math.Min(FieldWidth, NumberWidth));
            return RowHeight;
        }

        protected override void ShowValue(object ShownValue)
        {
            if (ShownValue == null)
            {
                txtNumber.ShowNumber(0);
                return;
            }

            txtNumber.ShowNumber(ShownValue);
        }

        private void txtNumber_ValueChanged(object sender, EventArgs e)
        {
            if (!IsFilling)
            {
                ChangeValue(txtNumber.GetNumber());
            }
        }
    }
}
