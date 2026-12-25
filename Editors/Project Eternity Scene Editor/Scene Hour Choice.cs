using System;
using System.Drawing;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Whether an entry is the same at every hour, and which one of the day and the night is shown when it isn't.
    /// </summary>
    public sealed class SceneHourChoice : Panel
    {
        private const int ButtonWidth = 58;
        private readonly CheckBox SameHoursBox;
        private readonly RadioButton DayButton;
        private readonly RadioButton NightButton;
        public SceneLight.Hours ChosenHour { get; private set; }

        // Asked for an entry of its own at night, for the same one at every hour again, or for the one of ChosenHour.
        public event EventHandler HoursSplit;
        public event EventHandler HoursJoined;
        public event EventHandler HourChosen;

        public SceneHourChoice(string Caption, int ButtonLeft)
        {
            SameHoursBox = new CheckBox();
            SameHoursBox.Text = Caption;
            SameHoursBox.AutoSize = true;
            SameHoursBox.AutoCheck = false;
            SameHoursBox.Location = new Point(2, 3);
            SameHoursBox.Click += ChangeSameHours;
            Controls.Add(SameHoursBox);
            DayButton = AddHourButton("Day", ButtonLeft);
            NightButton = AddHourButton("Night", ButtonLeft + ButtonWidth + 4);
            Size = new Size(NightButton.Right, NightButton.Bottom);
        }

        private RadioButton AddHourButton(string Caption, int Left)
        {
            RadioButton HourButton = new RadioButton();
            HourButton.Text = Caption;
            HourButton.Appearance = Appearance.Button;
            HourButton.TextAlign = ContentAlignment.MiddleCenter;
            HourButton.AutoCheck = false;
            HourButton.Location = new Point(Left, 0);
            HourButton.Size = new Size(ButtonWidth, 24);
            HourButton.Click += ChooseHour;
            Controls.Add(HourButton);
            return HourButton;
        }

        public void ShowHour(SceneLight.Hours Hour)
        {
            SameHoursBox.Checked = Hour == SceneLight.Hours.Always;
            DayButton.Visible = !SameHoursBox.Checked;
            NightButton.Visible = !SameHoursBox.Checked;
            DayButton.Checked = Hour == SceneLight.Hours.Day;
            NightButton.Checked = Hour == SceneLight.Hours.Night;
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
    }
}
