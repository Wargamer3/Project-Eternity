using System;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A button that plays the sound file a property names. It cannot be pressed when there is none.
    /// </summary>
    public class SoundRow : FieldRow
    {
        private const int ButtonWidth = 80;

        private readonly Button btnPlay;
        private readonly SoundPlayer Player;

        public SoundRow(string Title, string PropertyPath)
            : base(Title, PropertyPath)
        {
            btnPlay = new Button();
            btnPlay.Text = "Play";
            btnPlay.UseVisualStyleBackColor = true;
            btnPlay.Click += btnPlay_Click;
            btnPlay.Disposed += btnPlay_Disposed;
            Player = new SoundPlayer();
        }

        public override int AddControls(GroupBox gbOwner, int RowTop, int FieldLeft, int FieldWidth)
        {
            AddLabel(gbOwner, RowTop);
            AddField(gbOwner, btnPlay, FieldLeft, RowTop, ButtonWidth);
            return RowHeight;
        }

        protected override void ShowValue(object ShownValue)
        {
            string SoundPath = ShownValue as string;
            btnPlay.Enabled = SoundPath != null && File.Exists(SoundPath);
        }

        private void btnPlay_Click(object sender, EventArgs e)
        {
            Player.SoundLocation = Path.GetFullPath((string)GetValue());
            Player.Play();
        }

        private void btnPlay_Disposed(object sender, EventArgs e)
        {
            Player.Stop();
            Player.Dispose();
        }
    }
}
