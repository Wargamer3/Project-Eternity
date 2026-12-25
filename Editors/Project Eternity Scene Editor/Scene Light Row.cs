using System;
using System.Drawing;
using System.Windows.Forms;
using Vector3 = Microsoft.Xna.Framework.Vector3;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The color and the strength of one light: a button that opens the colors, and a bar.
    /// </summary>
    public sealed class SceneLightRow : Panel
    {
        private const int StrongestPercent = 200;
        private readonly Label Caption;
        private readonly Button ColorButton;
        private readonly TrackBar StrengthBar;
        private string CaptionText;

        // Kept apart from the strength: a light turned down to nothing has its color back when it is turned up.
        public Vector3 Hue { get; private set; }
        public float Strength
        {
            get
            {
                return SceneLightColor.GetStrength(LightColor);
            }
        }

        // The color of the cue: the hue times the strength.
        public Vector3 LightColor { get; private set; }
        public bool Holding
        {
            get
            {
                return StrengthBar.Capture;
            }
        }

        public event EventHandler LightEdited;
        public event EventHandler LightPlaced;

        public SceneLightRow(string CaptionText)
        {
            this.CaptionText = CaptionText;
            Hue = Vector3.One;
            Size = new Size(190, 44);
            Caption = new Label();
            Caption.AutoSize = true;
            Caption.Location = new Point(0, 2);
            ColorButton = new Button();
            ColorButton.Location = new Point(2, 19);
            ColorButton.Size = new Size(26, 22);
            ColorButton.FlatStyle = FlatStyle.Flat;
            ColorButton.Click += OpenColors;
            StrengthBar = new TrackBar();
            StrengthBar.AutoSize = false;
            StrengthBar.TickStyle = TickStyle.None;
            StrengthBar.Maximum = StrongestPercent;
            StrengthBar.SmallChange = 2;
            StrengthBar.LargeChange = 10;
            StrengthBar.Location = new Point(32, 19);
            StrengthBar.Size = new Size(Width - 34, 24);
            StrengthBar.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            StrengthBar.Scroll += ChangeStrength;
            StrengthBar.MouseUp += PlaceStrength;
            Controls.Add(Caption);
            Controls.Add(ColorButton);
            Controls.Add(StrengthBar);
        }

        public void Rename(string CaptionText)
        {
            this.CaptionText = CaptionText;
            ShowStrength();
        }

        public void ShowLight(Vector3 LightColor)
        {
            this.LightColor = LightColor;
            if (SceneLightColor.GetStrength(LightColor) > 0)
            {
                Hue = SceneLightColor.GetHue(LightColor);
            }

            StrengthBar.Value = Math.Min(StrongestPercent, GetPercent());
            ShowStrength();
        }

        /// <summary>
        /// Shows a light whose color is written apart from its strength.
        /// </summary>
        public void ShowLight(Vector3 Hue, float Strength)
        {
            this.Hue = SceneLightColor.GetHue(Hue);
            ShowLight(this.Hue * Strength);
        }

        /// <summary>
        /// Forgets the color of the light shown before, for one that is off to start from white.
        /// </summary>
        public void ForgetHue()
        {
            Hue = Vector3.One;
        }

        private int GetPercent()
        {
            return Convert.ToInt32(SceneLightColor.GetStrength(LightColor) * 100);
        }

        private void ShowStrength()
        {
            ColorButton.BackColor = SceneLightColor.GetScreenColor(Hue);
            Caption.Text = CaptionText + "  " + GetPercent() + "%";
        }

        private void OpenColors(object sender, EventArgs e)
        {
            using ColorDialog Colors = new ColorDialog();
            Colors.FullOpen = true;
            Colors.Color = SceneLightColor.GetScreenColor(Hue);
            if (Colors.ShowDialog(this) == DialogResult.OK)
            {
                TakeColor(Colors.Color);
            }
        }

        /// <summary>
        /// Gives the light another color with the same strength. The darkness of a chosen color doesn't count: the bar is there for it.
        /// </summary>
        private void TakeColor(Color ChosenColor)
        {
            Hue = SceneLightColor.ReadHue(ChosenColor);
            WriteLight();
            LightPlaced(this, EventArgs.Empty);
        }

        private void ChangeStrength(object sender, EventArgs e)
        {
            WriteLight();
        }

        private void PlaceStrength(object sender, MouseEventArgs e)
        {
            LightPlaced(this, EventArgs.Empty);
        }

        private void WriteLight()
        {
            LightColor = Hue * StrengthBar.Value / 100;
            ShowStrength();
            LightEdited(this, EventArgs.Empty);
        }
    }
}
