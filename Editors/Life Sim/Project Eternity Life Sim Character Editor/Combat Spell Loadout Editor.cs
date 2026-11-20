using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public sealed class CombatSpellLoadoutEditor : Form
    {
        private readonly string FilePath;
        private readonly DataGridView SpellGrid;

        public CombatSpellLoadoutEditor(string CharacterFilePath)
        {
            FilePath = Path.ChangeExtension(CharacterFilePath, ".pfs");
            Text = Path.GetFileName(CharacterFilePath) + " - Combat Spell Loadout";
            ClientSize = new Size(800, 400);
            StartPosition = FormStartPosition.CenterParent;

            MenuStrip Menu = new MenuStrip();
            ToolStripMenuItem SaveMenuItem = new ToolStripMenuItem("Save");
            SaveMenuItem.Click += SaveMenuItem_Click;
            Menu.Items.Add(SaveMenuItem);
            MainMenuStrip = Menu;

            SpellGrid = new DataGridView();
            SpellGrid.AllowUserToAddRows = true;
            SpellGrid.AllowUserToDeleteRows = true;
            SpellGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            SpellGrid.Dock = DockStyle.Fill;
            SpellGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TraitPath", HeaderText = "Trait path" });
            SpellGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Actions", HeaderText = "Actions" });
            SpellGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Rank", HeaderText = "Base rank" });
            SpellGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Range", HeaderText = "Range (feet)" });
            SpellGrid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Cantrip", HeaderText = "Cantrip" });
            SpellGrid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "StationaryCasting", HeaderText = "Stationary cast (dungeon)" });

            Panel Buttons = new Panel();
            Buttons.Dock = DockStyle.Bottom;
            Buttons.Height = 36;
            Button RemoveButton = new Button();
            RemoveButton.Text = "Remove selected spell";
            RemoveButton.Dock = DockStyle.Right;
            RemoveButton.Click += RemoveButton_Click;
            Buttons.Controls.Add(RemoveButton);

            Controls.Add(SpellGrid);
            Controls.Add(Buttons);
            Controls.Add(Menu);
            LoadCards();
        }

        private void LoadCards()
        {
            if (!File.Exists(FilePath))
            {
                return;
            }

            foreach (SpellCard ActiveCard in SpellLoadout.Parse(File.ReadAllLines(FilePath)))
            {
                SpellGrid.Rows.Add(
                    ActiveCard.TraitRelativePath,
                    ActiveCard.Actions.ToString(CultureInfo.InvariantCulture),
                    ActiveCard.BaseRank.ToString(CultureInfo.InvariantCulture),
                    ActiveCard.RangeFeet.ToString(CultureInfo.InvariantCulture),
                    ActiveCard.Cantrip,
                    ActiveCard.StationaryCasting);
            }
        }

        private void SaveItem()
        {
            SpellGrid.EndEdit();
            List<SpellCard> Cards = new List<SpellCard>();
            foreach (DataGridViewRow ActiveRow in SpellGrid.Rows)
            {
                if (ActiveRow.IsNewRow)
                {
                    continue;
                }

                string TraitPath = Convert.ToString(ActiveRow.Cells["TraitPath"].Value);
                if (string.IsNullOrWhiteSpace(TraitPath))
                {
                    continue;
                }

                SpellCard Card = new SpellCard();
                Card.TraitRelativePath = TraitPath;
                Card.Actions = ParseInteger(ActiveRow.Cells["Actions"].Value, "Actions");
                Card.BaseRank = ParseInteger(ActiveRow.Cells["Rank"].Value, "Base rank");
                Card.RangeFeet = ParseFloat(ActiveRow.Cells["Range"].Value, "Range");
                Card.Cantrip = Convert.ToBoolean(ActiveRow.Cells["Cantrip"].Value ?? false);
                Card.StationaryCasting = Convert.ToBoolean(ActiveRow.Cells["StationaryCasting"].Value ?? false);
                Cards.Add(Card);
            }

            SpellLoadout.Save(FilePath, Cards);
        }

        private static int ParseInteger(object Value, string FieldName)
        {
            int Parsed;
            if (!int.TryParse(Convert.ToString(Value, CultureInfo.InvariantCulture), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out Parsed))
            {
                throw new FormatException(FieldName + " must be a whole number.");
            }

            return Parsed;
        }

        private static float ParseFloat(object Value, string FieldName)
        {
            float Parsed;
            if (!float.TryParse(Convert.ToString(Value, CultureInfo.InvariantCulture), NumberStyles.Float,
                CultureInfo.InvariantCulture, out Parsed))
            {
                throw new FormatException(FieldName + " must be a number.");
            }

            return Parsed;
        }

        private void SaveMenuItem_Click(object sender, EventArgs e)
        {
            SaveItem();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void RemoveButton_Click(object sender, EventArgs e)
        {
            for (int RowIndex = SpellGrid.Rows.Count - 1; RowIndex >= 0; RowIndex--)
            {
                DataGridViewRow ActiveRow = SpellGrid.Rows[RowIndex];
                if (ActiveRow.Selected && !ActiveRow.IsNewRow)
                {
                    SpellGrid.Rows.Remove(ActiveRow);
                }
            }
        }
    }
}
