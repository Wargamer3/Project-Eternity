using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A tab with a property grid of some of the edited file's own values: those of a few categories, or all those without a field.
    /// </summary>
    public class PropertyPage : TabPage
    {
        private const string OtherTitle = "Other values";
        private const int PageMargin = 6;

        private readonly PropertyView ShownView;

        public PropertyPage(string Title, object EditedObject, List<string> ListCategory, List<string> ListHiddenProperty)
        {
            ShownView = new PropertyView(EditedObject, ListCategory, ListHiddenProperty);
            Text = Title;
            Padding = new Padding(PageMargin);
            UseVisualStyleBackColor = true;

            PropertyGrid pgFile = new PropertyGrid();
            pgFile.Dock = DockStyle.Fill;
            pgFile.SelectedObject = ShownView;
            Controls.Add(pgFile);
        }

        /// <summary>
        /// Adds a last tab with the values no other tab shows, so that one added to the game's data later can be edited before it has its field.
        /// Dark Cloud 2's values are there too.
        /// </summary>
        public static void AddOtherPage(TabControl tcPages, object EditedObject, List<string> ListShownProperty)
        {
            PropertyPage OtherPage = new PropertyPage(OtherTitle, EditedObject, new List<string>(), ListShownProperty);
            if (OtherPage.GetPropertyNames().Count > 0)
            {
                tcPages.TabPages.Add(OtherPage);
            }
        }

        public List<string> GetPropertyNames()
        {
            List<string> ListPropertyName = new List<string>();
            foreach (PropertyDescriptor ActiveProperty in ShownView.GetProperties())
            {
                ListPropertyName.Add(ActiveProperty.Name);
            }

            return ListPropertyName;
        }
    }
}
