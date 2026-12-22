using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Editors.ImageViewer;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    public partial class ProjectEternityRacingMapEditor : BaseEditor
    {
        private enum ItemSelectionChoices { Tile, TileAsBackground, BGM, UnitPosition, Cutscene, Scenery };
        private enum AddedObjects { CollisionBox, TrackObject, Mine }

        private const string SceneryFolder = "Content/Racing/Scenery/";
        private const string SceneryExtension = ".glb";
        private const int CollisionBoxesTabIndex = 0;
        private const int TrackLayoutTabIndex = 2;
        private const int TrackMinesTabIndex = 3;
        /// <summary>
        /// Where the camera starts from the track's first player start, in world units.
        /// </summary>
        private const float CameraDistanceBehindStart = 60f;
        private const float CameraHeightOverStart = 25f;

        private ItemSelectionChoices ItemSelectionChoice;

        private string MapLogicName;
        private SnapshotHistory History;
        private ToolStripMenuItem tsmUndo;
        private ToolStripMenuItem tsmRedo;
        private TestRaceDialog RaceDialog;
        private TrackChoiceCosts ChoiceCosts;

        private RadioButton cbMoveObject;
        private RadioButton cbRotateObject;
        private CheckBox cbFollowGround;

        /// <summary>
        /// What the next place chosen in the viewport is for, with its type for a track object.
        /// </summary>
        private AddedObjects AddedObject;
        private RaceTrackObject.ObjectTypes AddedTrackObjectType;

        private RaceTrackObject SelectedTrackObject;
        private readonly List<RaceTrackLink> ListSelectedTrackObjectLink;
        private bool IsChoosingLinkEnd;
        /// <summary>
        /// The object types the race uses, in the order of the type list.
        /// </summary>
        private readonly List<RaceTrackObject.ObjectTypes> ListAddableTrackObjectType;

        public ProjectEternityRacingMapEditor()
        {
            InitializeComponent();

            ListSelectedTrackObjectLink = new List<RaceTrackLink>();
            ListAddableTrackObjectType = new List<RaceTrackObject.ObjectTypes>();
            ListAddableTrackObjectType.Add(RaceTrackObject.ObjectTypes.PathNode);
            ListAddableTrackObjectType.Add(RaceTrackObject.ObjectTypes.Checkpoint);
            ListAddableTrackObjectType.Add(RaceTrackObject.ObjectTypes.WeaponGate);
            ListAddableTrackObjectType.Add(RaceTrackObject.ObjectTypes.RepairBay);
            ListAddableTrackObjectType.Add(RaceTrackObject.ObjectTypes.PlayerStart);
            foreach (RaceTrackObject.ObjectTypes AddableType in ListAddableTrackObjectType)
            {
                cboTrackObjectType.Items.Add(RaceTrackLayout.GetTypeName(AddableType));
            }

            cboTrackObjectType.SelectedIndex = 0;

            tsmSave.ShortcutKeys = Keys.Control | Keys.S;

            tsmUndo = new ToolStripMenuItem("Undo (Ctrl+Z)");
            tsmUndo.ShortcutKeys = Keys.Control | Keys.Z;
            tsmUndo.Click += new EventHandler(tsmUndo_Click);
            mnuToolBar.Items.Add(tsmUndo);

            tsmRedo = new ToolStripMenuItem("Redo (Ctrl+Y)");
            tsmRedo.ShortcutKeys = Keys.Control | Keys.Y;
            tsmRedo.Click += new EventHandler(tsmRedo_Click);
            mnuToolBar.Items.Add(tsmRedo);

            #region cbMoveObject

            cbMoveObject = new RadioButton();
            cbMoveObject.Text = "Move";
            cbMoveObject.AutoSize = false;
            //Make it 10 pixel after the last mnuToolBar item.
            cbMoveObject.Padding = new Padding(10, 0, 0, 0);
            ToolStripControlHost s = new ToolStripControlHost(cbMoveObject);
            s.AutoSize = false;
            s.Width = 150;
            mnuToolBar.Items.Add(s);

            #endregion

            #region cbRotateObject

            cbRotateObject = new RadioButton();
            cbRotateObject.Text = "Rotate";
            cbRotateObject.AutoSize = false;
            //Make it 10 pixel after the last mnuToolBar item.
            cbRotateObject.Padding = new Padding(10, 0, 0, 0);
            s = new ToolStripControlHost(cbRotateObject);
            s.AutoSize = false;
            s.Width = 150;
            mnuToolBar.Items.Add(s);

            #endregion

            #region cbFollowGround

            cbFollowGround = new CheckBox();
            cbFollowGround.Text = "Follow Ground";
            cbFollowGround.AutoSize = false;
            //Make it 10 pixel after the last mnuToolBar item.
            cbFollowGround.Padding = new Padding(10, 0, 0, 0);
            s = new ToolStripControlHost(cbFollowGround);
            s.AutoSize = false;
            s.Width = 150;
            mnuToolBar.Items.Add(s);

            #endregion

            ToolStripMenuItem tsmDropToGround = new ToolStripMenuItem("Drop to Ground (End)");
            tsmDropToGround.Click += new EventHandler(tsmDropToGround_Click);
            mnuToolBar.Items.Add(tsmDropToGround);

            ToolStripMenuItem tsmTestRace = new ToolStripMenuItem("Test Race (F5)");
            tsmTestRace.ShortcutKeys = Keys.F5;
            tsmTestRace.Click += new EventHandler(tsmTestRace_Click);
            mnuToolBar.Items.Add(tsmTestRace);

            cbFollowGround.CheckedChanged += new EventHandler(cbFollowGround_CheckedChanged);
            cbMoveObject.Checked = true;
            cbMoveObject.CheckedChanged += new EventHandler(ObjectSelection_CheckedChanged);
            cbRotateObject.CheckedChanged += new EventHandler(ObjectSelection_CheckedChanged);
        }

        private void ObjectSelection_CheckedChanged(object sender, EventArgs e)
        {
            if (cbMoveObject.Checked)
            {
                RacingMapViewer.SelectionMode = Scene3DViewerControl.SelectionModes.Move;
            }
            else if (cbRotateObject.Checked)
            {
                RacingMapViewer.SelectionMode = Scene3DViewerControl.SelectionModes.Rotate;
            }
        }

        private void cbFollowGround_CheckedChanged(object sender, EventArgs e)
        {
            RacingMapViewer.IsFollowingGround = cbFollowGround.Checked;
        }

        private void tsmDropToGround_Click(object sender, EventArgs e)
        {
            DropSelectedObject();
        }

        private void DropSelectedObject()
        {
            RacingMapViewer.DropSelectedObject();
            ShowMovedObject();
        }

        public ProjectEternityRacingMapEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream fs = File.Create(FilePath);
                fs.Close();
                MapLogicName = FilePath.Substring(0, FilePath.Length - 4).Substring(20);
                RacingMapViewer.ActiveMap = new RacingMap(MapLogicName);

                SaveItem(FilePath, FilePath);
            }

            LoadMap(FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathRacingMaps }, "Racing/Maps/", new string[] { ".pem" }, typeof(ProjectEternityRacingMapEditor)),
                new EditorInfo(new string[] { EditorHelper.GUIRootPathRacingScenery }, "Racing/Scenery/", new string[] { SceneryExtension }, typeof(ProjectEternityImageViewer), false, null, true)
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            RacingMapViewer.ActiveMap.Save();
        }

        private void LoadMap(string Path)
        {
            MapLogicName = FilePath.Substring(0, FilePath.Length - 4).Substring(20);
            RaceDialog = new TestRaceDialog();
            ChoiceCosts = new TrackChoiceCosts();

            RacingMapViewer.Preload();
            RacingMapViewer.ActiveMap = new RacingMap(MapLogicName);
            RacingMapViewer.ActiveMap.IsEditor = true;
            RacingMapViewer.ActiveMap.Content = RacingMapViewer.content;
            RacingMapViewer.ActiveMap.Load();
            RacingMapViewer.MapCamera = new FreeCamera(RacingMapViewer.GraphicsDevice);
            RacingMapViewer.ActiveMap.ListView[0].Camera = RacingMapViewer.MapCamera;
            RacingMapViewer.ActiveCamera = RacingMapViewer.MapCamera;
            RacingMapViewer.ActiveMap.ListView[0].Camera.MoveCamera(250, Vector3.Forward);
            RacingMapViewer.BackgroundGrid = new Lines3D(RacingMapViewer.GraphicsDevice, RacingMapViewer.ActiveMap.ListView[0].Camera.Projection);
            RacingMapViewer.MoveHelper = new CrossArrow3D(RacingMapViewer.GraphicsDevice, RacingMapViewer.ActiveMap.ListView[0].Camera.Projection);
            RacingMapViewer.RotationHelper = new CrossRing3D(RacingMapViewer.GraphicsDevice, RacingMapViewer.ActiveMap.ListView[0].Camera.Projection);
            RacingMapViewer.LayoutDrawer = new TrackLayoutDrawer(RacingMapViewer.GraphicsDevice);
            RacingMapViewer.UpdateProjection();
            pgTrackInfo.SelectedObject = RacingMapViewer.ActiveMap.TrackInfo;

            ShowCollisionBoxes();
            ShowTrackMines();
            ShowTrackLayout();
            PlaceCameraBehindStart();
            History = new SnapshotHistory(RacingMapViewer.ActiveMap.CreateSnapshot());
            ShowHistory();
        }

        /// <summary>
        /// Remembers the edit made to the map, if any, so that it can be undone, with the costs it gives the track's choices.
        /// </summary>
        private void RecordEdit()
        {
            ChoiceCosts.Update();
            History.Record(RacingMapViewer.ActiveMap.CreateSnapshot());
            ShowHistory();
        }

        /// <summary>
        /// The title names the map, with a star while it has changes to save.
        /// </summary>
        private void ShowHistory()
        {
            tsmUndo.Enabled = History.CanUndo;
            tsmRedo.Enabled = History.CanRedo;
            Text = MapLogicName;
            if (!History.IsSaved)
            {
                Text += " *";
            }
        }

        /// <summary>
        /// Taking the focus from a property being typed in gives it its value, which is then recorded with an object still being dragged.
        /// </summary>
        private void FinishEdit()
        {
            RacingMapViewer.Focus();
            ShowMovedObject();
        }

        private void tsmUndo_Click(object sender, EventArgs e)
        {
            FinishEdit();
            if (History.CanUndo)
            {
                RestoreMap(History.Undo());
            }
        }

        private void tsmRedo_Click(object sender, EventArgs e)
        {
            FinishEdit();
            if (History.CanRedo)
            {
                RestoreMap(History.Redo());
            }
        }

        /// <summary>
        /// Shows the map as the snapshot has it, with the open tab's object, link and choice still selected when the snapshot has them.
        /// </summary>
        private void RestoreMap(byte[] ArraySnapshotByte)
        {
            int SelectedBoxIndex = GetSelectedIndex(lvCollisionsBoxes);
            int SelectedMineIndex = GetSelectedIndex(lvTrackMines);
            int SelectedLinkIndex = lsTrackLinks.SelectedIndex;
            int SelectedChoiceIndex = lsTrackChoices.SelectedIndex;
            string SelectedTrackObjectName = string.Empty;
            if (SelectedTrackObject != null)
            {
                SelectedTrackObjectName = RaceTrackLayout.GetObjectName(SelectedTrackObject);
            }

            RacingMapViewer.ActiveMap.RestoreSnapshot(ArraySnapshotByte);
            pgTrackInfo.SelectedObject = RacingMapViewer.ActiveMap.TrackInfo;
            ShowCollisionBoxes();
            ShowTrackMines();
            ShowTrackLayout();

            switch (tabToolBox.SelectedIndex)
            {
                case CollisionBoxesTabIndex:
                    SelectListItem(lvCollisionsBoxes, SelectedBoxIndex);
                    break;

                case TrackLayoutTabIndex:
                    SelectTrackObjectByName(SelectedTrackObjectName, SelectedLinkIndex, SelectedChoiceIndex);
                    break;

                case TrackMinesTabIndex:
                    SelectListItem(lvTrackMines, SelectedMineIndex);
                    break;
            }

            ShowHistory();
        }

        private static int GetSelectedIndex(ListView SelectionList)
        {
            if (SelectionList.SelectedIndices.Count == 0)
            {
                return -1;
            }

            return SelectionList.SelectedIndices[0];
        }

        private static void SelectListItem(ListView SelectionList, int ItemIndex)
        {
            if (ItemIndex >= 0 && ItemIndex < SelectionList.Items.Count)
            {
                SelectionList.Items[ItemIndex].Selected = true;
                SelectionList.EnsureVisible(ItemIndex);
            }
        }

        private void SelectTrackObjectByName(string TrackObjectName, int LinkIndex, int ChoiceIndex)
        {
            for (int O = 0; O < lvTrackObjects.Items.Count; ++O)
            {
                if (lvTrackObjects.Items[O].Text == TrackObjectName)
                {
                    SelectListItem(lvTrackObjects, O);
                    if (LinkIndex < lsTrackLinks.Items.Count)
                    {
                        lsTrackLinks.SelectedIndex = LinkIndex;
                    }

                    if (ChoiceIndex < lsTrackChoices.Items.Count)
                    {
                        lsTrackChoices.SelectedIndex = ChoiceIndex;
                    }

                    return;
                }
            }
        }

        private void SaveMap()
        {
            FinishEdit();
            SaveItem(FilePath, null);
            History.MarkSaved();
            ShowHistory();
        }

        /// <summary>
        /// Saves the map if the user wants to. Returns false when the user would rather stay on it.
        /// </summary>
        private bool AskToSave(string Question)
        {
            switch (MessageBox.Show(this, Question, MapLogicName, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question))
            {
                case DialogResult.Yes:
                    SaveMap();
                    return true;

                case DialogResult.No:
                    return true;
            }

            return false;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);

            FinishEdit();
            if (!History.IsSaved)
            {
                e.Cancel = !AskToSave("Save the changes to this map before closing it?");
            }
        }

        private Object3D GetObjectUnderMouse(MouseEventArgs e, int TabIndex)
        {
            switch (TabIndex)
            {
                case CollisionBoxesTabIndex:
                    return RacingMapViewer.ActiveMap.GetCollisionBoxUnderMouse(e.X, e.Y, RacingMapViewer.ControlViewport,
                                                                                                RacingMapViewer.ActiveMap.ListView[0].Camera.View,
                                                                                                RacingMapViewer.ActiveMap.ListView[0].Camera.Projection);

                case TrackLayoutTabIndex:
                    return RacingMapViewer.GetTrackMarkerUnderMouse(e.X, e.Y);

                case TrackMinesTabIndex:
                    return RacingMapViewer.ActiveMap.GetTrackMineUnderMouse(e.X, e.Y, RacingMapViewer.ControlViewport,
                                                                                                RacingMapViewer.ActiveMap.ListView[0].Camera.View,
                                                                                                RacingMapViewer.ActiveMap.ListView[0].Camera.Projection);
            }

            return null;
        }

        private void OnObjectSelected(Object3D SelectedObject)
        {
            switch (tabToolBox.SelectedIndex)
            {
                case CollisionBoxesTabIndex:
                    pgCollisionBox.SelectedObject = SelectedObject;
                    break;

                case TrackLayoutTabIndex:
                    SelectTrackMarker(SelectedObject);
                    break;

                case TrackMinesTabIndex:
                    pgTrackMine.SelectedObject = SelectedObject;
                    break;
            }
        }

        protected void ListMenuItemsSelected(List<string> Items)
        {
            if (Items == null)
            {
                return;
            }

            for (int I = 0; I < Items.Count; I++)
            {
                switch (ItemSelectionChoice)
                {
                    case ItemSelectionChoices.Tile:
                        break;

                    case ItemSelectionChoices.TileAsBackground:
                        break;

                    case ItemSelectionChoices.Scenery:
                        SelectScenery(Items[I]);
                        break;
                }
            }
        }

        /// <summary>
        /// Gives the map the scenery picked, a file of Content/Racing/Scenery, or none for the None entry, and draws it with its track.
        /// The history starts over, since the edits before it were made to the tracks of the scenery before.
        /// </summary>
        private void SelectScenery(string SceneryItem)
        {
            FinishEdit();
            bool HasEdits = History.CanUndo || History.CanRedo;
            if (HasEdits && !History.IsSaved && !AskToSave("Save the changes to this map before changing its scenery? Those to the scenery's tracks are lost otherwise."))
            {
                return;
            }

            string SceneryPath = string.Empty;
            if (SceneryItem.StartsWith(SceneryFolder) && SceneryItem.EndsWith(SceneryExtension))
            {
                SceneryPath = SceneryItem.Substring(SceneryFolder.Length, SceneryItem.Length - SceneryFolder.Length - SceneryExtension.Length);
            }

            RacingMapViewer.ActiveMap.TrackInfo.SceneryPath = SceneryPath;
            RacingMapViewer.ActiveMap.LoadScenery();
            pgTrackInfo.Refresh();
            ShowTrackLayout();
            PlaceCameraBehindStart();
            History = new SnapshotHistory(RacingMapViewer.ActiveMap.CreateSnapshot());
            History.MarkUnsaved();
            ShowHistory();
        }

        private void btnSelectScenery_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Scenery;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathRacingScenery, null, false));
        }

        /// <summary>
        /// A new track index takes the map to that track of the scenery.
        /// </summary>
        private void pgTrackInfo_PropertyValueChanged(object s, PropertyValueChangedEventArgs e)
        {
            RacingMapViewer.ActiveMap.LoadTrack();
            ShowTrackLayout();
            RecordEdit();
        }

        private void pgMapObject_PropertyValueChanged(object s, PropertyValueChangedEventArgs e)
        {
            RecordEdit();
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveMap();
        }

        /// <summary>
        /// Starts the game on a race of the map, saved first since the game reads its files.
        /// </summary>
        private void tsmTestRace_Click(object sender, EventArgs e)
        {
            FinishEdit();
            RaceDialog.ShowTrack(new RaceTrackCheck(RacingMapViewer.ActiveMap.Layout), History.IsSaved);
            if (RaceDialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            if (!History.IsSaved)
            {
                SaveMap();
            }

            RacingTestRaceScreen.StartGame(MapLogicName, RaceDialog.GetCraftFilePath(), RaceDialog.GetDifficulty(), RaceDialog.GetRaceMode());
        }

        private void ProjectEternityRacingEditor_Shown(object sender, EventArgs e)
        {
            RacingMapViewer.GetObjectUnderMouse = delegate (MouseEventArgs E) { return GetObjectUnderMouse(E, tabToolBox.SelectedIndex); };
            RacingMapViewer.OnObjectSelected = OnObjectSelected;
            RacingMapViewer.OnPlaceChosen = AddObjectAtPlace;
            RacingMapViewer.MouseUp += new MouseEventHandler(RacingMapViewer_MouseUp);
            RacingMapViewer.MouseWheel += new MouseEventHandler(RacingMapViewer_MouseWheel);
            RacingMapViewer.KeyDown += new KeyEventHandler(RacingMapViewer_KeyDown);
        }

        private void RacingMapViewer_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.End:
                    DropSelectedObject();
                    break;

                case Keys.Escape:
                    StopChoosing();
                    break;
            }
        }

        /// <summary>
        /// The next click in the viewport chooses where the object added goes.
        /// </summary>
        private void StartChoosingPlace(AddedObjects AddedObject, string AddedObjectName)
        {
            IsChoosingLinkEnd = false;
            this.AddedObject = AddedObject;
            RacingMapViewer.IsChoosingPlace = true;
            tslInformation.Text = "Click where the new " + AddedObjectName + " goes. Escape cancels.";
        }

        /// <summary>
        /// Lets go of the link's end or of the place that was to be picked.
        /// </summary>
        private void StopChoosing()
        {
            IsChoosingLinkEnd = false;
            RacingMapViewer.IsChoosingPlace = false;
            tslInformation.Text = string.Empty;
        }

        private void AddObjectAtPlace(Vector3 ChosenPlace)
        {
            StopChoosing();
            switch (AddedObject)
            {
                case AddedObjects.CollisionBox:
                    AddCollisionBox(ChosenPlace);
                    break;

                case AddedObjects.TrackObject:
                    AddTrackObject(ChosenPlace);
                    break;

                case AddedObjects.Mine:
                    AddTrackMine(ChosenPlace);
                    break;
            }
        }

        /// <summary>
        /// Tells the camera's new speed, unless the status bar asks to pick a link's end or a place.
        /// </summary>
        private void RacingMapViewer_MouseWheel(object sender, MouseEventArgs e)
        {
            if (!IsChoosingLinkEnd && !RacingMapViewer.IsChoosingPlace)
            {
                tslInformation.Text = "Camera speed: " + RacingMapViewer.MapCamera.CameraSpeed.ToString("0");
            }
        }

        private void RacingMapViewer_MouseUp(object sender, MouseEventArgs e)
        {
            ShowMovedObject();
        }

        /// <summary>
        /// Once an object is let go, its properties show where it was moved, the race track is built again from the places its markers wrote,
        /// and the move is recorded.
        /// </summary>
        private void ShowMovedObject()
        {
            RacingMapViewer.UpdateTrackMarkers();
            pgCollisionBox.Refresh();
            pgTrackMine.Refresh();

            if (RacingMapViewer.HasTrackChanged)
            {
                RacingMapViewer.HasTrackChanged = false;
                RacingMapViewer.ActiveMap.LoadTrack();
                pgTrackObject.Refresh();
            }

            RecordEdit();
        }

        #region Collision Boxes

        private void ShowCollisionBoxes()
        {
            pgCollisionBox.SelectedObject = null;
            lvCollisionsBoxes.Items.Clear();
            for (int C = 0; C < RacingMapViewer.ActiveMap.GetCollisionBoxCount(); ++C)
            {
                lvCollisionsBoxes.Items.Add(new ListViewItem("Collision Box " + (lvCollisionsBoxes.Items.Count + 1)));
            }
        }

        private void btnAddCollisionBox_Click(object sender, EventArgs e)
        {
            StartChoosingPlace(AddedObjects.CollisionBox, "collision box");
        }

        private void AddCollisionBox(Vector3 GroundPosition)
        {
            CollisionBox NewCollisionBox = RacingMapViewer.ActiveMap.CreateCollisionBox();
            NewCollisionBox.Position = GroundPosition - Vector3.UnitY * RacingMapViewer.GetGroundHeight(NewCollisionBox);
            lvCollisionsBoxes.SelectedIndices.Clear();
            lvCollisionsBoxes.Items.Add(new ListViewItem("Collision Box " + (lvCollisionsBoxes.Items.Count + 1)));
            lvCollisionsBoxes.Items[lvCollisionsBoxes.Items.Count - 1].Selected = true;
            RecordEdit();
        }

        private void btnRemoveCollisionBox_Click(object sender, EventArgs e)
        {
            if (lvCollisionsBoxes.SelectedIndices.Count > 0)
            {
                RacingMapViewer.ActiveMap.RemoveCollisionBox(lvCollisionsBoxes.SelectedIndices[0]);
                lvCollisionsBoxes.Items.RemoveAt(lvCollisionsBoxes.SelectedIndices[0]);
                pgCollisionBox.SelectedObject = null;
                RacingMapViewer.SelectObject(null);
                RecordEdit();
            }
        }

        private void lvCollisionsBoxes_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lvCollisionsBoxes.SelectedIndices.Count > 0)
            {
                Object3D SelectedCollisionBox = RacingMapViewer.ActiveMap.GetCollisionBox(lvCollisionsBoxes.SelectedIndices[0]);
                pgCollisionBox.SelectedObject = SelectedCollisionBox;
                RacingMapViewer.SelectObject(SelectedCollisionBox);
            }
        }

        #endregion

        #region Track Layout

        /// <summary>
        /// Lists the objects of the map's track and gives each a marker in the viewport, or clears them when the map has no track.
        /// </summary>
        private void ShowTrackLayout()
        {
            lvTrackObjects.Items.Clear();
            lsTrackLinks.Items.Clear();
            lsTrackChoices.Items.Clear();
            pgTrackObject.SelectedObject = null;
            SelectedTrackObject = null;
            ListSelectedTrackObjectLink.Clear();
            StopChoosing();
            RacingMapViewer.SelectedTrackLink = null;
            RacingMapViewer.ListTrackObjectMarker.Clear();
            RacingMapViewer.ListTrackWidthMarker.Clear();
            RacingMapViewer.SelectObject(null);

            RaceTrackLayout Layout = RacingMapViewer.ActiveMap.Layout;
            pgTrackLayout.SelectedObject = Layout;
            ChoiceCosts.Follow(Layout);
            if (Layout == null)
            {
                return;
            }

            foreach (RaceTrackObject ShownObject in Layout.GetAllObjects())
            {
                lvTrackObjects.Items.Add(new ListViewItem(RaceTrackLayout.GetObjectName(ShownObject)));
                RacingMapViewer.ListTrackObjectMarker.Add(new TrackObjectMarker(RacingMapViewer.GraphicsDevice, RacingMapViewer.ActiveMap.ListView[0].Camera.Projection, ShownObject));
            }
        }

        /// <summary>
        /// Puts the camera behind and above the track's first player start, looking at it, when the track has one.
        /// </summary>
        private void PlaceCameraBehindStart()
        {
            RaceTrackLayout Layout = RacingMapViewer.ActiveMap.Layout;
            if (Layout == null || Layout.ListPlayerStart.Count == 0)
            {
                return;
            }

            RaceTrackObject FirstStart = Layout.ListPlayerStart[0];
            Vector3 StartPosition = TrackEditorSpace.ToWorldUnits(FirstStart.Location);
            Vector3 StartForward = TrackEditorSpace.ToWorldAxes(FirstStart.GetYawDirection());
            Vector3 WorldUp = TrackEditorSpace.ToWorldAxes(System.Numerics.Vector3.UnitZ);
            Camera3D MapCamera = RacingMapViewer.ActiveMap.ListView[0].Camera;
            MapCamera.CameraPosition3D = StartPosition - StartForward * CameraDistanceBehindStart + WorldUp * CameraHeightOverStart;
            MapCamera.CameraRotation = Matrix.CreateWorld(Vector3.Zero, Vector3.Normalize(StartPosition - MapCamera.CameraPosition3D), WorldUp);
        }

        /// <summary>
        /// A track object picked while choosing a link's end becomes that end. Otherwise picking selects its object, or its link for a width marker.
        /// </summary>
        private void SelectTrackMarker(Object3D SelectedMarker)
        {
            foreach (TrackWidthMarker ActiveWidthMarker in RacingMapViewer.ListTrackWidthMarker)
            {
                if (ActiveWidthMarker == SelectedMarker)
                {
                    pgTrackObject.SelectedObject = ActiveWidthMarker.TrackLink;
                    return;
                }
            }

            for (int O = 0; O < RacingMapViewer.ListTrackObjectMarker.Count; ++O)
            {
                if (RacingMapViewer.ListTrackObjectMarker[O] == SelectedMarker)
                {
                    PickTrackObject(RacingMapViewer.ListTrackObjectMarker[O].TrackObject);
                    lvTrackObjects.SelectedIndices.Clear();
                    lvTrackObjects.Items[O].Selected = true;
                    lvTrackObjects.EnsureVisible(O);
                    return;
                }
            }
        }

        /// <summary>
        /// While choosing a link's end, links the selected object to the one picked, which becomes the selected object so that a chain of links goes on from it.
        /// </summary>
        private void PickTrackObject(RaceTrackObject PickedObject)
        {
            if (PickedObject == SelectedTrackObject)
            {
                return;
            }

            if (IsChoosingLinkEnd)
            {
                StopChoosing();
                OfferChoices(RacingMapViewer.ActiveMap.Layout.AddLink(SelectedTrackObject, PickedObject));
                RacingMapViewer.ActiveMap.LoadTrack();
                RecordEdit();
            }

            SelectTrackObject(PickedObject);
        }

        /// <summary>
        /// Asks to add a choice for each link the new link makes a way to the next checkpoint, which the bots ignore otherwise.
        /// </summary>
        private void OfferChoices(RaceTrackLink NewLink)
        {
            foreach (RaceTrackLink IgnoredLink in new TrackBranchSearch(RacingMapViewer.ActiveMap.Layout, NewLink).ListIgnoredLink)
            {
                string StartName = RaceTrackLayout.GetObjectName(IgnoredLink.StartObject);
                string Question = "The bots only take the links the choices of " + StartName + " name. Add a choice to " + RaceTrackLayout.GetObjectName(IgnoredLink.EndObject) + "?";
                if (MessageBox.Show(this, Question, MapLogicName, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    RacingMapViewer.ActiveMap.Layout.AddChoice(IgnoredLink);
                }
            }
        }

        /// <summary>
        /// Shows the object's properties and lists its links, those leaving it then those reaching it, and its choices. The first link shows its
        /// width markers until another is picked in the list.
        /// </summary>
        private void SelectTrackObject(RaceTrackObject SelectedObject)
        {
            SelectedTrackObject = SelectedObject;
            pgTrackObject.SelectedObject = SelectedObject;
            lsTrackLinks.Items.Clear();
            ListSelectedTrackObjectLink.Clear();

            foreach (RaceTrackLink LeavingLink in SelectedObject.ListLink)
            {
                ListSelectedTrackObjectLink.Add(LeavingLink);
                lsTrackLinks.Items.Add("To " + RaceTrackLayout.GetObjectName(LeavingLink.EndObject));
            }

            foreach (RaceTrackLink ReachingLink in SelectedObject.ListIncomingLink)
            {
                ListSelectedTrackObjectLink.Add(ReachingLink);
                lsTrackLinks.Items.Add("From " + RaceTrackLayout.GetObjectName(ReachingLink.StartObject));
            }

            ShowTrackChoices();
            if (ListSelectedTrackObjectLink.Count > 0)
            {
                SelectTrackLink(ListSelectedTrackObjectLink[0]);
            }
            else
            {
                SelectTrackLink(null);
            }
        }

        /// <summary>
        /// Draws the link in its selected color and gives it a marker on each of its widths, or takes them away for no link.
        /// </summary>
        private void SelectTrackLink(RaceTrackLink SelectedLink)
        {
            RacingMapViewer.SelectedTrackLink = SelectedLink;
            RacingMapViewer.ListTrackWidthMarker.Clear();
            if (SelectedLink == null)
            {
                return;
            }

            GraphicsDevice ViewerDevice = RacingMapViewer.GraphicsDevice;
            Matrix Projection = RacingMapViewer.ActiveMap.ListView[0].Camera.Projection;
            RacingMapViewer.ListTrackWidthMarker.Add(new TrackWidthMarker(ViewerDevice, Projection, SelectedLink, TrackWidthMarker.LinkWidths.StartLeft));
            RacingMapViewer.ListTrackWidthMarker.Add(new TrackWidthMarker(ViewerDevice, Projection, SelectedLink, TrackWidthMarker.LinkWidths.StartRight));
            RacingMapViewer.ListTrackWidthMarker.Add(new TrackWidthMarker(ViewerDevice, Projection, SelectedLink, TrackWidthMarker.LinkWidths.EndLeft));
            RacingMapViewer.ListTrackWidthMarker.Add(new TrackWidthMarker(ViewerDevice, Projection, SelectedLink, TrackWidthMarker.LinkWidths.EndRight));
        }

        private void lvTrackObjects_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lvTrackObjects.SelectedIndices.Count > 0)
            {
                TrackObjectMarker SelectedMarker = RacingMapViewer.ListTrackObjectMarker[lvTrackObjects.SelectedIndices[0]];
                PickTrackObject(SelectedMarker.TrackObject);
                RacingMapViewer.SelectObject(SelectedMarker);
            }
        }

        private void lsTrackLinks_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lsTrackLinks.SelectedIndex >= 0)
            {
                RaceTrackLink SelectedLink = ListSelectedTrackObjectLink[lsTrackLinks.SelectedIndex];
                SelectTrackLink(SelectedLink);
                pgTrackObject.SelectedObject = SelectedLink;
            }
        }

        private void ShowTrackChoices()
        {
            lsTrackChoices.Items.Clear();
            foreach (RaceTrackChoice ListedChoice in SelectedTrackObject.ListChoice)
            {
                lsTrackChoices.Items.Add(GetChoiceText(ListedChoice));
            }
        }

        private static string GetChoiceText(RaceTrackChoice ListedChoice)
        {
            string ChoiceText = "Choice: " + RaceTrackLayout.GetObjectName(ListedChoice.Destination) + ", weight " + ListedChoice.Weight;
            if (ListedChoice.IsJump)
            {
                ChoiceText += ", jump";
            }

            return ChoiceText;
        }

        /// <summary>
        /// Shows the choice's properties and its link in the viewport.
        /// </summary>
        private void lsTrackChoices_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lsTrackChoices.SelectedIndex >= 0)
            {
                RaceTrackChoice SelectedChoice = SelectedTrackObject.ListChoice[lsTrackChoices.SelectedIndex];
                SelectTrackLink(SelectedTrackObject.GetLinkTo(SelectedChoice.Destination));
                pgTrackObject.SelectedObject = SelectedChoice;
            }
        }

        /// <summary>
        /// The link picked in the list when it leaves the selected object without a choice naming it yet. Otherwise tells what to pick and returns null.
        /// </summary>
        private RaceTrackLink GetLinkForChoice()
        {
            if (SelectedTrackObject == null || lsTrackLinks.SelectedIndex < 0 || lsTrackLinks.SelectedIndex >= SelectedTrackObject.ListLink.Count)
            {
                tslInformation.Text = "Select a link that leaves the object, a \"To\" link, for the choice to take.";
                return null;
            }

            RaceTrackLink SelectedLink = SelectedTrackObject.ListLink[lsTrackLinks.SelectedIndex];
            foreach (RaceTrackChoice ObjectChoice in SelectedTrackObject.ListChoice)
            {
                if (ObjectChoice.Destination == SelectedLink.EndObject)
                {
                    tslInformation.Text = "A choice already takes this link.";
                    return null;
                }
            }

            tslInformation.Text = string.Empty;
            return SelectedLink;
        }

        private void btnAddTrackChoice_Click(object sender, EventArgs e)
        {
            RaceTrackLink ChosenLink = GetLinkForChoice();
            if (ChosenLink == null)
            {
                return;
            }

            if (RacingMapViewer.ActiveMap.Layout.GetChoiceCheckpointIndex(SelectedTrackObject) < 0)
            {
                tslInformation.Text = RaceTrackLayout.GetObjectName(SelectedTrackObject) + " is on the way to no checkpoint. Link it first.";
                return;
            }

            RacingMapViewer.ActiveMap.Layout.AddChoice(ChosenLink);
            ShowEditedChoices(SelectedTrackObject.ListChoice.Count - 1);
        }

        /// <summary>
        /// The selected choice takes the selected link instead of its own.
        /// </summary>
        private void btnRedirectTrackChoice_Click(object sender, EventArgs e)
        {
            int ChoiceIndex = lsTrackChoices.SelectedIndex;
            if (ChoiceIndex < 0)
            {
                tslInformation.Text = "Select the choice to change, and the link it should take.";
                return;
            }

            RaceTrackLink ChosenLink = GetLinkForChoice();
            if (ChosenLink != null)
            {
                SelectedTrackObject.ListChoice[ChoiceIndex].SetDestination(ChosenLink.EndObject);
                ShowEditedChoices(ChoiceIndex);
            }
        }

        private void btnRemoveTrackChoice_Click(object sender, EventArgs e)
        {
            if (lsTrackChoices.SelectedIndex >= 0)
            {
                RacingMapViewer.ActiveMap.Layout.RemoveChoice(SelectedTrackObject.ListChoice[lsTrackChoices.SelectedIndex]);
                pgTrackObject.SelectedObject = SelectedTrackObject;
                ShowEditedChoices(-1);
            }
        }

        /// <summary>
        /// Builds the race track again after its choices were edited, and lists them with the one at the index selected, or none for -1.
        /// </summary>
        private void ShowEditedChoices(int SelectedChoiceIndex)
        {
            RacingMapViewer.ActiveMap.LoadTrack();
            RecordEdit();
            ShowTrackChoices();
            lsTrackChoices.SelectedIndex = SelectedChoiceIndex;
        }

        private void btnAddTrackObject_Click(object sender, EventArgs e)
        {
            if (RacingMapViewer.ActiveMap.Layout == null || cboTrackObjectType.SelectedIndex < 0)
            {
                return;
            }

            AddedTrackObjectType = ListAddableTrackObjectType[cboTrackObjectType.SelectedIndex];
            StartChoosingPlace(AddedObjects.TrackObject, RaceTrackLayout.GetTypeName(AddedTrackObjectType));
        }

        /// <summary>
        /// Adds an object of the type chosen over the ground position. It is linked from the selected object when Link From Selected is checked.
        /// </summary>
        private void AddTrackObject(Vector3 GroundPosition)
        {
            RaceTrackLayout Layout = RacingMapViewer.ActiveMap.Layout;
            Vector3 NewPosition = GroundPosition - Vector3.UnitY * TrackObjectMarker.GetGroundHeight(AddedTrackObjectType);
            RaceTrackObject NewObject = Layout.AddObject(AddedTrackObjectType, TrackEditorSpace.ToSimulationUnits(NewPosition));
            if (SelectedTrackObject != null && cbLinkFromSelected.Checked)
            {
                Layout.AddLink(SelectedTrackObject, NewObject);
            }

            RacingMapViewer.ActiveMap.LoadTrack();
            ShowTrackLayout();
            SelectTrackObjectInList(NewObject);
            RecordEdit();
        }

        private void SelectTrackObjectInList(RaceTrackObject ListedObject)
        {
            for (int O = 0; O < RacingMapViewer.ListTrackObjectMarker.Count; ++O)
            {
                if (RacingMapViewer.ListTrackObjectMarker[O].TrackObject == ListedObject)
                {
                    lvTrackObjects.Items[O].Selected = true;
                    lvTrackObjects.EnsureVisible(O);
                }
            }
        }

        private void btnRemoveTrackObject_Click(object sender, EventArgs e)
        {
            if (SelectedTrackObject != null)
            {
                RacingMapViewer.ActiveMap.Layout.RemoveObject(SelectedTrackObject);
                RacingMapViewer.ActiveMap.LoadTrack();
                ShowTrackLayout();
                RecordEdit();
            }
        }

        /// <summary>
        /// The next track object picked, in the viewport or the list, becomes the end of a link from the selected one.
        /// </summary>
        private void btnLinkTrackObject_Click(object sender, EventArgs e)
        {
            if (SelectedTrackObject != null)
            {
                RacingMapViewer.IsChoosingPlace = false;
                IsChoosingLinkEnd = true;
                tslInformation.Text = "Pick the object the link from " + RaceTrackLayout.GetObjectName(SelectedTrackObject) + " goes to.";
            }
        }

        private void btnRemoveTrackLink_Click(object sender, EventArgs e)
        {
            if (lsTrackLinks.SelectedIndex >= 0)
            {
                RacingMapViewer.ActiveMap.Layout.RemoveLink(ListSelectedTrackObjectLink[lsTrackLinks.SelectedIndex]);
                RacingMapViewer.ActiveMap.LoadTrack();
                SelectTrackObject(SelectedTrackObject);
                RecordEdit();
            }
        }

        /// <summary>
        /// A place typed in moves the markers, and the race track is built again. A choice's text and cost show its new values.
        /// </summary>
        private void pgTrackObject_PropertyValueChanged(object s, PropertyValueChangedEventArgs e)
        {
            foreach (TrackObjectMarker ActiveObjectMarker in RacingMapViewer.ListTrackObjectMarker)
            {
                ActiveObjectMarker.PlaceOnTrackObject();
            }

            foreach (TrackWidthMarker ActiveWidthMarker in RacingMapViewer.ListTrackWidthMarker)
            {
                ActiveWidthMarker.PlaceOnLink();
            }

            RacingMapViewer.ActiveMap.LoadTrack();
            RecordEdit();
            pgTrackObject.Refresh();
            for (int C = 0; C < lsTrackChoices.Items.Count; ++C)
            {
                lsTrackChoices.Items[C] = GetChoiceText(SelectedTrackObject.ListChoice[C]);
            }
        }

        #endregion

        #region Mines

        private void ShowTrackMines()
        {
            pgTrackMine.SelectedObject = null;
            lvTrackMines.Items.Clear();
            for (int M = 0; M < RacingMapViewer.ActiveMap.GetTrackMineCount(); ++M)
            {
                lvTrackMines.Items.Add(new ListViewItem("Mine " + (lvTrackMines.Items.Count + 1)));
            }
        }

        private void btnAddTrackMine_Click(object sender, EventArgs e)
        {
            StartChoosingPlace(AddedObjects.Mine, "mine");
        }

        private void AddTrackMine(Vector3 GroundPosition)
        {
            TrackMine NewTrackMine = RacingMapViewer.ActiveMap.CreateTrackMine();
            NewTrackMine.Position = GroundPosition - Vector3.UnitY * RacingMapViewer.GetGroundHeight(NewTrackMine);
            lvTrackMines.SelectedIndices.Clear();
            lvTrackMines.Items.Add(new ListViewItem("Mine " + (lvTrackMines.Items.Count + 1)));
            lvTrackMines.Items[lvTrackMines.Items.Count - 1].Selected = true;
            RecordEdit();
        }

        private void btnRemoveTrackMine_Click(object sender, EventArgs e)
        {
            if (lvTrackMines.SelectedIndices.Count > 0)
            {
                RacingMapViewer.ActiveMap.RemoveTrackMine(lvTrackMines.SelectedIndices[0]);
                lvTrackMines.Items.RemoveAt(lvTrackMines.SelectedIndices[0]);
                pgTrackMine.SelectedObject = null;
                RacingMapViewer.SelectObject(null);
                RecordEdit();
            }
        }

        private void lvTrackMines_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lvTrackMines.SelectedIndices.Count > 0)
            {
                TrackMine SelectedTrackMine = RacingMapViewer.ActiveMap.GetTrackMine(lvTrackMines.SelectedIndices[0]);
                pgTrackMine.SelectedObject = SelectedTrackMine;
                RacingMapViewer.SelectObject(SelectedTrackMine);
            }
        }

        #endregion
    }
}
