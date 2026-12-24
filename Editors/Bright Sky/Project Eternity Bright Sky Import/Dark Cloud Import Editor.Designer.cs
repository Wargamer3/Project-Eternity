namespace ProjectEternity.Editors.BrightSkyImport
{
    partial class DarkCloudImportEditor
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
            this.lblExtractedFolder = new System.Windows.Forms.Label();
            this.txtExtractedFolder = new System.Windows.Forms.TextBox();
            this.btnExtractedFolder = new System.Windows.Forms.Button();
            this.lblUnpackedFolder = new System.Windows.Forms.Label();
            this.txtUnpackedFolder = new System.Windows.Forms.TextBox();
            this.btnUnpackedFolder = new System.Windows.Forms.Button();
            this.lblGltfFolder = new System.Windows.Forms.Label();
            this.txtGltfFolder = new System.Windows.Forms.TextBox();
            this.btnGltfFolder = new System.Windows.Forms.Button();
            this.lblLanguage = new System.Windows.Forms.Label();
            this.cboLanguage = new System.Windows.Forms.ComboBox();
            this.chkReplace = new System.Windows.Forms.CheckBox();
            this.btnImport = new System.Windows.Forms.Button();
            this.txtReport = new System.Windows.Forms.TextBox();
            this.SuspendLayout();
            //
            // lblExtractedFolder
            //
            this.lblExtractedFolder.AutoSize = true;
            this.lblExtractedFolder.Location = new System.Drawing.Point(12, 15);
            this.lblExtractedFolder.Name = "lblExtractedFolder";
            this.lblExtractedFolder.Size = new System.Drawing.Size(160, 13);
            this.lblExtractedFolder.TabIndex = 0;
            this.lblExtractedFolder.Text = "Extracted disc (SCUS_971.11)";
            //
            // txtExtractedFolder
            //
            this.txtExtractedFolder.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtExtractedFolder.Location = new System.Drawing.Point(180, 12);
            this.txtExtractedFolder.Name = "txtExtractedFolder";
            this.txtExtractedFolder.Size = new System.Drawing.Size(311, 20);
            this.txtExtractedFolder.TabIndex = 1;
            //
            // btnExtractedFolder
            //
            this.btnExtractedFolder.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnExtractedFolder.Location = new System.Drawing.Point(497, 10);
            this.btnExtractedFolder.Name = "btnExtractedFolder";
            this.btnExtractedFolder.Size = new System.Drawing.Size(75, 23);
            this.btnExtractedFolder.TabIndex = 2;
            this.btnExtractedFolder.Text = "Browse";
            this.btnExtractedFolder.UseVisualStyleBackColor = true;
            this.btnExtractedFolder.Click += new System.EventHandler(this.btnExtractedFolder_Click);
            //
            // lblUnpackedFolder
            //
            this.lblUnpackedFolder.AutoSize = true;
            this.lblUnpackedFolder.Location = new System.Drawing.Point(12, 44);
            this.lblUnpackedFolder.Name = "lblUnpackedFolder";
            this.lblUnpackedFolder.Size = new System.Drawing.Size(147, 13);
            this.lblUnpackedFolder.TabIndex = 3;
            this.lblUnpackedFolder.Text = "Unpacked data (DATA_unpacked)";
            //
            // txtUnpackedFolder
            //
            this.txtUnpackedFolder.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtUnpackedFolder.Location = new System.Drawing.Point(180, 41);
            this.txtUnpackedFolder.Name = "txtUnpackedFolder";
            this.txtUnpackedFolder.Size = new System.Drawing.Size(311, 20);
            this.txtUnpackedFolder.TabIndex = 4;
            //
            // btnUnpackedFolder
            //
            this.btnUnpackedFolder.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnUnpackedFolder.Location = new System.Drawing.Point(497, 39);
            this.btnUnpackedFolder.Name = "btnUnpackedFolder";
            this.btnUnpackedFolder.Size = new System.Drawing.Size(75, 23);
            this.btnUnpackedFolder.TabIndex = 5;
            this.btnUnpackedFolder.Text = "Browse";
            this.btnUnpackedFolder.UseVisualStyleBackColor = true;
            this.btnUnpackedFolder.Click += new System.EventHandler(this.btnUnpackedFolder_Click);
            //
            // lblGltfFolder
            //
            this.lblGltfFolder.AutoSize = true;
            this.lblGltfFolder.Location = new System.Drawing.Point(12, 73);
            this.lblGltfFolder.Name = "lblGltfFolder";
            this.lblGltfFolder.Size = new System.Drawing.Size(150, 13);
            this.lblGltfFolder.TabIndex = 6;
            this.lblGltfFolder.Text = "glTF export (Explorer)";
            //
            // txtGltfFolder
            //
            this.txtGltfFolder.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtGltfFolder.Location = new System.Drawing.Point(180, 70);
            this.txtGltfFolder.Name = "txtGltfFolder";
            this.txtGltfFolder.Size = new System.Drawing.Size(311, 20);
            this.txtGltfFolder.TabIndex = 7;
            //
            // btnGltfFolder
            //
            this.btnGltfFolder.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnGltfFolder.Location = new System.Drawing.Point(497, 68);
            this.btnGltfFolder.Name = "btnGltfFolder";
            this.btnGltfFolder.Size = new System.Drawing.Size(75, 23);
            this.btnGltfFolder.TabIndex = 8;
            this.btnGltfFolder.Text = "Browse";
            this.btnGltfFolder.UseVisualStyleBackColor = true;
            this.btnGltfFolder.Click += new System.EventHandler(this.btnGltfFolder_Click);
            //
            // lblLanguage
            //
            this.lblLanguage.AutoSize = true;
            this.lblLanguage.Location = new System.Drawing.Point(12, 102);
            this.lblLanguage.Name = "lblLanguage";
            this.lblLanguage.Size = new System.Drawing.Size(55, 13);
            this.lblLanguage.TabIndex = 9;
            this.lblLanguage.Text = "Language";
            //
            // cboLanguage
            //
            this.cboLanguage.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboLanguage.FormattingEnabled = true;
            this.cboLanguage.Location = new System.Drawing.Point(180, 99);
            this.cboLanguage.Name = "cboLanguage";
            this.cboLanguage.Size = new System.Drawing.Size(150, 21);
            this.cboLanguage.TabIndex = 10;
            //
            // chkReplace
            //
            this.chkReplace.AutoSize = true;
            this.chkReplace.Location = new System.Drawing.Point(15, 132);
            this.chkReplace.Name = "chkReplace";
            this.chkReplace.Size = new System.Drawing.Size(450, 17);
            this.chkReplace.TabIndex = 13;
            this.chkReplace.Text = "Replace the files that are already there (loses the changes made in the editors)";
            this.chkReplace.UseVisualStyleBackColor = true;
            //
            // btnImport
            //
            this.btnImport.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnImport.Location = new System.Drawing.Point(497, 97);
            this.btnImport.Name = "btnImport";
            this.btnImport.Size = new System.Drawing.Size(75, 23);
            this.btnImport.TabIndex = 11;
            this.btnImport.Text = "Import";
            this.btnImport.UseVisualStyleBackColor = true;
            this.btnImport.Click += new System.EventHandler(this.btnImport_Click);
            //
            // txtReport
            //
            this.txtReport.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtReport.Location = new System.Drawing.Point(12, 158);
            this.txtReport.Multiline = true;
            this.txtReport.Name = "txtReport";
            this.txtReport.ReadOnly = true;
            this.txtReport.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtReport.Size = new System.Drawing.Size(560, 191);
            this.txtReport.TabIndex = 12;
            //
            // DarkCloudImportEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(584, 361);
            this.Controls.Add(this.txtReport);
            this.Controls.Add(this.btnImport);
            this.Controls.Add(this.chkReplace);
            this.Controls.Add(this.cboLanguage);
            this.Controls.Add(this.lblLanguage);
            this.Controls.Add(this.btnGltfFolder);
            this.Controls.Add(this.txtGltfFolder);
            this.Controls.Add(this.lblGltfFolder);
            this.Controls.Add(this.btnUnpackedFolder);
            this.Controls.Add(this.txtUnpackedFolder);
            this.Controls.Add(this.lblUnpackedFolder);
            this.Controls.Add(this.btnExtractedFolder);
            this.Controls.Add(this.txtExtractedFolder);
            this.Controls.Add(this.lblExtractedFolder);
            this.Name = "DarkCloudImportEditor";
            this.Text = "Dark Cloud Import";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblExtractedFolder;
        private System.Windows.Forms.TextBox txtExtractedFolder;
        private System.Windows.Forms.Button btnExtractedFolder;
        private System.Windows.Forms.Label lblUnpackedFolder;
        private System.Windows.Forms.TextBox txtUnpackedFolder;
        private System.Windows.Forms.Button btnUnpackedFolder;
        private System.Windows.Forms.Label lblGltfFolder;
        private System.Windows.Forms.TextBox txtGltfFolder;
        private System.Windows.Forms.Button btnGltfFolder;
        private System.Windows.Forms.Label lblLanguage;
        private System.Windows.Forms.ComboBox cboLanguage;
        private System.Windows.Forms.CheckBox chkReplace;
        private System.Windows.Forms.Button btnImport;
        private System.Windows.Forms.TextBox txtReport;
    }
}
