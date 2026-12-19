using System;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class ArenaWeaponEditor : BaseEditor
    {
        private ArenaWeapon EditedWeapon;

        public ArenaWeaponEditor()
        {
            InitializeComponent();
        }

        public ArenaWeaponEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                EditedWeapon = new ArenaWeapon();
                EditedWeapon.Name = Path.GetFileNameWithoutExtension(FilePath);
                SaveItem(FilePath, EditedWeapon.Name);
            }
            else
            {
                EditedWeapon = new ArenaWeapon(GetContentItemName(FilePath));
            }

            Text = EditedWeapon.Name + " - Arena Weapon Editor";
            pgWeapon.SelectedObject = EditedWeapon;
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimArenaWeapons }, "Life Sim/Arena Weapons/", new string[] { ArenaWeapon.FileExtension }, typeof(ArenaWeaponEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            if (EditedWeapon.Visual != null)
            {
                EditedWeapon.Visual.Validate();
            }

            using FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS);
            EditedWeapon.Write(BW);
            Text = ItemName + " - Arena Weapon Editor";
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }

        private void tsmVisual_Click(object sender, EventArgs e)
        {
            WeaponVisual Edited = new WeaponVisual();
            if (EditedWeapon.Visual != null)
            {
                Edited = EditedWeapon.Visual.Copy();
            }

            using (WeaponModelEditor Dialog = new WeaponModelEditor(Edited))
            {
                if (Dialog.ShowDialog(this) == DialogResult.OK)
                {
                    Edited.Validate();
                    EditedWeapon.Visual = null;
                    if (!string.IsNullOrWhiteSpace(Edited.ModelPath))
                    {
                        EditedWeapon.Visual = Edited;
                    }
                }
            }
        }

        private static string GetContentItemName(string ItemPath)
        {
            string RootPath = Path.Combine("Content", "Life Sim", "Arena Weapons");
            string RelativePath = Path.GetRelativePath(RootPath, ItemPath);
            return Path.ChangeExtension(RelativePath, null);
        }
    }
}
