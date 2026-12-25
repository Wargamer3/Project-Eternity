namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class WorldRulesEditor
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.tsmSave = new System.Windows.Forms.ToolStripMenuItem();
            this.pgRules = new System.Windows.Forms.PropertyGrid();
            this.tabLists = new System.Windows.Forms.TabControl();
            this.tabIgnoredTraits = new System.Windows.Forms.TabPage();
            this.lsIgnoredTraits = new System.Windows.Forms.ListBox();
            this.btnAddIgnoredTrait = new System.Windows.Forms.Button();
            this.btnRemoveIgnoredTrait = new System.Windows.Forms.Button();
            this.tabContentFolders = new System.Windows.Forms.TabPage();
            this.lblContentFolders = new System.Windows.Forms.Label();
            this.lsContentFolders = new System.Windows.Forms.CheckedListBox();
            this.tabReplacements = new System.Windows.Forms.TabPage();
            this.dgvReplacements = new System.Windows.Forms.DataGridView();
            this.btnReplaceFeat = new System.Windows.Forms.Button();
            this.btnReplaceSpell = new System.Windows.Forms.Button();
            this.btnReplaceTrait = new System.Windows.Forms.Button();
            this.btnRemoveReplacement = new System.Windows.Forms.Button();
            this.gbLevelGains = new System.Windows.Forms.GroupBox();
            this.tblLevelGains = new ProjectEternity.Editors.LifeSimCharacterEditor.LevelGainTable();
            this.colPrinted = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReplacement = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.menuStrip1.SuspendLayout();
            this.tabLists.SuspendLayout();
            this.tabIgnoredTraits.SuspendLayout();
            this.tabContentFolders.SuspendLayout();
            this.tabReplacements.SuspendLayout();
            this.gbLevelGains.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvReplacements)).BeginInit();
            this.SuspendLayout();
            //
            // menuStrip1
            //
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(984, 24);
            this.menuStrip1.TabIndex = 0;
            this.menuStrip1.Text = "menuStrip1";
            //
            // tsmSave
            //
            this.tsmSave.Name = "tsmSave";
            this.tsmSave.Size = new System.Drawing.Size(43, 20);
            this.tsmSave.Text = "Save";
            this.tsmSave.Click += new System.EventHandler(this.tsmSave_Click);
            //
            // pgRules
            //
            this.pgRules.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left)));
            this.pgRules.Location = new System.Drawing.Point(12, 27);
            this.pgRules.Name = "pgRules";
            this.pgRules.Size = new System.Drawing.Size(380, 330);
            this.pgRules.TabIndex = 1;
            this.pgRules.PropertySort = System.Windows.Forms.PropertySort.Categorized;
            //
            // tabLists
            //
            this.tabLists.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.tabLists.Controls.Add(this.tabIgnoredTraits);
            this.tabLists.Controls.Add(this.tabContentFolders);
            this.tabLists.Controls.Add(this.tabReplacements);
            this.tabLists.Location = new System.Drawing.Point(12, 363);
            this.tabLists.Name = "tabLists";
            this.tabLists.Size = new System.Drawing.Size(380, 216);
            this.tabLists.TabIndex = 2;
            this.tabLists.SelectedIndex = 0;
            //
            // tabIgnoredTraits
            //
            this.tabIgnoredTraits.Controls.Add(this.lsIgnoredTraits);
            this.tabIgnoredTraits.Controls.Add(this.btnAddIgnoredTrait);
            this.tabIgnoredTraits.Controls.Add(this.btnRemoveIgnoredTrait);
            this.tabIgnoredTraits.Location = new System.Drawing.Point(4, 22);
            this.tabIgnoredTraits.Name = "tabIgnoredTraits";
            this.tabIgnoredTraits.Size = new System.Drawing.Size(372, 190);
            this.tabIgnoredTraits.TabIndex = 3;
            this.tabIgnoredTraits.Text = "Idle weapon traits";
            this.tabIgnoredTraits.UseVisualStyleBackColor = true;
            //
            // lsIgnoredTraits
            //
            this.lsIgnoredTraits.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.lsIgnoredTraits.Location = new System.Drawing.Point(6, 6);
            this.lsIgnoredTraits.Name = "lsIgnoredTraits";
            this.lsIgnoredTraits.Size = new System.Drawing.Size(360, 147);
            this.lsIgnoredTraits.TabIndex = 4;
            this.lsIgnoredTraits.FormattingEnabled = true;
            //
            // btnAddIgnoredTrait
            //
            this.btnAddIgnoredTrait.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnAddIgnoredTrait.Location = new System.Drawing.Point(6, 159);
            this.btnAddIgnoredTrait.Name = "btnAddIgnoredTrait";
            this.btnAddIgnoredTrait.Size = new System.Drawing.Size(110, 25);
            this.btnAddIgnoredTrait.TabIndex = 5;
            this.btnAddIgnoredTrait.Text = "Add trait";
            this.btnAddIgnoredTrait.UseVisualStyleBackColor = true;
            this.btnAddIgnoredTrait.Click += new System.EventHandler(this.btnAddIgnoredTrait_Click);
            //
            // btnRemoveIgnoredTrait
            //
            this.btnRemoveIgnoredTrait.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnRemoveIgnoredTrait.Location = new System.Drawing.Point(122, 159);
            this.btnRemoveIgnoredTrait.Name = "btnRemoveIgnoredTrait";
            this.btnRemoveIgnoredTrait.Size = new System.Drawing.Size(110, 25);
            this.btnRemoveIgnoredTrait.TabIndex = 6;
            this.btnRemoveIgnoredTrait.Text = "Remove trait";
            this.btnRemoveIgnoredTrait.UseVisualStyleBackColor = true;
            this.btnRemoveIgnoredTrait.Click += new System.EventHandler(this.btnRemoveIgnoredTrait_Click);
            //
            // tabContentFolders
            //
            this.tabContentFolders.Controls.Add(this.lblContentFolders);
            this.tabContentFolders.Controls.Add(this.lsContentFolders);
            this.tabContentFolders.Location = new System.Drawing.Point(4, 22);
            this.tabContentFolders.Name = "tabContentFolders";
            this.tabContentFolders.Size = new System.Drawing.Size(372, 190);
            this.tabContentFolders.TabIndex = 7;
            this.tabContentFolders.Text = "Own feats and spells";
            this.tabContentFolders.UseVisualStyleBackColor = true;
            //
            // lblContentFolders
            //
            this.lblContentFolders.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)));
            this.lblContentFolders.Location = new System.Drawing.Point(6, 6);
            this.lblContentFolders.Name = "lblContentFolders";
            this.lblContentFolders.Size = new System.Drawing.Size(340, 13);
            this.lblContentFolders.TabIndex = 8;
            this.lblContentFolders.AutoSize = true;
            this.lblContentFolders.Text = "Folders under World Rules this world offers:";
            //
            // lsContentFolders
            //
            this.lsContentFolders.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.lsContentFolders.Location = new System.Drawing.Point(6, 25);
            this.lsContentFolders.Name = "lsContentFolders";
            this.lsContentFolders.Size = new System.Drawing.Size(360, 154);
            this.lsContentFolders.TabIndex = 9;
            this.lsContentFolders.CheckOnClick = true;
            this.lsContentFolders.FormattingEnabled = true;
            this.lsContentFolders.ItemCheck += new System.Windows.Forms.ItemCheckEventHandler(this.lsContentFolders_ItemCheck);
            //
            // tabReplacements
            //
            this.tabReplacements.Controls.Add(this.dgvReplacements);
            this.tabReplacements.Controls.Add(this.btnReplaceFeat);
            this.tabReplacements.Controls.Add(this.btnReplaceSpell);
            this.tabReplacements.Controls.Add(this.btnReplaceTrait);
            this.tabReplacements.Controls.Add(this.btnRemoveReplacement);
            this.tabReplacements.Location = new System.Drawing.Point(4, 22);
            this.tabReplacements.Name = "tabReplacements";
            this.tabReplacements.Size = new System.Drawing.Size(372, 190);
            this.tabReplacements.TabIndex = 10;
            this.tabReplacements.Text = "Replaced";
            this.tabReplacements.UseVisualStyleBackColor = true;
            //
            // dgvReplacements
            //
            this.dgvReplacements.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.dgvReplacements.Location = new System.Drawing.Point(6, 6);
            this.dgvReplacements.Name = "dgvReplacements";
            this.dgvReplacements.Size = new System.Drawing.Size(360, 147);
            this.dgvReplacements.TabIndex = 11;
            this.dgvReplacements.AllowUserToAddRows = false;
            this.dgvReplacements.AllowUserToDeleteRows = false;
            this.dgvReplacements.AllowUserToResizeRows = false;
            this.dgvReplacements.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvReplacements.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colPrinted,
            this.colReplacement});
            this.dgvReplacements.ReadOnly = true;
            this.dgvReplacements.MultiSelect = false;
            this.dgvReplacements.RowHeadersWidth = 28;
            this.dgvReplacements.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            //
            // btnReplaceFeat
            //
            this.btnReplaceFeat.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnReplaceFeat.Location = new System.Drawing.Point(6, 159);
            this.btnReplaceFeat.Name = "btnReplaceFeat";
            this.btnReplaceFeat.Size = new System.Drawing.Size(80, 25);
            this.btnReplaceFeat.TabIndex = 12;
            this.btnReplaceFeat.Text = "Feat...";
            this.btnReplaceFeat.UseVisualStyleBackColor = true;
            this.btnReplaceFeat.Click += new System.EventHandler(this.btnReplaceFeat_Click);
            //
            // btnReplaceSpell
            //
            this.btnReplaceSpell.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnReplaceSpell.Location = new System.Drawing.Point(92, 159);
            this.btnReplaceSpell.Name = "btnReplaceSpell";
            this.btnReplaceSpell.Size = new System.Drawing.Size(80, 25);
            this.btnReplaceSpell.TabIndex = 13;
            this.btnReplaceSpell.Text = "Spell...";
            this.btnReplaceSpell.UseVisualStyleBackColor = true;
            this.btnReplaceSpell.Click += new System.EventHandler(this.btnReplaceSpell_Click);
            //
            // btnReplaceTrait
            //
            this.btnReplaceTrait.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnReplaceTrait.Location = new System.Drawing.Point(178, 159);
            this.btnReplaceTrait.Name = "btnReplaceTrait";
            this.btnReplaceTrait.Size = new System.Drawing.Size(80, 25);
            this.btnReplaceTrait.TabIndex = 14;
            this.btnReplaceTrait.Text = "Trait...";
            this.btnReplaceTrait.UseVisualStyleBackColor = true;
            this.btnReplaceTrait.Click += new System.EventHandler(this.btnReplaceTrait_Click);
            //
            // btnRemoveReplacement
            //
            this.btnRemoveReplacement.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnRemoveReplacement.Location = new System.Drawing.Point(264, 159);
            this.btnRemoveReplacement.Name = "btnRemoveReplacement";
            this.btnRemoveReplacement.Size = new System.Drawing.Size(80, 25);
            this.btnRemoveReplacement.TabIndex = 15;
            this.btnRemoveReplacement.Text = "Remove";
            this.btnRemoveReplacement.UseVisualStyleBackColor = true;
            this.btnRemoveReplacement.Click += new System.EventHandler(this.btnRemoveReplacement_Click);
            //
            // gbLevelGains
            //
            this.gbLevelGains.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.gbLevelGains.Controls.Add(this.tblLevelGains);
            this.gbLevelGains.Location = new System.Drawing.Point(398, 27);
            this.gbLevelGains.Name = "gbLevelGains";
            this.gbLevelGains.Size = new System.Drawing.Size(574, 552);
            this.gbLevelGains.TabIndex = 16;
            this.gbLevelGains.TabStop = false;
            this.gbLevelGains.Text = "What every character gains by level (no last level)";
            //
            // tblLevelGains
            //
            this.tblLevelGains.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.tblLevelGains.Location = new System.Drawing.Point(6, 19);
            this.tblLevelGains.Name = "tblLevelGains";
            this.tblLevelGains.Size = new System.Drawing.Size(562, 527);
            this.tblLevelGains.TabIndex = 17;
            //
            // colPrinted
            //
            this.colPrinted.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colPrinted.HeaderText = "Printed";
            this.colPrinted.Name = "colPrinted";
            this.colPrinted.ReadOnly = true;
            this.colPrinted.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colPrinted.Width = 160;
            //
            // colReplacement
            //
            this.colReplacement.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colReplacement.HeaderText = "Read instead";
            this.colReplacement.Name = "colReplacement";
            this.colReplacement.ReadOnly = true;
            this.colReplacement.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colReplacement.Width = 160;
            //
            // WorldRulesEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(984, 591);
            this.Controls.Add(this.gbLevelGains);
            this.Controls.Add(this.tabLists);
            this.Controls.Add(this.pgRules);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.MinimumSize = new System.Drawing.Size(850, 560);
            this.Name = "WorldRulesEditor";
            this.Text = "World Rules Editor";
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.tabLists.ResumeLayout(false);
            this.tabLists.PerformLayout();
            this.tabIgnoredTraits.ResumeLayout(false);
            this.tabIgnoredTraits.PerformLayout();
            this.tabContentFolders.ResumeLayout(false);
            this.tabContentFolders.PerformLayout();
            this.tabReplacements.ResumeLayout(false);
            this.tabReplacements.PerformLayout();
            this.gbLevelGains.ResumeLayout(false);
            this.gbLevelGains.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvReplacements)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.PropertyGrid pgRules;
        private System.Windows.Forms.TabControl tabLists;
        private System.Windows.Forms.TabPage tabIgnoredTraits;
        private System.Windows.Forms.ListBox lsIgnoredTraits;
        private System.Windows.Forms.Button btnAddIgnoredTrait;
        private System.Windows.Forms.Button btnRemoveIgnoredTrait;
        private System.Windows.Forms.TabPage tabContentFolders;
        private System.Windows.Forms.Label lblContentFolders;
        private System.Windows.Forms.CheckedListBox lsContentFolders;
        private System.Windows.Forms.TabPage tabReplacements;
        private System.Windows.Forms.DataGridView dgvReplacements;
        private System.Windows.Forms.Button btnReplaceFeat;
        private System.Windows.Forms.Button btnReplaceSpell;
        private System.Windows.Forms.Button btnReplaceTrait;
        private System.Windows.Forms.Button btnRemoveReplacement;
        private System.Windows.Forms.GroupBox gbLevelGains;
        private ProjectEternity.Editors.LifeSimCharacterEditor.LevelGainTable tblLevelGains;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPrinted;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReplacement;
    }
}
