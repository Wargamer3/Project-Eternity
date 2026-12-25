using System;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Editors.ConquestMapEditor;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.Editors.MapEditor
{
    /// <summary>
    /// Settings of the spell circles and of the path switches.
    /// </summary>
    public class SorcererStreetSpecialSquareTab : IMapEditorTab
    {
        private const int SquareOpacity = 90;

        private readonly SorcererStreetMap ActiveMap;
        private BattleMapViewerControl _BattleMapViewer;
        private IMapHelper _Helper;
        private Label lblSquare;
        private PropertyGrid pgSquare;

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

        public SorcererStreetSpecialSquareTab(SorcererStreetMap ActiveMap)
        {
            this.ActiveMap = ActiveMap;
        }

        public TabPage InitTab(MenuStrip mnuToolBar)
        {
            ExtraTabsUserControl ExtraTabs = new ExtraTabsUserControl();
            lblSquare = ExtraTabs.lblSpecialSquare;
            pgSquare = ExtraTabs.pgSpecialSquare;
            SelectSquare(null);

            return ExtraTabs.tabSpecialSquare;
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
            int GridX = Convert.ToInt32(Math.Floor(ActiveMap.CursorPosition.X / ActiveMap.TileSize.X));
            int GridY = Convert.ToInt32(Math.Floor(ActiveMap.CursorPosition.Y / ActiveMap.TileSize.Y));

            SelectSquare(null);
            foreach (TerrainSorcererStreet SpecialSquare in GetSpecialSquares())
            {
                if (SpecialSquare.GridPosition.X == GridX && SpecialSquare.GridPosition.Y == GridY)
                {
                    SelectSquare(GetSquareSettings(SpecialSquare));
                }
            }
        }

        public void TabOnMouseUp(MouseEventArgs e)
        {
        }

        public void OnMouseMove(MouseEventArgs e)
        {
        }

        public void OnMapResize(int NewMapSizeX, int NewMapSizeY)
        {
            SelectSquare(null);
        }

        public void DrawInfo(ToolStripStatusLabel tslInformation)
        {
            tslInformation.Text += " Left click a spell circle or a path switch to change its settings";
        }

        public void DrawMap(CustomSpriteBatch g, GraphicsDevice GraphicsDevice)
        {
            BattleMapViewer.DrawMap();

            if (ActiveMap.ShowUnits)
            {
                return;
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);

            foreach (TerrainSorcererStreet SpecialSquare in GetSpecialSquares())
            {
                int PosX = Convert.ToInt32(SpecialSquare.GridPosition.X * ActiveMap.TileSize.X - ActiveMap.Camera2DPosition.X);
                int PosY = Convert.ToInt32(SpecialSquare.GridPosition.Y * ActiveMap.TileSize.Y - ActiveMap.Camera2DPosition.Y);
                Rectangle SquareBox = new Rectangle(PosX, PosY, ActiveMap.TileSize.X, ActiveMap.TileSize.Y);
                g.Draw(GameScreen.sprPixel, SquareBox, Color.FromNonPremultiplied(255, 255, 255, SquareOpacity));
            }

            g.End();
        }

        private void SelectSquare(object SquareSettings)
        {
            pgSquare.SelectedObject = SquareSettings;
            lblSquare.Text = "Click a spell circle or a path switch on the board.";
            if (SquareSettings != null)
            {
                lblSquare.Text = SquareSettings.ToString();
            }
        }

        private MapLayer GetSelectedLayer()
        {
            BaseMapLayer SelectedLayer = Helper.GetLayersAndSubLayers()[BattleMapViewer.SelectedListLayerIndex];
            foreach (MapLayer BoardLayer in ActiveMap.LayerManager.ListLayer)
            {
                if (BoardLayer == SelectedLayer)
                {
                    return BoardLayer;
                }
            }

            return null;
        }

        private List<TerrainSorcererStreet> GetSpecialSquares()
        {
            List<TerrainSorcererStreet> ListSpecialSquare = new List<TerrainSorcererStreet>();
            MapLayer BoardLayer = GetSelectedLayer();
            if (BoardLayer == null)
            {
                return ListSpecialSquare;
            }

            foreach (TerrainSorcererStreet BoardSquare in BoardLayer.ArrayTerrain)
            {
                string TerrainType = ActiveMap.TerrainHolder.ListTerrainType[BoardSquare.TerrainTypeIndex];
                if (TerrainType == TerrainSorcererStreet.SpellCircle || TerrainType == TerrainSorcererStreet.PathSwitch)
                {
                    ListSpecialSquare.Add(BoardSquare);
                }
            }

            return ListSpecialSquare;
        }

        private object GetSquareSettings(TerrainSorcererStreet SpecialSquare)
        {
            MapLayer BoardLayer = GetSelectedLayer();
            if (ActiveMap.TerrainHolder.ListTerrainType[SpecialSquare.TerrainTypeIndex] == TerrainSorcererStreet.SpellCircle)
            {
                return BoardLayer.GetSpellCircleStock(SpecialSquare.GridPosition.X, SpecialSquare.GridPosition.Y);
            }

            return BoardLayer.GetPathSwitchExits(SpecialSquare.GridPosition.X, SpecialSquare.GridPosition.Y);
        }
    }
}
