namespace ProjectEternity.Editors.SorcererStreetShrineEditor
{
    partial class ShrineEventEditor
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
            this.gbEventInformation = new System.Windows.Forms.GroupBox();
            this.lblName = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.lblDescription = new System.Windows.Forms.Label();
            this.txtDescription = new System.Windows.Forms.TextBox();
            this.lblOracleAnimation = new System.Windows.Forms.Label();
            this.txtOracleAnimation = new System.Windows.Forms.TextBox();
            this.btnSetOracleAnimation = new System.Windows.Forms.Button();
            this.cbOminousOpening = new System.Windows.Forms.CheckBox();
            this.lblSkill = new System.Windows.Forms.Label();
            this.txtSkill = new System.Windows.Forms.TextBox();
            this.btnSetSkill = new System.Windows.Forms.Button();
            this.menuStrip1.SuspendLayout();
            this.gbEventInformation.SuspendLayout();
            this.SuspendLayout();
            //
            // menuStrip1
            //
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(334, 24);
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
            // gbEventInformation
            //
            this.gbEventInformation.Controls.Add(this.lblName);
            this.gbEventInformation.Controls.Add(this.txtName);
            this.gbEventInformation.Controls.Add(this.lblDescription);
            this.gbEventInformation.Controls.Add(this.txtDescription);
            this.gbEventInformation.Controls.Add(this.lblOracleAnimation);
            this.gbEventInformation.Controls.Add(this.txtOracleAnimation);
            this.gbEventInformation.Controls.Add(this.btnSetOracleAnimation);
            this.gbEventInformation.Controls.Add(this.cbOminousOpening);
            this.gbEventInformation.Controls.Add(this.lblSkill);
            this.gbEventInformation.Controls.Add(this.txtSkill);
            this.gbEventInformation.Controls.Add(this.btnSetSkill);
            this.gbEventInformation.Location = new System.Drawing.Point(12, 27);
            this.gbEventInformation.Name = "gbEventInformation";
            this.gbEventInformation.Size = new System.Drawing.Size(310, 280);
            this.gbEventInformation.TabIndex = 1;
            this.gbEventInformation.TabStop = false;
            this.gbEventInformation.Text = "Event Information";
            //
            // lblName
            //
            this.lblName.AutoSize = true;
            this.lblName.Location = new System.Drawing.Point(6, 22);
            this.lblName.Name = "lblName";
            this.lblName.Size = new System.Drawing.Size(38, 13);
            this.lblName.TabIndex = 0;
            this.lblName.Text = "Name:";
            //
            // txtName
            //
            this.txtName.Location = new System.Drawing.Point(6, 38);
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(298, 20);
            this.txtName.TabIndex = 1;
            //
            // lblDescription
            //
            this.lblDescription.AutoSize = true;
            this.lblDescription.Location = new System.Drawing.Point(6, 66);
            this.lblDescription.Name = "lblDescription";
            this.lblDescription.Size = new System.Drawing.Size(63, 13);
            this.lblDescription.TabIndex = 2;
            this.lblDescription.Text = "Description:";
            //
            // txtDescription
            //
            this.txtDescription.AcceptsReturn = true;
            this.txtDescription.Location = new System.Drawing.Point(6, 82);
            this.txtDescription.Multiline = true;
            this.txtDescription.Name = "txtDescription";
            this.txtDescription.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtDescription.Size = new System.Drawing.Size(298, 60);
            this.txtDescription.TabIndex = 3;
            //
            // lblOracleAnimation
            //
            this.lblOracleAnimation.AutoSize = true;
            this.lblOracleAnimation.Location = new System.Drawing.Point(6, 156);
            this.lblOracleAnimation.Name = "lblOracleAnimation";
            this.lblOracleAnimation.Size = new System.Drawing.Size(89, 13);
            this.lblOracleAnimation.TabIndex = 4;
            this.lblOracleAnimation.Text = "Oracle Animation:";
            //
            // txtOracleAnimation
            //
            this.txtOracleAnimation.Location = new System.Drawing.Point(6, 172);
            this.txtOracleAnimation.Name = "txtOracleAnimation";
            this.txtOracleAnimation.ReadOnly = true;
            this.txtOracleAnimation.Size = new System.Drawing.Size(254, 20);
            this.txtOracleAnimation.TabIndex = 5;
            this.txtOracleAnimation.TabStop = false;
            //
            // btnSetOracleAnimation
            //
            this.btnSetOracleAnimation.Location = new System.Drawing.Point(266, 170);
            this.btnSetOracleAnimation.Name = "btnSetOracleAnimation";
            this.btnSetOracleAnimation.Size = new System.Drawing.Size(38, 23);
            this.btnSetOracleAnimation.TabIndex = 6;
            this.btnSetOracleAnimation.Text = "Set";
            this.btnSetOracleAnimation.UseVisualStyleBackColor = true;
            this.btnSetOracleAnimation.Click += new System.EventHandler(this.btnSetOracleAnimation_Click);
            //
            // cbOminousOpening
            //
            this.cbOminousOpening.AutoSize = true;
            this.cbOminousOpening.Location = new System.Drawing.Point(6, 200);
            this.cbOminousOpening.Name = "cbOminousOpening";
            this.cbOminousOpening.Size = new System.Drawing.Size(108, 17);
            this.cbOminousOpening.TabIndex = 7;
            this.cbOminousOpening.Text = "Ominous opening";
            this.cbOminousOpening.UseVisualStyleBackColor = true;
            //
            // lblSkill
            //
            this.lblSkill.AutoSize = true;
            this.lblSkill.Location = new System.Drawing.Point(6, 228);
            this.lblSkill.Name = "lblSkill";
            this.lblSkill.Size = new System.Drawing.Size(62, 13);
            this.lblSkill.TabIndex = 8;
            this.lblSkill.Text = "Skill Chain:";
            //
            // txtSkill
            //
            this.txtSkill.Location = new System.Drawing.Point(6, 244);
            this.txtSkill.Name = "txtSkill";
            this.txtSkill.ReadOnly = true;
            this.txtSkill.Size = new System.Drawing.Size(254, 20);
            this.txtSkill.TabIndex = 9;
            this.txtSkill.TabStop = false;
            //
            // btnSetSkill
            //
            this.btnSetSkill.Location = new System.Drawing.Point(266, 242);
            this.btnSetSkill.Name = "btnSetSkill";
            this.btnSetSkill.Size = new System.Drawing.Size(38, 23);
            this.btnSetSkill.TabIndex = 10;
            this.btnSetSkill.Text = "Set";
            this.btnSetSkill.UseVisualStyleBackColor = true;
            this.btnSetSkill.Click += new System.EventHandler(this.btnSetSkill_Click);
            //
            // ShrineEventEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(334, 319);
            this.Controls.Add(this.gbEventInformation);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "ShrineEventEditor";
            this.Text = "Shrine Event Editor";
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbEventInformation.ResumeLayout(false);
            this.gbEventInformation.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.GroupBox gbEventInformation;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Label lblDescription;
        private System.Windows.Forms.TextBox txtDescription;
        private System.Windows.Forms.Label lblOracleAnimation;
        private System.Windows.Forms.TextBox txtOracleAnimation;
        private System.Windows.Forms.Button btnSetOracleAnimation;
        private System.Windows.Forms.CheckBox cbOminousOpening;
        private System.Windows.Forms.Label lblSkill;
        private System.Windows.Forms.TextBox txtSkill;
        private System.Windows.Forms.Button btnSetSkill;
    }
}
