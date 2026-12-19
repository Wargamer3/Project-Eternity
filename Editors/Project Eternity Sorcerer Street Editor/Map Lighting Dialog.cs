using System;
using System.Drawing;
using System.Windows.Forms;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public partial class MapLightingDialog : Form
    {
        public readonly BoardLighting EditedLighting;
        private bool IsShowingLight;

        public MapLightingDialog(BoardLighting SourceLighting)
        {
            InitializeComponent();

            EditedLighting = new BoardLighting(SourceLighting);

            IsShowingLight = true;
            txtAmbientRed.Value = new decimal(EditedLighting.Ambient.X);
            txtAmbientGreen.Value = new decimal(EditedLighting.Ambient.Y);
            txtAmbientBlue.Value = new decimal(EditedLighting.Ambient.Z);
            IsShowingLight = false;
            pnlAmbientColor.BackColor = GetPreviewColor(EditedLighting.Ambient.X, EditedLighting.Ambient.Y, EditedLighting.Ambient.Z);

            for (int L = 0; L < EditedLighting.ListDirectionalLight.Count; L++)
            {
                lsDirectionalLights.Items.Add(GetLightName(L));
            }

            if (lsDirectionalLights.Items.Count > 0)
            {
                lsDirectionalLights.SelectedIndex = 0;
            }
            else
            {
                ShowSelectedLight();
            }
        }

        private void ShowSelectedLight()
        {
            bool HasSelectedLight = lsDirectionalLights.SelectedIndex >= 0;
            txtPitch.Enabled = HasSelectedLight;
            txtYaw.Enabled = HasSelectedLight;
            txtLightRed.Enabled = HasSelectedLight;
            txtLightGreen.Enabled = HasSelectedLight;
            txtLightBlue.Enabled = HasSelectedLight;
            btnRemoveLight.Enabled = HasSelectedLight;

            if (!HasSelectedLight)
            {
                pnlLightColor.BackColor = SystemColors.Control;
                return;
            }

            BoardDirectionalLight SelectedLight = EditedLighting.ListDirectionalLight[lsDirectionalLights.SelectedIndex];

            IsShowingLight = true;
            txtPitch.Value = new decimal(SelectedLight.Pitch);
            txtYaw.Value = new decimal(SelectedLight.Yaw);
            txtLightRed.Value = new decimal(SelectedLight.Color.X);
            txtLightGreen.Value = new decimal(SelectedLight.Color.Y);
            txtLightBlue.Value = new decimal(SelectedLight.Color.Z);
            IsShowingLight = false;

            pnlLightColor.BackColor = GetPreviewColor(SelectedLight.Color.X, SelectedLight.Color.Y, SelectedLight.Color.Z);
        }

        private static string GetLightName(int LightIndex)
        {
            return "Light " + (LightIndex + 1);
        }

        private static Color GetPreviewColor(float Red, float Green, float Blue)
        {
            return Color.FromArgb(GetPreviewChannel(Red), GetPreviewChannel(Green), GetPreviewChannel(Blue));
        }

        private static int GetPreviewChannel(float Channel)
        {
            return Convert.ToInt32(Math.Min(1f, Math.Max(0f, Channel)) * 255f);
        }

        private void lsDirectionalLights_SelectedIndexChanged(object sender, EventArgs e)
        {
            ShowSelectedLight();
        }

        private void btnAddLight_Click(object sender, EventArgs e)
        {
            EditedLighting.ListDirectionalLight.Add(new BoardDirectionalLight(-45f, 0f, Microsoft.Xna.Framework.Vector3.One));
            lsDirectionalLights.Items.Add(GetLightName(EditedLighting.ListDirectionalLight.Count - 1));
            lsDirectionalLights.SelectedIndex = EditedLighting.ListDirectionalLight.Count - 1;
        }

        private void btnRemoveLight_Click(object sender, EventArgs e)
        {
            int RemovedLightIndex = lsDirectionalLights.SelectedIndex;
            EditedLighting.ListDirectionalLight.RemoveAt(RemovedLightIndex);

            lsDirectionalLights.Items.Clear();
            for (int L = 0; L < EditedLighting.ListDirectionalLight.Count; L++)
            {
                lsDirectionalLights.Items.Add(GetLightName(L));
            }

            lsDirectionalLights.SelectedIndex = Math.Min(RemovedLightIndex, EditedLighting.ListDirectionalLight.Count - 1);
            ShowSelectedLight();
        }

        private void txtAmbient_ValueChanged(object sender, EventArgs e)
        {
            if (IsShowingLight)
            {
                return;
            }

            EditedLighting.Ambient = new Microsoft.Xna.Framework.Vector3(decimal.ToSingle(txtAmbientRed.Value), decimal.ToSingle(txtAmbientGreen.Value), decimal.ToSingle(txtAmbientBlue.Value));
            pnlAmbientColor.BackColor = GetPreviewColor(EditedLighting.Ambient.X, EditedLighting.Ambient.Y, EditedLighting.Ambient.Z);
        }

        private void txtLight_ValueChanged(object sender, EventArgs e)
        {
            if (IsShowingLight || lsDirectionalLights.SelectedIndex < 0)
            {
                return;
            }

            BoardDirectionalLight SelectedLight = EditedLighting.ListDirectionalLight[lsDirectionalLights.SelectedIndex];
            SelectedLight.Pitch = decimal.ToSingle(txtPitch.Value);
            SelectedLight.Yaw = decimal.ToSingle(txtYaw.Value);
            SelectedLight.Color = new Microsoft.Xna.Framework.Vector3(decimal.ToSingle(txtLightRed.Value), decimal.ToSingle(txtLightGreen.Value), decimal.ToSingle(txtLightBlue.Value));
            pnlLightColor.BackColor = GetPreviewColor(SelectedLight.Color.X, SelectedLight.Color.Y, SelectedLight.Color.Z);
        }
    }
}
