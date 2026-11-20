using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public sealed class CombatRelationsEditor : BaseEditor
    {
        private readonly DataGridView RelationsGrid;

        public CombatRelationsEditor()
        {
            Text = "Combat Relations Editor";
            ClientSize = new Size(640, 400);

            MenuStrip Menu = new MenuStrip();
            ToolStripMenuItem SaveMenuItem = new ToolStripMenuItem("Save");
            SaveMenuItem.Click += SaveMenuItem_Click;
            Menu.Items.Add(SaveMenuItem);
            MainMenuStrip = Menu;

            RelationsGrid = new DataGridView();
            RelationsGrid.AllowUserToAddRows = true;
            RelationsGrid.AllowUserToDeleteRows = true;
            RelationsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            RelationsGrid.Dock = DockStyle.Fill;
            RelationsGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "FirstFaction", HeaderText = "Faction A" });
            RelationsGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "SecondFaction", HeaderText = "Faction B" });
            RelationsGrid.Columns.Add(new DataGridViewComboBoxColumn
            {
                Name = "Disposition",
                HeaderText = "Disposition",
                DataSource = Enum.GetNames(typeof(CombatDisposition)),
            });

            Panel Buttons = new Panel();
            Buttons.Dock = DockStyle.Bottom;
            Buttons.Height = 36;
            Button RemoveRuleButton = new Button();
            RemoveRuleButton.Text = "Remove selected rule";
            RemoveRuleButton.Dock = DockStyle.Right;
            RemoveRuleButton.Click += RemoveRuleButton_Click;
            Buttons.Controls.Add(RemoveRuleButton);

            Controls.Add(RelationsGrid);
            Controls.Add(Buttons);
            Controls.Add(Menu);
        }

        public CombatRelationsEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                string DirectoryPath = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(DirectoryPath))
                {
                    Directory.CreateDirectory(DirectoryPath);
                }

                SaveItem(FilePath, Path.GetFileName(FilePath));
            }

            LoadRules(FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            return new[]
            {
                new EditorInfo(
                    new[] { EditorHelper.GUIRootPathLifeSimCombatRelations },
                    "Life Sim/Combat Relations/",
                    new[] { ".csv" },
                    typeof(CombatRelationsEditor),
                    true,
                    null,
                    false),
            };
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            RelationsGrid.EndEdit();
            List<string> Lines = new List<string> { "# Faction A,Faction B,Disposition" };
            foreach (DataGridViewRow ActiveRow in RelationsGrid.Rows)
            {
                if (ActiveRow.IsNewRow)
                {
                    continue;
                }

                string FirstFaction = Convert.ToString(ActiveRow.Cells["FirstFaction"].Value);
                string SecondFaction = Convert.ToString(ActiveRow.Cells["SecondFaction"].Value);
                string Disposition = Convert.ToString(ActiveRow.Cells["Disposition"].Value);
                if (string.IsNullOrWhiteSpace(FirstFaction)
                    && string.IsNullOrWhiteSpace(SecondFaction)
                    && string.IsNullOrWhiteSpace(Disposition))
                {
                    continue;
                }

                Lines.Add(FirstFaction + "," + SecondFaction + "," + Disposition);
            }

            CombatRelations.ParseRules(Lines);
            File.WriteAllLines(ItemPath, Lines);
            Text = Path.GetFileName(ItemPath) + " - Combat Relations Editor";
        }

        private void LoadRules(string ItemPath)
        {
            RelationsGrid.Rows.Clear();
            IList<CombatFactionDispositionRule> Rules = CombatRelations.ParseRules(File.ReadAllLines(ItemPath));
            foreach (CombatFactionDispositionRule ActiveRule in Rules)
            {
                RelationsGrid.Rows.Add(ActiveRule.FirstFaction, ActiveRule.SecondFaction, ActiveRule.Disposition.ToString());
            }

            Text = Path.GetFileName(ItemPath) + " - Combat Relations Editor";
        }

        private void SaveMenuItem_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileName(FilePath));
        }

        private void RemoveRuleButton_Click(object sender, EventArgs e)
        {
            for (int RowIndex = RelationsGrid.Rows.Count - 1; RowIndex >= 0; RowIndex--)
            {
                DataGridViewRow ActiveRow = RelationsGrid.Rows[RowIndex];
                if (ActiveRow.Selected && !ActiveRow.IsNewRow)
                {
                    RelationsGrid.Rows.Remove(ActiveRow);
                }
            }
        }
    }
}
