using System;
using System.Drawing;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;
using Vector3 = Microsoft.Xna.Framework.Vector3;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Sets the film look of the selected cue with the mouse. Hidden while something else is selected.
    /// </summary>
    public sealed class SceneFilmPanel : Panel
    {
        private readonly SceneLightRow GlowRow;
        private readonly SceneSliderRow GlowFromRow;
        private readonly SceneSliderRow GlowSizeRow;
        private readonly SceneSliderRow VignetteRow;
        private readonly SceneSliderRow GrainRow;
        private readonly Button ReadyButton;
        private readonly ContextMenuStrip ReadyMenu;
        public readonly SceneHourChoice HourChoice;
        private SceneFilmLook Look;

        // Whether the mouse holds a bar: one gesture is undone at once.
        public bool Holding
        {
            get
            {
                return GlowRow.Holding || GlowFromRow.Holding || GlowSizeRow.Holding || VignetteRow.Holding || GrainRow.Holding;
            }
        }

        // Raised at each step of the mouse, then once when it lets go.
        public event EventHandler LookEdited;
        public event EventHandler LookPlaced;

        public SceneFilmPanel()
        {
            Dock = DockStyle.Top;
            Visible = false;
            Height = 176;
            GlowRow = new SceneLightRow("Glow");
            GlowRow.Location = new Point(8, 4);
            GlowRow.Width = 176;
            GlowRow.LightEdited += ChangeLook;
            GlowRow.LightPlaced += PlaceLook;
            Controls.Add(GlowRow);
            GlowFromRow = AddRow("Glows from", 8, 50);
            GlowSizeRow = AddRow("Glow size", 8, 96);
            VignetteRow = AddRow("Dark edges", 192, 4);
            GrainRow = AddRow("Grain", 192, 50);
            ReadyButton = new Button();
            ReadyButton.Text = "Ready-made film";
            ReadyButton.AutoSize = true;
            ReadyButton.Location = new Point(192, 108);
            ReadyButton.Click += OpenReadyFilms;
            Controls.Add(ReadyButton);
            HourChoice = new SceneHourChoice("Same look at every hour", 184);
            HourChoice.Location = new Point(8, 146);
            Controls.Add(HourChoice);
            ReadyMenu = new ContextMenuStrip();
            foreach (SceneReadyFilm ReadyFilm in SceneReadyFilm.GetAll())
            {
                ToolStripItem ReadyItem = ReadyMenu.Items.Add(ReadyFilm.Name);
                ReadyItem.Tag = ReadyFilm.Look;
                ReadyItem.Click += TakeReadyFilm;
            }
        }

        private SceneSliderRow AddRow(string Caption, int Left, int Top)
        {
            SceneSliderRow Row = new SceneSliderRow(Caption);
            Row.Location = new Point(Left, Top);
            Row.ShareEdited += ChangeLook;
            Row.SharePlaced += PlaceLook;
            Controls.Add(Row);
            return Row;
        }

        /// <summary>
        /// Shows the selected entry when it is a film look, and hides for any other.
        /// </summary>
        public void ShowEntry(object Entry)
        {
            Look = Entry as SceneFilmLook;
            Visible = Look != null;
            ShowLook();
        }

        /// <summary>
        /// Shows the cue again, after its settings changed elsewhere.
        /// </summary>
        public void ShowLook()
        {
            if (Look == null)
            {
                return;
            }

            GlowRow.ShowLight(CinematicScene.ReadVector(Look.GlowTint, Vector3.One), Look.Glow);
            GlowFromRow.ShowShare(Look.GlowFrom);
            GlowSizeRow.ShowShare(Look.GlowSize);
            VignetteRow.ShowShare(Look.Vignette);
            GrainRow.ShowShare(Look.Grain);
            HourChoice.ShowHour(Look.Hour);
        }

        private void ChangeLook(object sender, EventArgs e)
        {
            if (sender == GlowRow)
            {
                Look.Glow = GlowRow.Strength;
                Look.GlowTint = SceneLightEdit.WriteColor(GlowRow.Hue);
            }
            else if (sender == GlowFromRow)
            {
                Look.GlowFrom = GlowFromRow.Share;
            }
            else if (sender == GlowSizeRow)
            {
                Look.GlowSize = GlowSizeRow.Share;
            }
            else if (sender == VignetteRow)
            {
                Look.Vignette = VignetteRow.Share;
            }
            else
            {
                Look.Grain = GrainRow.Share;
            }

            LookEdited(this, EventArgs.Empty);
        }

        private void PlaceLook(object sender, EventArgs e)
        {
            LookPlaced(this, EventArgs.Empty);
        }

        private void OpenReadyFilms(object sender, EventArgs e)
        {
            ReadyMenu.Show(ReadyButton, new Point(0, ReadyButton.Height));
        }

        private void TakeReadyFilm(object sender, EventArgs e)
        {
            Look.TakeLook((SceneFilmLook)((ToolStripItem)sender).Tag);
            ShowLook();
            LookEdited(this, EventArgs.Empty);
            LookPlaced(this, EventArgs.Empty);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ReadyMenu.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
