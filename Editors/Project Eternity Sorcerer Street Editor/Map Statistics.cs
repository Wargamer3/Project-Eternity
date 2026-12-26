using System;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core;
using ProjectEternity.Editors.MapEditor;
using ProjectEternity.GameScreens.SorcererStreetScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public partial class SorcererStreetMapStatistics : MapStatistics
    {
        public BoardLighting Lighting;

        public SorcererStreetMapStatistics()
            : base()
        {
            InitializeComponent();
            Lighting = new BoardLighting();
        }

        public SorcererStreetMapStatistics(SorcererStreetMap Map)
            : base(Map)
        {
            InitializeComponent();
            Lighting = new BoardLighting(Map.Lighting);
            cbCameraType.Items.Add(SorcererStreetMap.IsometricCameraType);
            cbCameraType.Items.Add(SorcererStreetMap.PanoramicCameraType);
            cbCameraType.SelectedItem = Map.CameraType;
            txtMagicAtStart.Value = Map.MagicAtStart;
            txtMagicPerLap.Value = Map.MagicGainPerLap;
            txtMagicPerTower.Value = Map.TowerMagicGain;
            txtMagicGoal.Value = Map.MagicGoal;
            txtLowestDieRoll.Value = Map.LowestDieRoll;
            txtHighestDieRoll.Value = Map.HighestDieRoll;
            AddCardSeries();
            cbCardSeries.Text = Map.CardSeries;
        }

        private void AddCardSeries()
        {
            cbCardSeries.Items.Add(string.Empty);//Every series
            foreach (string SeriesFolder in Directory.EnumerateDirectories(ContentPaths.GetReadPath("Content/Sorcerer Street/Creature Cards")))
            {
                cbCardSeries.Items.Add(Path.GetFileName(SeriesFolder));
            }
        }

        private void btnSetLighting_Click(object sender, EventArgs e)
        {
            MapLightingDialog LightingDialog = new MapLightingDialog(Lighting);
            if (LightingDialog.ShowDialog(this) == DialogResult.OK)
            {
                Lighting = LightingDialog.EditedLighting;
            }

            LightingDialog.Dispose();
        }
    }
}
