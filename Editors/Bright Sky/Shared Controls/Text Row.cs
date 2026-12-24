using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A field for a text, with a Set button when the text names a file.
    /// </summary>
    public class TextRow : FieldRow
    {
        private const int LongTextHeight = 60;
        private const int LongRowHeight = 66;
        private const int ButtonWidth = 44;
        private const int ButtonHeight = 23;
        private const int ButtonSpacing = 6;

        private readonly TextBox txtValue;
        private readonly ContentFile NamedFile;

        /// <summary>
        /// The named file is null for a text that is not picked.
        /// </summary>
        public TextRow(string Title, string PropertyPath, bool IsLongText, ContentFile NamedFile)
            : base(Title, PropertyPath)
        {
            this.NamedFile = NamedFile;
            txtValue = new TextBox();
            txtValue.Multiline = IsLongText;
            txtValue.AcceptsReturn = IsLongText;
            txtValue.Validating += txtValue_Validating;
        }

        public override int AddControls(GroupBox gbOwner, int RowTop, int FieldLeft, int FieldWidth)
        {
            AddLabel(gbOwner, RowTop);
            if (NamedFile != null)
            {
                Button btnSet = new Button();
                btnSet.Text = "Set";
                btnSet.Height = ButtonHeight;
                btnSet.UseVisualStyleBackColor = true;
                btnSet.Click += btnSet_Click;
                AddField(gbOwner, txtValue, FieldLeft, RowTop, FieldWidth - ButtonWidth - ButtonSpacing);
                AddField(gbOwner, btnSet, FieldLeft + FieldWidth - ButtonWidth, RowTop, ButtonWidth);
                return RowHeight;
            }

            AddField(gbOwner, txtValue, FieldLeft, RowTop, FieldWidth);
            if (txtValue.Multiline)
            {
                txtValue.Height = LongTextHeight;
                return LongRowHeight;
            }

            return RowHeight;
        }

        protected override void ShowValue(object ShownValue)
        {
            if (ShownValue == null)
            {
                txtValue.Text = string.Empty;
                return;
            }

            txtValue.Text = GetShownText((string)ShownValue);
        }

        /// <summary>
        /// The text box only breaks a line on both characters, the game's texts on the second one alone.
        /// </summary>
        private string GetShownText(string GameText)
        {
            return GameText.Replace("\n", Environment.NewLine);
        }

        private void txtValue_Validating(object sender, CancelEventArgs e)
        {
            string EditedText = GetValue() as string;

            // Leaving a text as it was must not change it.
            if (EditedText != null && GetShownText(EditedText) != txtValue.Text)
            {
                ChangeValue(txtValue.Text.Replace(Environment.NewLine, "\n"));
            }
        }

        private void btnSet_Click(object sender, EventArgs e)
        {
            string PickedPath = NamedFile.PickPath();
            if (PickedPath != null)
            {
                txtValue.Text = PickedPath;
                ChangeValue(PickedPath);
            }
        }
    }
}
