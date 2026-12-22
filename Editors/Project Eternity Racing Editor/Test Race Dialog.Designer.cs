namespace ProjectEternity.Editors.RacingMapEditor
{
    partial class TestRaceDialog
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
            this.lblCraft = new System.Windows.Forms.Label();
            this.cboCraft = new System.Windows.Forms.ComboBox();
            this.lblDifficulty = new System.Windows.Forms.Label();
            this.cboDifficulty = new System.Windows.Forms.ComboBox();
            this.lblRaceMode = new System.Windows.Forms.Label();
            this.cboRaceMode = new System.Windows.Forms.ComboBox();
            this.lblProblems = new System.Windows.Forms.Label();
            this.lsProblems = new System.Windows.Forms.ListBox();
            this.btnStart = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // lblCraft
            // 
            this.lblCraft.AutoSize = true;
            this.lblCraft.Location = new System.Drawing.Point(12, 15);
            this.lblCraft.Name = "lblCraft";
            this.lblCraft.Size = new System.Drawing.Size(60, 13);
            this.lblCraft.TabIndex = 0;
            this.lblCraft.Text = "Ship:";
            // 
            // cboCraft
            // 
            this.cboCraft.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboCraft.Location = new System.Drawing.Point(90, 12);
            this.cboCraft.Name = "cboCraft";
            this.cboCraft.Size = new System.Drawing.Size(302, 21);
            this.cboCraft.TabIndex = 1;
            this.cboCraft.SelectedIndexChanged += new System.EventHandler(this.cboCraft_SelectedIndexChanged);
            // 
            // lblDifficulty
            // 
            this.lblDifficulty.AutoSize = true;
            this.lblDifficulty.Location = new System.Drawing.Point(12, 45);
            this.lblDifficulty.Name = "lblDifficulty";
            this.lblDifficulty.Size = new System.Drawing.Size(60, 13);
            this.lblDifficulty.TabIndex = 2;
            this.lblDifficulty.Text = "Difficulty:";
            // 
            // cboDifficulty
            // 
            this.cboDifficulty.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboDifficulty.Location = new System.Drawing.Point(90, 42);
            this.cboDifficulty.Name = "cboDifficulty";
            this.cboDifficulty.Size = new System.Drawing.Size(302, 21);
            this.cboDifficulty.TabIndex = 3;
            // 
            // lblRaceMode
            // 
            this.lblRaceMode.AutoSize = true;
            this.lblRaceMode.Location = new System.Drawing.Point(12, 75);
            this.lblRaceMode.Name = "lblRaceMode";
            this.lblRaceMode.Size = new System.Drawing.Size(60, 13);
            this.lblRaceMode.TabIndex = 4;
            this.lblRaceMode.Text = "Mode:";
            // 
            // cboRaceMode
            // 
            this.cboRaceMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboRaceMode.Location = new System.Drawing.Point(90, 72);
            this.cboRaceMode.Name = "cboRaceMode";
            this.cboRaceMode.Size = new System.Drawing.Size(302, 21);
            this.cboRaceMode.TabIndex = 5;
            // 
            // lblProblems
            // 
            this.lblProblems.AutoSize = true;
            this.lblProblems.Location = new System.Drawing.Point(12, 106);
            this.lblProblems.Name = "lblProblems";
            this.lblProblems.Size = new System.Drawing.Size(40, 13);
            this.lblProblems.TabIndex = 6;
            this.lblProblems.Text = "Track:";
            // 
            // lsProblems
            // 
            this.lsProblems.FormattingEnabled = true;
            this.lsProblems.HorizontalScrollbar = true;
            this.lsProblems.Location = new System.Drawing.Point(12, 124);
            this.lsProblems.Name = "lsProblems";
            this.lsProblems.SelectionMode = System.Windows.Forms.SelectionMode.None;
            this.lsProblems.Size = new System.Drawing.Size(380, 121);
            this.lsProblems.TabIndex = 7;
            // 
            // btnStart
            // 
            this.btnStart.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.btnStart.Location = new System.Drawing.Point(186, 256);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(110, 23);
            this.btnStart.TabIndex = 8;
            this.btnStart.Text = "Start";
            this.btnStart.UseVisualStyleBackColor = true;
            // 
            // btnCancel
            // 
            this.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCancel.Location = new System.Drawing.Point(302, 256);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(90, 23);
            this.btnCancel.TabIndex = 9;
            this.btnCancel.Text = "Cancel";
            this.btnCancel.UseVisualStyleBackColor = true;
            // 
            // TestRaceDialog
            // 
            this.AcceptButton = this.btnStart;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnCancel;
            this.ClientSize = new System.Drawing.Size(404, 291);
            this.Controls.Add(this.lblCraft);
            this.Controls.Add(this.cboCraft);
            this.Controls.Add(this.lblDifficulty);
            this.Controls.Add(this.cboDifficulty);
            this.Controls.Add(this.lblRaceMode);
            this.Controls.Add(this.cboRaceMode);
            this.Controls.Add(this.lblProblems);
            this.Controls.Add(this.lsProblems);
            this.Controls.Add(this.btnStart);
            this.Controls.Add(this.btnCancel);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "TestRaceDialog";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Test Race";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblCraft;
        private System.Windows.Forms.ComboBox cboCraft;
        private System.Windows.Forms.Label lblDifficulty;
        private System.Windows.Forms.ComboBox cboDifficulty;
        private System.Windows.Forms.Label lblRaceMode;
        private System.Windows.Forms.ComboBox cboRaceMode;
        private System.Windows.Forms.Label lblProblems;
        private System.Windows.Forms.ListBox lsProblems;
        private System.Windows.Forms.Button btnStart;
        private System.Windows.Forms.Button btnCancel;
    }
}
