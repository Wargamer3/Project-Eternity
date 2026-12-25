using System;
using System.Drawing;
using System.Windows.Forms;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// A name, a percentage and a bar to change it with.
    /// </summary>
    public sealed class SceneSliderRow : Panel
    {
        private readonly Label Caption;
        private readonly TrackBar ShareBar;
        private readonly string CaptionText;

        // From 0 to 1.
        public float Share { get; private set; }
        public event EventHandler ShareEdited;
        public event EventHandler SharePlaced;

        // Whether the mouse holds the bar.
        public bool Holding
        {
            get
            {
                return ShareBar.Capture;
            }
        }

        public SceneSliderRow(string CaptionText)
        {
            this.CaptionText = CaptionText;
            Size = new Size(176, 44);
            Caption = new Label();
            Caption.AutoSize = true;
            Caption.Location = new Point(0, 2);
            ShareBar = new TrackBar();
            ShareBar.AutoSize = false;
            ShareBar.TickStyle = TickStyle.None;
            ShareBar.Maximum = 100;
            ShareBar.SmallChange = 1;
            ShareBar.LargeChange = 10;
            ShareBar.Location = new Point(0, 19);
            ShareBar.Size = new Size(Width - 4, 24);
            ShareBar.Scroll += ChangeShare;
            ShareBar.MouseUp += PlaceShare;
            Controls.Add(Caption);
            Controls.Add(ShareBar);
        }

        public void ShowShare(float Share)
        {
            this.Share = Share;
            ShareBar.Value = Math.Clamp(Convert.ToInt32(Share * 100), 0, 100);
            ShowCaption();
        }

        private void ShowCaption()
        {
            Caption.Text = CaptionText + "  " + Convert.ToInt32(Share * 100) + "%";
        }

        private void ChangeShare(object sender, EventArgs e)
        {
            Share = ShareBar.Value / 100f;
            ShowCaption();
            ShareEdited(this, EventArgs.Empty);
        }

        private void PlaceShare(object sender, MouseEventArgs e)
        {
            SharePlaced(this, EventArgs.Empty);
        }
    }
}
