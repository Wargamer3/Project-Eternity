using System;
using System.Windows.Forms;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The bars, buttons and scrolling panels the parts of the workbench are made of.
    /// </summary>
    public static class SceneWorkbenchControls
    {
        public static FlowLayoutPanel CreateCommandBar()
        {
            FlowLayoutPanel CommandBar = new FlowLayoutPanel();
            CommandBar.Dock = DockStyle.Top;
            CommandBar.AutoSize = true;
            return CommandBar;
        }

        public static Label CreateBarLabel(string Caption, int LeftPadding)
        {
            Label BarLabel = new Label();
            BarLabel.Text = Caption;
            BarLabel.AutoSize = true;
            BarLabel.Padding = new Padding(LeftPadding, 7, 0, 0);
            return BarLabel;
        }

        public static Button AddButton(FlowLayoutPanel CommandBar, string Caption, EventHandler Click)
        {
            Button Command = new Button();
            Command.Text = Caption;
            Command.AutoSize = true;
            Command.Click += Click;
            CommandBar.Controls.Add(Command);
            return Command;
        }

        public static Panel CreateTimelineScroll()
        {
            Panel TimelineScroll = new SceneWorkbenchTimelinePanel();
            TimelineScroll.Dock = DockStyle.Fill;
            TimelineScroll.AutoScroll = true;
            return TimelineScroll;
        }
    }
}
