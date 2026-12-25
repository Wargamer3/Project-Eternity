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
        public const int UsualTextHeight = 60;
        private const int TextSpacing = 6;
        private const int ButtonWidth = 44;
        private const int ButtonHeight = 23;
        private const int ButtonSpacing = 6;

        private readonly TextBox txtValue;
        private readonly ContentFile NamedFile;
        private readonly int TextHeight;

        /// <summary>
        /// The named file is null for a text that is not picked, the height 0 for one on a single line.
        /// </summary>
        public TextRow(string Title, string PropertyPath, int TextHeight, ContentFile NamedFile)
            : base(Title, PropertyPath)
        {
            this.NamedFile = NamedFile;
            txtValue = new TextBox();
            this.TextHeight = TextHeight;
            txtValue.Multiline = TextHeight > 0;
            txtValue.AcceptsReturn = TextHeight > 0;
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
                txtValue.Height = TextHeight;
                return TextHeight + TextSpacing;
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
