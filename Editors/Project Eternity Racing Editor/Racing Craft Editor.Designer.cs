namespace ProjectEternity.Editors.RacingMapEditor
{
    partial class RacingCraftEditor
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
            this.pgCraft = new System.Windows.Forms.PropertyGrid();
            this.mnuToolBar = new System.Windows.Forms.MenuStrip();
            this.tsmSave = new System.Windows.Forms.ToolStripMenuItem();
            this.scCraft = new System.Windows.Forms.SplitContainer();
            this.CraftViewer = new ProjectEternity.Editors.RacingMapEditor.RacingVehicleViewerControl();
            this.scCraftSettings = new System.Windows.Forms.SplitContainer();
            this.lvCraftParts = new System.Windows.Forms.ListView();
            this.colCraftPart = new System.Windows.Forms.ColumnHeader();
            this.cboVehicle = new System.Windows.Forms.ComboBox();
            this.lblVehicle = new System.Windows.Forms.Label();
            this.mnuToolBar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scCraftSettings)).BeginInit();
            this.scCraftSettings.Panel1.SuspendLayout();
            this.scCraftSettings.Panel2.SuspendLayout();
            this.scCraftSettings.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scCraft)).BeginInit();
            this.scCraft.Panel1.SuspendLayout();
            this.scCraft.Panel2.SuspendLayout();
            this.scCraft.SuspendLayout();
            this.SuspendLayout();
            //
            // pgCraft
            //
            this.pgCraft.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pgCraft.LineColor = System.Drawing.SystemColors.ControlDark;
            this.pgCraft.Location = new System.Drawing.Point(0, 0);
            this.pgCraft.Name = "pgCraft";
            this.pgCraft.Size = new System.Drawing.Size(400, 293);
            this.pgCraft.TabIndex = 1;
            this.pgCraft.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgCraft_PropertyValueChanged);
            //
            // lblVehicle
            //
            this.lblVehicle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblVehicle.Location = new System.Drawing.Point(0, 0);
            this.lblVehicle.Name = "lblVehicle";
            this.lblVehicle.Size = new System.Drawing.Size(400, 18);
            this.lblVehicle.TabIndex = 0;
            this.lblVehicle.Text = "Vehicle";
            //
            // cboVehicle
            //
            this.cboVehicle.Dock = System.Windows.Forms.DockStyle.Top;
            this.cboVehicle.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboVehicle.Location = new System.Drawing.Point(0, 18);
            this.cboVehicle.Name = "cboVehicle";
            this.cboVehicle.Size = new System.Drawing.Size(400, 21);
            this.cboVehicle.TabIndex = 1;
            this.cboVehicle.SelectedIndexChanged += new System.EventHandler(this.cboVehicle_SelectedIndexChanged);
            //
            // colCraftPart
            //
            this.colCraftPart.Text = "Part";
            this.colCraftPart.Width = 370;
            //
            // lvCraftParts
            //
            this.lvCraftParts.CheckBoxes = true;
            this.lvCraftParts.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.colCraftPart});
            this.lvCraftParts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lvCraftParts.FullRowSelect = true;
            this.lvCraftParts.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.None;
            this.lvCraftParts.HideSelection = false;
            this.lvCraftParts.Location = new System.Drawing.Point(0, 39);
            this.lvCraftParts.MultiSelect = false;
            this.lvCraftParts.Name = "lvCraftParts";
            this.lvCraftParts.Size = new System.Drawing.Size(400, 201);
            this.lvCraftParts.TabIndex = 2;
            this.lvCraftParts.UseCompatibleStateImageBehavior = false;
            this.lvCraftParts.View = System.Windows.Forms.View.Details;
            this.lvCraftParts.ItemCheck += new System.Windows.Forms.ItemCheckEventHandler(this.lvCraftParts_ItemCheck);
            //
            // scCraftSettings
            //
            this.scCraftSettings.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scCraftSettings.Location = new System.Drawing.Point(0, 0);
            this.scCraftSettings.Name = "scCraftSettings";
            this.scCraftSettings.Orientation = System.Windows.Forms.Orientation.Horizontal;
            //
            // scCraftSettings.Panel1
            //
            this.scCraftSettings.Panel1.Controls.Add(this.lvCraftParts);
            this.scCraftSettings.Panel1.Controls.Add(this.cboVehicle);
            this.scCraftSettings.Panel1.Controls.Add(this.lblVehicle);
            //
            // scCraftSettings.Panel2
            //
            this.scCraftSettings.Panel2.Controls.Add(this.pgCraft);
            this.scCraftSettings.Size = new System.Drawing.Size(400, 537);
            this.scCraftSettings.SplitterDistance = 240;
            this.scCraftSettings.TabIndex = 2;
            //
            // CraftViewer
            //
            this.CraftViewer.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(64)))), ((int)(((byte)(72)))));
            this.CraftViewer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.CraftViewer.Location = new System.Drawing.Point(0, 0);
            this.CraftViewer.Name = "CraftViewer";
            this.CraftViewer.Size = new System.Drawing.Size(500, 537);
            this.CraftViewer.TabIndex = 0;
            //
            // scCraft
            //
            this.scCraft.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scCraft.Location = new System.Drawing.Point(0, 24);
            this.scCraft.Name = "scCraft";
            //
            // scCraft.Panel1
            //
            this.scCraft.Panel1.Controls.Add(this.scCraftSettings);
            //
            // scCraft.Panel2
            //
            this.scCraft.Panel2.Controls.Add(this.CraftViewer);
            this.scCraft.Size = new System.Drawing.Size(904, 537);
            this.scCraft.SplitterDistance = 400;
            this.scCraft.TabIndex = 2;
            //
            // mnuToolBar
            //
            this.mnuToolBar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.mnuToolBar.Location = new System.Drawing.Point(0, 0);
            this.mnuToolBar.Name = "mnuToolBar";
            this.mnuToolBar.Size = new System.Drawing.Size(904, 24);
            this.mnuToolBar.TabIndex = 0;
            this.mnuToolBar.Text = "menuStrip1";
            //
            // tsmSave
            //
            this.tsmSave.Name = "tsmSave";
            this.tsmSave.Size = new System.Drawing.Size(43, 20);
            this.tsmSave.Text = "Save";
            this.tsmSave.Click += new System.EventHandler(this.tsmSave_Click);
            //
            // RacingCraftEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(904, 561);
            this.Controls.Add(this.scCraft);
            this.Controls.Add(this.mnuToolBar);
            this.MainMenuStrip = this.mnuToolBar;
            this.Name = "RacingCraftEditor";
            this.Text = "Racing Craft Editor";
            this.scCraftSettings.Panel1.ResumeLayout(false);
            this.scCraftSettings.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.scCraftSettings)).EndInit();
            this.scCraftSettings.ResumeLayout(false);
            this.mnuToolBar.ResumeLayout(false);
            this.mnuToolBar.PerformLayout();
            this.scCraft.Panel1.ResumeLayout(false);
            this.scCraft.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.scCraft)).EndInit();
            this.scCraft.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.PropertyGrid pgCraft;
        private System.Windows.Forms.MenuStrip mnuToolBar;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.SplitContainer scCraft;
        private RacingVehicleViewerControl CraftViewer;
        private System.Windows.Forms.SplitContainer scCraftSettings;
        private System.Windows.Forms.ListView lvCraftParts;
        private System.Windows.Forms.ColumnHeader colCraftPart;
        private System.Windows.Forms.ComboBox cboVehicle;
        private System.Windows.Forms.Label lblVehicle;
    }
}
