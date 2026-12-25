namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    internal sealed partial class CharacterLevelGainsEditor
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
            this.lblUniqueTraits = new System.Windows.Forms.Label();
            this.tblLevelGains = new ProjectEternity.Editors.LifeSimCharacterEditor.LevelGainTable();
            this.btnClose = new System.Windows.Forms.Button();
            this.SuspendLayout();
            //
            // lblUniqueTraits
            //
            this.lblUniqueTraits.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)));
            this.lblUniqueTraits.Location = new System.Drawing.Point(12, 9);
            this.lblUniqueTraits.Name = "lblUniqueTraits";
            this.lblUniqueTraits.Size = new System.Drawing.Size(560, 13);
            this.lblUniqueTraits.TabIndex = 1;
            this.lblUniqueTraits.AutoSize = true;
            this.lblUniqueTraits.Text = "What this character alone gains by level, outside of its class and its feat slots.";
            //
            // tblLevelGains
            //
            this.tblLevelGains.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.tblLevelGains.Location = new System.Drawing.Point(12, 28);
            this.tblLevelGains.Name = "tblLevelGains";
            this.tblLevelGains.Size = new System.Drawing.Size(562, 496);
            this.tblLevelGains.TabIndex = 2;
            //
            // btnClose
            //
            this.btnClose.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClose.Location = new System.Drawing.Point(474, 530);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(100, 25);
            this.btnClose.TabIndex = 3;
            this.btnClose.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.btnClose.Text = "Close";
            this.btnClose.UseVisualStyleBackColor = true;
            //
            // CharacterLevelGainsEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(586, 567);
            this.Controls.Add(this.btnClose);
            this.Controls.Add(this.tblLevelGains);
            this.Controls.Add(this.lblUniqueTraits);
            this.MinimumSize = new System.Drawing.Size(560, 480);
            this.Name = "CharacterLevelGainsEditor";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Unique Traits";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblUniqueTraits;
        private ProjectEternity.Editors.LifeSimCharacterEditor.LevelGainTable tblLevelGains;
        private System.Windows.Forms.Button btnClose;
    }
}
