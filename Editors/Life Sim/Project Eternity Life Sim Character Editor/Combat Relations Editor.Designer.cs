namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class CombatRelationsEditor
    {
        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.menuStrip = new System.Windows.Forms.MenuStrip();
            this.tsmSave = new System.Windows.Forms.ToolStripMenuItem();
            this.RelationsGrid = new System.Windows.Forms.DataGridView();
            this.FirstFaction = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.SecondFaction = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Disposition = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.pnlButtons = new System.Windows.Forms.Panel();
            this.btnRemove = new System.Windows.Forms.Button();
            this.menuStrip.SuspendLayout();
            this.pnlButtons.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.RelationsGrid)).BeginInit();
            this.SuspendLayout();
            //
            // menuStrip
            //
            this.menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip.Location = new System.Drawing.Point(0, 0);
            this.menuStrip.Name = "menuStrip";
            this.menuStrip.Size = new System.Drawing.Size(640, 24);
            this.menuStrip.TabIndex = 0;
            //
            // tsmSave
            //
            this.tsmSave.Name = "tsmSave";
            this.tsmSave.Size = new System.Drawing.Size(43, 20);
            this.tsmSave.Text = "Save";
            this.tsmSave.Click += new System.EventHandler(this.SaveMenuItem_Click);
            //
            // RelationsGrid
            //
            this.RelationsGrid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.FirstFaction,
            this.SecondFaction,
            this.Disposition});
            this.RelationsGrid.AllowUserToAddRows = true;
            this.RelationsGrid.AllowUserToDeleteRows = true;
            this.RelationsGrid.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.RelationsGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            this.RelationsGrid.Location = new System.Drawing.Point(0, 24);
            this.RelationsGrid.Name = "RelationsGrid";
            this.RelationsGrid.Size = new System.Drawing.Size(640, 340);
            this.RelationsGrid.TabIndex = 1;
            //
            // FirstFaction
            //
            this.FirstFaction.HeaderText = "Faction A";
            this.FirstFaction.Name = "FirstFaction";
            //
            // SecondFaction
            //
            this.SecondFaction.HeaderText = "Faction B";
            this.SecondFaction.Name = "SecondFaction";
            //
            // Disposition
            //
            this.Disposition.HeaderText = "Disposition";
            this.Disposition.Name = "Disposition";
            //
            // pnlButtons
            //
            this.pnlButtons.Controls.Add(this.btnRemove);
            this.pnlButtons.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlButtons.Location = new System.Drawing.Point(0, 364);
            this.pnlButtons.Name = "pnlButtons";
            this.pnlButtons.Size = new System.Drawing.Size(640, 36);
            this.pnlButtons.TabIndex = 2;
            //
            // btnRemove
            //
            this.btnRemove.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnRemove.Location = new System.Drawing.Point(490, 0);
            this.btnRemove.Name = "btnRemove";
            this.btnRemove.Size = new System.Drawing.Size(150, 36);
            this.btnRemove.TabIndex = 0;
            this.btnRemove.Text = "Remove selected rule";
            this.btnRemove.UseVisualStyleBackColor = true;
            this.btnRemove.Click += new System.EventHandler(this.RemoveRuleButton_Click);
            //
            // CombatRelationsEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(640, 400);
            this.Controls.Add(this.RelationsGrid);
            this.Controls.Add(this.pnlButtons);
            this.Controls.Add(this.menuStrip);
            this.MainMenuStrip = this.menuStrip;
            this.Name = "CombatRelationsEditor";
            this.Text = "Combat Relations Editor";
            ((System.ComponentModel.ISupportInitialize)(this.RelationsGrid)).EndInit();
            this.pnlButtons.ResumeLayout(false);
            this.menuStrip.ResumeLayout(false);
            this.menuStrip.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.DataGridView RelationsGrid;
        private System.Windows.Forms.DataGridViewTextBoxColumn FirstFaction;
        private System.Windows.Forms.DataGridViewTextBoxColumn SecondFaction;
        private System.Windows.Forms.DataGridViewComboBoxColumn Disposition;
        private System.Windows.Forms.Panel pnlButtons;
        private System.Windows.Forms.Button btnRemove;
    }
}
