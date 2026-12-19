using System;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public sealed partial class StartingCombatLoadoutEditor : Form
    {
        public CharacterCombatLoadout Loadout { get; private set; }

        public StartingCombatLoadoutEditor()
        {
            InitializeComponent();
        }

        public StartingCombatLoadoutEditor(string CharacterFilePath, CharacterCombatLoadout StartingLoadout)
            : this()
        {
            Text = Path.GetFileName(CharacterFilePath) + " - Starting Combat Loadout";
            if (StartingLoadout == null)
            {
                StartingLoadout = new CharacterCombatLoadout();
            }

            FillGearChoice(WeaponChoice, "Weapons", "*.pew", StartingLoadout.WeaponPath);
            FillGearChoice(OtherWeaponChoice, "Weapons", "*.pew", StartingLoadout.OtherWeaponPath);
            FillGearChoice(ArmorChoice, "Armors", "*.pea", StartingLoadout.ArmorPath);
            FillGearChoice(ShieldChoice, "Shields", "*.pes", StartingLoadout.ShieldPath);
        }

        void SaveButton_Click(object Sender, EventArgs e)
        {
            CharacterCombatLoadout EditedLoadout = new CharacterCombatLoadout
            {
                WeaponPath = (string)WeaponChoice.SelectedItem,
                OtherWeaponPath = (string)OtherWeaponChoice.SelectedItem,
                ArmorPath = (string)ArmorChoice.SelectedItem,
                ShieldPath = (string)ShieldChoice.SelectedItem,
            };
            if (!string.IsNullOrEmpty(EditedLoadout.WeaponPath))
            {
                new Weapon(EditedLoadout.WeaponPath, null);
            }
            if (!string.IsNullOrEmpty(EditedLoadout.OtherWeaponPath))
            {
                new Weapon(EditedLoadout.OtherWeaponPath, null);
            }
            if (!string.IsNullOrEmpty(EditedLoadout.ArmorPath))
            {
                new Armor(EditedLoadout.ArmorPath, null, null, null, null, null);
            }
            if (!string.IsNullOrEmpty(EditedLoadout.ShieldPath))
            {
                new Shield(EditedLoadout.ShieldPath, null);
            }
            EditedLoadout.Validate();
            Loadout = EditedLoadout;
            DialogResult = DialogResult.OK;
            Close();
        }

        // Lists the gear files of one Content/Life Sim folder, blank first, and selects the loadout's current path.
        private static void FillGearChoice(ComboBox GearChoice, string FolderName, string SearchPattern, string SelectedPath)
        {
            GearChoice.Items.Add("");
            string Folder = Path.Combine("Content", "Life Sim", FolderName);
            string[] ArrayGearFile = Directory.GetFiles(Folder, SearchPattern, SearchOption.AllDirectories);
            Array.Sort(ArrayGearFile, StringComparer.OrdinalIgnoreCase);
            foreach (string GearFilePath in ArrayGearFile)
            {
                string Relative = Path.GetRelativePath(Folder, GearFilePath);
                GearChoice.Items.Add(Relative.Substring(0, Relative.Length - 4));
            }
            if (!GearChoice.Items.Contains(SelectedPath))
            {
                GearChoice.Items.Add(SelectedPath);
            }
            GearChoice.SelectedItem = SelectedPath;
        }
    }
}
