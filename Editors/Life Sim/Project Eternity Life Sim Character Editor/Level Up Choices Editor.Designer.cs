namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class LevelUpChoicesEditor
    {
        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblChoices = new System.Windows.Forms.Label();
            this.lsChoices = new System.Windows.Forms.ListBox();
            this.lblSelection = new System.Windows.Forms.Label();
            this.cbOption = new System.Windows.Forms.ComboBox();
            this.txtSelection = new System.Windows.Forms.TextBox();
            this.lblAvailability = new System.Windows.Forms.Label();
            this.btnApply = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.SuspendLayout();
            //
            // lblChoices
            //
            this.lblChoices.AutoSize = true;
            this.lblChoices.Location = new System.Drawing.Point(12, 12);
            this.lblChoices.Name = "lblChoices";
            this.lblChoices.Size = new System.Drawing.Size(90, 13);
            this.lblChoices.TabIndex = 0;
            this.lblChoices.Text = "Level-up choices:";
            //
            // lsChoices
            //
            this.lsChoices.FormattingEnabled = true;
            this.lsChoices.Location = new System.Drawing.Point(12, 32);
            this.lsChoices.Name = "lsChoices";
            this.lsChoices.Size = new System.Drawing.Size(226, 168);
            this.lsChoices.TabIndex = 1;
            this.lsChoices.SelectedIndexChanged += new System.EventHandler(this.lsChoices_SelectedIndexChanged);
            //
            // lblSelection
            //
            this.lblSelection.AutoSize = true;
            this.lblSelection.Location = new System.Drawing.Point(252, 12);
            this.lblSelection.Name = "lblSelection";
            this.lblSelection.Size = new System.Drawing.Size(54, 13);
            this.lblSelection.TabIndex = 2;
            this.lblSelection.Text = "Selection:";
            //
            // cbOption
            //
            this.cbOption.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbOption.Enabled = false;
            this.cbOption.FormattingEnabled = true;
            this.cbOption.Location = new System.Drawing.Point(252, 32);
            this.cbOption.Name = "cbOption";
            this.cbOption.Size = new System.Drawing.Size(236, 21);
            this.cbOption.TabIndex = 3;
            this.cbOption.SelectionChangeCommitted += new System.EventHandler(this.cbOption_SelectionChangeCommitted);
            //
            // txtSelection
            //
            this.txtSelection.Location = new System.Drawing.Point(252, 32);
            this.txtSelection.MaxLength = 64;
            this.txtSelection.Name = "txtSelection";
            this.txtSelection.Size = new System.Drawing.Size(236, 20);
            this.txtSelection.TabIndex = 3;
            this.txtSelection.Visible = false;
            this.txtSelection.TextChanged += new System.EventHandler(this.txtSelection_TextChanged);
            //
            // lblAvailability
            //
            this.lblAvailability.Location = new System.Drawing.Point(252, 67);
            this.lblAvailability.Name = "lblAvailability";
            this.lblAvailability.Size = new System.Drawing.Size(236, 63);
            this.lblAvailability.TabIndex = 4;
            this.lblAvailability.Text = "No progression choices are available at this level.";
            //
            // btnApply
            //
            this.btnApply.Enabled = false;
            this.btnApply.Location = new System.Drawing.Point(332, 213);
            this.btnApply.Name = "btnApply";
            this.btnApply.Size = new System.Drawing.Size(75, 26);
            this.btnApply.TabIndex = 5;
            this.btnApply.Text = "Apply";
            this.btnApply.UseVisualStyleBackColor = true;
            this.btnApply.Click += new System.EventHandler(this.btnApply_Click);
            //
            // btnCancel
            //
            this.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCancel.Location = new System.Drawing.Point(413, 213);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(75, 26);
            this.btnCancel.TabIndex = 6;
            this.btnCancel.Text = "Cancel";
            this.btnCancel.UseVisualStyleBackColor = true;
            //
            // LevelUpChoicesEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(500, 252);
            this.Controls.Add(this.lblChoices);
            this.Controls.Add(this.lsChoices);
            this.Controls.Add(this.lblSelection);
            this.Controls.Add(this.cbOption);
            this.Controls.Add(this.txtSelection);
            this.Controls.Add(this.lblAvailability);
            this.Controls.Add(this.btnApply);
            this.Controls.Add(this.btnCancel);
            this.AcceptButton = this.btnApply;
            this.CancelButton = this.btnCancel;
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "LevelUpChoicesEditor";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Progression";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblChoices;
        private System.Windows.Forms.ListBox lsChoices;
        private System.Windows.Forms.Label lblSelection;
        private System.Windows.Forms.ComboBox cbOption;
        private System.Windows.Forms.TextBox txtSelection;
        private System.Windows.Forms.Label lblAvailability;
        private System.Windows.Forms.Button btnApply;
        private System.Windows.Forms.Button btnCancel;
    }
}
