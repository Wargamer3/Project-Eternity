namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class LevelGainTable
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
            ((System.ComponentModel.ISupportInitialize)(this.dgvLevelGains)).BeginInit();
            this.SuspendLayout();
            //
            // dgvLevelGains
            //
            this.dgvLevelGains.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.dgvLevelGains.Location = new System.Drawing.Point(0, 0);
            this.dgvLevelGains.Name = "dgvLevelGains";
            this.dgvLevelGains.Size = new System.Drawing.Size(562, 270);
            this.dgvLevelGains.TabIndex = 1;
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
            this.btnAddGain.Location = new System.Drawing.Point(0, 276);
            this.btnAddGain.Name = "btnAddGain";
            this.btnAddGain.Size = new System.Drawing.Size(120, 25);
            this.btnAddGain.TabIndex = 2;
            this.btnAddGain.Text = "Add";
            this.btnAddGain.UseVisualStyleBackColor = true;
            this.btnAddGain.Click += new System.EventHandler(this.btnAddGain_Click);
            //
            // btnCopyGain
            //
            this.btnCopyGain.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnCopyGain.Location = new System.Drawing.Point(126, 276);
            this.btnCopyGain.Name = "btnCopyGain";
            this.btnCopyGain.Size = new System.Drawing.Size(150, 25);
            this.btnCopyGain.TabIndex = 3;
            this.btnCopyGain.Text = "Copy to next level";
            this.btnCopyGain.UseVisualStyleBackColor = true;
            this.btnCopyGain.Click += new System.EventHandler(this.btnCopyGain_Click);
            //
            // btnRemoveGain
            //
            this.btnRemoveGain.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnRemoveGain.Location = new System.Drawing.Point(282, 276);
            this.btnRemoveGain.Name = "btnRemoveGain";
            this.btnRemoveGain.Size = new System.Drawing.Size(120, 25);
            this.btnRemoveGain.TabIndex = 4;
            this.btnRemoveGain.Text = "Remove";
            this.btnRemoveGain.UseVisualStyleBackColor = true;
            this.btnRemoveGain.Click += new System.EventHandler(this.btnRemoveGain_Click);
            //
            // lblGainType
            //
            this.lblGainType.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.lblGainType.Location = new System.Drawing.Point(0, 314);
            this.lblGainType.Name = "lblGainType";
            this.lblGainType.Size = new System.Drawing.Size(60, 13);
            this.lblGainType.TabIndex = 5;
            this.lblGainType.AutoSize = true;
            this.lblGainType.Text = "Gain:";
            //
            // cbGainType
            //
            this.cbGainType.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.cbGainType.Location = new System.Drawing.Point(66, 311);
            this.cbGainType.Name = "cbGainType";
            this.cbGainType.Size = new System.Drawing.Size(336, 21);
            this.cbGainType.TabIndex = 6;
            this.cbGainType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbGainType.FormattingEnabled = true;
            this.cbGainType.SelectedIndexChanged += new System.EventHandler(this.cbGainType_SelectedIndexChanged);
            //
            // pgGain
            //
            this.pgGain.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.pgGain.Location = new System.Drawing.Point(0, 338);
            this.pgGain.Name = "pgGain";
            this.pgGain.Size = new System.Drawing.Size(562, 158);
            this.pgGain.TabIndex = 7;
            this.pgGain.PropertySort = System.Windows.Forms.PropertySort.Categorized;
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
            this.colDetails.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colDetails.HeaderText = "Details";
            this.colDetails.Name = "colDetails";
            this.colDetails.ReadOnly = true;
            this.colDetails.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colDetails.Width = 320;
            //
            // LevelGainTable
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Inherit;
            this.Controls.Add(this.pgGain);
            this.Controls.Add(this.cbGainType);
            this.Controls.Add(this.lblGainType);
            this.Controls.Add(this.btnRemoveGain);
            this.Controls.Add(this.btnCopyGain);
            this.Controls.Add(this.btnAddGain);
            this.Controls.Add(this.dgvLevelGains);
            this.Name = "LevelGainTable";
            this.Size = new System.Drawing.Size(562, 496);
            ((System.ComponentModel.ISupportInitialize)(this.dgvLevelGains)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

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
