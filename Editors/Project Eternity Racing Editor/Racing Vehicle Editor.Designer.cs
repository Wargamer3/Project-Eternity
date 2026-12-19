namespace ProjectEternity.Editors.RacingMapEditor
{
    partial class RacingVehicleEditor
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
            this.pgVehicle = new System.Windows.Forms.PropertyGrid();
            this.mnuToolBar = new System.Windows.Forms.MenuStrip();
            this.tsmSave = new System.Windows.Forms.ToolStripMenuItem();
            this.scVehicle = new System.Windows.Forms.SplitContainer();
            this.VehicleViewer = new ProjectEternity.Editors.RacingMapEditor.RacingVehicleViewerControl();
            this.scVehicleSettings = new System.Windows.Forms.SplitContainer();
            this.lvShipParts = new System.Windows.Forms.ListView();
            this.colShipPart = new System.Windows.Forms.ColumnHeader();
            this.cboShipType = new System.Windows.Forms.ComboBox();
            this.lblShipType = new System.Windows.Forms.Label();
            this.mnuToolBar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scVehicleSettings)).BeginInit();
            this.scVehicleSettings.Panel1.SuspendLayout();
            this.scVehicleSettings.Panel2.SuspendLayout();
            this.scVehicleSettings.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scVehicle)).BeginInit();
            this.scVehicle.Panel1.SuspendLayout();
            this.scVehicle.Panel2.SuspendLayout();
            this.scVehicle.SuspendLayout();
            this.SuspendLayout();
            //
            // pgVehicle
            //
            this.pgVehicle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pgVehicle.LineColor = System.Drawing.SystemColors.ControlDark;
            this.pgVehicle.Location = new System.Drawing.Point(0, 0);
            this.pgVehicle.Name = "pgVehicle";
            this.pgVehicle.Size = new System.Drawing.Size(400, 293);
            this.pgVehicle.TabIndex = 1;
            this.pgVehicle.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgVehicle_PropertyValueChanged);
            //
            // lblShipType
            //
            this.lblShipType.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblShipType.Location = new System.Drawing.Point(0, 0);
            this.lblShipType.Name = "lblShipType";
            this.lblShipType.Size = new System.Drawing.Size(400, 18);
            this.lblShipType.TabIndex = 0;
            this.lblShipType.Text = "Ship model";
            //
            // cboShipType
            //
            this.cboShipType.Dock = System.Windows.Forms.DockStyle.Top;
            this.cboShipType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboShipType.Location = new System.Drawing.Point(0, 18);
            this.cboShipType.Name = "cboShipType";
            this.cboShipType.Size = new System.Drawing.Size(400, 21);
            this.cboShipType.TabIndex = 1;
            this.cboShipType.SelectedIndexChanged += new System.EventHandler(this.cboShipType_SelectedIndexChanged);
            //
            // colShipPart
            //
            this.colShipPart.Text = "Part";
            this.colShipPart.Width = 370;
            //
            // lvShipParts
            //
            this.lvShipParts.CheckBoxes = true;
            this.lvShipParts.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.colShipPart});
            this.lvShipParts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lvShipParts.FullRowSelect = true;
            this.lvShipParts.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.None;
            this.lvShipParts.HideSelection = false;
            this.lvShipParts.Location = new System.Drawing.Point(0, 39);
            this.lvShipParts.MultiSelect = false;
            this.lvShipParts.Name = "lvShipParts";
            this.lvShipParts.Size = new System.Drawing.Size(400, 201);
            this.lvShipParts.TabIndex = 2;
            this.lvShipParts.UseCompatibleStateImageBehavior = false;
            this.lvShipParts.View = System.Windows.Forms.View.Details;
            this.lvShipParts.ItemCheck += new System.Windows.Forms.ItemCheckEventHandler(this.lvShipParts_ItemCheck);
            this.lvShipParts.ItemSelectionChanged += new System.Windows.Forms.ListViewItemSelectionChangedEventHandler(this.lvShipParts_ItemSelectionChanged);
            //
            // scVehicleSettings
            //
            this.scVehicleSettings.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scVehicleSettings.Location = new System.Drawing.Point(0, 0);
            this.scVehicleSettings.Name = "scVehicleSettings";
            this.scVehicleSettings.Orientation = System.Windows.Forms.Orientation.Horizontal;
            //
            // scVehicleSettings.Panel1
            //
            this.scVehicleSettings.Panel1.Controls.Add(this.lvShipParts);
            this.scVehicleSettings.Panel1.Controls.Add(this.cboShipType);
            this.scVehicleSettings.Panel1.Controls.Add(this.lblShipType);
            //
            // scVehicleSettings.Panel2
            //
            this.scVehicleSettings.Panel2.Controls.Add(this.pgVehicle);
            this.scVehicleSettings.Size = new System.Drawing.Size(400, 537);
            this.scVehicleSettings.SplitterDistance = 240;
            this.scVehicleSettings.TabIndex = 2;
            //
            // VehicleViewer
            //
            this.VehicleViewer.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(64)))), ((int)(((byte)(72)))));
            this.VehicleViewer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.VehicleViewer.Location = new System.Drawing.Point(0, 0);
            this.VehicleViewer.Name = "VehicleViewer";
            this.VehicleViewer.Size = new System.Drawing.Size(500, 537);
            this.VehicleViewer.TabIndex = 0;
            //
            // scVehicle
            //
            this.scVehicle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scVehicle.Location = new System.Drawing.Point(0, 24);
            this.scVehicle.Name = "scVehicle";
            //
            // scVehicle.Panel1
            //
            this.scVehicle.Panel1.Controls.Add(this.scVehicleSettings);
            //
            // scVehicle.Panel2
            //
            this.scVehicle.Panel2.Controls.Add(this.VehicleViewer);
            this.scVehicle.Size = new System.Drawing.Size(904, 537);
            this.scVehicle.SplitterDistance = 400;
            this.scVehicle.TabIndex = 2;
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
            // RacingVehicleEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(904, 561);
            this.Controls.Add(this.scVehicle);
            this.Controls.Add(this.mnuToolBar);
            this.MainMenuStrip = this.mnuToolBar;
            this.Name = "RacingVehicleEditor";
            this.Text = "Racing Vehicle Editor";
            this.scVehicleSettings.Panel1.ResumeLayout(false);
            this.scVehicleSettings.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.scVehicleSettings)).EndInit();
            this.scVehicleSettings.ResumeLayout(false);
            this.mnuToolBar.ResumeLayout(false);
            this.mnuToolBar.PerformLayout();
            this.scVehicle.Panel1.ResumeLayout(false);
            this.scVehicle.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.scVehicle)).EndInit();
            this.scVehicle.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.PropertyGrid pgVehicle;
        private System.Windows.Forms.MenuStrip mnuToolBar;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.SplitContainer scVehicle;
        private RacingVehicleViewerControl VehicleViewer;
        private System.Windows.Forms.SplitContainer scVehicleSettings;
        private System.Windows.Forms.ListView lvShipParts;
        private System.Windows.Forms.ColumnHeader colShipPart;
        private System.Windows.Forms.ComboBox cboShipType;
        private System.Windows.Forms.Label lblShipType;
    }
}
