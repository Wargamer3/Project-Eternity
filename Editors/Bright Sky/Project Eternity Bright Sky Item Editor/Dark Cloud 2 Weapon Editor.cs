using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// Edits one weapon of Dark Cloud 2, a fishing rod or a piece of the ridepod.
    /// </summary>
    public partial class DarkCloud2WeaponEditor : BaseEditor
    {
        private Weapon ActiveWeapon;

        public DarkCloud2WeaponEditor()
        {
            InitializeComponent();
        }

        public DarkCloud2WeaponEditor(string FilePath, object[] Params)
            : this()
        {
            string RelativePath = DarkCloud2FileList.GetRelativePath(FilePath, BrightSky2Content.WeaponsPath, Weapon.FileExtension);
            this.FilePath = BrightSky2Content.WeaponsPath + RelativePath + Weapon.FileExtension;
            ActiveWeapon = LoadWeapon(RelativePath);
            FillPages();
            Text = DarkCloud2FileList.GetListedName(RelativePath, ActiveWeapon.Name) + " - Dark Cloud 2 Weapon Editor";
        }

        public override EditorInfo[] LoadEditors()
        {
            Dictionary<string, string> DicNameByPath = new Dictionary<string, string>();
            foreach (string RelativePath in DarkCloud2FileList.GetRelativePaths(BrightSky2Content.WeaponsPath, Weapon.FileExtension))
            {
                DicNameByPath.Add(RelativePath, LoadWeapon(RelativePath).Name);
            }

            return new EditorInfo[]
            {
                DarkCloud2FileList.CreateInfo(DarkCloud2FileList.WeaponRootPath, BrightSky2Content.WeaponsPath, Weapon.FileExtension, typeof(DarkCloud2WeaponEditor), DicNameByPath),
            };
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveWeapon.Save(BW);

            BW.Close();
            FS.Close();
        }

        private static Weapon LoadWeapon(string RelativePath)
        {
            return new Weapon(BrightSky2Content.WeaponsPath, RelativePath);
        }

        private void FillPages()
        {
            tcWeapon.TabPages.Clear();
            tcWeapon.TabPages.Add(new FieldPage("General", DarkCloud2WeaponFields.CreatePanel(ActiveWeapon), ActiveWeapon));
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            // Clicking the menu does not leave the field being typed in.
            Validate();
            SaveItem(FilePath, null);
        }
    }
}
