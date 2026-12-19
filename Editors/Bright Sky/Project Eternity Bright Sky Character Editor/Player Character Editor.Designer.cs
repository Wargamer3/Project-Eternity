namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    partial class PlayerCharacterEditor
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
            this.pgCharacter = new System.Windows.Forms.PropertyGrid();
            this.mnuToolBar = new System.Windows.Forms.MenuStrip();
            this.tsmSave = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuToolBar.SuspendLayout();
            this.SuspendLayout();
            //
            // pgCharacter
            //
            this.pgCharacter.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pgCharacter.LineColor = System.Drawing.SystemColors.ControlDark;
            this.pgCharacter.Location = new System.Drawing.Point(0, 24);
            this.pgCharacter.Name = "pgCharacter";
            this.pgCharacter.Size = new System.Drawing.Size(464, 637);
            this.pgCharacter.TabIndex = 1;
            //
            // mnuToolBar
            //
            this.mnuToolBar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.mnuToolBar.Location = new System.Drawing.Point(0, 0);
            this.mnuToolBar.Name = "mnuToolBar";
            this.mnuToolBar.Size = new System.Drawing.Size(464, 24);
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
            // PlayerCharacterEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(464, 661);
            this.Controls.Add(this.pgCharacter);
            this.Controls.Add(this.mnuToolBar);
            this.MainMenuStrip = this.mnuToolBar;
            this.Name = "PlayerCharacterEditor";
            this.Text = "Character Editor";
            this.mnuToolBar.ResumeLayout(false);
            this.mnuToolBar.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.PropertyGrid pgCharacter;
        private System.Windows.Forms.MenuStrip mnuToolBar;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
    }
}
