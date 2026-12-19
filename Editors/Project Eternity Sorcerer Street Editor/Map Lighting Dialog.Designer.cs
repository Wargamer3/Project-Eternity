namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    partial class MapLightingDialog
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
            this.gbAmbient = new System.Windows.Forms.GroupBox();
            this.gbDirectionalLights = new System.Windows.Forms.GroupBox();
            this.lblAmbientRed = new System.Windows.Forms.Label();
            this.txtAmbientRed = new System.Windows.Forms.NumericUpDown();
            this.lblAmbientGreen = new System.Windows.Forms.Label();
            this.txtAmbientGreen = new System.Windows.Forms.NumericUpDown();
            this.lblAmbientBlue = new System.Windows.Forms.Label();
            this.txtAmbientBlue = new System.Windows.Forms.NumericUpDown();
            this.pnlAmbientColor = new System.Windows.Forms.Panel();
            this.lsDirectionalLights = new System.Windows.Forms.ListBox();
            this.btnAddLight = new System.Windows.Forms.Button();
            this.btnRemoveLight = new System.Windows.Forms.Button();
            this.lblPitch = new System.Windows.Forms.Label();
            this.txtPitch = new System.Windows.Forms.NumericUpDown();
            this.lblYaw = new System.Windows.Forms.Label();
            this.txtYaw = new System.Windows.Forms.NumericUpDown();
            this.lblLightRed = new System.Windows.Forms.Label();
            this.txtLightRed = new System.Windows.Forms.NumericUpDown();
            this.lblLightGreen = new System.Windows.Forms.Label();
            this.txtLightGreen = new System.Windows.Forms.NumericUpDown();
            this.lblLightBlue = new System.Windows.Forms.Label();
            this.txtLightBlue = new System.Windows.Forms.NumericUpDown();
            this.pnlLightColor = new System.Windows.Forms.Panel();
            this.btnAccept = new System.Windows.Forms.Button();
            this.btnClose = new System.Windows.Forms.Button();
            this.gbAmbient.SuspendLayout();
            this.gbDirectionalLights.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtAmbientRed)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtAmbientGreen)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtAmbientBlue)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtPitch)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtYaw)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightRed)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightGreen)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightBlue)).BeginInit();
            this.SuspendLayout();
            //
            // gbAmbient
            //
            this.gbAmbient.Controls.Add(this.lblAmbientRed);
            this.gbAmbient.Controls.Add(this.txtAmbientRed);
            this.gbAmbient.Controls.Add(this.lblAmbientGreen);
            this.gbAmbient.Controls.Add(this.txtAmbientGreen);
            this.gbAmbient.Controls.Add(this.lblAmbientBlue);
            this.gbAmbient.Controls.Add(this.txtAmbientBlue);
            this.gbAmbient.Controls.Add(this.pnlAmbientColor);
            this.gbAmbient.Location = new System.Drawing.Point(12, 12);
            this.gbAmbient.Name = "gbAmbient";
            this.gbAmbient.Size = new System.Drawing.Size(390, 50);
            this.gbAmbient.TabStop = false;
            this.gbAmbient.Text = "Ambient";
            //
            // gbDirectionalLights
            //
            this.gbDirectionalLights.Controls.Add(this.lsDirectionalLights);
            this.gbDirectionalLights.Controls.Add(this.btnAddLight);
            this.gbDirectionalLights.Controls.Add(this.btnRemoveLight);
            this.gbDirectionalLights.Controls.Add(this.lblPitch);
            this.gbDirectionalLights.Controls.Add(this.txtPitch);
            this.gbDirectionalLights.Controls.Add(this.lblYaw);
            this.gbDirectionalLights.Controls.Add(this.txtYaw);
            this.gbDirectionalLights.Controls.Add(this.lblLightRed);
            this.gbDirectionalLights.Controls.Add(this.txtLightRed);
            this.gbDirectionalLights.Controls.Add(this.lblLightGreen);
            this.gbDirectionalLights.Controls.Add(this.txtLightGreen);
            this.gbDirectionalLights.Controls.Add(this.lblLightBlue);
            this.gbDirectionalLights.Controls.Add(this.txtLightBlue);
            this.gbDirectionalLights.Controls.Add(this.pnlLightColor);
            this.gbDirectionalLights.Location = new System.Drawing.Point(12, 68);
            this.gbDirectionalLights.Name = "gbDirectionalLights";
            this.gbDirectionalLights.Size = new System.Drawing.Size(390, 178);
            this.gbDirectionalLights.TabStop = false;
            this.gbDirectionalLights.Text = "Directional Lights";
            //
            // lblAmbientRed
            //
            this.lblAmbientRed.AutoSize = true;
            this.lblAmbientRed.Location = new System.Drawing.Point(6, 22);
            this.lblAmbientRed.Name = "lblAmbientRed";
            this.lblAmbientRed.Text = "Red";
            //
            // txtAmbientRed
            //
            this.txtAmbientRed.DecimalPlaces = 4;
            this.txtAmbientRed.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.txtAmbientRed.Location = new System.Drawing.Point(46, 20);
            this.txtAmbientRed.Maximum = new decimal(new int[] {
            4,
            0,
            0,
            0});
            this.txtAmbientRed.Minimum = new decimal(new int[] {
            0,
            0,
            0,
            0});
            this.txtAmbientRed.Name = "txtAmbientRed";
            this.txtAmbientRed.Size = new System.Drawing.Size(70, 20);
            this.txtAmbientRed.ValueChanged += new System.EventHandler(this.txtAmbient_ValueChanged);
            //
            // lblAmbientGreen
            //
            this.lblAmbientGreen.AutoSize = true;
            this.lblAmbientGreen.Location = new System.Drawing.Point(122, 22);
            this.lblAmbientGreen.Name = "lblAmbientGreen";
            this.lblAmbientGreen.Text = "Green";
            //
            // txtAmbientGreen
            //
            this.txtAmbientGreen.DecimalPlaces = 4;
            this.txtAmbientGreen.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.txtAmbientGreen.Location = new System.Drawing.Point(162, 20);
            this.txtAmbientGreen.Maximum = new decimal(new int[] {
            4,
            0,
            0,
            0});
            this.txtAmbientGreen.Minimum = new decimal(new int[] {
            0,
            0,
            0,
            0});
            this.txtAmbientGreen.Name = "txtAmbientGreen";
            this.txtAmbientGreen.Size = new System.Drawing.Size(70, 20);
            this.txtAmbientGreen.ValueChanged += new System.EventHandler(this.txtAmbient_ValueChanged);
            //
            // lblAmbientBlue
            //
            this.lblAmbientBlue.AutoSize = true;
            this.lblAmbientBlue.Location = new System.Drawing.Point(238, 22);
            this.lblAmbientBlue.Name = "lblAmbientBlue";
            this.lblAmbientBlue.Text = "Blue";
            //
            // txtAmbientBlue
            //
            this.txtAmbientBlue.DecimalPlaces = 4;
            this.txtAmbientBlue.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.txtAmbientBlue.Location = new System.Drawing.Point(278, 20);
            this.txtAmbientBlue.Maximum = new decimal(new int[] {
            4,
            0,
            0,
            0});
            this.txtAmbientBlue.Minimum = new decimal(new int[] {
            0,
            0,
            0,
            0});
            this.txtAmbientBlue.Name = "txtAmbientBlue";
            this.txtAmbientBlue.Size = new System.Drawing.Size(70, 20);
            this.txtAmbientBlue.ValueChanged += new System.EventHandler(this.txtAmbient_ValueChanged);
            //
            // pnlAmbientColor
            //
            this.pnlAmbientColor.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlAmbientColor.Location = new System.Drawing.Point(354, 20);
            this.pnlAmbientColor.Name = "pnlAmbientColor";
            this.pnlAmbientColor.Size = new System.Drawing.Size(30, 20);
            //
            // lsDirectionalLights
            //
            this.lsDirectionalLights.FormattingEnabled = true;
            this.lsDirectionalLights.Location = new System.Drawing.Point(6, 19);
            this.lsDirectionalLights.Name = "lsDirectionalLights";
            this.lsDirectionalLights.Size = new System.Drawing.Size(130, 121);
            this.lsDirectionalLights.SelectedIndexChanged += new System.EventHandler(this.lsDirectionalLights_SelectedIndexChanged);
            //
            // btnAddLight
            //
            this.btnAddLight.Location = new System.Drawing.Point(6, 146);
            this.btnAddLight.Name = "btnAddLight";
            this.btnAddLight.Size = new System.Drawing.Size(62, 23);
            this.btnAddLight.Text = "Add";
            this.btnAddLight.UseVisualStyleBackColor = true;
            this.btnAddLight.Click += new System.EventHandler(this.btnAddLight_Click);
            //
            // btnRemoveLight
            //
            this.btnRemoveLight.Location = new System.Drawing.Point(74, 146);
            this.btnRemoveLight.Name = "btnRemoveLight";
            this.btnRemoveLight.Size = new System.Drawing.Size(62, 23);
            this.btnRemoveLight.Text = "Remove";
            this.btnRemoveLight.UseVisualStyleBackColor = true;
            this.btnRemoveLight.Click += new System.EventHandler(this.btnRemoveLight_Click);
            //
            // lblPitch
            //
            this.lblPitch.AutoSize = true;
            this.lblPitch.Location = new System.Drawing.Point(150, 22);
            this.lblPitch.Name = "lblPitch";
            this.lblPitch.Text = "Pitch";
            //
            // txtPitch
            //
            this.txtPitch.DecimalPlaces = 4;
            this.txtPitch.Increment = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.txtPitch.Location = new System.Drawing.Point(194, 20);
            this.txtPitch.Maximum = new decimal(new int[] {
            360,
            0,
            0,
            0});
            this.txtPitch.Minimum = new decimal(new int[] {
            360,
            0,
            0,
            -2147483648});
            this.txtPitch.Name = "txtPitch";
            this.txtPitch.Size = new System.Drawing.Size(70, 20);
            this.txtPitch.ValueChanged += new System.EventHandler(this.txtLight_ValueChanged);
            //
            // lblYaw
            //
            this.lblYaw.AutoSize = true;
            this.lblYaw.Location = new System.Drawing.Point(150, 48);
            this.lblYaw.Name = "lblYaw";
            this.lblYaw.Text = "Yaw";
            //
            // txtYaw
            //
            this.txtYaw.DecimalPlaces = 4;
            this.txtYaw.Increment = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.txtYaw.Location = new System.Drawing.Point(194, 46);
            this.txtYaw.Maximum = new decimal(new int[] {
            360,
            0,
            0,
            0});
            this.txtYaw.Minimum = new decimal(new int[] {
            360,
            0,
            0,
            -2147483648});
            this.txtYaw.Name = "txtYaw";
            this.txtYaw.Size = new System.Drawing.Size(70, 20);
            this.txtYaw.ValueChanged += new System.EventHandler(this.txtLight_ValueChanged);
            //
            // lblLightRed
            //
            this.lblLightRed.AutoSize = true;
            this.lblLightRed.Location = new System.Drawing.Point(150, 74);
            this.lblLightRed.Name = "lblLightRed";
            this.lblLightRed.Text = "Red";
            //
            // txtLightRed
            //
            this.txtLightRed.DecimalPlaces = 4;
            this.txtLightRed.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.txtLightRed.Location = new System.Drawing.Point(194, 72);
            this.txtLightRed.Maximum = new decimal(new int[] {
            4,
            0,
            0,
            0});
            this.txtLightRed.Minimum = new decimal(new int[] {
            0,
            0,
            0,
            0});
            this.txtLightRed.Name = "txtLightRed";
            this.txtLightRed.Size = new System.Drawing.Size(70, 20);
            this.txtLightRed.ValueChanged += new System.EventHandler(this.txtLight_ValueChanged);
            //
            // lblLightGreen
            //
            this.lblLightGreen.AutoSize = true;
            this.lblLightGreen.Location = new System.Drawing.Point(150, 100);
            this.lblLightGreen.Name = "lblLightGreen";
            this.lblLightGreen.Text = "Green";
            //
            // txtLightGreen
            //
            this.txtLightGreen.DecimalPlaces = 4;
            this.txtLightGreen.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.txtLightGreen.Location = new System.Drawing.Point(194, 98);
            this.txtLightGreen.Maximum = new decimal(new int[] {
            4,
            0,
            0,
            0});
            this.txtLightGreen.Minimum = new decimal(new int[] {
            0,
            0,
            0,
            0});
            this.txtLightGreen.Name = "txtLightGreen";
            this.txtLightGreen.Size = new System.Drawing.Size(70, 20);
            this.txtLightGreen.ValueChanged += new System.EventHandler(this.txtLight_ValueChanged);
            //
            // lblLightBlue
            //
            this.lblLightBlue.AutoSize = true;
            this.lblLightBlue.Location = new System.Drawing.Point(150, 126);
            this.lblLightBlue.Name = "lblLightBlue";
            this.lblLightBlue.Text = "Blue";
            //
            // txtLightBlue
            //
            this.txtLightBlue.DecimalPlaces = 4;
            this.txtLightBlue.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.txtLightBlue.Location = new System.Drawing.Point(194, 124);
            this.txtLightBlue.Maximum = new decimal(new int[] {
            4,
            0,
            0,
            0});
            this.txtLightBlue.Minimum = new decimal(new int[] {
            0,
            0,
            0,
            0});
            this.txtLightBlue.Name = "txtLightBlue";
            this.txtLightBlue.Size = new System.Drawing.Size(70, 20);
            this.txtLightBlue.ValueChanged += new System.EventHandler(this.txtLight_ValueChanged);
            //
            // pnlLightColor
            //
            this.pnlLightColor.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlLightColor.Location = new System.Drawing.Point(274, 72);
            this.pnlLightColor.Name = "pnlLightColor";
            this.pnlLightColor.Size = new System.Drawing.Size(30, 72);
            //
            // btnAccept
            //
            this.btnAccept.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.btnAccept.Location = new System.Drawing.Point(246, 262);
            this.btnAccept.Name = "btnAccept";
            this.btnAccept.Size = new System.Drawing.Size(75, 23);
            this.btnAccept.Text = "Accept";
            this.btnAccept.UseVisualStyleBackColor = true;
            //
            // btnClose
            //
            this.btnClose.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnClose.Location = new System.Drawing.Point(327, 262);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(75, 23);
            this.btnClose.Text = "Close";
            this.btnClose.UseVisualStyleBackColor = true;
            //
            // MapLightingDialog
            //
            this.AcceptButton = this.btnAccept;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnClose;
            this.ClientSize = new System.Drawing.Size(414, 297);
            this.Controls.Add(this.btnClose);
            this.Controls.Add(this.btnAccept);
            this.Controls.Add(this.gbDirectionalLights);
            this.Controls.Add(this.gbAmbient);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "MapLightingDialog";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Map Lighting";
            this.gbAmbient.ResumeLayout(false);
            this.gbAmbient.PerformLayout();
            this.gbDirectionalLights.ResumeLayout(false);
            this.gbDirectionalLights.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtAmbientRed)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtAmbientGreen)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtAmbientBlue)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtPitch)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtYaw)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightRed)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightGreen)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightBlue)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.GroupBox gbAmbient;
        private System.Windows.Forms.GroupBox gbDirectionalLights;
        private System.Windows.Forms.Label lblAmbientRed;
        private System.Windows.Forms.NumericUpDown txtAmbientRed;
        private System.Windows.Forms.Label lblAmbientGreen;
        private System.Windows.Forms.NumericUpDown txtAmbientGreen;
        private System.Windows.Forms.Label lblAmbientBlue;
        private System.Windows.Forms.NumericUpDown txtAmbientBlue;
        private System.Windows.Forms.Panel pnlAmbientColor;
        private System.Windows.Forms.ListBox lsDirectionalLights;
        private System.Windows.Forms.Button btnAddLight;
        private System.Windows.Forms.Button btnRemoveLight;
        private System.Windows.Forms.Label lblPitch;
        private System.Windows.Forms.NumericUpDown txtPitch;
        private System.Windows.Forms.Label lblYaw;
        private System.Windows.Forms.NumericUpDown txtYaw;
        private System.Windows.Forms.Label lblLightRed;
        private System.Windows.Forms.NumericUpDown txtLightRed;
        private System.Windows.Forms.Label lblLightGreen;
        private System.Windows.Forms.NumericUpDown txtLightGreen;
        private System.Windows.Forms.Label lblLightBlue;
        private System.Windows.Forms.NumericUpDown txtLightBlue;
        private System.Windows.Forms.Panel pnlLightColor;
        private System.Windows.Forms.Button btnAccept;
        private System.Windows.Forms.Button btnClose;
    }
}
