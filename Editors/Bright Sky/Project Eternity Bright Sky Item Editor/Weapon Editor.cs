using System;
using System.IO;
using System.Text;
using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// Edits one Bright Sky weapon: stats, slots, attributes, special abilities and build-up weapons.
    /// </summary>
    public partial class WeaponEditor : BaseEditor
    {
        private Weapon ActiveWeapon;

        public WeaponEditor()
        {
            InitializeComponent();
        }

        public WeaponEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                ActiveWeapon = new Weapon();
                SaveItem(FilePath, FilePath);
            }

            LoadWeapon(FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            Directory.CreateDirectory(Weapon.ContentPath);

            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathBrightSkyWeapons }, "Bright Sky/Weapons/", new string[] { Weapon.FileExtension }, typeof(WeaponEditor)),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ItemPath));
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveWeapon.Save(BW);

            BW.Close();
            FS.Close();
        }

        private void LoadWeapon(string WeaponFilePath)
        {
            string WeaponPath = GetRelativePath(WeaponFilePath);

            ActiveWeapon = new Weapon(WeaponPath);
            FillPages();
            Text = WeaponPath + " - Weapon Editor";
        }

        private void FillPages()
        {
            FieldPage GeneralPage = new FieldPage("General", ItemFields.CreateWeaponPanel(), ActiveWeapon);
            tcWeapon.TabPages.Clear();
            tcWeapon.TabPages.Add(GeneralPage);
            PropertyPage.AddOtherPage(tcWeapon, ActiveWeapon, GeneralPage.GetPropertyNames());
        }

        /// <summary>
        /// The path the game uses for the file: relative to the content folder of its kind, without the extension.
        /// </summary>
        private static string GetRelativePath(string ItemFilePath)
        {
            string RelativePath = ItemFilePath.Replace("\\", "/");

            int ContentIndex = RelativePath.IndexOf(Weapon.ContentPath, StringComparison.OrdinalIgnoreCase);
            if (ContentIndex >= 0)
            {
                RelativePath = RelativePath.Substring(ContentIndex + Weapon.ContentPath.Length);
            }

            if (RelativePath.EndsWith(Weapon.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                RelativePath = RelativePath.Substring(0, RelativePath.Length - Weapon.FileExtension.Length);
            }

            return RelativePath;
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            // Clicking the menu does not leave the field being typed in.
            Validate();
            SaveItem(FilePath, null);
        }
    }
}
