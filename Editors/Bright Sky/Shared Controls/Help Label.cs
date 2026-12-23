using System.Drawing;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// The box at the bottom of a page that describes the field the user is on.
    /// </summary>
    public class HelpLabel : Label
    {
        private const string FirstText = "Click a field to see what it does.";
        private const int HelpHeight = 54;

        public HelpLabel()
        {
            Dock = DockStyle.Bottom;
            Height = HelpHeight;
            BorderStyle = BorderStyle.FixedSingle;
            BackColor = SystemColors.ControlLightLight;
            Padding = new Padding(4, 2, 4, 2);
            Text = FirstText;
        }

        public void Describe(string Title, string Description)
        {
            Text = Title + ": " + Description;
        }
    }
}
