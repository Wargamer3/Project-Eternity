using System;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimMapEditor
{
    // Edits one kind of dungeon room: what it is for, who lives there, what its chests hold and what stands in it. Its shape is drawn in the game, and only shown here.
    public sealed class DungeonRoomEditor : BaseEditor
    {
        private const string GUIRootPathLifeSimDungeonRooms = "Life Sim/Dungeon Rooms";
        private const int GridWidth = 460;

        private readonly PropertyGrid RoomGrid;
        private readonly DungeonRoomPreview RoomPreview;
        private readonly ToolStripMenuItem ForgetShapeMenuItem;
        private DungeonRoomKind ActiveRoomKind;

        public DungeonRoomEditor()
        {
            ToolStripMenuItem SaveMenuItem = new ToolStripMenuItem("Save");
            SaveMenuItem.Click += SaveMenuItem_Click;
            ForgetShapeMenuItem = new ToolStripMenuItem("Forget the shape");
            ForgetShapeMenuItem.ToolTipText = "The rooms of this kind then take any shape.";
            ForgetShapeMenuItem.Click += ForgetShapeMenuItem_Click;
            MenuStrip EditorMenu = new MenuStrip();
            EditorMenu.Items.Add(SaveMenuItem);
            EditorMenu.Items.Add(ForgetShapeMenuItem);

            RoomGrid = new PropertyGrid();
            RoomGrid.Dock = DockStyle.Left;
            RoomGrid.Width = GridWidth;
            RoomPreview = new DungeonRoomPreview();
            RoomPreview.Dock = DockStyle.Fill;
            Splitter GridSplitter = new Splitter();
            GridSplitter.Dock = DockStyle.Left;

            // The last ones take their place first.
            Controls.Add(RoomPreview);
            Controls.Add(GridSplitter);
            Controls.Add(RoomGrid);
            Controls.Add(EditorMenu);
            MainMenuStrip = EditorMenu;
            ClientSize = new System.Drawing.Size(900, 640);
        }

        public DungeonRoomEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            string RelativePath = DungeonRoomKind.GetRelativePath(FilePath);
            if (File.Exists(FilePath))
            {
                ActiveRoomKind = DungeonRoomKind.Load(RelativePath);
            }
            else
            {
                ActiveRoomKind = new DungeonRoomKind(RelativePath);
                ActiveRoomKind.Save();
            }

            RoomGrid.SelectedObject = ActiveRoomKind;
            Text = RelativePath + " - Dungeon Room Editor";
            ShowShape();
        }

        public override EditorInfo[] LoadEditors()
        {
            Directory.CreateDirectory(DungeonRoomKind.ContentFolder);

            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { GUIRootPathLifeSimDungeonRooms }, "Life Sim/Dungeon Rooms/", new string[] { DungeonRoomKind.FileExtension }, typeof(DungeonRoomEditor), true, null, false),
            };

            return Info;
        }

        private void ShowShape()
        {
            RoomPreview.ShowRoom(ActiveRoomKind.Drawing);
            ForgetShapeMenuItem.Enabled = ActiveRoomKind.Drawing != null;
        }

        private void SaveMenuItem_Click(object sender, EventArgs e)
        {
            ActiveRoomKind.Save();
        }

        private void ForgetShapeMenuItem_Click(object sender, EventArgs e)
        {
            ActiveRoomKind.Drawing = null;
            ShowShape();
        }
    }
}
