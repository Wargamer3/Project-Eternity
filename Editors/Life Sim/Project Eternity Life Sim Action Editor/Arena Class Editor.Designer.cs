namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class ArenaClassEditor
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
            this.pgClass = new System.Windows.Forms.PropertyGrid();
            this.gbTraits = new System.Windows.Forms.GroupBox();
            this.lsTraits = new System.Windows.Forms.ListBox();
            this.btnAddTrait = new System.Windows.Forms.Button();
            this.btnRemoveTrait = new System.Windows.Forms.Button();
            this.menuStrip1.SuspendLayout();
            this.gbTraits.SuspendLayout();
            this.SuspendLayout();
            //
            // menuStrip1
            //
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(640, 24);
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
            // pgClass
            //
            this.pgClass.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)));
            this.pgClass.Location = new System.Drawing.Point(12, 27);
            this.pgClass.Name = "pgClass";
            this.pgClass.Size = new System.Drawing.Size(380, 380);
            this.pgClass.TabIndex = 1;
            //
            // gbTraits
            //
            this.gbTraits.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gbTraits.Controls.Add(this.lsTraits);
            this.gbTraits.Controls.Add(this.btnAddTrait);
            this.gbTraits.Controls.Add(this.btnRemoveTrait);
            this.gbTraits.Location = new System.Drawing.Point(398, 27);
            this.gbTraits.Name = "gbTraits";
            this.gbTraits.Size = new System.Drawing.Size(230, 380);
            this.gbTraits.TabIndex = 2;
            this.gbTraits.TabStop = false;
            this.gbTraits.Text = "Traits";
            //
            // lsTraits
            //
            this.lsTraits.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lsTraits.FormattingEnabled = true;
            this.lsTraits.Location = new System.Drawing.Point(6, 19);
            this.lsTraits.Name = "lsTraits";
            this.lsTraits.Size = new System.Drawing.Size(218, 316);
            this.lsTraits.TabIndex = 0;
            //
            // btnAddTrait
            //
            this.btnAddTrait.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnAddTrait.Location = new System.Drawing.Point(6, 345);
            this.btnAddTrait.Name = "btnAddTrait";
            this.btnAddTrait.Size = new System.Drawing.Size(105, 25);
            this.btnAddTrait.TabIndex = 1;
            this.btnAddTrait.Text = "Add trait";
            this.btnAddTrait.UseVisualStyleBackColor = true;
            this.btnAddTrait.Click += new System.EventHandler(this.btnAddTrait_Click);
            //
            // btnRemoveTrait
            //
            this.btnRemoveTrait.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnRemoveTrait.Location = new System.Drawing.Point(119, 345);
            this.btnRemoveTrait.Name = "btnRemoveTrait";
            this.btnRemoveTrait.Size = new System.Drawing.Size(105, 25);
            this.btnRemoveTrait.TabIndex = 2;
            this.btnRemoveTrait.Text = "Remove trait";
            this.btnRemoveTrait.UseVisualStyleBackColor = true;
            this.btnRemoveTrait.Click += new System.EventHandler(this.btnRemoveTrait_Click);
            //
            // ArenaClassEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(640, 419);
            this.Controls.Add(this.gbTraits);
            this.Controls.Add(this.pgClass);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "ArenaClassEditor";
            this.Text = "Arena Class Editor";
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbTraits.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.PropertyGrid pgClass;
        private System.Windows.Forms.GroupBox gbTraits;
        private System.Windows.Forms.ListBox lsTraits;
        private System.Windows.Forms.Button btnAddTrait;
        private System.Windows.Forms.Button btnRemoveTrait;
    }
}
