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
            this.gbIgnoredTraits = new System.Windows.Forms.GroupBox();
            this.lsIgnoredTraits = new System.Windows.Forms.ListBox();
            this.btnAddIgnoredTrait = new System.Windows.Forms.Button();
            this.btnRemoveIgnoredTrait = new System.Windows.Forms.Button();
            this.gbLevelGains = new System.Windows.Forms.GroupBox();
            this.dgvLevelGains = new System.Windows.Forms.DataGridView();
            this.btnAddGain = new System.Windows.Forms.Button();
            this.btnCopyGain = new System.Windows.Forms.Button();
            this.btnRemoveGain = new System.Windows.Forms.Button();
            this.lblGainType = new System.Windows.Forms.Label();
            this.cbGainType = new System.Windows.Forms.ComboBox();
            this.pgGain = new System.Windows.Forms.PropertyGrid();
            this.colLevel = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colGain = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDetails = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.menuStrip1.SuspendLayout();
            this.gbIgnoredTraits.SuspendLayout();
            this.gbLevelGains.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvLevelGains)).BeginInit();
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
            this.pgRules.PropertySort = System.Windows.Forms.PropertySort.Categorized;
            this.pgRules.Size = new System.Drawing.Size(380, 330);
            this.pgRules.TabIndex = 1;
            //
            // gbIgnoredTraits
            //
            this.gbIgnoredTraits.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.gbIgnoredTraits.Controls.Add(this.lsIgnoredTraits);
            this.gbIgnoredTraits.Controls.Add(this.btnAddIgnoredTrait);
            this.gbIgnoredTraits.Controls.Add(this.btnRemoveIgnoredTrait);
            this.gbIgnoredTraits.Location = new System.Drawing.Point(12, 363);
            this.gbIgnoredTraits.Name = "gbIgnoredTraits";
            this.gbIgnoredTraits.Size = new System.Drawing.Size(380, 185);
            this.gbIgnoredTraits.TabIndex = 2;
            this.gbIgnoredTraits.TabStop = false;
            this.gbIgnoredTraits.Text = "Weapon traits that do nothing under these rules";
            //
            // lsIgnoredTraits
            //
            this.lsIgnoredTraits.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.lsIgnoredTraits.Location = new System.Drawing.Point(6, 19);
            this.lsIgnoredTraits.Name = "lsIgnoredTraits";
            this.lsIgnoredTraits.Size = new System.Drawing.Size(368, 121);
            this.lsIgnoredTraits.TabIndex = 3;
            this.lsIgnoredTraits.FormattingEnabled = true;
            //
            // btnAddIgnoredTrait
            //
            this.btnAddIgnoredTrait.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnAddIgnoredTrait.Location = new System.Drawing.Point(6, 150);
            this.btnAddIgnoredTrait.Name = "btnAddIgnoredTrait";
            this.btnAddIgnoredTrait.Size = new System.Drawing.Size(120, 25);
            this.btnAddIgnoredTrait.TabIndex = 4;
            this.btnAddIgnoredTrait.Text = "Add trait";
            this.btnAddIgnoredTrait.UseVisualStyleBackColor = true;
            this.btnAddIgnoredTrait.Click += new System.EventHandler(this.btnAddIgnoredTrait_Click);
            //
            // btnRemoveIgnoredTrait
            //
            this.btnRemoveIgnoredTrait.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnRemoveIgnoredTrait.Location = new System.Drawing.Point(132, 150);
            this.btnRemoveIgnoredTrait.Name = "btnRemoveIgnoredTrait";
            this.btnRemoveIgnoredTrait.Size = new System.Drawing.Size(120, 25);
            this.btnRemoveIgnoredTrait.TabIndex = 5;
            this.btnRemoveIgnoredTrait.Text = "Remove trait";
            this.btnRemoveIgnoredTrait.UseVisualStyleBackColor = true;
            this.btnRemoveIgnoredTrait.Click += new System.EventHandler(this.btnRemoveIgnoredTrait_Click);
            //
            // gbLevelGains
            //
            this.gbLevelGains.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.gbLevelGains.Controls.Add(this.dgvLevelGains);
            this.gbLevelGains.Controls.Add(this.btnAddGain);
            this.gbLevelGains.Controls.Add(this.btnCopyGain);
            this.gbLevelGains.Controls.Add(this.btnRemoveGain);
            this.gbLevelGains.Controls.Add(this.lblGainType);
            this.gbLevelGains.Controls.Add(this.cbGainType);
            this.gbLevelGains.Controls.Add(this.pgGain);
            this.gbLevelGains.Location = new System.Drawing.Point(398, 27);
            this.gbLevelGains.Name = "gbLevelGains";
            this.gbLevelGains.Size = new System.Drawing.Size(574, 521);
            this.gbLevelGains.TabIndex = 6;
            this.gbLevelGains.TabStop = false;
            this.gbLevelGains.Text = "What every character gains by level (no last level)";
            //
            // dgvLevelGains
            //
            this.dgvLevelGains.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.dgvLevelGains.Location = new System.Drawing.Point(6, 19);
            this.dgvLevelGains.Name = "dgvLevelGains";
            this.dgvLevelGains.Size = new System.Drawing.Size(562, 270);
            this.dgvLevelGains.TabIndex = 7;
            this.dgvLevelGains.AllowUserToAddRows = false;
            this.dgvLevelGains.AllowUserToDeleteRows = false;
            this.dgvLevelGains.AllowUserToResizeRows = false;
            this.dgvLevelGains.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvLevelGains.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colLevel,
            this.colGain,
            this.colDetails});
            this.dgvLevelGains.EditMode = System.Windows.Forms.DataGridViewEditMode.EditOnKeystrokeOrF2;
            this.dgvLevelGains.MultiSelect = false;
            this.dgvLevelGains.RowHeadersWidth = 28;
            this.dgvLevelGains.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvLevelGains.CellEndEdit += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvLevelGains_CellEndEdit);
            this.dgvLevelGains.SelectionChanged += new System.EventHandler(this.dgvLevelGains_SelectionChanged);
            //
            // btnAddGain
            //
            this.btnAddGain.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnAddGain.Location = new System.Drawing.Point(6, 295);
            this.btnAddGain.Name = "btnAddGain";
            this.btnAddGain.Size = new System.Drawing.Size(120, 25);
            this.btnAddGain.TabIndex = 8;
            this.btnAddGain.Text = "Add";
            this.btnAddGain.UseVisualStyleBackColor = true;
            this.btnAddGain.Click += new System.EventHandler(this.btnAddGain_Click);
            //
            // btnCopyGain
            //
            this.btnCopyGain.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnCopyGain.Location = new System.Drawing.Point(132, 295);
            this.btnCopyGain.Name = "btnCopyGain";
            this.btnCopyGain.Size = new System.Drawing.Size(150, 25);
            this.btnCopyGain.TabIndex = 9;
            this.btnCopyGain.Text = "Copy to next level";
            this.btnCopyGain.UseVisualStyleBackColor = true;
            this.btnCopyGain.Click += new System.EventHandler(this.btnCopyGain_Click);
            //
            // btnRemoveGain
            //
            this.btnRemoveGain.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnRemoveGain.Location = new System.Drawing.Point(288, 295);
            this.btnRemoveGain.Name = "btnRemoveGain";
            this.btnRemoveGain.Size = new System.Drawing.Size(120, 25);
            this.btnRemoveGain.TabIndex = 10;
            this.btnRemoveGain.Text = "Remove";
            this.btnRemoveGain.UseVisualStyleBackColor = true;
            this.btnRemoveGain.Click += new System.EventHandler(this.btnRemoveGain_Click);
            //
            // lblGainType
            //
            this.lblGainType.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.lblGainType.Location = new System.Drawing.Point(6, 333);
            this.lblGainType.Name = "lblGainType";
            this.lblGainType.Size = new System.Drawing.Size(60, 13);
            this.lblGainType.TabIndex = 11;
            this.lblGainType.AutoSize = true;
            this.lblGainType.Text = "Gain:";
            //
            // cbGainType
            //
            this.cbGainType.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.cbGainType.Location = new System.Drawing.Point(72, 330);
            this.cbGainType.Name = "cbGainType";
            this.cbGainType.Size = new System.Drawing.Size(336, 21);
            this.cbGainType.TabIndex = 12;
            this.cbGainType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbGainType.FormattingEnabled = true;
            this.cbGainType.SelectedIndexChanged += new System.EventHandler(this.cbGainType_SelectedIndexChanged);
            //
            // pgGain
            //
            this.pgGain.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.pgGain.Location = new System.Drawing.Point(6, 357);
            this.pgGain.Name = "pgGain";
            this.pgGain.PropertySort = System.Windows.Forms.PropertySort.Categorized;
            this.pgGain.Size = new System.Drawing.Size(562, 158);
            this.pgGain.TabIndex = 13;
            this.pgGain.ToolbarVisible = false;
            this.pgGain.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgGain_PropertyValueChanged);
            //
            // colLevel
            //
            this.colLevel.HeaderText = "Level";
            this.colLevel.Name = "colLevel";
            this.colLevel.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colLevel.Width = 60;
            //
            // colGain
            //
            this.colGain.HeaderText = "Gain";
            this.colGain.Name = "colGain";
            this.colGain.ReadOnly = true;
            this.colGain.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colGain.Width = 150;
            //
            // colDetails
            //
            this.colDetails.HeaderText = "Details";
            this.colDetails.Name = "colDetails";
            this.colDetails.ReadOnly = true;
            this.colDetails.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colDetails.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colDetails.Width = 320;
            //
            // WorldRulesEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(984, 560);
            this.Controls.Add(this.gbLevelGains);
            this.Controls.Add(this.gbIgnoredTraits);
            this.Controls.Add(this.pgRules);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.MinimumSize = new System.Drawing.Size(850, 500);
            this.Name = "WorldRulesEditor";
            this.Text = "World Rules Editor";
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbIgnoredTraits.ResumeLayout(false);
            this.gbLevelGains.ResumeLayout(false);
            this.gbLevelGains.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvLevelGains)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.PropertyGrid pgRules;
        private System.Windows.Forms.GroupBox gbIgnoredTraits;
        private System.Windows.Forms.ListBox lsIgnoredTraits;
        private System.Windows.Forms.Button btnAddIgnoredTrait;
        private System.Windows.Forms.Button btnRemoveIgnoredTrait;
        private System.Windows.Forms.GroupBox gbLevelGains;
        private System.Windows.Forms.DataGridView dgvLevelGains;
        private System.Windows.Forms.Button btnAddGain;
        private System.Windows.Forms.Button btnCopyGain;
        private System.Windows.Forms.Button btnRemoveGain;
        private System.Windows.Forms.Label lblGainType;
        private System.Windows.Forms.ComboBox cbGainType;
        private System.Windows.Forms.PropertyGrid pgGain;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLevel;
        private System.Windows.Forms.DataGridViewTextBoxColumn colGain;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDetails;
    }
}
