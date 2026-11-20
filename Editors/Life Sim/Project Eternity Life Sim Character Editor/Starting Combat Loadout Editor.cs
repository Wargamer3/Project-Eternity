using System;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public sealed class StartingCombatLoadoutEditor : Form
    {
        readonly string CharacterFilePath;
        readonly ComboBox WeaponChoice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly ComboBox CastingStat = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly ComboBox SpellRank = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly NumericUpDown[] Slots = new NumericUpDown[11];

        public StartingCombatLoadoutEditor(string CharacterFilePath)
        {
            this.CharacterFilePath = CharacterFilePath;
            Text = Path.GetFileName(CharacterFilePath) + " - Starting Combat Loadout";
            ClientSize = new System.Drawing.Size(440, 470);
            StartPosition = FormStartPosition.CenterParent;
            CharacterCombatLoadout Loadout = CharacterCombatLoadout.Load(CharacterFilePath) ?? new CharacterCombatLoadout();
            TableLayoutPanel Layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true };
            Layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            Layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            WeaponChoice.Items.Add("");
            string Folder = Path.Combine("Content", "Life Sim", "Weapons");
            string[] Weapons = Directory.GetFiles(Folder, "*.pew", SearchOption.AllDirectories);
            Array.Sort(Weapons, StringComparer.OrdinalIgnoreCase);
            foreach (string ActiveFile in Weapons)
            {
                string Relative = Path.GetRelativePath(Folder, ActiveFile);
                WeaponChoice.Items.Add(Relative.Substring(0, Relative.Length - 4));
            }
            if (!WeaponChoice.Items.Contains(Loadout.WeaponPath))
            {
                WeaponChoice.Items.Add(Loadout.WeaponPath);
            }
            WeaponChoice.SelectedItem = Loadout.WeaponPath;
            foreach (PlayerCharacter.CharacterStats ActiveStat in Enum.GetValues(typeof(PlayerCharacter.CharacterStats)))
            {
                if (ActiveStat != PlayerCharacter.CharacterStats.Free)
                {
                    CastingStat.Items.Add(ActiveStat);
                }
            }
            CastingStat.SelectedItem = Loadout.CastingStat;
            foreach (Proficiency.ProficiencyRanks ActiveRank in Enum.GetValues(typeof(Proficiency.ProficiencyRanks)))
            {
                SpellRank.Items.Add(ActiveRank);
            }
            SpellRank.SelectedItem = Loadout.SpellRank;
            AddRow(Layout, "Starting weapon (blank = none)", WeaponChoice);
            AddRow(Layout, "Spellcasting ability", CastingStat);
            AddRow(Layout, "Spellcasting proficiency", SpellRank);
            for (int Rank = 1; Rank <= 10; Rank++)
            {
                Slots[Rank] = new NumericUpDown { Minimum = 0, Maximum = int.MaxValue, Value = Loadout.SpellSlots[Rank] };
                AddRow(Layout, "Rank " + Rank + " starting slots", Slots[Rank]);
            }
            Button SaveButton = new Button { Text = "Save", AutoSize = true };
            SaveButton.Click += SaveButton_Click;
            Layout.Controls.Add(SaveButton);
            Controls.Add(Layout);
        }

        static void AddRow(TableLayoutPanel Layout, string Text, Control Input)
        {
            Input.Dock = DockStyle.Fill;
            Layout.Controls.Add(new Label { Text = Text, AutoSize = true });
            Layout.Controls.Add(Input);
        }

        void SaveButton_Click(object Sender, EventArgs e)
        {
            CharacterCombatLoadout Existing = CharacterCombatLoadout.Load(CharacterFilePath);
            CharacterCombatLoadout Loadout = new CharacterCombatLoadout
            {
                WeaponPath = (string)WeaponChoice.SelectedItem,
                CastingStat = (PlayerCharacter.CharacterStats)CastingStat.SelectedItem,
                SpellRank = (Proficiency.ProficiencyRanks)SpellRank.SelectedItem,
                Level = Existing == null ? 0 : Existing.Level,
            };
            for (int Rank = 1; Rank <= 10; Rank++)
            {
                Loadout.SpellSlots[Rank] = (int)Slots[Rank].Value;
            }
            if (!string.IsNullOrEmpty(Loadout.WeaponPath))
            {
                new Weapon(Loadout.WeaponPath, null);
            }
            Loadout.Save(CharacterFilePath);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
