using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Editors.ConquestMapEditor;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.Editors.MapEditor
{
    public class SorcererStreetCardShopTab : IMapEditorTab
    {
        private const string CardFolder = "Content/Sorcerer Street";
        private const int ShopOpacity = 90;
        private const int SelectedShopOpacity = 180;

        private readonly SorcererStreetMap ActiveMap;
        private BattleMapViewerControl _BattleMapViewer;
        private IMapHelper _Helper;
        private Label lblSquare;
        private ListBox lsCards;
        private Button btnAddCard;
        private Button btnRemoveCard;
        private NumericUpDown txtCardPrice;
        private CardShopStock SelectedStock;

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

        public SorcererStreetCardShopTab(SorcererStreetMap ActiveMap)
        {
            this.ActiveMap = ActiveMap;
        }

        public TabPage InitTab(MenuStrip mnuToolBar)
        {
            ExtraTabsUserControl ExtraTabs = new ExtraTabsUserControl();
            lblSquare = ExtraTabs.lblCardShopSquare;
            lsCards = ExtraTabs.lsCardShopCards;
            btnAddCard = ExtraTabs.btnAddCardShopCard;
            btnRemoveCard = ExtraTabs.btnRemoveCardShopCard;
            txtCardPrice = ExtraTabs.txtCardShopPrice;

            btnAddCard.Click += btnAddCard_Click;
            btnRemoveCard.Click += btnRemoveCard_Click;
            lsCards.SelectedIndexChanged += lsCards_SelectedIndexChanged;
            txtCardPrice.ValueChanged += txtCardPrice_ValueChanged;
            ShowSelectedStock();

            return ExtraTabs.tabCardShop;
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

            SelectedStock = null;
            foreach (CardShopStock ActiveStock in GetSelectedLayerStocks())
            {
                if (ActiveStock.X == GridX && ActiveStock.Y == GridY)
                {
                    SelectedStock = ActiveStock;
                }
            }

            ShowSelectedStock();
        }

        public void TabOnMouseUp(MouseEventArgs e)
        {
        }

        public void OnMouseMove(MouseEventArgs e)
        {
        }

        public void OnMapResize(int NewMapSizeX, int NewMapSizeY)
        {
            SelectedStock = null;
            ShowSelectedStock();
        }

        public void DrawInfo(ToolStripStatusLabel tslInformation)
        {
            tslInformation.Text += " Left click a card shop to choose its cards";
        }

        public void DrawMap(CustomSpriteBatch g, GraphicsDevice GraphicsDevice)
        {
            BattleMapViewer.DrawMap();

            if (ActiveMap.ShowUnits)
            {
                return;
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);

            foreach (CardShopStock ActiveStock in GetSelectedLayerStocks())
            {
                int Opacity = ShopOpacity;
                if (ActiveStock == SelectedStock)
                {
                    Opacity = SelectedShopOpacity;
                }

                int PosX = Convert.ToInt32(ActiveStock.X * ActiveMap.TileSize.X - ActiveMap.Camera2DPosition.X);
                int PosY = Convert.ToInt32(ActiveStock.Y * ActiveMap.TileSize.Y - ActiveMap.Camera2DPosition.Y);
                Rectangle SquareBox = new Rectangle(PosX, PosY, ActiveMap.TileSize.X, ActiveMap.TileSize.Y);
                g.Draw(GameScreen.sprPixel, SquareBox, Color.FromNonPremultiplied(255, 255, 255, Opacity));
            }

            g.End();
        }

        private void ShowSelectedStock()
        {
            lsCards.Items.Clear();
            lblSquare.Text = "Click a card shop on the board.";
            if (SelectedStock != null)
            {
                lblSquare.Text = "Card shop at " + SelectedStock.X + ", " + SelectedStock.Y;
                txtCardPrice.Value = SelectedStock.CardPrice;
                foreach (string CardPath in SelectedStock.ListCardPath)
                {
                    lsCards.Items.Add(CardPath);
                }
            }

            UpdateButtons();
        }

        private void UpdateButtons()
        {
            btnAddCard.Enabled = SelectedStock != null && SelectedStock.ListCardPath.Count < CardShopStock.MaximumCardCount;
            btnRemoveCard.Enabled = SelectedStock != null && lsCards.SelectedIndex >= 0;
            txtCardPrice.Enabled = SelectedStock != null;
        }

        private void lsCards_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void txtCardPrice_ValueChanged(object sender, EventArgs e)
        {
            SelectedStock.CardPrice = Convert.ToInt32(txtCardPrice.Value);
        }

        private void btnAddCard_Click(object sender, EventArgs e)
        {
            List<string> ListSelectedCardPath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetCards);
            if (ListSelectedCardPath == null)
            {
                return;
            }

            AddCards(ListSelectedCardPath);
        }

        private void AddCards(List<string> ListSelectedCardPath)
        {
            foreach (string SelectedCardPath in ListSelectedCardPath)
            {
                if (SelectedStock.ListCardPath.Count < CardShopStock.MaximumCardCount)
                {
                    SelectedStock.ListCardPath.Add(Path.ChangeExtension(Path.GetRelativePath(CardFolder, SelectedCardPath), null).Replace('\\', '/'));
                }
            }

            ShowSelectedStock();
        }

        private void btnRemoveCard_Click(object sender, EventArgs e)
        {
            SelectedStock.ListCardPath.RemoveAt(lsCards.SelectedIndex);
            ShowSelectedStock();
        }

        private List<CardShopStock> GetSelectedLayerStocks()
        {
            List<CardShopStock> ListStock = new List<CardShopStock>();
            BaseMapLayer SelectedLayer = Helper.GetLayersAndSubLayers()[BattleMapViewer.SelectedListLayerIndex];

            foreach (MapLayer BoardLayer in ActiveMap.LayerManager.ListLayer)
            {
                if (BoardLayer == SelectedLayer)
                {
                    foreach (TerrainSorcererStreet BoardSquare in BoardLayer.ArrayTerrain)
                    {
                        if (ActiveMap.TerrainHolder.ListTerrainType[BoardSquare.TerrainTypeIndex] == TerrainSorcererStreet.CardShop)
                        {
                            ListStock.Add(BoardLayer.GetCardShopStock(BoardSquare.GridPosition.X, BoardSquare.GridPosition.Y));
                        }
                    }
                }
            }

            return ListStock;
        }
    }
}
