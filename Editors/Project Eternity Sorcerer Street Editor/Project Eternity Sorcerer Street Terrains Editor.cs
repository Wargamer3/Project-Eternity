using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public partial class ProjectEternitySorcererStreetTerrainsEditor : Form
    {
        private readonly SorcererStreetTerrainHolder TerrainHolder;
        private bool UpdatingTerrainFields;

        public ProjectEternitySorcererStreetTerrainsEditor()
        {
            InitializeComponent();
            TerrainHolder = new SorcererStreetTerrainHolder();
        }

        private void ProjectEternitySorcererStreetTerrainsEditor_Load(object sender, EventArgs e)
        {
            TerrainHolder.LoadData();
            UpdatingTerrainFields = true;
            foreach (string TilesetPath in Directory.EnumerateFiles(ContentPaths.GetReadPath("Content/Sorcerer Street/Tilesets presets"), "*.pet"))
            {
                cbTileset.Items.Add(Path.GetFileNameWithoutExtension(TilesetPath));
            }
            cbTileset.SelectedIndex = 0;
            UpdatingTerrainFields = false;

            foreach (string TerrainType in TerrainHolder.ListTerrainType)
            {
                lsMoveTypes.Items.Add(TerrainType);
            }

            if (lsMoveTypes.Items.Count != 0)
            {
                lsMoveTypes.SelectedIndex = 0;
            }
            else
            {
                ShowSelectedTerrainType();
            }
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            Validate();
            using FileStream FS = File.Create(SorcererStreetTerrainHolder.DataPath);
            using BinaryWriter BW = new BinaryWriter(FS, Encoding.Unicode);
            TerrainHolder.Write(BW);
        }

        private void lsMoveTypes_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!UpdatingTerrainFields)
            {
                ShowSelectedTerrainType();
            }
        }

        private void cbTileset_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!UpdatingTerrainFields)
            {
                ShowSelectedTerrainType();
            }
        }

        private void ShowSelectedTerrainType()
        {
            UpdatingTerrainFields = true;
            int TerrainTypeIndex = lsMoveTypes.SelectedIndex;
            gbTerrainChange.Enabled = TerrainTypeIndex >= 0;
            gbTileModels.Enabled = TerrainTypeIndex >= 0;
            lsTileModels.Items.Clear();
            if (TerrainTypeIndex < 0)
            {
                txtMoveTypeName.Clear();
                txtChangeAnimation.Clear();
                txtChangeSound.Clear();
            }
            else
            {
                string TerrainType = TerrainHolder.ListTerrainType[TerrainTypeIndex];
                txtMoveTypeName.Text = TerrainType;
                SorcererStreetTerrainHolder.TerrainChangeCue Cue = TerrainHolder.GetTerrainChangeCue(TerrainType);
                if (Cue == null)
                {
                    txtChangeAnimation.Clear();
                    txtChangeSound.Clear();
                }
                else
                {
                    txtChangeAnimation.Text = Cue.AnimationPath;
                    txtChangeSound.Text = Cue.SoundPath;
                }

                foreach (string TileModelPath in TerrainHolder.GetTileModelPaths(cbTileset.Text, TerrainType))
                {
                    lsTileModels.Items.Add(TileModelPath);
                }
            }
            UpdatingTerrainFields = false;
        }

        private void txtMoveTypeName_Validated(object sender, EventArgs e)
        {
            int TerrainTypeIndex = lsMoveTypes.SelectedIndex;
            if (TerrainTypeIndex < 0 || UpdatingTerrainFields)
            {
                return;
            }

            string NewTerrainType = txtMoveTypeName.Text.Trim();
            int ExistingTerrainTypeIndex = TerrainHolder.ListTerrainType.IndexOf(NewTerrainType);
            if (NewTerrainType.Length == 0 || ExistingTerrainTypeIndex >= 0 && ExistingTerrainTypeIndex != TerrainTypeIndex)
            {
                txtMoveTypeName.Text = TerrainHolder.ListTerrainType[TerrainTypeIndex];
                return;
            }

            UpdatingTerrainFields = true;
            TerrainHolder.RenameTerrainType(TerrainTypeIndex, NewTerrainType);
            lsMoveTypes.Items[TerrainTypeIndex] = NewTerrainType;
            UpdatingTerrainFields = false;
        }

        private void btnAddNewMoveType_Click(object sender, EventArgs e)
        {
            string TerrainType = "New Terrain Type";
            int TerrainNumber = 2;
            while (TerrainHolder.ListTerrainType.Contains(TerrainType))
            {
                TerrainType = "New Terrain Type " + TerrainNumber;
                TerrainNumber++;
            }

            TerrainHolder.ListTerrainType.Add(TerrainType);
            lsMoveTypes.Items.Add(TerrainType);
            lsMoveTypes.SelectedIndex = lsMoveTypes.Items.Count - 1;
        }

        private void btnDeleteMoveType_Click(object sender, EventArgs e)
        {
            int TerrainTypeIndex = lsMoveTypes.SelectedIndex;
            if (TerrainTypeIndex < 0)
            {
                return;
            }

            TerrainHolder.RemoveTerrainType(TerrainTypeIndex);
            lsMoveTypes.Items.RemoveAt(TerrainTypeIndex);
            lsMoveTypes.SelectedIndex = Math.Min(TerrainTypeIndex, lsMoveTypes.Items.Count - 1);
        }

        private void btnBrowseChangeAnimation_Click(object sender, EventArgs e)
        {
            string AnimationPath = BrowseContentAsset("Animation (*.pea)|*.pea");
            if (AnimationPath != null)
            {
                txtChangeAnimation.Text = AnimationPath;
                SaveSelectedCue();
            }
        }

        private void btnBrowseChangeSound_Click(object sender, EventArgs e)
        {
            string SoundPath = BrowseContentAsset("Audio (*.wav;*.mp3;*.ogg)|*.wav;*.mp3;*.ogg");
            if (SoundPath != null)
            {
                txtChangeSound.Text = SoundPath;
                SaveSelectedCue();
            }
        }

        private void btnClearChangeAnimation_Click(object sender, EventArgs e)
        {
            txtChangeAnimation.Clear();
            SaveSelectedCue();
        }

        private void btnClearChangeSound_Click(object sender, EventArgs e)
        {
            txtChangeSound.Clear();
            SaveSelectedCue();
        }

        private void btnAddTileModel_Click(object sender, EventArgs e)
        {
            string TileModelPath = BrowseContentAsset("Model (*.glb)|*.glb");
            if (TileModelPath != null)
            {
                string TerrainType = TerrainHolder.ListTerrainType[lsMoveTypes.SelectedIndex];
                TerrainHolder.GetTileModelPaths(cbTileset.Text, TerrainType).Add(TileModelPath);
                lsTileModels.Items.Add(TileModelPath);
            }
        }

        private void btnRemoveTileModel_Click(object sender, EventArgs e)
        {
            int TileModelIndex = lsTileModels.SelectedIndex;
            if (TileModelIndex < 0)
            {
                return;
            }

            string TerrainType = TerrainHolder.ListTerrainType[lsMoveTypes.SelectedIndex];
            TerrainHolder.GetTileModelPaths(cbTileset.Text, TerrainType).RemoveAt(TileModelIndex);
            lsTileModels.Items.RemoveAt(TileModelIndex);
        }

        private void SaveSelectedCue()
        {
            string TerrainType = TerrainHolder.ListTerrainType[lsMoveTypes.SelectedIndex];
            TerrainHolder.SetTerrainChangeCue(TerrainType, txtChangeAnimation.Text, txtChangeSound.Text);
        }

        private string BrowseContentAsset(string Filter)
        {
            string ContentRoot = Path.GetFullPath("Content");
            using OpenFileDialog Dialog = new OpenFileDialog
            {
                Filter = Filter,
                InitialDirectory = ContentRoot,
            };
            if (Dialog.ShowDialog(this) != DialogResult.OK)
            {
                return null;
            }

            string AssetPath = Path.GetRelativePath(ContentRoot, Dialog.FileName);
            if (Path.IsPathRooted(AssetPath) || AssetPath == ".." || AssetPath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                MessageBox.Show(this, "Choose an asset inside the game's Content folder.", "Terrain Editor", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            return AssetPath.Replace(Path.DirectorySeparatorChar, '/');
        }
    }
}
