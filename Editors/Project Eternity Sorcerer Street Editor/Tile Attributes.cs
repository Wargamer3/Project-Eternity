using System;
using System.Windows.Forms;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public partial class SorcererStreetTileAttributes : Form, ITileAttributes
    {
        public byte TerrainTypeIndex;
        public float TerrainHeight;

        TerrainSorcererStreet ActiveTerrain;

        Terrain ITileAttributes.ActiveTerrain => ActiveTerrain;

        public SorcererStreetTileAttributes()
        {
            InitializeComponent();

            SorcererStreetTerrainHolder TerrainHolder = new SorcererStreetTerrainHolder();
            TerrainHolder.LoadData();
            foreach (string TerrainType in TerrainHolder.ListTerrainType)
            {
                cboTerrainType.Items.Add(TerrainType);
            }
        }

        public SorcererStreetTileAttributes(byte TerrainTypeIndex, float Height)
            : this()
        {
            cboTerrainType.SelectedIndex = TerrainTypeIndex;
            txtHeight.Value = (decimal)Height;
        }

        public void Init(Terrain ActiveTerrain,  BattleMap Map)
        {
            ActiveTerrain = this.ActiveTerrain = new TerrainSorcererStreet((TerrainSorcererStreet)ActiveTerrain, ActiveTerrain.GridPosition, ActiveTerrain.LayerIndex);
            cboTerrainType.SelectedIndex = ActiveTerrain.TerrainTypeIndex;
        }

        private void cboTerrainType_SelectedIndexChanged(object sender, EventArgs e)
        {
            TerrainTypeIndex = (byte)cboTerrainType.SelectedIndex;
        }

        private void txtHeight_ValueChanged(object sender, EventArgs e)
        {
            TerrainHeight = (float)txtHeight.Value;
        }

        private void btnAccept_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.OK;
        }

        public string GetTerrainName(int Index)
        {
            return cboTerrainType.Items[Index].ToString();
        }
    }
}
