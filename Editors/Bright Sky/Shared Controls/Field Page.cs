using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A tab with fields for some of the edited file's own values.
    /// </summary>
    public class FieldPage : TabPage
    {
        private const int PageMargin = 6;

        private readonly FieldPanel pnlFields;
        private readonly HelpLabel lblHelp;

        public FieldPage(string Title, FieldPanel pnlFields, object EditedObject)
        {
            this.pnlFields = pnlFields;
            Text = Title;
            Padding = new Padding(PageMargin);
            UseVisualStyleBackColor = true;

            lblHelp = new HelpLabel();
            Controls.Add(pnlFields);
            Controls.Add(lblHelp);
            pnlFields.FieldEntered += pnlFields_FieldEntered;
            pnlFields.SetObject(EditedObject);
        }

        public List<string> GetPropertyNames()
        {
            return pnlFields.GetPropertyNames();
        }

        private void pnlFields_FieldEntered(object sender, EventArgs e)
        {
            FieldRow EnteredRow = (FieldRow)sender;
            lblHelp.Describe(EnteredRow.Title, EnteredRow.GetDescription());
        }
    }
}
