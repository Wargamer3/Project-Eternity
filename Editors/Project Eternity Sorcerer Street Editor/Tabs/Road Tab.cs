using System;
using System.Windows.Forms;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Editors.ConquestMapEditor;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.Editors.MapEditor
{
    /// <summary>
    /// The roads by which a piece can leave each square.
    /// </summary>
    public class SorcererStreetRoadTab : IMapEditorTab
    {
        private const int SideThickness = 5;
        private const int HoveredSideOpacity = 120;

        private static readonly float[] ArrayDirection = new float[] { DirectionDown, DirectionRight, DirectionUp, DirectionLeft };

        private readonly SorcererStreetMap ActiveMap;
        private BattleMapViewerControl _BattleMapViewer;
        private IMapHelper _Helper;
        private ComboBox cbRoad;
        private Point HoveredSquare;
        private float HoveredDirection;

        public BattleMapViewerControl BattleMapViewer
        {
            get
            {
                return _BattleMapViewer;
            }

            set
            {
                _BattleMapViewer = value;
            }
        }

        public IMapHelper Helper
        {
            get
            {
                return _Helper;
            }

            set
            {
                _Helper = value;
            }
        }

        public SorcererStreetRoadTab(SorcererStreetMap ActiveMap)
        {
            this.ActiveMap = ActiveMap;
        }

        public TabPage InitTab(MenuStrip mnuToolBar)
        {
            ExtraTabsUserControl ExtraTabs = new ExtraTabsUserControl();
            cbRoad = ExtraTabs.cbRoad;
            cbRoad.SelectedIndex = Convert.ToInt32(SquareRoads.Roads.Closed);

            return ExtraTabs.tabRoads;
        }

        public void OnMapLoaded()
        {
        }

        public bool TabProcessCmdKey(ref Message msg, System.Windows.Forms.Keys keyData)
        {
            return false;
        }

        public void TabOnMouseDown(MouseEventArgs e)
        {
            OnMouseMove(e);
        }

        public void TabOnMouseUp(MouseEventArgs e)
        {
        }

        public void OnMouseMove(MouseEventArgs e)
        {
            HoverSide(e.X + ActiveMap.Camera2DPosition.X, e.Y + ActiveMap.Camera2DPosition.Y);
            if (e.Button == MouseButtons.Left)
            {
                PaintRoad((SquareRoads.Roads)cbRoad.SelectedIndex);
            }
            else if (e.Button == MouseButtons.Right)
            {
                PaintRoad(SquareRoads.Roads.Open);
            }
        }

        public void OnMapResize(int NewMapSizeX, int NewMapSizeY)
        {
            for (int R = ActiveMap.ListSquareRoads.Count - 1; R >= 0; R--)
            {
                Point GridPosition = ActiveMap.ListSquareRoads[R].GridPosition;
                if (GridPosition.X >= NewMapSizeX || GridPosition.Y >= NewMapSizeY)
                {
                    ActiveMap.ListSquareRoads.RemoveAt(R);
                }
            }
        }

        public void DrawInfo(ToolStripStatusLabel tslInformation)
        {
            tslInformation.Text += " Left click near a side of a square to change its road";
            tslInformation.Text += " Right click to open it again";
        }

        public void DrawMap(CustomSpriteBatch g, GraphicsDevice GraphicsDevice)
        {
            BattleMapViewer.DrawMap();

            if (ActiveMap.ShowUnits)
            {
                return;
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);

            int LayerIndex = GetSelectedLayerIndex();
            foreach (SquareRoads DrawnRoads in ActiveMap.ListSquareRoads)
            {
                if (DrawnRoads.LayerIndex != LayerIndex)
                {
                    continue;
                }

                foreach (float SideDirection in ArrayDirection)
                {
                    SquareRoads.Roads SideRoad = DrawnRoads.GetRoad(SideDirection);
                    if (SideRoad == SquareRoads.Roads.Closed)
                    {
                        g.Draw(GameScreen.sprPixel, GetSideBox(DrawnRoads.GridPosition, SideDirection, SideThickness), Color.Red);
                    }
                    else if (SideRoad == SquareRoads.Roads.OverGap)
                    {
                        g.Draw(GameScreen.sprPixel, GetSideBox(DrawnRoads.GridPosition, SideDirection, SideThickness), Color.DodgerBlue);
                    }
                }
            }

            g.Draw(GameScreen.sprPixel, GetSideBox(HoveredSquare, HoveredDirection, SideThickness), Color.FromNonPremultiplied(255, 255, 255, HoveredSideOpacity));

            g.End();
        }

        private void HoverSide(float BoardX, float BoardY)
        {
            int GridX = Math.Clamp(Convert.ToInt32(Math.Floor(BoardX / ActiveMap.TileSize.X)), 0, ActiveMap.MapSize.X - 1);
            int GridY = Math.Clamp(Convert.ToInt32(Math.Floor(BoardY / ActiveMap.TileSize.Y)), 0, ActiveMap.MapSize.Y - 1);
            float OffsetX = BoardX / ActiveMap.TileSize.X - GridX - 0.5f;
            float OffsetY = BoardY / ActiveMap.TileSize.Y - GridY - 0.5f;

            HoveredSquare = new Point(GridX, GridY);
            if (Math.Abs(OffsetX) > Math.Abs(OffsetY))
            {
                HoveredDirection = DirectionLeft;
                if (OffsetX > 0)
                {
                    HoveredDirection = DirectionRight;
                }
            }
            else
            {
                HoveredDirection = DirectionUp;
                if (OffsetY > 0)
                {
                    HoveredDirection = DirectionDown;
                }
            }
        }

        private void PaintRoad(SquareRoads.Roads Road)
        {
            int LayerIndex = GetSelectedLayerIndex();
            foreach (SquareRoads ExistingRoads in ActiveMap.ListSquareRoads)
            {
                if (ExistingRoads.GridPosition == HoveredSquare && ExistingRoads.LayerIndex == LayerIndex)
                {
                    ExistingRoads.SetRoad(HoveredDirection, Road);
                    return;
                }
            }

            SquareRoads NewRoads = new SquareRoads(HoveredSquare, LayerIndex);
            NewRoads.SetRoad(HoveredDirection, Road);
            ActiveMap.ListSquareRoads.Add(NewRoads);
        }

        private int GetSelectedLayerIndex()
        {
            BaseMapLayer SelectedLayer = Helper.GetLayersAndSubLayers()[BattleMapViewer.SelectedListLayerIndex];
            for (int L = 0; L < ActiveMap.LayerManager.ListLayer.Count; L++)
            {
                if (ActiveMap.LayerManager.ListLayer[L] == SelectedLayer)
                {
                    return L;
                }
            }

            return 0;
        }

        private Rectangle GetSideBox(Point GridPosition, float SideDirection, int Thickness)
        {
            int PosX = Convert.ToInt32(GridPosition.X * ActiveMap.TileSize.X - ActiveMap.Camera2DPosition.X);
            int PosY = Convert.ToInt32(GridPosition.Y * ActiveMap.TileSize.Y - ActiveMap.Camera2DPosition.Y);
            switch (SideDirection)
            {
                case DirectionDown:
                    return new Rectangle(PosX, PosY + ActiveMap.TileSize.Y - Thickness, ActiveMap.TileSize.X, Thickness);

                case DirectionRight:
                    return new Rectangle(PosX + ActiveMap.TileSize.X - Thickness, PosY, Thickness, ActiveMap.TileSize.Y);

                case DirectionUp:
                    return new Rectangle(PosX, PosY, ActiveMap.TileSize.X, Thickness);

                default:
                    return new Rectangle(PosX, PosY, Thickness, ActiveMap.TileSize.Y);
            }
        }
    }
}
