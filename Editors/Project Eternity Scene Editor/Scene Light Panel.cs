using System;
using System.Drawing;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;
using Matrix = Microsoft.Xna.Framework.Matrix;
using Vector3 = Microsoft.Xna.Framework.Vector3;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Places the lights of the selected cue with the mouse and sets their colors. Hidden while something else is selected.
    /// </summary>
    public sealed class SceneLightPanel : Panel
    {
        private readonly SceneLightBall Ball;
        private readonly SceneLightRow MainRow;
        private readonly SceneLightRow SecondRow;
        private readonly SceneLightRow AmbientRow;
        private readonly Button ReadyButton;
        private readonly ContextMenuStrip ReadyMenu;
        private readonly CheckBox SameHoursBox;
        private readonly RadioButton DayButton;
        private readonly RadioButton NightButton;
        private readonly Label Hint;
        private SceneLight Light;
        private ScenePointLight PointLight;
        // From the axes the cue is written in to those of the camera.
        private Matrix LightView;

        // Whether the mouse is moving a light or its strength: one gesture is undone at once.
        public bool Holding
        {
            get
            {
                return Ball.Holding || MainRow.Holding || SecondRow.Holding || AmbientRow.Holding;
            }
        }

        // Raised at each step of the mouse, then once when it lets go.
        public event EventHandler LightEdited;
        public event EventHandler LightPlaced;
        // Asked for a light of its own at night, for the same one at every hour again, or for the one of ChosenHour.
        public event EventHandler HoursSplit;
        public event EventHandler HoursJoined;
        public event EventHandler HourChosen;
        public SceneLight.Hours ChosenHour { get; private set; }

        public SceneLightPanel()
        {
            LightView = Matrix.Identity;
            Dock = DockStyle.Top;
            Visible = false;
            Ball = new SceneLightBall();
            Ball.Location = new Point(8, 6);
            Ball.LightMoved += MoveLight;
            Ball.LightPlaced += PlaceLight;
            int RowLeft = Ball.Right + 10;
            MainRow = AddRow("1  Main light", RowLeft, 4);
            SecondRow = AddRow("2  Second light", RowLeft, 50);
            AmbientRow = AddRow("Everywhere", RowLeft, 96);
            ReadyButton = new Button();
            ReadyButton.Text = "Ready-made light";
            ReadyButton.AutoSize = true;
            ReadyButton.Location = new Point(RowLeft, 144);
            ReadyButton.Click += OpenReadyLights;
            Controls.Add(ReadyButton);
            Controls.Add(Ball);
            Hint = new Label();
            Hint.ForeColor = SystemColors.GrayText;
            Hint.Location = new Point(8, 204);
            Hint.Size = new Size(Width - 12, 34);
            Hint.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            Controls.Add(Hint);
            SameHoursBox = new CheckBox();
            SameHoursBox.Text = "Same light at every hour";
            SameHoursBox.AutoSize = true;
            SameHoursBox.AutoCheck = false;
            SameHoursBox.Location = new Point(10, 176);
            SameHoursBox.Click += ChangeSameHours;
            Controls.Add(SameHoursBox);
            DayButton = AddHourButton("Day", RowLeft);
            NightButton = AddHourButton("Night", RowLeft + 62);
            ReadyMenu = new ContextMenuStrip();
        }

        private RadioButton AddHourButton(string Caption, int Left)
        {
            RadioButton HourButton = new RadioButton();
            HourButton.Text = Caption;
            HourButton.Appearance = Appearance.Button;
            HourButton.TextAlign = ContentAlignment.MiddleCenter;
            HourButton.AutoCheck = false;
            HourButton.Location = new Point(Left, 173);
            HourButton.Size = new Size(58, 24);
            HourButton.Click += ChooseHour;
            Controls.Add(HourButton);
            return HourButton;
        }

        private SceneLightRow AddRow(string Caption, int Left, int Top)
        {
            SceneLightRow Row = new SceneLightRow(Caption);
            Row.Location = new Point(Left, Top);
            Row.LightEdited += ChangeColor;
            Row.LightPlaced += PlaceLight;
            Controls.Add(Row);
            return Row;
        }

        /// <summary>
        /// Shows the selected entry when it is a light, and hides for any other.
        /// </summary>
        public void ShowEntry(object Entry)
        {
            if (Entry == null || (Entry != Light && Entry != PointLight))
            {
                MainRow.ForgetHue();
                SecondRow.ForgetHue();
                AmbientRow.ForgetHue();
            }

            Light = Entry as SceneLight;
            PointLight = Entry as ScenePointLight;
            Visible = Light != null || PointLight != null;
            Ball.Visible = Light != null;
            SecondRow.Visible = Light != null;
            AmbientRow.Visible = Light != null;
            ReadyButton.Visible = Light != null;
            SameHoursBox.Visible = Light != null;
            if (PointLight != null)
            {
                MainRow.Left = 8;
                MainRow.Rename("Light");
                Hint.Top = 50;
                Hint.Text = "Drag the square in the picture to move the light, with Shift to raise or lower it. The circle shows its Radius.";
                Height = 88;
            }
            else
            {
                MainRow.Left = SecondRow.Left;
                Hint.Top = 204;
                Hint.Text = "Drag 1 and 2: on the ball, the light comes from the front; in the ring around it, from behind.";
                Height = 240;
            }

            ShowLight();
        }

        /// <summary>
        /// Shows the cue again, after its settings changed elsewhere.
        /// </summary>
        public void ShowLight()
        {
            if (PointLight != null)
            {
                MainRow.ShowLight(CinematicScene.ReadVector(PointLight.Color, Vector3.One));
            }
            else if (Light != null)
            {
                string MainCaption = "1  Main light";
                string AmbientCaption = "Everywhere";
                if (Light.LightingGroup == SceneLight.WorldGroup)
                {
                    MainCaption = "1  Sun or moon";
                    AmbientCaption = "Sky";
                }

                MainRow.Rename(MainCaption);
                AmbientRow.Rename(AmbientCaption);
                SameHoursBox.Checked = Light.Hour == SceneLight.Hours.Always;
                DayButton.Visible = !SameHoursBox.Checked;
                NightButton.Visible = !SameHoursBox.Checked;
                DayButton.Checked = Light.Hour == SceneLight.Hours.Day;
                NightButton.Checked = Light.Hour == SceneLight.Hours.Night;
                MainRow.ShowLight(CinematicScene.ReadVector(Light.Color, Vector3.Zero));
                SecondRow.ShowLight(CinematicScene.ReadVector(Light.FillColor, Vector3.Zero));
                AmbientRow.ShowLight(CinematicScene.ReadVector(Light.Ambient, Vector3.One));
                ShowBall();
            }
        }

        /// <summary>
        /// Turns the ball with the camera.
        /// </summary>
        public void ShowView(Matrix LightView)
        {
            if (this.LightView != LightView)
            {
                this.LightView = LightView;
                if (Light != null)
                {
                    ShowBall();
                }
            }
        }

        private void ShowBall()
        {
            Vector3[] ArrayDirection = new Vector3[] { SceneLightEdit.ReadDirection(Light.Direction, LightView), SceneLightEdit.ReadDirection(Light.FillDirection, LightView) };
            Vector3[] ArrayColor = new Vector3[] { MainRow.LightColor, SecondRow.LightColor };
            Ball.ShowLights(AmbientRow.LightColor, ArrayDirection, ArrayColor);
        }

        private void MoveLight(object sender, EventArgs e)
        {
            string Direction = SceneLightEdit.WriteDirection(Ball.GetDirection(Ball.SelectedLight), LightView);
            if (Ball.SelectedLight == 0)
            {
                Light.Direction = Direction;
            }
            else
            {
                Light.FillDirection = Direction;
            }

            LightEdited(this, EventArgs.Empty);
        }

        private void ChangeColor(object sender, EventArgs e)
        {
            if (PointLight != null)
            {
                PointLight.Color = SceneLightEdit.WriteColor(MainRow.LightColor);
            }
            else
            {
                Light.Color = SceneLightEdit.WriteColor(MainRow.LightColor);
                Light.FillColor = SceneLightEdit.WriteColor(SecondRow.LightColor);
                Light.Ambient = SceneLightEdit.WriteColor(AmbientRow.LightColor);
                ShowBall();
            }

            LightEdited(this, EventArgs.Empty);
        }

        private void PlaceLight(object sender, EventArgs e)
        {
            LightPlaced(this, EventArgs.Empty);
        }

        private void ChangeSameHours(object sender, EventArgs e)
        {
            if (SameHoursBox.Checked)
            {
                HoursSplit(this, EventArgs.Empty);
            }
            else
            {
                HoursJoined(this, EventArgs.Empty);
            }
        }

        private void ChooseHour(object sender, EventArgs e)
        {
            ChosenHour = SceneLight.Hours.Day;
            if (sender == NightButton)
            {
                ChosenHour = SceneLight.Hours.Night;
            }

            HourChosen(this, EventArgs.Empty);
        }

        private void OpenReadyLights(object sender, EventArgs e)
        {
            while (ReadyMenu.Items.Count > 0)
            {
                ReadyMenu.Items[0].Dispose();
            }

            foreach (SceneReadyLight ReadyLight in SceneReadyLight.GetAll(Light.LightingGroup))
            {
                ToolStripItem ReadyItem = ReadyMenu.Items.Add(ReadyLight.Name);
                ReadyItem.Tag = ReadyLight;
                ReadyItem.Click += TakeReadyLight;
            }

            ReadyMenu.Show(ReadyButton, new Point(0, ReadyButton.Height));
        }

        private void TakeReadyLight(object sender, EventArgs e)
        {
            SceneLightEdit.TakeReadyLight(Light, (SceneReadyLight)((ToolStripItem)sender).Tag, LightView);
            ShowLight();
            LightEdited(this, EventArgs.Empty);
            LightPlaced(this, EventArgs.Empty);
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
