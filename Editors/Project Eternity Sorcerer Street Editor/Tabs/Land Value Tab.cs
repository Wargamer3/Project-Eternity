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
    public class SorcererStreetLandValueTab : IMapEditorTab
    {
        private const int LabelBackgroundOpacity = 160;

        private readonly SorcererStreetMap ActiveMap;
        private BattleMapViewerControl _BattleMapViewer;
        private IMapHelper _Helper;
        private NumericUpDown txtLandValue;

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

        public SorcererStreetLandValueTab(SorcererStreetMap ActiveMap)
        {
            this.ActiveMap = ActiveMap;
        }

        public TabPage InitTab(MenuStrip mnuToolBar)
        {
            ExtraTabsUserControl ExtraTabs = new ExtraTabsUserControl();
            txtLandValue = ExtraTabs.txtLandValue;
            txtLandValue.Value = TerrainSorcererStreet.DefaultBaseValue;

            return ExtraTabs.tabLandValue;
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
            if (e.Button == MouseButtons.Left)
            {
                PaintBaseValue(Convert.ToInt32(txtLandValue.Value));
            }
            else if (e.Button == MouseButtons.Right)
            {
                PaintBaseValue(TerrainSorcererStreet.DefaultBaseValue);
            }
        }

        public void OnMapResize(int NewMapSizeX, int NewMapSizeY)
        {
        }

        public void DrawInfo(ToolStripStatusLabel tslInformation)
        {
            tslInformation.Text += " Left click to give the value to a land";
            tslInformation.Text += " Right click to put the default value back";
        }

        public void DrawMap(CustomSpriteBatch g, GraphicsDevice GraphicsDevice)
        {
            BattleMapViewer.DrawMap();

            if (ActiveMap.ShowUnits)
            {
                return;
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);

            foreach (TerrainSorcererStreet ActiveLand in GetSelectedLayerLands())
            {
                string BaseValueText = ActiveLand.BaseValue.ToString();
                Vector2 TextSize = ActiveMap.fntArial9.MeasureString(BaseValueText);
                float CenterX = (ActiveLand.GridPosition.X + 0.5f) * ActiveMap.TileSize.X - ActiveMap.Camera2DPosition.X;
                float CenterY = (ActiveLand.GridPosition.Y + 0.5f) * ActiveMap.TileSize.Y - ActiveMap.Camera2DPosition.Y;
                Vector2 TextPosition = new Vector2(Convert.ToInt32(CenterX - TextSize.X / 2), Convert.ToInt32(CenterY - TextSize.Y / 2));
                Rectangle LabelBox = new Rectangle(Convert.ToInt32(TextPosition.X) - 2, Convert.ToInt32(TextPosition.Y), Convert.ToInt32(TextSize.X) + 4, Convert.ToInt32(TextSize.Y));

                g.Draw(GameScreen.sprPixel, LabelBox, Color.FromNonPremultiplied(0, 0, 0, LabelBackgroundOpacity));
                g.DrawString(ActiveMap.fntArial9, BaseValueText, TextPosition, Color.White);
            }

            g.End();
        }

        private void PaintBaseValue(int BaseValue)
        {
            int GridX = Convert.ToInt32(Math.Floor(ActiveMap.CursorPosition.X / ActiveMap.TileSize.X));
            int GridY = Convert.ToInt32(Math.Floor(ActiveMap.CursorPosition.Y / ActiveMap.TileSize.Y));

            foreach (TerrainSorcererStreet ActiveLand in GetSelectedLayerLands())
            {
                if (ActiveLand.GridPosition.X == GridX && ActiveLand.GridPosition.Y == GridY)
                {
                    ActiveLand.BaseValue = BaseValue;
                }
            }
        }

        private List<TerrainSorcererStreet> GetSelectedLayerLands()
        {
            List<TerrainSorcererStreet> ListLand = new List<TerrainSorcererStreet>();
            BaseMapLayer SelectedLayer = Helper.GetLayersAndSubLayers()[BattleMapViewer.SelectedListLayerIndex];

            foreach (MapLayer BoardLayer in ActiveMap.LayerManager.ListLayer)
            {
                if (BoardLayer == SelectedLayer)
                {
                    foreach (TerrainSorcererStreet BoardSquare in BoardLayer.ArrayTerrain)
                    {
                        if (TerrainSorcererStreet.IsCreatureLand(ActiveMap.TerrainHolder.ListTerrainType[BoardSquare.TerrainTypeIndex]))
                        {
                            ListLand.Add(BoardSquare);
                        }
                    }
                }
            }

            return ListLand;
        }
    }
}
