using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A field with a drop-down: the values of an enumeration, or those the property's converter lists, such as the monsters of the content.
    /// </summary>
    public class ChoiceRow : FieldRow
    {
        private const int DropDownRowCount = 20;

        private readonly ComboBox cboValue;
        private readonly TypeConverter ValueConverter;

        public ChoiceRow(string Title, string PropertyPath, TypeConverter ValueConverter)
            : base(Title, PropertyPath)
        {
            this.ValueConverter = ValueConverter;
            cboValue = new ComboBox();
            cboValue.MaxDropDownItems = DropDownRowCount;
            if (ValueConverter.GetStandardValuesExclusive())
            {
                cboValue.DropDownStyle = ComboBoxStyle.DropDownList;
                FillChoices(null);
            }
            else
            {
                cboValue.DropDown += cboValue_DropDown;
                cboValue.Validating += cboValue_Validating;
            }

            cboValue.SelectionChangeCommitted += cboValue_SelectionChangeCommitted;
        }

        public override int AddControls(GroupBox gbOwner, int RowTop, int FieldLeft, int FieldWidth)
        {
            AddLabel(gbOwner, RowTop);
            AddField(gbOwner, cboValue, FieldLeft, RowTop, FieldWidth);
            return RowHeight;
        }

        protected override void ShowValue(object ShownValue)
        {
            if (ShownValue == null)
            {
                cboValue.SelectedIndex = -1;
                cboValue.Text = string.Empty;
                return;
            }

            string ShownText = ValueConverter.ConvertToString(CreateContext(), ShownValue);
            if (cboValue.DropDownStyle == ComboBoxStyle.DropDownList)
            {
                cboValue.SelectedItem = ShownText;
            }
            else
            {
                cboValue.Text = ShownText;
            }
        }

        private FieldContext CreateContext()
        {
            return new FieldContext(GetPropertyOwner(), GetProperty());
        }

        private void FillChoices(FieldContext Context)
        {
            cboValue.Items.Clear();
            foreach (object ActiveValue in ValueConverter.GetStandardValues(Context))
            {
                cboValue.Items.Add(ValueConverter.ConvertToString(Context, ActiveValue));
            }
        }

        private void ReadText(string ChosenText)
        {
            FieldContext Context = CreateContext();
            if (ValueConverter.IsValid(Context, ChosenText))
            {
                ChangeValue(ValueConverter.ConvertFromString(Context, ChosenText));
            }

            // A text that means nothing gives the value back; a number gets its name.
            RefreshValue();
        }

        /// <summary>
        /// The choices can depend on the edited object and on the files there are.
        /// </summary>
        private void cboValue_DropDown(object sender, EventArgs e)
        {
            string EnteredText = cboValue.Text;
            FillChoices(CreateContext());
            cboValue.Text = EnteredText;
        }

        private void cboValue_SelectionChangeCommitted(object sender, EventArgs e)
        {
            ReadText((string)cboValue.SelectedItem);
        }

        private void cboValue_Validating(object sender, CancelEventArgs e)
        {
            ReadText(cboValue.Text);
        }
    }
}
