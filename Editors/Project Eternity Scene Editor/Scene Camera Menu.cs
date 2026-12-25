using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The menu of the camera changes: it adds a camera on the clicked frame, or switches to one the scene has.
    /// </summary>
    public sealed class SceneCameraMenu
    {
        private readonly ContextMenuStrip Menu;
        private readonly ToolStripMenuItem FrameLabel;
        private readonly ToolStripMenuItem AddMenuItem;
        private readonly ToolStripMenuItem SwitchMenu;
        private string NewCameraName;
        // What was chosen, and the frame of the timeline it was chosen on.
        public string CameraName { get; private set; }
        public int Frame { get; private set; }

        public event EventHandler CameraAdded;
        public event EventHandler CameraChosen;

        public SceneCameraMenu()
        {
            NewCameraName = string.Empty;
            CameraName = string.Empty;
            Menu = new ContextMenuStrip();
            FrameLabel = new ToolStripMenuItem();
            FrameLabel.Enabled = false;
            Menu.Items.Add(FrameLabel);
            AddMenuItem = new ToolStripMenuItem();
            AddMenuItem.Click += AddCamera;
            Menu.Items.Add(AddMenuItem);
            SwitchMenu = new ToolStripMenuItem("Switch to existing camera");
            SwitchMenu.DropDownItemClicked += ChooseCamera;
            Menu.Items.Add(SwitchMenu);
        }

        public void Show(SceneWorkbenchTimeline Timeline, SortedSet<string> SetCameraName, Point Location)
        {
            Frame = Timeline.GetCameraMenuFrame(Location.X);
            int CameraNumber = 1;
            while (SetCameraName.Contains("Camera " + CameraNumber))
            {
                CameraNumber++;
            }

            NewCameraName = "Camera " + CameraNumber;
            FrameLabel.Text = "Frame " + Timeline.GetFrameName(Frame);
            AddMenuItem.Text = "Add camera (" + NewCameraName + ") and switch here";
            while (SwitchMenu.DropDownItems.Count > 0)
            {
                SwitchMenu.DropDownItems[0].Dispose();
            }

            foreach (string SceneCameraName in SetCameraName)
            {
                string CameraLabel = SceneCameraName;
                if (CameraLabel.Length == 0)
                {
                    CameraLabel = "Unnamed camera";
                }

                ToolStripItem SwitchItem = SwitchMenu.DropDownItems.Add(CameraLabel);
                SwitchItem.Name = SceneCameraName;
            }

            SwitchMenu.Visible = SetCameraName.Count > 0;
            Menu.Show(Timeline, Location);
        }

        private void AddCamera(object sender, EventArgs e)
        {
            CameraName = NewCameraName;
            CameraAdded(this, EventArgs.Empty);
        }

        private void ChooseCamera(object sender, ToolStripItemClickedEventArgs e)
        {
            CameraName = e.ClickedItem.Name;
            CameraChosen(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            Menu.Dispose();
        }
    }
}
