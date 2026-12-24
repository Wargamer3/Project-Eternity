namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    partial class ProjectEternitySorcererStreetTerrainsEditor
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
            this.gbMoveTypes = new System.Windows.Forms.GroupBox();
            this.txtMoveTypeName = new System.Windows.Forms.TextBox();
            this.lblMoveTypeName = new System.Windows.Forms.Label();
            this.lsMoveTypes = new System.Windows.Forms.ListBox();
            this.btnDeleteMoveType = new System.Windows.Forms.Button();
            this.btnAddNewMoveType = new System.Windows.Forms.Button();
            this.mnuToolBar = new System.Windows.Forms.MenuStrip();
            this.tsmSave = new System.Windows.Forms.ToolStripMenuItem();
            this.gbTerrainChange = new System.Windows.Forms.GroupBox();
            this.lblChangeAnimation = new System.Windows.Forms.Label();
            this.txtChangeAnimation = new System.Windows.Forms.TextBox();
            this.btnBrowseChangeAnimation = new System.Windows.Forms.Button();
            this.btnClearChangeAnimation = new System.Windows.Forms.Button();
            this.lblChangeSound = new System.Windows.Forms.Label();
            this.txtChangeSound = new System.Windows.Forms.TextBox();
            this.btnBrowseChangeSound = new System.Windows.Forms.Button();
            this.btnClearChangeSound = new System.Windows.Forms.Button();
            this.gbTileModels = new System.Windows.Forms.GroupBox();
            this.lblTileset = new System.Windows.Forms.Label();
            this.cbTileset = new System.Windows.Forms.ComboBox();
            this.lsTileModels = new System.Windows.Forms.ListBox();
            this.btnAddTileModel = new System.Windows.Forms.Button();
            this.btnRemoveTileModel = new System.Windows.Forms.Button();
            this.gbTerrainChange.SuspendLayout();
            this.gbTileModels.SuspendLayout();
            this.gbMoveTypes.SuspendLayout();
            this.mnuToolBar.SuspendLayout();
            this.SuspendLayout();
            // 
            // gbMoveTypes
            // 
            this.gbMoveTypes.Controls.Add(this.txtMoveTypeName);
            this.gbMoveTypes.Controls.Add(this.lblMoveTypeName);
            this.gbMoveTypes.Controls.Add(this.lsMoveTypes);
            this.gbMoveTypes.Controls.Add(this.btnDeleteMoveType);
            this.gbMoveTypes.Controls.Add(this.btnAddNewMoveType);
            this.gbMoveTypes.Location = new System.Drawing.Point(12, 27);
            this.gbMoveTypes.Name = "gbMoveTypes";
            this.gbMoveTypes.Size = new System.Drawing.Size(154, 398);
            this.gbMoveTypes.TabIndex = 11;
            this.gbMoveTypes.TabStop = false;
            this.gbMoveTypes.Text = "Terrain Types";
            // 
            // txtMoveTypeName
            // 
            this.txtMoveTypeName.Location = new System.Drawing.Point(14, 314);
            this.txtMoveTypeName.Name = "txtMoveTypeName";
            this.txtMoveTypeName.Size = new System.Drawing.Size(100, 20);
            this.txtMoveTypeName.TabIndex = 13;
            this.txtMoveTypeName.Validated += new System.EventHandler(this.txtMoveTypeName_Validated);
            // 
            // lblMoveTypeName
            // 
            this.lblMoveTypeName.AutoSize = true;
            this.lblMoveTypeName.Location = new System.Drawing.Point(11, 298);
            this.lblMoveTypeName.Name = "lblMoveTypeName";
            this.lblMoveTypeName.Size = new System.Drawing.Size(35, 13);
            this.lblMoveTypeName.TabIndex = 12;
            this.lblMoveTypeName.Text = "Name";
            // 
            // lsMoveTypes
            // 
            this.lsMoveTypes.FormattingEnabled = true;
            this.lsMoveTypes.Location = new System.Drawing.Point(6, 19);
            this.lsMoveTypes.Name = "lsMoveTypes";
            this.lsMoveTypes.Size = new System.Drawing.Size(142, 264);
            this.lsMoveTypes.TabIndex = 11;
            this.lsMoveTypes.SelectedIndexChanged += new System.EventHandler(this.lsMoveTypes_SelectedIndexChanged);
            // 
            // btnDeleteMoveType
            // 
            this.btnDeleteMoveType.Location = new System.Drawing.Point(14, 369);
            this.btnDeleteMoveType.Name = "btnDeleteMoveType";
            this.btnDeleteMoveType.Size = new System.Drawing.Size(126, 23);
            this.btnDeleteMoveType.TabIndex = 9;
            this.btnDeleteMoveType.Text = "Delete Terrain Type";
            this.btnDeleteMoveType.UseVisualStyleBackColor = true;
            this.btnDeleteMoveType.Click += new System.EventHandler(this.btnDeleteMoveType_Click);
            // 
            // btnAddNewMoveType
            // 
            this.btnAddNewMoveType.Location = new System.Drawing.Point(14, 340);
            this.btnAddNewMoveType.Name = "btnAddNewMoveType";
            this.btnAddNewMoveType.Size = new System.Drawing.Size(126, 23);
            this.btnAddNewMoveType.TabIndex = 8;
            this.btnAddNewMoveType.Text = "Add Terrain Type";
            this.btnAddNewMoveType.UseVisualStyleBackColor = true;
            this.btnAddNewMoveType.Click += new System.EventHandler(this.btnAddNewMoveType_Click);
            this.gbTerrainChange.Enabled = false;
            this.gbTerrainChange.Location = new System.Drawing.Point(176, 27);
            this.gbTerrainChange.Name = "gbTerrainChange";
            this.gbTerrainChange.Size = new System.Drawing.Size(450, 164);
            this.gbTerrainChange.TabIndex = 12;
            this.gbTerrainChange.TabStop = false;
            this.gbTerrainChange.Text = "Terrain Transformation";
            this.gbTerrainChange.Controls.Add(this.lblChangeAnimation);
            this.gbTerrainChange.Controls.Add(this.txtChangeAnimation);
            this.gbTerrainChange.Controls.Add(this.btnBrowseChangeAnimation);
            this.gbTerrainChange.Controls.Add(this.btnClearChangeAnimation);
            this.gbTerrainChange.Controls.Add(this.lblChangeSound);
            this.gbTerrainChange.Controls.Add(this.txtChangeSound);
            this.gbTerrainChange.Controls.Add(this.btnBrowseChangeSound);
            this.gbTerrainChange.Controls.Add(this.btnClearChangeSound);
            this.lblChangeAnimation.AutoSize = true;
            this.lblChangeAnimation.Location = new System.Drawing.Point(12, 24);
            this.lblChangeAnimation.Text = "Animation";
            this.txtChangeAnimation.Location = new System.Drawing.Point(12, 42);
            this.txtChangeAnimation.Name = "txtChangeAnimation";
            this.txtChangeAnimation.ReadOnly = true;
            this.txtChangeAnimation.Size = new System.Drawing.Size(300, 20);
            this.txtChangeAnimation.TabIndex = 0;
            this.btnBrowseChangeAnimation.Location = new System.Drawing.Point(318, 40);
            this.btnBrowseChangeAnimation.Name = "btnBrowseChangeAnimation";
            this.btnBrowseChangeAnimation.Size = new System.Drawing.Size(68, 23);
            this.btnBrowseChangeAnimation.TabIndex = 1;
            this.btnBrowseChangeAnimation.Text = "Browse…";
            this.btnBrowseChangeAnimation.Click += new System.EventHandler(this.btnBrowseChangeAnimation_Click);
            this.btnClearChangeAnimation.Location = new System.Drawing.Point(392, 40);
            this.btnClearChangeAnimation.Name = "btnClearChangeAnimation";
            this.btnClearChangeAnimation.Size = new System.Drawing.Size(48, 23);
            this.btnClearChangeAnimation.TabIndex = 2;
            this.btnClearChangeAnimation.Text = "Clear";
            this.btnClearChangeAnimation.Click += new System.EventHandler(this.btnClearChangeAnimation_Click);
            this.lblChangeSound.AutoSize = true;
            this.lblChangeSound.Location = new System.Drawing.Point(12, 90);
            this.lblChangeSound.Text = "Sound";
            this.txtChangeSound.Location = new System.Drawing.Point(12, 108);
            this.txtChangeSound.Name = "txtChangeSound";
            this.txtChangeSound.ReadOnly = true;
            this.txtChangeSound.Size = new System.Drawing.Size(300, 20);
            this.txtChangeSound.TabIndex = 3;
            this.btnBrowseChangeSound.Location = new System.Drawing.Point(318, 106);
            this.btnBrowseChangeSound.Name = "btnBrowseChangeSound";
            this.btnBrowseChangeSound.Size = new System.Drawing.Size(68, 23);
            this.btnBrowseChangeSound.TabIndex = 4;
            this.btnBrowseChangeSound.Text = "Browse…";
            this.btnBrowseChangeSound.Click += new System.EventHandler(this.btnBrowseChangeSound_Click);
            this.btnClearChangeSound.Location = new System.Drawing.Point(392, 106);
            this.btnClearChangeSound.Name = "btnClearChangeSound";
            this.btnClearChangeSound.Size = new System.Drawing.Size(48, 23);
            this.btnClearChangeSound.TabIndex = 5;
            this.btnClearChangeSound.Text = "Clear";
            this.btnClearChangeSound.Click += new System.EventHandler(this.btnClearChangeSound_Click);
            // 
            // gbTileModels
            // 
            this.gbTileModels.Controls.Add(this.lblTileset);
            this.gbTileModels.Controls.Add(this.cbTileset);
            this.gbTileModels.Controls.Add(this.lsTileModels);
            this.gbTileModels.Controls.Add(this.btnAddTileModel);
            this.gbTileModels.Controls.Add(this.btnRemoveTileModel);
            this.gbTileModels.Enabled = false;
            this.gbTileModels.Location = new System.Drawing.Point(176, 197);
            this.gbTileModels.Name = "gbTileModels";
            this.gbTileModels.Size = new System.Drawing.Size(450, 164);
            this.gbTileModels.TabIndex = 13;
            this.gbTileModels.TabStop = false;
            this.gbTileModels.Text = "Tile Models";
            // 
            // lblTileset
            // 
            this.lblTileset.AutoSize = true;
            this.lblTileset.Location = new System.Drawing.Point(12, 22);
            this.lblTileset.Name = "lblTileset";
            this.lblTileset.Size = new System.Drawing.Size(38, 13);
            this.lblTileset.TabIndex = 3;
            this.lblTileset.Text = "Tileset";
            // 
            // cbTileset
            // 
            this.cbTileset.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbTileset.FormattingEnabled = true;
            this.cbTileset.Location = new System.Drawing.Point(56, 19);
            this.cbTileset.Name = "cbTileset";
            this.cbTileset.Size = new System.Drawing.Size(330, 21);
            this.cbTileset.TabIndex = 0;
            this.cbTileset.SelectedIndexChanged += new System.EventHandler(this.cbTileset_SelectedIndexChanged);
            // 
            // lsTileModels
            // 
            this.lsTileModels.FormattingEnabled = true;
            this.lsTileModels.Location = new System.Drawing.Point(12, 48);
            this.lsTileModels.Name = "lsTileModels";
            this.lsTileModels.Size = new System.Drawing.Size(374, 108);
            this.lsTileModels.TabIndex = 4;
            // 
            // btnAddTileModel
            // 
            this.btnAddTileModel.Location = new System.Drawing.Point(392, 48);
            this.btnAddTileModel.Name = "btnAddTileModel";
            this.btnAddTileModel.Size = new System.Drawing.Size(48, 23);
            this.btnAddTileModel.TabIndex = 1;
            this.btnAddTileModel.Text = "Add";
            this.btnAddTileModel.UseVisualStyleBackColor = true;
            this.btnAddTileModel.Click += new System.EventHandler(this.btnAddTileModel_Click);
            // 
            // btnRemoveTileModel
            // 
            this.btnRemoveTileModel.Location = new System.Drawing.Point(392, 77);
            this.btnRemoveTileModel.Name = "btnRemoveTileModel";
            this.btnRemoveTileModel.Size = new System.Drawing.Size(48, 23);
            this.btnRemoveTileModel.TabIndex = 2;
            this.btnRemoveTileModel.Text = "Remove";
            this.btnRemoveTileModel.UseVisualStyleBackColor = true;
            this.btnRemoveTileModel.Click += new System.EventHandler(this.btnRemoveTileModel_Click);
            // 
            // mnuToolBar
            // 
            this.mnuToolBar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.mnuToolBar.Location = new System.Drawing.Point(0, 0);
            this.mnuToolBar.Name = "mnuToolBar";
            this.mnuToolBar.Size = new System.Drawing.Size(638, 24);
            this.mnuToolBar.TabIndex = 18;
            this.mnuToolBar.Text = "menuStrip1";
            // 
            // tsmSave
            // 
            this.tsmSave.Name = "tsmSave";
            this.tsmSave.Size = new System.Drawing.Size(43, 20);
            this.tsmSave.Text = "Save";
            this.tsmSave.Click += new System.EventHandler(this.tsmSave_Click);
            // 
            // ProjectEternitySorcererStreetTerrainsEditor
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(638, 429);
            this.Controls.Add(this.gbTileModels);
            this.Controls.Add(this.gbTerrainChange);
            this.Controls.Add(this.mnuToolBar);
            this.Controls.Add(this.gbMoveTypes);
            this.Name = "ProjectEternitySorcererStreetTerrainsEditor";
            this.Text = "Sorcerer Street Terrain Editor";
            this.Load += new System.EventHandler(this.ProjectEternitySorcererStreetTerrainsEditor_Load);
            this.gbTerrainChange.ResumeLayout(false);
            this.gbTerrainChange.PerformLayout();
            this.gbTileModels.ResumeLayout(false);
            this.gbTileModels.PerformLayout();
            this.gbMoveTypes.ResumeLayout(false);
            this.gbMoveTypes.PerformLayout();
            this.mnuToolBar.ResumeLayout(false);
            this.mnuToolBar.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.GroupBox gbTerrainChange;
        private System.Windows.Forms.Label lblChangeAnimation;
        private System.Windows.Forms.TextBox txtChangeAnimation;
        private System.Windows.Forms.Button btnBrowseChangeAnimation;
        private System.Windows.Forms.Button btnClearChangeAnimation;
        private System.Windows.Forms.Label lblChangeSound;
        private System.Windows.Forms.TextBox txtChangeSound;
        private System.Windows.Forms.Button btnBrowseChangeSound;
        private System.Windows.Forms.Button btnClearChangeSound;
        private System.Windows.Forms.GroupBox gbTileModels;
        private System.Windows.Forms.Label lblTileset;
        private System.Windows.Forms.ComboBox cbTileset;
        private System.Windows.Forms.ListBox lsTileModels;
        private System.Windows.Forms.Button btnAddTileModel;
        private System.Windows.Forms.Button btnRemoveTileModel;
        private System.Windows.Forms.GroupBox gbMoveTypes;
        private System.Windows.Forms.TextBox txtMoveTypeName;
        private System.Windows.Forms.Label lblMoveTypeName;
        private System.Windows.Forms.ListBox lsMoveTypes;
        private System.Windows.Forms.Button btnDeleteMoveType;
        private System.Windows.Forms.Button btnAddNewMoveType;
        private System.Windows.Forms.MenuStrip mnuToolBar;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
    }
}