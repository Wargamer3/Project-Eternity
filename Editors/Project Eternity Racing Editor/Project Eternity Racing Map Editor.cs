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
        /// <summary>
        /// Distance from the selected object to a new track object, in simulation units.
        /// </summary>
        private const float NewObjectSpacing = 4000f;
        /// <summary>
        /// Distance from the camera to a new track object when no object is selected, in world units.
        /// </summary>
        private const float NewObjectDistanceFromCamera = 100f;

        private ItemSelectionChoices ItemSelectionChoice;

        private RadioButton cbMoveObject;
        private RadioButton cbRotateObject;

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

        public ProjectEternityRacingMapEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream fs = File.Create(FilePath);
                fs.Close();
                string MapLogicName = FilePath.Substring(0, FilePath.Length - 4).Substring(20);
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
            string MapLogicName = FilePath.Substring(0, FilePath.Length - 4).Substring(20);

            RacingMapViewer.Preload();
            RacingMapViewer.ActiveMap = new RacingMap(MapLogicName);
            RacingMapViewer.ActiveMap.Content = RacingMapViewer.content;
            RacingMapViewer.ActiveMap.Load();
            RacingMapViewer.ActiveCamera = RacingMapViewer.ActiveMap.ListView[0].Camera = new FreeCamera(RacingMapViewer.GraphicsDevice);
            RacingMapViewer.ActiveMap.ListView[0].Camera.MoveCamera(250, Vector3.Forward);
            RacingMapViewer.BackgroundGrid = new Lines3D(RacingMapViewer.GraphicsDevice, RacingMapViewer.ActiveMap.ListView[0].Camera.Projection);
            RacingMapViewer.MoveHelper = new CrossArrow3D(RacingMapViewer.GraphicsDevice, RacingMapViewer.ActiveMap.ListView[0].Camera.Projection);
            RacingMapViewer.RotationHelper = new CrossRing3D(RacingMapViewer.GraphicsDevice, RacingMapViewer.ActiveMap.ListView[0].Camera.Projection);
            RacingMapViewer.LayoutDrawer = new TrackLayoutDrawer(RacingMapViewer.GraphicsDevice);
            pgTrackInfo.SelectedObject = RacingMapViewer.ActiveMap.TrackInfo;

            for (int C = 0; C < RacingMapViewer.ActiveMap.GetCollisionBoxCount(); ++C)
            {
                lvCollisionsBoxes.Items.Add(new ListViewItem("Collision Box " + (lvCollisionsBoxes.Items.Count + 1)));
            }

            for (int M = 0; M < RacingMapViewer.ActiveMap.GetTrackMineCount(); ++M)
            {
                lvTrackMines.Items.Add(new ListViewItem("Mine " + (lvTrackMines.Items.Count + 1)));
            }

            ShowTrackLayout();
            PlaceCameraBehindStart();
        }

        private Object3D GetObjectUnderMouse(MouseEventArgs e, int TabIndex)
        {
            switch (TabIndex)
            {
                case CollisionBoxesTabIndex:
                    return RacingMapViewer.ActiveMap.GetCollisionBoxUnderMouse(e.X, e.Y, RacingMapViewer.GraphicsDevice.Viewport,
                                                                                                RacingMapViewer.ActiveMap.ListView[0].Camera.View,
                                                                                                RacingMapViewer.ActiveMap.ListView[0].Camera.Projection);

                case TrackLayoutTabIndex:
                    return RacingMapViewer.GetTrackMarkerUnderMouse(e.X, e.Y);

                case TrackMinesTabIndex:
                    return RacingMapViewer.ActiveMap.GetTrackMineUnderMouse(e.X, e.Y, RacingMapViewer.GraphicsDevice.Viewport,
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
        /// </summary>
        private void SelectScenery(string SceneryItem)
        {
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
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, null);
        }

        private void ProjectEternityRacingEditor_Shown(object sender, EventArgs e)
        {
            RacingMapViewer.GetObjectUnderMouse = delegate (MouseEventArgs E) { return GetObjectUnderMouse(E, tabToolBox.SelectedIndex); };
            RacingMapViewer.OnObjectSelected = OnObjectSelected;
            RacingMapViewer.MouseUp += new MouseEventHandler(RacingMapViewer_MouseUp);
        }

        /// <summary>
        /// Once a marker is let go, the race track is built again from the places it wrote.
        /// </summary>
        private void RacingMapViewer_MouseUp(object sender, MouseEventArgs e)
        {
            if (RacingMapViewer.HasTrackChanged)
            {
                RacingMapViewer.HasTrackChanged = false;
                RacingMapViewer.ActiveMap.LoadTrack();
                pgTrackObject.Refresh();
            }
        }

        #region Collision Boxes

        private void btnAddCollisionBox_Click(object sender, EventArgs e)
        {
            RacingMapViewer.ActiveMap.CreateCollisionBox();
            lvCollisionsBoxes.Items.Add(new ListViewItem("Collision Box " + (lvCollisionsBoxes.Items.Count + 1)));
        }

        private void btnRemoveCollisionBox_Click(object sender, EventArgs e)
        {
            if (lvCollisionsBoxes.SelectedIndices.Count > 0)
            {
                RacingMapViewer.ActiveMap.RemoveCollisionBox(lvCollisionsBoxes.SelectedIndices[0]);
                lvCollisionsBoxes.Items.RemoveAt(lvCollisionsBoxes.SelectedIndices[0]);
                pgCollisionBox.SelectedObject = null;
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
            pgTrackObject.SelectedObject = null;
            SelectedTrackObject = null;
            ListSelectedTrackObjectLink.Clear();
            IsChoosingLinkEnd = false;
            RacingMapViewer.SelectedTrackLink = null;
            RacingMapViewer.ListTrackObjectMarker.Clear();
            RacingMapViewer.ListTrackWidthMarker.Clear();
            RacingMapViewer.SelectObject(null);

            RaceTrackLayout Layout = RacingMapViewer.ActiveMap.Layout;
            pgTrackLayout.SelectedObject = Layout;
            if (Layout == null)
            {
                return;
            }

            foreach (RaceTrackObject ShownObject in Layout.GetAllObjects())
            {
                lvTrackObjects.Items.Add(new ListViewItem(GetTrackObjectName(ShownObject)));
                RacingMapViewer.ListTrackObjectMarker.Add(new TrackObjectMarker(RacingMapViewer.GraphicsDevice, RacingMapViewer.ActiveMap.ListView[0].Camera.Projection, ShownObject));
            }
        }

        private static string GetTrackObjectName(RaceTrackObject NamedObject)
        {
            return RaceTrackLayout.GetTypeName(NamedObject.ObjectType) + " " + NamedObject.ObjectIndex;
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
                IsChoosingLinkEnd = false;
                tslInformation.Text = string.Empty;
                RacingMapViewer.ActiveMap.Layout.AddLink(SelectedTrackObject, PickedObject);
                RacingMapViewer.ActiveMap.LoadTrack();
            }

            SelectTrackObject(PickedObject);
        }

        /// <summary>
        /// Shows the object's properties and lists its links, those leaving it then those reaching it. The first one shows its width markers
        /// until another is picked in the list.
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
                lsTrackLinks.Items.Add("To " + GetTrackObjectName(LeavingLink.EndObject));
            }

            foreach (RaceTrackLink ReachingLink in SelectedObject.ListIncomingLink)
            {
                ListSelectedTrackObjectLink.Add(ReachingLink);
                lsTrackLinks.Items.Add("From " + GetTrackObjectName(ReachingLink.StartObject));
            }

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

        /// <summary>
        /// Adds an object of the type chosen. Placed after the selected object, along the link reaching it or its yaw, it is linked from it
        /// when Link From Selected is checked. With no object selected, it is placed in front of the camera.
        /// </summary>
        private void btnAddTrackObject_Click(object sender, EventArgs e)
        {
            RaceTrackLayout Layout = RacingMapViewer.ActiveMap.Layout;
            if (Layout == null || cboTrackObjectType.SelectedIndex < 0)
            {
                return;
            }

            System.Numerics.Vector3 NewLocation;
            if (SelectedTrackObject == null)
            {
                Camera3D MapCamera = RacingMapViewer.ActiveMap.ListView[0].Camera;
                NewLocation = TrackEditorSpace.ToSimulationUnits(MapCamera.CameraPosition3D + MapCamera.Forward * NewObjectDistanceFromCamera);
            }
            else
            {
                NewLocation = SelectedTrackObject.Location + GetForwardFromSelectedObject() * NewObjectSpacing;
            }

            RaceTrackObject NewObject = Layout.AddObject(ListAddableTrackObjectType[cboTrackObjectType.SelectedIndex], NewLocation);
            if (SelectedTrackObject != null && cbLinkFromSelected.Checked)
            {
                Layout.AddLink(SelectedTrackObject, NewObject);
            }

            RacingMapViewer.ActiveMap.LoadTrack();
            ShowTrackLayout();
            SelectTrackObjectInList(NewObject);
        }

        /// <summary>
        /// The horizontal way the track goes at the selected object: along the first link reaching it, or its yaw when none does.
        /// </summary>
        private System.Numerics.Vector3 GetForwardFromSelectedObject()
        {
            if (SelectedTrackObject.ListIncomingLink.Count > 0)
            {
                RaceTrackLink ReachingLink = SelectedTrackObject.ListIncomingLink[0];
                System.Numerics.Vector3 Span = ReachingLink.EndObject.Location - ReachingLink.StartObject.Location;
                Span.Z = 0f;
                if (Span.LengthSquared() > 0f)
                {
                    return System.Numerics.Vector3.Normalize(Span);
                }
            }

            return SelectedTrackObject.GetYawDirection();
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
            }
        }

        /// <summary>
        /// The next track object picked, in the viewport or the list, becomes the end of a link from the selected one.
        /// </summary>
        private void btnLinkTrackObject_Click(object sender, EventArgs e)
        {
            if (SelectedTrackObject != null)
            {
                IsChoosingLinkEnd = true;
                tslInformation.Text = "Pick the object the link from " + GetTrackObjectName(SelectedTrackObject) + " goes to.";
            }
        }

        private void btnRemoveTrackLink_Click(object sender, EventArgs e)
        {
            if (lsTrackLinks.SelectedIndex >= 0)
            {
                RacingMapViewer.ActiveMap.Layout.RemoveLink(ListSelectedTrackObjectLink[lsTrackLinks.SelectedIndex]);
                RacingMapViewer.ActiveMap.LoadTrack();
                SelectTrackObject(SelectedTrackObject);
            }
        }

        /// <summary>
        /// A place typed in moves the markers, and the race track is built again.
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
        }

        #endregion

        #region Mines

        private void btnAddTrackMine_Click(object sender, EventArgs e)
        {
            RacingMapViewer.ActiveMap.CreateTrackMine();
            lvTrackMines.Items.Add(new ListViewItem("Mine " + (lvTrackMines.Items.Count + 1)));
        }

        private void btnRemoveTrackMine_Click(object sender, EventArgs e)
        {
            if (lvTrackMines.SelectedIndices.Count > 0)
            {
                RacingMapViewer.ActiveMap.RemoveTrackMine(lvTrackMines.SelectedIndices[0]);
                lvTrackMines.Items.RemoveAt(lvTrackMines.SelectedIndices[0]);
                pgTrackMine.SelectedObject = null;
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
