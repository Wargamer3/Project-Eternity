using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The menu of the ways to show the text of a dialogue: the boxes and the subtitles of every game, for the whole scene or for one dialogue.
    /// </summary>
    public sealed class SceneDisplayMenu
    {
        private const string AnimationFolder = "Content/Animations";
        // Each game keeps its own displays there. The folders in it are the animations of its scenes.
        private const string DisplayFolder = "Cutscenes";

        private readonly ContextMenuStrip Menu;
        private CinematicScene Scene;
        private SceneDialogue Dialogue;

        public event EventHandler DisplayChosen;

        public SceneDisplayMenu()
        {
            Menu = new ContextMenuStrip();
        }

        /// <summary>
        /// Opens under a button, with the display of the dialogue marked.
        /// </summary>
        public void Show(CinematicScene Scene, SceneDialogue Dialogue, Button DisplayButton)
        {
            this.Scene = Scene;
            this.Dialogue = Dialogue;
            while (Menu.Items.Count > 0)
            {
                Menu.Items[0].Dispose();
            }

            AddDisplays(Menu.Items, "Whole scene: ", UsesOneDisplay(), ChooseForScene);
            Menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem DialogueMenu = new ToolStripMenuItem("Only this dialogue");
            AddDisplays(DialogueMenu.DropDownItems, string.Empty, true, ChooseForDialogue);
            Menu.Items.Add(DialogueMenu);
            Menu.Show(DisplayButton, new Point(0, DisplayButton.Height));
        }

        private void AddDisplays(ToolStripItemCollection ListItem, string Caption, bool MarksDisplay, EventHandler Choose)
        {
            foreach (string GameFolder in Directory.GetDirectories(AnimationFolder))
            {
                string GameDisplayFolder = Path.Combine(GameFolder, DisplayFolder);
                if (!Directory.Exists(GameDisplayFolder))
                {
                    continue;
                }

                foreach (string DisplayFile in Directory.GetFiles(GameDisplayFolder, "*.pea"))
                {
                    string DisplayPath = SceneAssetPicker.GetContentRelativePath(DisplayFile);
                    ToolStripMenuItem DisplayItem = new ToolStripMenuItem(Caption + Path.GetFileNameWithoutExtension(DisplayFile) + " (" + Path.GetFileName(GameFolder) + ")");
                    DisplayItem.Name = DisplayPath;
                    DisplayItem.Checked = MarksDisplay && Dialogue.BoxAnimationPath == DisplayPath;
                    DisplayItem.Click += Choose;
                    ListItem.Add(DisplayItem);
                }
            }
        }

        private bool UsesOneDisplay()
        {
            foreach (SceneDialogue OtherDialogue in Scene.GetAllDialogues())
            {
                if (OtherDialogue.BoxAnimationPath != Dialogue.BoxAnimationPath)
                {
                    return false;
                }
            }

            return true;
        }

        private void ChooseForScene(object sender, EventArgs e)
        {
            string DisplayPath = ((ToolStripItem)sender).Name;
            foreach (SceneDialogue ChangedDialogue in Scene.GetAllDialogues())
            {
                ChangedDialogue.BoxAnimationPath = DisplayPath;
            }

            DisplayChosen(this, EventArgs.Empty);
        }

        private void ChooseForDialogue(object sender, EventArgs e)
        {
            Dialogue.BoxAnimationPath = ((ToolStripItem)sender).Name;
            DisplayChosen(this, EventArgs.Empty);
        }
    }
}
